using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAiShareWithCommentFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AiShareWithCommentEnabled",
                table: "LinkedInFeedConfigurations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiShareWithCommentInstructions",
                table: "LinkedInFeedConfigurations",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiShareWithCommentEnabled",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "AiShareWithCommentInstructions",
                table: "LinkedInFeedConfigurations");
        }
    }
}
