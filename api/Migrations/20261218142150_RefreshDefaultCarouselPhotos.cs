using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OneSource.Api.Migrations
{
    /// <summary>
    /// Replaces the original default carousel photos. Slides that use any other image are left alone.
    /// </summary>
    public partial class RefreshDefaultCarouselPhotos : Migration
    {
        private static readonly (string OldPhoto, string OldAlt, string NewPhoto, string NewAlt)[] Photos =
        [
            ("1558494949-ef010cbdcc31", "Rows of server racks in a modern data center",
             "1544197150-b99a580bb7a8", "Blue ethernet cable plugged into a numbered network patch panel"),
            ("1518770660439-4636190af475", "Close-up of modern computer components and circuit board",
             "1550751827-4bd374c3f58b", "Glowing teal electronic circuit diagram"),
            ("1497366754035-f200968a6e72", "Bright, connected modern office workspace",
             "1551288049-bebda4e38f71", "Performance analytics dashboard on a laptop screen"),
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var photo in Photos)
                ReplacePhoto(migrationBuilder, photo.OldPhoto, photo.OldAlt, photo.NewPhoto, photo.NewAlt);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var photo in Photos)
                ReplacePhoto(migrationBuilder, photo.NewPhoto, photo.NewAlt, photo.OldPhoto, photo.OldAlt);
        }

        private static void ReplacePhoto(MigrationBuilder migrationBuilder, string fromPhoto, string fromAlt, string toPhoto, string toAlt)
        {
            migrationBuilder.Sql(
                $"""
                UPDATE "CarouselSlides"
                SET "ImageUrl" = '{PhotoUrl(toPhoto)}',
                    "AltText" = CASE WHEN "AltText" = '{fromAlt}' THEN '{toAlt}' ELSE "AltText" END
                WHERE "ImageUrl" = '{PhotoUrl(fromPhoto)}';
                """);
        }

        private static string PhotoUrl(string photo) =>
            $"https://images.unsplash.com/photo-{photo}?auto=format&fit=crop&w=2000&q=85";
    }
}
