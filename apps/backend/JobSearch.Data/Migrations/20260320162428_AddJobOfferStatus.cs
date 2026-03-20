using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddJobOfferStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobOffers_JobAlertConfigurationId_IsProcessed",
                table: "JobOffers");

            migrationBuilder.DeleteData(
                table: "JobAlertProviders",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

            migrationBuilder.DropColumn(
                name: "IsMatched",
                table: "JobOffers");

            migrationBuilder.DropColumn(
                name: "IsProcessed",
                table: "JobOffers");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "JobOffers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Pending");

            migrationBuilder.CreateIndex(
                name: "IX_JobOffers_JobAlertConfigurationId_Status",
                table: "JobOffers",
                columns: new[] { "JobAlertConfigurationId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobOffers_JobAlertConfigurationId_Status",
                table: "JobOffers");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "JobOffers");

            migrationBuilder.AddColumn<bool>(
                name: "IsMatched",
                table: "JobOffers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsProcessed",
                table: "JobOffers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.InsertData(
                table: "JobAlertProviders",
                columns: new[] { "Id", "CreatedAt", "Description", "FetchType", "Name", "Url" },
                values: new object[] { new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "RemoteYeah RSS feed for remote job listings", "Rss", "RemoteYeahRss", "https://remoteyeah.com/rss.xml" });

            migrationBuilder.CreateIndex(
                name: "IX_JobOffers_JobAlertConfigurationId_IsProcessed",
                table: "JobOffers",
                columns: new[] { "JobAlertConfigurationId", "IsProcessed" });
        }
    }
}
