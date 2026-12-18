using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OneSource.Api.Services;

/// <summary>Raised when an image could not be stored. The message is safe to show to an admin.</summary>
public class ImageStorageException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Stores product photos and returns the address to save with the product. Uses Cloudinary when CLOUDINARY_URL
/// is set. Otherwise development uses wwwroot, and a live server refuses, because hosts such as Render
/// delete local files on every restart.
/// </summary>
public class ProductImageStorage(HttpClient http, IConfiguration configuration, IWebHostEnvironment env, ILogger<ProductImageStorage> logger)
{
    public const string SettingName = "CLOUDINARY_URL";
    public const long MaxImageSize = 10_000_000; // Cloudinary's free plan limit

    private readonly CloudinaryAccount? account = CloudinaryAccount.Parse(configuration[SettingName]);

    public async Task<string> SaveAsync(IFormFile file, string extension, int productId, string localFolder, CancellationToken cancellationToken)
    {
        if (account is not null) return await UploadAsync(account, file, extension, productId, cancellationToken);
        if (env.IsDevelopment()) return await SaveLocallyAsync(file, extension, localFolder, cancellationToken);
        throw new ImageStorageException($"Photo storage is not set up yet. Add {SettingName} to the server settings, then try again.");
    }

    private async Task<string> UploadAsync(CloudinaryAccount cloud, IFormFile file, string extension, int productId, CancellationToken cancellationToken)
    {
        // Cloudinary expects the signed fields in alphabetical order, followed by the secret.
        var folder = $"onesource/products/{productId}";
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var signature = Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes($"folder={folder}&timestamp={timestamp}{cloud.ApiSecret}")));

        await using var stream = file.OpenReadStream();
        using var form = new MultipartFormDataContent
        {
            { new StringContent(cloud.ApiKey), "api_key" },
            { new StringContent(folder), "folder" },
            { new StringContent(timestamp), "timestamp" },
            { new StringContent(signature), "signature" },
            { new StreamContent(stream), "file", $"photo{extension}" }
        };

        try
        {
            using var response = await http.PostAsync($"https://api.cloudinary.com/v1_1/{cloud.CloudName}/image/upload", form, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Cloudinary refused an upload ({Status}): {Body}", (int)response.StatusCode, body);
                throw new ImageStorageException(response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden
                    ? $"The photo storage login was refused. Check {SettingName} in the server settings."
                    : "The photo storage service could not accept this photo. Please try again.");
            }

            using var json = JsonDocument.Parse(body);
            var url = json.RootElement.GetProperty("secure_url").GetString()!;
            // Serve a screen-sized copy in the best format for each browser. The original is kept.
            return url.Replace("/image/upload/", "/image/upload/c_limit,w_1600/f_auto,q_auto/");
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or KeyNotFoundException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogError(exception, "Could not upload a product photo to Cloudinary.");
            throw new ImageStorageException("The photo storage service could not be reached. Please try again.", exception);
        }
    }

    private async Task<string> SaveLocallyAsync(IFormFile file, string extension, string folder, CancellationToken cancellationToken)
    {
        var webRootPath = string.IsNullOrEmpty(env.WebRootPath) ? Path.Combine(AppContext.BaseDirectory, "wwwroot") : env.WebRootPath;
        var targetDirectory = Path.Combine(webRootPath, "product-images", folder);
        Directory.CreateDirectory(targetDirectory);

        var fileName = $"{Guid.NewGuid()}{extension}";
        await using var stream = new FileStream(Path.Combine(targetDirectory, fileName), FileMode.CreateNew);
        await file.CopyToAsync(stream, cancellationToken);
        return $"/product-images/{folder}/{fileName}".Replace("\\", "/");
    }
}

/// <summary>The account details inside a CLOUDINARY_URL: cloudinary://key:secret@cloud-name.</summary>
public record CloudinaryAccount(string CloudName, string ApiKey, string ApiSecret)
{
    public static CloudinaryAccount? Parse(string? value)
    {
        value = value?.Trim();
        // The Cloudinary dashboard copies the whole "CLOUDINARY_URL=..." line.
        var prefix = ProductImageStorage.SettingName + "=";
        if (value?.StartsWith(prefix, StringComparison.Ordinal) == true) value = value[prefix.Length..];
        if (string.IsNullOrEmpty(value)) return null;

        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "cloudinary" && !value.Contains('<')
            && uri.UserInfo.Split(':') is [{ Length: > 0 } key, { Length: > 0 } secret] && uri.Host.Length > 0)
            return new CloudinaryAccount(value[(value.LastIndexOf('@') + 1)..].TrimEnd('/'), Uri.UnescapeDataString(key), Uri.UnescapeDataString(secret));

        // Never include the value here: it holds the secret.
        throw new InvalidOperationException($"{ProductImageStorage.SettingName} must look like cloudinary://key:secret@cloud-name, with your real key and secret.");
    }
}
