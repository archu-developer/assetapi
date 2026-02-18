using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ServiceIntakeSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssetId",
                table: "ServiceJobs",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClaimType",
                table: "ServiceJobs",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "ClosedDate",
                table: "ServiceJobs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FailureCategory",
                table: "ServiceJobs",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PhysicalCondition",
                table: "ServiceJobs",
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProtocolNumber",
                table: "ServiceJobs",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "TechnicianId",
                table: "ServiceJobs",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ServiceJobLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ServiceJobId = table.Column<int>(type: "INTEGER", nullable: false),
                    OldStatus = table.Column<int>(type: "INTEGER", nullable: false),
                    NewStatus = table.Column<int>(type: "INTEGER", nullable: false),
                    Remarks = table.Column<string>(type: "TEXT", nullable: true),
                    ChangedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceJobLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceJobLogs_ServiceJobs_ServiceJobId",
                        column: x => x.ServiceJobId,
                        principalTable: "ServiceJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobs_AssetId",
                table: "ServiceJobs",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobLogs_ServiceJobId",
                table: "ServiceJobLogs",
                column: "ServiceJobId");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceJobs_Assets_AssetId",
                table: "ServiceJobs",
                column: "AssetId",
                principalTable: "Assets",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceJobs_Assets_AssetId",
                table: "ServiceJobs");

            migrationBuilder.DropTable(
                name: "ServiceJobLogs");

            migrationBuilder.DropIndex(
                name: "IX_ServiceJobs_AssetId",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "AssetId",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "ClaimType",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "ClosedDate",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "FailureCategory",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "PhysicalCondition",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "ProtocolNumber",
                table: "ServiceJobs");

            migrationBuilder.DropColumn(
                name: "TechnicianId",
                table: "ServiceJobs");
        }
    }
}
