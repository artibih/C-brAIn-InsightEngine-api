using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cbrain.Migrations
{
    /// <inheritdoc />
    public partial class AddCreatedByUserIdAndIndexesToSpecializedMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreatedByUserId",
                table: "SpecializedModes",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_SpecializedModes_OrganizationId_CreatedByUserId_IsDeleted_C~",
                table: "SpecializedModes",
                columns: new[] { "OrganizationId", "CreatedByUserId", "IsDeleted", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SpecializedModes_OrganizationId_CreatedByUserId_IsDeleted_C~",
                table: "SpecializedModes");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "SpecializedModes");
        }
    }
}
