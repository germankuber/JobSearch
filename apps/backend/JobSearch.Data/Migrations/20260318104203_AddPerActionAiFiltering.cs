using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPerActionAiFiltering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AiFilteringCommentEnabled",
                table: "LinkedInFeedConfigurations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiFilteringCommentInstructions",
                table: "LinkedInFeedConfigurations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AiFilteringLikeEnabled",
                table: "LinkedInFeedConfigurations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiFilteringLikeInstructions",
                table: "LinkedInFeedConfigurations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AiFilteringShareEnabled",
                table: "LinkedInFeedConfigurations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiFilteringShareInstructions",
                table: "LinkedInFeedConfigurations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AiFilteringShareWithCommentEnabled",
                table: "LinkedInFeedConfigurations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiFilteringShareWithCommentInstructions",
                table: "LinkedInFeedConfigurations",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiFilteringCommentEnabled",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringCommentInstructions",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringLikeEnabled",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringLikeInstructions",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringShareEnabled",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringShareInstructions",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringShareWithCommentEnabled",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiFilteringShareWithCommentInstructions",
                table: "LinkedInFeedConfigurations");
        }
    }
}
