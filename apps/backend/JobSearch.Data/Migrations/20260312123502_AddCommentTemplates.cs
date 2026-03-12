using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCommentTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add columns with default empty array for existing records
            migrationBuilder.Sql(
                "ALTER TABLE \"LinkedInFeedConfigurations\" ADD COLUMN \"CommentTemplates\" text[] NOT NULL DEFAULT '{}'");

            migrationBuilder.Sql(
                "ALTER TABLE \"LinkedInFeedConfigurations\" ADD COLUMN \"ShareWithCommentTemplates\" text[] NOT NULL DEFAULT '{}'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CommentTemplates",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.DropColumn(
                name: "ShareWithCommentTemplates",
                table: "LinkedInFeedConfigurations");
        }
    }
}
