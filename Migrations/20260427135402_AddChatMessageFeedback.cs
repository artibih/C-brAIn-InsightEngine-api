using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cbrain.Migrations
{
    /// <inheritdoc />
    public partial class AddChatMessageFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FeedbackComment",
                table: "ChatMessages",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Rating",
                table: "ChatMessages",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FeedbackComment",
                table: "ChatMessages");

            migrationBuilder.DropColumn(
                name: "Rating",
                table: "ChatMessages");
        }
    }
}
