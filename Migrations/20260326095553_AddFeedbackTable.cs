using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cbrain.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedbackTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Feedbacks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    OutputsUnderstandable = table.Column<int>(type: "integer", nullable: true),
                    StatementsCorrect = table.Column<int>(type: "integer", nullable: true),
                    LogicSound = table.Column<int>(type: "integer", nullable: true),
                    SourcesIdentifiable = table.Column<int>(type: "integer", nullable: true),
                    IncorrectClaims = table.Column<string>(type: "text", nullable: true),
                    GoodReasoningExample = table.Column<string>(type: "text", nullable: true),
                    PoorReasoningExample = table.Column<string>(type: "text", nullable: true),
                    AdditionalInfoDesired = table.Column<string>(type: "text", nullable: true),
                    AdditionalTestingData = table.Column<string>(type: "text", nullable: true),
                    ToolFamiliarity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ToolStraightforward = table.Column<int>(type: "integer", nullable: true),
                    ExperienceStandout = table.Column<string>(type: "text", nullable: true),
                    WouldUseAgain = table.Column<int>(type: "integer", nullable: true),
                    Email = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Affiliation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ToolComparison = table.Column<string>(type: "text", nullable: true),
                    AdditionalFeatures = table.Column<string>(type: "text", nullable: true),
                    StartTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Feedbacks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Feedbacks_OrganizationId",
                table: "Feedbacks",
                column: "OrganizationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Feedbacks");
        }
    }
}
