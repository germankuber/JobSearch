using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFormQuestionsAndAppliedJobQuestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaxNeedsAnswersBeforeStop",
                table: "LinkedinConfigurations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "FormQuestions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionText = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    QuestionHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    FieldType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Options = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    FirstSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Answer = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormQuestions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppliedJobQuestions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppliedJobId = table.Column<Guid>(type: "uuid", nullable: false),
                    FormQuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AnswerGiven = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppliedJobQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppliedJobQuestions_AppliedJobs_AppliedJobId",
                        column: x => x.AppliedJobId,
                        principalTable: "AppliedJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AppliedJobQuestions_FormQuestions_FormQuestionId",
                        column: x => x.FormQuestionId,
                        principalTable: "FormQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppliedJobQuestions_AppliedJobId_FormQuestionId",
                table: "AppliedJobQuestions",
                columns: new[] { "AppliedJobId", "FormQuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppliedJobQuestions_FormQuestionId",
                table: "AppliedJobQuestions",
                column: "FormQuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_FormQuestions_QuestionHash",
                table: "FormQuestions",
                column: "QuestionHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppliedJobQuestions");

            migrationBuilder.DropTable(
                name: "FormQuestions");

            migrationBuilder.DropColumn(
                name: "MaxNeedsAnswersBeforeStop",
                table: "LinkedinConfigurations");
        }
    }
}
