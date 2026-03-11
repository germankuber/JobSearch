using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class FormQuestionScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FormQuestions_QuestionHash",
                table: "FormQuestions");

            migrationBuilder.AddColumn<Guid>(
                name: "ConfigurationId",
                table: "FormQuestions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProviderId",
                table: "FormQuestions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Scope",
                table: "FormQuestions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_FormQuestions_ConfigurationId",
                table: "FormQuestions",
                column: "ConfigurationId");

            migrationBuilder.CreateIndex(
                name: "IX_FormQuestions_ProviderId",
                table: "FormQuestions",
                column: "ProviderId");

            migrationBuilder.CreateIndex(
                name: "IX_FormQuestions_QuestionHash_ProviderId_ConfigurationId",
                table: "FormQuestions",
                columns: new[] { "QuestionHash", "ProviderId", "ConfigurationId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_FormQuestions_Configurations_ConfigurationId",
                table: "FormQuestions",
                column: "ConfigurationId",
                principalTable: "Configurations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_FormQuestions_Providers_ProviderId",
                table: "FormQuestions",
                column: "ProviderId",
                principalTable: "Providers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FormQuestions_Configurations_ConfigurationId",
                table: "FormQuestions");

            migrationBuilder.DropForeignKey(
                name: "FK_FormQuestions_Providers_ProviderId",
                table: "FormQuestions");

            migrationBuilder.DropIndex(
                name: "IX_FormQuestions_ConfigurationId",
                table: "FormQuestions");

            migrationBuilder.DropIndex(
                name: "IX_FormQuestions_ProviderId",
                table: "FormQuestions");

            migrationBuilder.DropIndex(
                name: "IX_FormQuestions_QuestionHash_ProviderId_ConfigurationId",
                table: "FormQuestions");

            migrationBuilder.DropColumn(
                name: "ConfigurationId",
                table: "FormQuestions");

            migrationBuilder.DropColumn(
                name: "ProviderId",
                table: "FormQuestions");

            migrationBuilder.DropColumn(
                name: "Scope",
                table: "FormQuestions");

            migrationBuilder.CreateIndex(
                name: "IX_FormQuestions_QuestionHash",
                table: "FormQuestions",
                column: "QuestionHash",
                unique: true);
        }
    }
}
