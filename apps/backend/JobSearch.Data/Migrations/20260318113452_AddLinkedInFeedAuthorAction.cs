using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLinkedInFeedAuthorAction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LinkedInFeedAuthorActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorUrn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    AuthorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ActionType = table.Column<string>(type: "text", nullable: false),
                    PostUrn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ProcessId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfigurationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PerformedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LinkedInFeedAuthorActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LinkedInFeedAuthorActions_Configurations_ConfigurationId",
                        column: x => x.ConfigurationId,
                        principalTable: "Configurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LinkedInFeedAuthorActions_Processes_ProcessId",
                        column: x => x.ProcessId,
                        principalTable: "Processes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInFeedAuthorActions_AuthorUrn_ConfigurationId_ActionT~",
                table: "LinkedInFeedAuthorActions",
                columns: new[] { "AuthorUrn", "ConfigurationId", "ActionType", "PerformedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInFeedAuthorActions_ConfigurationId",
                table: "LinkedInFeedAuthorActions",
                column: "ConfigurationId");

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInFeedAuthorActions_PerformedAt",
                table: "LinkedInFeedAuthorActions",
                column: "PerformedAt");

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInFeedAuthorActions_ProcessId",
                table: "LinkedInFeedAuthorActions",
                column: "ProcessId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LinkedInFeedAuthorActions");
        }
    }
}
