using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddJobAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JobAlertConfigurations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IncludeKeywords = table.Column<string>(type: "jsonb", nullable: false),
                    ExcludeKeywords = table.Column<string>(type: "jsonb", nullable: false),
                    AiFilteringPrompt = table.Column<string>(type: "text", nullable: true),
                    ScoreThreshold = table.Column<int>(type: "integer", nullable: false, defaultValue: 70),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobAlertConfigurations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JobAlertProviders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    FetchType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobAlertProviders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JobAlertConfigurationProviders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobAlertConfigurationId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobAlertProviderId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobAlertConfigurationProviders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobAlertConfigurationProviders_JobAlertConfigurations_JobAl~",
                        column: x => x.JobAlertConfigurationId,
                        principalTable: "JobAlertConfigurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobAlertConfigurationProviders_JobAlertProviders_JobAlertPr~",
                        column: x => x.JobAlertProviderId,
                        principalTable: "JobAlertProviders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobOffers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    UrlHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RawContent = table.Column<string>(type: "text", nullable: true),
                    Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsProcessed = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    IsMatched = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ScorePercentage = table.Column<int>(type: "integer", nullable: true),
                    AiReasoning = table.Column<string>(type: "text", nullable: true),
                    FetchedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    JobAlertConfigurationId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobAlertProviderId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobOffers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobOffers_JobAlertConfigurations_JobAlertConfigurationId",
                        column: x => x.JobAlertConfigurationId,
                        principalTable: "JobAlertConfigurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobOffers_JobAlertProviders_JobAlertProviderId",
                        column: x => x.JobAlertProviderId,
                        principalTable: "JobAlertProviders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "JobAlertProviders",
                columns: new[] { "Id", "CreatedAt", "Description", "FetchType", "Name", "Url" },
                values: new object[] { new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "RemoteYeah RSS feed for remote job listings", "Rss", "RemoteYeahRss", "https://remoteyeah.com/rss.xml" });

            migrationBuilder.CreateIndex(
                name: "IX_JobAlertConfigurationProviders_JobAlertConfigurationId_JobA~",
                table: "JobAlertConfigurationProviders",
                columns: new[] { "JobAlertConfigurationId", "JobAlertProviderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobAlertConfigurationProviders_JobAlertProviderId",
                table: "JobAlertConfigurationProviders",
                column: "JobAlertProviderId");

            migrationBuilder.CreateIndex(
                name: "IX_JobOffers_JobAlertConfigurationId_IsProcessed",
                table: "JobOffers",
                columns: new[] { "JobAlertConfigurationId", "IsProcessed" });

            migrationBuilder.CreateIndex(
                name: "IX_JobOffers_JobAlertConfigurationId_UrlHash",
                table: "JobOffers",
                columns: new[] { "JobAlertConfigurationId", "UrlHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobOffers_JobAlertProviderId",
                table: "JobOffers",
                column: "JobAlertProviderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobAlertConfigurationProviders");

            migrationBuilder.DropTable(
                name: "JobOffers");

            migrationBuilder.DropTable(
                name: "JobAlertConfigurations");

            migrationBuilder.DropTable(
                name: "JobAlertProviders");
        }
    }
}
