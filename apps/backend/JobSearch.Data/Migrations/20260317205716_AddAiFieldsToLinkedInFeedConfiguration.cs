using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAiFieldsToLinkedInFeedConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AiCommentEnabled",
                table: "LinkedInFeedConfigurations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiCommentInstructions",
                table: "LinkedInFeedConfigurations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AiFilteringEnabled",
                table: "LinkedInFeedConfigurations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiFilteringInstructions",
                table: "LinkedInFeedConfigurations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AiFilteringThreshold",
                table: "LinkedInFeedConfigurations",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiCommentEnabled",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiCommentInstructions",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringEnabled",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringInstructions",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringThreshold",
                table: "LinkedInFeedConfigurations");
        }
    }
}
