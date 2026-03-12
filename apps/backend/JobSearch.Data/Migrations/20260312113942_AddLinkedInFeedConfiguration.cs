using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLinkedInFeedConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LinkedInFeedConfigurations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IncludeKeywords = table.Column<List<string>>(type: "text[]", nullable: false),
                    ExcludeKeywords = table.Column<List<string>>(type: "text[]", nullable: false),
                    LikeEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LikeMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CommentEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CommentMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ShareEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ShareMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ShareWithCommentEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ShareWithCommentMode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MaxLikesPerSession = table.Column<int>(type: "integer", nullable: false),
                    MaxCommentsPerSession = table.Column<int>(type: "integer", nullable: false),
                    MaxSharesPerSession = table.Column<int>(type: "integer", nullable: false),
                    ConfigurationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LinkedInFeedConfigurations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LinkedInFeedConfigurations_Configurations_ConfigurationId",
                        column: x => x.ConfigurationId,
                        principalTable: "Configurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Providers",
                columns: new[] { "Id", "CreatedAt", "Description", "Name" },
                values: new object[] { new Guid("22222222-2222-2222-2222-222222222222"), new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "LinkedIn feed navigation and engagement provider", "LinkedInFeed" });

            migrationBuilder.CreateIndex(
                name: "IX_LinkedInFeedConfigurations_ConfigurationId",
                table: "LinkedInFeedConfigurations",
                column: "ConfigurationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LinkedInFeedConfigurations");

            migrationBuilder.DeleteData(
                table: "Providers",
                keyColumn: "Id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222222"));
        }
    }
}
