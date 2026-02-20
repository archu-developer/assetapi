using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceWorkflowFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Decision",
                table: "ServiceJobs",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DecisionDate",
                table: "ServiceJobs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DecisionRemarks",
                table: "ServiceJobs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InspectionNotes",
                table: "ServiceJobs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsLockedForService",
                table: "ServiceJobs",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ReplacementAssetId",
                table: "ServiceJobs",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RootCause",
                table: "ServiceJobs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsLockedForService",
                table: "Assets",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobs_ReplacementAssetId",
                table: "ServiceJobs",
                column: "ReplacementAssetId");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceJobs_Assets_ReplacementAssetId",
                table: "ServiceJobs",
                column: "ReplacementAssetId",
                principalTable: "Assets",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceJobs_Assets_ReplacementAssetId",
                table: "ServiceJobs");

            migrationBuilder.DropIndex(
                name: "IX_ServiceJobs_ReplacementAssetId",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "Decision",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "DecisionDate",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "DecisionRemarks",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "InspectionNotes",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "IsLockedForService",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "ReplacementAssetId",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "RootCause",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "IsLockedForService",
                table: "Assets");
        }
    }
}
