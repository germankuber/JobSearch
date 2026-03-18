using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLinkedInPublishEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LinkedInPublishConfigurations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Comments = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Instructions = table.Column<string>(type: "text", nullable: false),
                    PublishTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastPublishDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LinkedInPublishConfigurations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LinkedInPublishLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LinkedInPostUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PublishedContent = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfigurationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LinkedInPublishLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LinkedInPublishLinks_LinkedInPublishConfigurations_Configur~",
                        column: x => x.ConfigurationId,
                        principalTable: "LinkedInPublishConfigurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInPublishConfigurations_IsActive",
                table: "LinkedInPublishConfigurations",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInPublishConfigurations_LastPublishDate",
                table: "LinkedInPublishConfigurations",
                column: "LastPublishDate");

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInPublishLinks_ConfigurationId",
                table: "LinkedInPublishLinks",
                column: "ConfigurationId");

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInPublishLinks_ConfigurationId_IsPublished",
                table: "LinkedInPublishLinks",
                columns: new[] { "ConfigurationId", "IsPublished" });

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInPublishLinks_IsPublished",
                table: "LinkedInPublishLinks",
                column: "IsPublished");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LinkedInPublishLinks");

            migrationBuilder.DropTable(
                name: "LinkedInPublishConfigurations");
        }
    }
}
