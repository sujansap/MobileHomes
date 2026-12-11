using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MobileHomes.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261211150818_AddNotes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "NoteCategories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                NormalizedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NoteCategories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Notes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AuthorUserId = table.Column<string>(type: "text", nullable: false),
                LotId = table.Column<Guid>(type: "uuid", nullable: true),
                ResidentId = table.Column<Guid>(type: "uuid", nullable: true),
                CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                Text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                EditedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                EditedByUserId = table.Column<string>(type: "text", nullable: true),
                VoidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                VoidedByUserId = table.Column<string>(type: "text", nullable: true),
                VoidReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notes", x => x.Id);
                table.ForeignKey(
                    name: "FK_Notes_AspNetUsers_AuthorUserId",
                    column: x => x.AuthorUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Notes_AspNetUsers_EditedByUserId",
                    column: x => x.EditedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Notes_AspNetUsers_VoidedByUserId",
                    column: x => x.VoidedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Notes_Lots_LotId",
                    column: x => x.LotId,
                    principalTable: "Lots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Notes_NoteCategories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "NoteCategories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Notes_Residents_ResidentId",
                    column: x => x.ResidentId,
                    principalTable: "Residents",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "NoteFollowUps",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AuthorUserId = table.Column<string>(type: "text", nullable: false),
                Text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                OldStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                NewStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                NoteId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NoteFollowUps", x => x.Id);
                table.ForeignKey(
                    name: "FK_NoteFollowUps_AspNetUsers_AuthorUserId",
                    column: x => x.AuthorUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_NoteFollowUps_Notes_NoteId",
                    column: x => x.NoteId,
                    principalTable: "Notes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_NoteCategories_NormalizedName",
            table: "NoteCategories",
            column: "NormalizedName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_NoteFollowUps_AuthorUserId",
            table: "NoteFollowUps",
            column: "AuthorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_NoteFollowUps_NoteId",
            table: "NoteFollowUps",
            column: "NoteId");

        migrationBuilder.CreateIndex(
            name: "IX_Notes_AuthorUserId",
            table: "Notes",
            column: "AuthorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Notes_CategoryId",
            table: "Notes",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_Notes_EditedByUserId",
            table: "Notes",
            column: "EditedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Notes_LotId",
            table: "Notes",
            column: "LotId");

        migrationBuilder.CreateIndex(
            name: "IX_Notes_OccurredAt",
            table: "Notes",
            column: "OccurredAt");

        migrationBuilder.CreateIndex(
            name: "IX_Notes_ResidentId",
            table: "Notes",
            column: "ResidentId");

        migrationBuilder.CreateIndex(
            name: "IX_Notes_Status",
            table: "Notes",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Notes_VoidedByUserId",
            table: "Notes",
            column: "VoidedByUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "NoteFollowUps");

        migrationBuilder.DropTable(
            name: "Notes");

        migrationBuilder.DropTable(
            name: "NoteCategories");
    }
}
