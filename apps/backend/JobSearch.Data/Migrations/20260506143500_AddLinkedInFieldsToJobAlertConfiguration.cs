using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLinkedInFieldsToJobAlertConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LinkedInKeywords",
                table: "JobAlertConfigurations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LinkedInLocation",
                table: "JobAlertConfigurations",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LinkedInSearchUrl",
                table: "JobAlertConfigurations",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LinkedInKeywords",
                table: "JobAlertConfigurations");

            migrationBuilder.DropColumn(
                name: "LinkedInLocation",
                table: "JobAlertConfigurations");

            migrationBuilder.DropColumn(
                name: "LinkedInSearchUrl",
                table: "JobAlertConfigurations");
        }
    }
}
