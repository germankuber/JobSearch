using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class ChangeAuthorCooldownToRateLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AuthorCooldownMinutes",
                table: "LinkedInFeedConfigurations",
                newName: "MaxInteractionsPerAuthor");

            migrationBuilder.AddColumn<int>(
                name: "AuthorInteractionWindowMinutes",
                table: "LinkedInFeedConfigurations",
                type: "integer",
                nullable: false,
                defaultValue: 10);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AuthorInteractionWindowMinutes",
                table: "LinkedInFeedConfigurations");

            migrationBuilder.RenameColumn(
                name: "MaxInteractionsPerAuthor",
                table: "LinkedInFeedConfigurations",
                newName: "AuthorCooldownMinutes");
        }
    }
}
