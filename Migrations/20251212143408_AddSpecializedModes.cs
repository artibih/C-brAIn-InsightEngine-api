using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cbrain.Migrations
{
    /// <inheritdoc />
    public partial class AddSpecializedModes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChatSessions_SpecializedMode_SpecializedModeId",
                table: "ChatSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_SpecializedModeExample_SpecializedMode_SpecializedModeId",
                table: "SpecializedModeExample");

            migrationBuilder.DropForeignKey(
                name: "FK_SpecializedModeFile_SpecializedMode_SpecializedModeId",
                table: "SpecializedModeFile");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SpecializedModeFile",
                table: "SpecializedModeFile");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SpecializedModeExample",
                table: "SpecializedModeExample");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SpecializedMode",
                table: "SpecializedMode");

            migrationBuilder.RenameTable(
                name: "SpecializedModeFile",
                newName: "SpecializedModeFiles");

            migrationBuilder.RenameTable(
                name: "SpecializedModeExample",
                newName: "SpecializedModeExamples");

            migrationBuilder.RenameTable(
                name: "SpecializedMode",
                newName: "SpecializedModes");

            migrationBuilder.RenameIndex(
                name: "IX_SpecializedModeFile_SpecializedModeId",
                table: "SpecializedModeFiles",
                newName: "IX_SpecializedModeFiles_SpecializedModeId");

            migrationBuilder.RenameIndex(
                name: "IX_SpecializedModeExample_SpecializedModeId",
                table: "SpecializedModeExamples",
                newName: "IX_SpecializedModeExamples_SpecializedModeId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SpecializedModeFiles",
                table: "SpecializedModeFiles",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SpecializedModeExamples",
                table: "SpecializedModeExamples",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SpecializedModes",
                table: "SpecializedModes",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ChatSessions_SpecializedModes_SpecializedModeId",
                table: "ChatSessions",
                column: "SpecializedModeId",
                principalTable: "SpecializedModes",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SpecializedModeExamples_SpecializedModes_SpecializedModeId",
                table: "SpecializedModeExamples",
                column: "SpecializedModeId",
                principalTable: "SpecializedModes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SpecializedModeFiles_SpecializedModes_SpecializedModeId",
                table: "SpecializedModeFiles",
                column: "SpecializedModeId",
                principalTable: "SpecializedModes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChatSessions_SpecializedModes_SpecializedModeId",
                table: "ChatSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_SpecializedModeExamples_SpecializedModes_SpecializedModeId",
                table: "SpecializedModeExamples");

            migrationBuilder.DropForeignKey(
                name: "FK_SpecializedModeFiles_SpecializedModes_SpecializedModeId",
                table: "SpecializedModeFiles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SpecializedModes",
                table: "SpecializedModes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SpecializedModeFiles",
                table: "SpecializedModeFiles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SpecializedModeExamples",
                table: "SpecializedModeExamples");

            migrationBuilder.RenameTable(
                name: "SpecializedModes",
                newName: "SpecializedMode");

            migrationBuilder.RenameTable(
                name: "SpecializedModeFiles",
                newName: "SpecializedModeFile");

            migrationBuilder.RenameTable(
                name: "SpecializedModeExamples",
                newName: "SpecializedModeExample");

            migrationBuilder.RenameIndex(
                name: "IX_SpecializedModeFiles_SpecializedModeId",
                table: "SpecializedModeFile",
                newName: "IX_SpecializedModeFile_SpecializedModeId");

            migrationBuilder.RenameIndex(
                name: "IX_SpecializedModeExamples_SpecializedModeId",
                table: "SpecializedModeExample",
                newName: "IX_SpecializedModeExample_SpecializedModeId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SpecializedMode",
                table: "SpecializedMode",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SpecializedModeFile",
                table: "SpecializedModeFile",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SpecializedModeExample",
                table: "SpecializedModeExample",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ChatSessions_SpecializedMode_SpecializedModeId",
                table: "ChatSessions",
                column: "SpecializedModeId",
                principalTable: "SpecializedMode",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SpecializedModeExample_SpecializedMode_SpecializedModeId",
                table: "SpecializedModeExample",
                column: "SpecializedModeId",
                principalTable: "SpecializedMode",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SpecializedModeFile_SpecializedMode_SpecializedModeId",
                table: "SpecializedModeFile",
                column: "SpecializedModeId",
                principalTable: "SpecializedMode",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
