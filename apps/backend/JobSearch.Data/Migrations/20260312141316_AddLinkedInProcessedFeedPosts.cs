using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLinkedInProcessedFeedPosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LinkedInProcessedFeedPosts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PostUrn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PostUrnHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PostTextPreview = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ActionType = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    ConfigurationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LinkedInProcessedFeedPosts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LinkedInProcessedFeedPosts_Configurations_ConfigurationId",
                        column: x => x.ConfigurationId,
                        principalTable: "Configurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInProcessedFeedPosts_ConfigurationId",
                table: "LinkedInProcessedFeedPosts",
                column: "ConfigurationId");

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInProcessedFeedPosts_PostUrnHash_ConfigurationId_Acti~",
                table: "LinkedInProcessedFeedPosts",
                columns: new[] { "PostUrnHash", "ConfigurationId", "ActionType" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LinkedInProcessedFeedPosts");
        }
    }
}
