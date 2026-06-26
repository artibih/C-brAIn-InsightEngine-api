using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cbrain.Migrations
{
    /// <inheritdoc />
    public partial class PendingModelChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChatSessions_SpecializedModes_SpecializedModeId",
                table: "ChatSessions");

            migrationBuilder.DropTable(
                name: "SpecializedModeExamples");

            migrationBuilder.DropTable(
                name: "SpecializedModeFiles");

            migrationBuilder.DropTable(
                name: "SpecializedModes");

            migrationBuilder.DropIndex(
                name: "IX_ChatSessions_SpecializedModeId",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "SpecializedModeId",
                table: "ChatSessions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SpecializedModeId",
                table: "ChatSessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SpecializedModes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    OrganizationId = table.Column<int>(type: "integer", nullable: false),
                    StandardsText = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecializedModes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SpecializedModeExamples",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ExampleType = table.Column<string>(type: "text", nullable: false),
                    FileMetadataId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "text", nullable: false),
                    SpecializedModeId = table.Column<Guid>(type: "uuid", nullable: false),
                    StoredFileName = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecializedModeExamples", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpecializedModeExamples_FileMetadata_FileMetadataId",
                        column: x => x.FileMetadataId,
                        principalTable: "FileMetadata",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SpecializedModeExamples_SpecializedModes_SpecializedModeId",
                        column: x => x.SpecializedModeId,
                        principalTable: "SpecializedModes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SpecializedModeFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileMetadataId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "text", nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    SpecializedModeId = table.Column<Guid>(type: "uuid", nullable: false),
                    StoredFileName = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecializedModeFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpecializedModeFiles_FileMetadata_FileMetadataId",
                        column: x => x.FileMetadataId,
                        principalTable: "FileMetadata",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SpecializedModeFiles_SpecializedModes_SpecializedModeId",
                        column: x => x.SpecializedModeId,
                        principalTable: "SpecializedModes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChatSessions_SpecializedModeId",
                table: "ChatSessions",
                column: "SpecializedModeId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModeExamples_FileMetadataId",
                table: "SpecializedModeExamples",
                column: "FileMetadataId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModeExamples_SpecializedModeId",
                table: "SpecializedModeExamples",
                column: "SpecializedModeId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModeFiles_FileMetadataId",
                table: "SpecializedModeFiles",
                column: "FileMetadataId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModeFiles_SpecializedModeId",
                table: "SpecializedModeFiles",
                column: "SpecializedModeId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModes_OrganizationId_CreatedByUserId_IsDeleted_C~",
                table: "SpecializedModes",
                columns: new[] { "OrganizationId", "CreatedByUserId", "IsDeleted", "CreatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_ChatSessions_SpecializedModes_SpecializedModeId",
                table: "ChatSessions",
                column: "SpecializedModeId",
                principalTable: "SpecializedModes",
                principalColumn: "Id");
        }
    }
}
