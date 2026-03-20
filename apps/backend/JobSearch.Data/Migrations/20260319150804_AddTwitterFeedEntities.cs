using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTwitterFeedEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TwitterFeedAuthorActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<string>(type: "text", nullable: false),
                    AuthorUsername = table.Column<string>(type: "text", nullable: true),
                    ActionType = table.Column<int>(type: "integer", nullable: false),
                    TweetId = table.Column<string>(type: "text", nullable: true),
                    ProcessId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfigurationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PerformedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TwitterFeedAuthorActions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TwitterFeedConfigurations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfigurationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IncludeKeywords = table.Column<List<string>>(type: "text[]", nullable: false),
                    ExcludeKeywords = table.Column<List<string>>(type: "text[]", nullable: false),
                    CustomSearchUrl = table.Column<string>(type: "text", nullable: true),
                    LikeEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LikeMode = table.Column<int>(type: "integer", nullable: false),
                    ReplyEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ReplyMode = table.Column<int>(type: "integer", nullable: false),
                    ReplyOnBestResponse = table.Column<bool>(type: "boolean", nullable: false),
                    RetweetEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    RetweetMode = table.Column<int>(type: "integer", nullable: false),
                    QuoteTweetEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    QuoteTweetMode = table.Column<int>(type: "integer", nullable: false),
                    MaxLikesPerSession = table.Column<int>(type: "integer", nullable: false),
                    MaxRepliesPerSession = table.Column<int>(type: "integer", nullable: false),
                    MaxRetweetsPerSession = table.Column<int>(type: "integer", nullable: false),
                    MaxPostsToProcess = table.Column<int>(type: "integer", nullable: false),
                    MaxInteractionsPerAuthor = table.Column<int>(type: "integer", nullable: false),
                    AuthorInteractionWindowMinutes = table.Column<int>(type: "integer", nullable: false),
                    AiFilteringEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AiFilteringInstructions = table.Column<string>(type: "text", nullable: true),
                    AiFilteringThreshold = table.Column<int>(type: "integer", nullable: false),
                    AiFilteringLikeEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AiFilteringLikeInstructions = table.Column<string>(type: "text", nullable: true),
                    AiFilteringReplyEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AiFilteringReplyInstructions = table.Column<string>(type: "text", nullable: true),
                    AiFilteringRetweetEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AiFilteringRetweetInstructions = table.Column<string>(type: "text", nullable: true),
                    AiFilteringQuoteTweetEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AiFilteringQuoteTweetInstructions = table.Column<string>(type: "text", nullable: true),
                    AiReplyEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AiReplyInstructions = table.Column<string>(type: "text", nullable: true),
                    ReplyTemplates = table.Column<List<string>>(type: "text[]", nullable: false),
                    QuoteTweetTemplates = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TwitterFeedConfigurations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TwitterFeedConfigurations_Configurations_ConfigurationId",
                        column: x => x.ConfigurationId,
                        principalTable: "Configurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TwitterProcessedPosts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TweetId = table.Column<string>(type: "text", nullable: false),
                    TweetIdHash = table.Column<string>(type: "text", nullable: false),
                    TweetTextPreview = table.Column<string>(type: "text", nullable: true),
                    ActionType = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    GeneratedContent = table.Column<string>(type: "text", nullable: true),
                    ProcessId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfigurationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TwitterProcessedPosts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TwitterActionFilters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TwitterFeedConfigurationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionType = table.Column<int>(type: "integer", nullable: false),
                    FilterType = table.Column<int>(type: "integer", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Instructions = table.Column<string>(type: "text", nullable: true),
                    Threshold = table.Column<int>(type: "integer", nullable: false),
                    MinValue = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TwitterActionFilters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TwitterActionFilters_TwitterFeedConfigurations_TwitterFeedC~",
                        column: x => x.TwitterFeedConfigurationId,
                        principalTable: "TwitterFeedConfigurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TwitterActionFilters_TwitterFeedConfigurationId",
                table: "TwitterActionFilters",
                column: "TwitterFeedConfigurationId");

            migrationBuilder.CreateIndex(
                name: "IX_TwitterFeedConfigurations_ConfigurationId",
                table: "TwitterFeedConfigurations",
                column: "ConfigurationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TwitterActionFilters");

            migrationBuilder.DropTable(
                name: "TwitterFeedAuthorActions");

            migrationBuilder.DropTable(
                name: "TwitterProcessedPosts");

            migrationBuilder.DropTable(
                name: "TwitterFeedConfigurations");
        }
    }
}
