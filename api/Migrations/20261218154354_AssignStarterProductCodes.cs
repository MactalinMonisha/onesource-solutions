using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OneSource.Api.Migrations
{
    /// <summary>
    /// Gives the starter products their codes (001 to 015). On a new database BackfillProductCodes ran
    /// before these products were added, so they were left without one. Existing codes are never changed.
    /// </summary>
    public partial class AssignStarterProductCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Products" AS product
                SET "ProductCode" = starter.code
                FROM (VALUES
                    (1, 'K10 Electronic Tax Register', '001'),
                    (2, 'Ace Control Unit', '002'),
                    (3, 'Hospitality & Restaurant Systems', '003'),
                    (4, 'Payroll & HR Systems', '004'),
                    (5, 'Phoenix Cash Drawer', '005'),
                    (6, 'Phoenix BC25 Table Scanner', '006'),
                    (7, 'Phoenix BC108 Wireless Scanner', '007'),
                    (8, 'Phoenix Bluetooth Thermal Printer', '008'),
                    (9, 'Thermal Paper Rolls', '009'),
                    (10, 'Structured Cabling & Networking', '010'),
                    (11, 'Server & IT Infrastructure Setup', '011'),
                    (12, 'Annual Maintenance Contracts', '012'),
                    (13, 'CCTV Systems with Remote Monitoring', '013'),
                    (14, 'PTZ & Dome Cameras', '014'),
                    (15, 'Scalable DVR Systems', '015')
                ) AS starter (id, name, code)
                WHERE product."ProductId" = starter.id
                  AND product."ProductName" = starter.name
                  AND (product."ProductCode" IS NULL OR BTRIM(product."ProductCode") = '')
                  AND NOT EXISTS (SELECT 1 FROM "Products" AS other WHERE other."ProductCode" = starter.code);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The codes stay: they cannot be told apart from codes typed in by an admin.
        }
    }
}
