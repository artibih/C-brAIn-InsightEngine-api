using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cbrain.Migrations
{
    /// <inheritdoc />
    public partial class AddSpecializedModeToChatSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SpecializedModeId",
                table: "ChatSessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SpecializedMode",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    StandardsText = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecializedMode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SpecializedModeExample",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SpecializedModeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExampleType = table.Column<string>(type: "text", nullable: false),
                    FileName = table.Column<string>(type: "text", nullable: false),
                    StoredFileName = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecializedModeExample", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpecializedModeExample_SpecializedMode_SpecializedModeId",
                        column: x => x.SpecializedModeId,
                        principalTable: "SpecializedMode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SpecializedModeFile",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SpecializedModeId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "text", nullable: false),
                    StoredFileName = table.Column<string>(type: "text", nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecializedModeFile", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpecializedModeFile_SpecializedMode_SpecializedModeId",
                        column: x => x.SpecializedModeId,
                        principalTable: "SpecializedMode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChatSessions_SpecializedModeId",
                table: "ChatSessions",
                column: "SpecializedModeId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModeExample_SpecializedModeId",
                table: "SpecializedModeExample",
                column: "SpecializedModeId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModeFile_SpecializedModeId",
                table: "SpecializedModeFile",
                column: "SpecializedModeId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChatSessions_SpecializedMode_SpecializedModeId",
                table: "ChatSessions",
                column: "SpecializedModeId",
                principalTable: "SpecializedMode",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChatSessions_SpecializedMode_SpecializedModeId",
                table: "ChatSessions");

            migrationBuilder.DropTable(
                name: "SpecializedModeExample");

            migrationBuilder.DropTable(
                name: "SpecializedModeFile");

            migrationBuilder.DropTable(
                name: "SpecializedMode");

            migrationBuilder.DropIndex(
                name: "IX_ChatSessions_SpecializedModeId",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "SpecializedModeId",
                table: "ChatSessions");
        }
    }
}
