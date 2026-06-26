using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cbrain.Migrations
{
    /// <inheritdoc />
    public partial class AddChatSessionLlmSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LlmDisplayName",
                table: "ChatSessions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                defaultValue: "OpenAI GPT-4.1");

            migrationBuilder.AddColumn<string>(
                name: "LlmModelKey",
                table: "ChatSessions",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "azure-openai-gpt-4.1");

            migrationBuilder.AddColumn<string>(
                name: "LlmProvider",
                table: "ChatSessions",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "openai");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LlmDisplayName",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "LlmModelKey",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "LlmProvider",
                table: "ChatSessions");
        }
    }
}
