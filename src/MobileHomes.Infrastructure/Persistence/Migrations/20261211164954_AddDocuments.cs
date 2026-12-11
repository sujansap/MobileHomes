using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MobileHomes.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261211164954_AddDocuments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DocumentTypes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                NormalizedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                IsConfidential = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DocumentTypes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Documents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                LotId = table.Column<Guid>(type: "uuid", nullable: false),
                ResidentId = table.Column<Guid>(type: "uuid", nullable: true),
                DocumentTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                StorageKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                DocumentDate = table.Column<DateOnly>(type: "date", nullable: true),
                Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                UploadedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UploadedByUserId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Documents", x => x.Id);
                table.ForeignKey(
                    name: "FK_Documents_AspNetUsers_UploadedByUserId",
                    column: x => x.UploadedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Documents_DocumentTypes_DocumentTypeId",
                    column: x => x.DocumentTypeId,
                    principalTable: "DocumentTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Documents_Lots_LotId",
                    column: x => x.LotId,
                    principalTable: "Lots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Documents_Residents_ResidentId",
                    column: x => x.ResidentId,
                    principalTable: "Residents",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Documents_DocumentTypeId",
            table: "Documents",
            column: "DocumentTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_Documents_LotId",
            table: "Documents",
            column: "LotId");

        migrationBuilder.CreateIndex(
            name: "IX_Documents_ResidentId",
            table: "Documents",
            column: "ResidentId");

        migrationBuilder.CreateIndex(
            name: "IX_Documents_StorageKey",
            table: "Documents",
            column: "StorageKey",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Documents_UploadedByUserId",
            table: "Documents",
            column: "UploadedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_DocumentTypes_NormalizedName",
            table: "DocumentTypes",
            column: "NormalizedName",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Documents");

        migrationBuilder.DropTable(
            name: "DocumentTypes");
    }
}
