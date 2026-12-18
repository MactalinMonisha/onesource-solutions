namespace OneSource.Api.Services;

/// <summary>Shared checks for uploaded images. The stored extension always comes from here, never from the client's file name.</summary>
public static class ImageFiles
{
    private static readonly IReadOnlyDictionary<string, string> AllowedTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
        ["image/gif"] = ".gif"
    };

    /// <summary>Returns the safe extension, or null when the declared type or the file contents are not a supported image.</summary>
    public static async Task<string?> GetSafeExtensionAsync(IFormFile file)
    {
        if (!AllowedTypes.TryGetValue(file.ContentType ?? string.Empty, out var extension)) return null;

        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);

        var matches = extension switch
        {
            ".jpg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8
                && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".webp" => bytesRead >= 12
                && header.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            ".gif" => bytesRead >= 6
                && (header.AsSpan(0, 6).SequenceEqual("GIF87a"u8) || header.AsSpan(0, 6).SequenceEqual("GIF89a"u8)),
            _ => false
        };
        return matches ? extension : null;
    }
}
