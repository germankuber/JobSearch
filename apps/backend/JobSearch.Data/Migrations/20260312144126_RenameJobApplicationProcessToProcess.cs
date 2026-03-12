using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameJobApplicationProcessToProcess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Rename the table
            migrationBuilder.RenameTable(
                name: "JobApplicationProcesses",
                newName: "Processes");

            // Rename the primary key
            migrationBuilder.RenameIndex(
                name: "PK_JobApplicationProcesses",
                table: "Processes",
                newName: "PK_Processes");

            // Rename the foreign key index
            migrationBuilder.RenameIndex(
                name: "IX_JobApplicationProcesses_ConfigurationId",
                table: "Processes",
                newName: "IX_Processes_ConfigurationId");

            // Drop the old foreign key from AppliedJobs
            migrationBuilder.DropForeignKey(
                name: "FK_AppliedJobs_JobApplicationProcesses_JobApplicationProcessId",
                table: "AppliedJobs");

            // Rename column in AppliedJobs
            migrationBuilder.RenameColumn(
                name: "JobApplicationProcessId",
                table: "AppliedJobs",
                newName: "ProcessId");

            // Rename index in AppliedJobs
            migrationBuilder.RenameIndex(
                name: "IX_AppliedJobs_JobApplicationProcessId",
                table: "AppliedJobs",
                newName: "IX_AppliedJobs_ProcessId");

            // Add ProcessId column to LinkedInProcessedFeedPosts
            migrationBuilder.AddColumn<Guid>(
                name: "ProcessId",
                table: "LinkedInProcessedFeedPosts",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Create index for ProcessId in LinkedInProcessedFeedPosts
            migrationBuilder.CreateIndex(
                name: "IX_LinkedInProcessedFeedPosts_ProcessId",
                table: "LinkedInProcessedFeedPosts",
                column: "ProcessId");

            // Rename the foreign key constraint from Configurations to Processes
            migrationBuilder.DropForeignKey(
                name: "FK_JobApplicationProcesses_Configurations_ConfigurationId",
                table: "Processes");

            migrationBuilder.AddForeignKey(
                name: "FK_Processes_Configurations_ConfigurationId",
                table: "Processes",
                column: "ConfigurationId",
                principalTable: "Configurations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // Add new foreign key from AppliedJobs to Processes
            migrationBuilder.AddForeignKey(
                name: "FK_AppliedJobs_Processes_ProcessId",
                table: "AppliedJobs",
                column: "ProcessId",
                principalTable: "Processes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // Add foreign key from LinkedInProcessedFeedPosts to Processes
            migrationBuilder.AddForeignKey(
                name: "FK_LinkedInProcessedFeedPosts_Processes_ProcessId",
                table: "LinkedInProcessedFeedPosts",
                column: "ProcessId",
                principalTable: "Processes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop foreign keys
            migrationBuilder.DropForeignKey(
                name: "FK_AppliedJobs_Processes_ProcessId",
                table: "AppliedJobs");

            migrationBuilder.DropForeignKey(
                name: "FK_LinkedInProcessedFeedPosts_Processes_ProcessId",
                table: "LinkedInProcessedFeedPosts");

            migrationBuilder.DropForeignKey(
                name: "FK_Processes_Configurations_ConfigurationId",
                table: "Processes");

            // Drop index and column from LinkedInProcessedFeedPosts
            migrationBuilder.DropIndex(
                name: "IX_LinkedInProcessedFeedPosts_ProcessId",
                table: "LinkedInProcessedFeedPosts");

            migrationBuilder.DropColumn(
                name: "ProcessId",
                table: "LinkedInProcessedFeedPosts");

            // Rename column in AppliedJobs
            migrationBuilder.RenameColumn(
                name: "ProcessId",
                table: "AppliedJobs",
                newName: "JobApplicationProcessId");

            migrationBuilder.RenameIndex(
                name: "IX_AppliedJobs_ProcessId",
                table: "AppliedJobs",
                newName: "IX_AppliedJobs_JobApplicationProcessId");

            // Rename indexes back
            migrationBuilder.RenameIndex(
                name: "IX_Processes_ConfigurationId",
                table: "Processes",
                newName: "IX_JobApplicationProcesses_ConfigurationId");

            migrationBuilder.RenameIndex(
                name: "PK_Processes",
                table: "Processes",
                newName: "PK_JobApplicationProcesses");

            // Rename table back
            migrationBuilder.RenameTable(
                name: "Processes",
                newName: "JobApplicationProcesses");

            // Re-add foreign keys
            migrationBuilder.AddForeignKey(
                name: "FK_JobApplicationProcesses_Configurations_ConfigurationId",
                table: "JobApplicationProcesses",
                column: "ConfigurationId",
                principalTable: "Configurations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AppliedJobs_JobApplicationProcesses_JobApplicationProcessId",
                table: "AppliedJobs",
                column: "JobApplicationProcessId",
                principalTable: "JobApplicationProcesses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
