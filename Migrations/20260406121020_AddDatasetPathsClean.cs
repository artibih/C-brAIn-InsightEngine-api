using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cbrain.Migrations
{
    /// <inheritdoc />
    public partial class AddDatasetPathsClean : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DatasetPaths",
                table: "ChatSessions",
                type: "text",
                nullable: false,
                defaultValueSql: "'[]'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DatasetPaths",
                table: "ChatSessions");
        }
    }
}
