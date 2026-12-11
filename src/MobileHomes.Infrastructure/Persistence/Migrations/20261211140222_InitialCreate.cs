using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MobileHomes.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261211140222_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Lots",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Number = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Lots", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Residents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FirstName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                LastName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                PreferredLanguage = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                BillingPreference = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                Remarks = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                Address_City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Address_Country = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Address_HouseNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                Address_PostalCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                Address_Street = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                PhoneNumbers = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Residents", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Occupancies",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                GroundTenure = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                LotId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Occupancies", x => x.Id);
                table.ForeignKey(
                    name: "FK_Occupancies_Lots_LotId",
                    column: x => x.LotId,
                    principalTable: "Lots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "OccupancyResidents",
            columns: table => new
            {
                ResidentId = table.Column<Guid>(type: "uuid", nullable: false),
                OccupancyId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OccupancyResidents", x => new { x.OccupancyId, x.ResidentId });
                table.ForeignKey(
                    name: "FK_OccupancyResidents_Occupancies_OccupancyId",
                    column: x => x.OccupancyId,
                    principalTable: "Occupancies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_OccupancyResidents_Residents_ResidentId",
                    column: x => x.ResidentId,
                    principalTable: "Residents",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Lots_Number",
            table: "Lots",
            column: "Number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Occupancies_LotId_Current",
            table: "Occupancies",
            column: "LotId",
            unique: true,
            filter: "\"EndDate\" IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_OccupancyResidents_ResidentId",
            table: "OccupancyResidents",
            column: "ResidentId");

        migrationBuilder.CreateIndex(
            name: "IX_Residents_LastName_FirstName",
            table: "Residents",
            columns: new[] { "LastName", "FirstName" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OccupancyResidents");

        migrationBuilder.DropTable(
            name: "Occupancies");

        migrationBuilder.DropTable(
            name: "Residents");

        migrationBuilder.DropTable(
            name: "Lots");
    }
}
