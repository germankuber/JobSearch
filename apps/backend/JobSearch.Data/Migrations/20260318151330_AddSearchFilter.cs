using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchFilter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SearchFilters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IncludeKeywords = table.Column<string>(type: "jsonb", nullable: false),
                    ExcludeKeywords = table.Column<string>(type: "jsonb", nullable: false),
                    AiFilteringEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AiFilteringInstructions = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    AiFilteringThreshold = table.Column<int>(type: "integer", nullable: false, defaultValue: 70),
                    ConfigurationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchFilters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SearchFilters_Configurations_ConfigurationId",
                        column: x => x.ConfigurationId,
                        principalTable: "Configurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SearchFilters_ConfigurationId",
                table: "SearchFilters",
                column: "ConfigurationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SearchFilters");
        }
    }
}
