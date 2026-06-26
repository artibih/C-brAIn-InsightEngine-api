using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cbrain.Migrations
{
    /// <inheritdoc />
    public partial class FixSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "FileMetadataId",
                table: "SpecializedModeFiles",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "FileMetadataId",
                table: "SpecializedModeExamples",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "ThumbnailContentType",
                table: "FileMetadata",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ThumbnailStoredFileName",
                table: "FileMetadata",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModeFiles_FileMetadataId",
                table: "SpecializedModeFiles",
                column: "FileMetadataId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModeExamples_FileMetadataId",
                table: "SpecializedModeExamples",
                column: "FileMetadataId");

            migrationBuilder.AddForeignKey(
                name: "FK_SpecializedModeExamples_FileMetadata_FileMetadataId",
                table: "SpecializedModeExamples",
                column: "FileMetadataId",
                principalTable: "FileMetadata",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SpecializedModeFiles_FileMetadata_FileMetadataId",
                table: "SpecializedModeFiles",
                column: "FileMetadataId",
                principalTable: "FileMetadata",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SpecializedModeExamples_FileMetadata_FileMetadataId",
                table: "SpecializedModeExamples");

            migrationBuilder.DropForeignKey(
                name: "FK_SpecializedModeFiles_FileMetadata_FileMetadataId",
                table: "SpecializedModeFiles");

            migrationBuilder.DropIndex(
                name: "IX_SpecializedModeFiles_FileMetadataId",
                table: "SpecializedModeFiles");

            migrationBuilder.DropIndex(
                name: "IX_SpecializedModeExamples_FileMetadataId",
                table: "SpecializedModeExamples");

            migrationBuilder.DropColumn(
                name: "FileMetadataId",
                table: "SpecializedModeFiles");

            migrationBuilder.DropColumn(
                name: "FileMetadataId",
                table: "SpecializedModeExamples");

            migrationBuilder.DropColumn(
                name: "ThumbnailContentType",
                table: "FileMetadata");

            migrationBuilder.DropColumn(
                name: "ThumbnailStoredFileName",
                table: "FileMetadata");
        }
    }
}
