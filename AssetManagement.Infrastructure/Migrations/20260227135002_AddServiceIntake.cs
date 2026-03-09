using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceIntake : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ServiceIntakes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "BLOB", nullable: false),
                    IntakeNumber = table.Column<string>(type: "TEXT", nullable: false),
                    BranchId = table.Column<int>(type: "INTEGER", nullable: false),
                    ReportedById = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    Priority = table.Column<string>(type: "TEXT", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: true),
                    ReviewedById = table.Column<int>(type: "INTEGER", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ReviewRemarks = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceIntakes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceIntakes_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServiceIntakes_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceIntakes_Users_ReportedById",
                        column: x => x.ReportedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServiceIntakes_Users_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServiceIntakeItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    ServiceIntakeId = table.Column<int>(type: "INTEGER", nullable: false),
                    AssetMasterId = table.Column<int>(type: "INTEGER", nullable: false),
                    DamagedQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    ApprovedQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    ReplacedQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    FailureCategory = table.Column<string>(type: "TEXT", nullable: false),
                    DamageDescription = table.Column<string>(type: "TEXT", nullable: true),
                    ItemStatus = table.Column<string>(type: "TEXT", nullable: false),
                    InspectionNotes = table.Column<string>(type: "TEXT", nullable: true),
                    WarrantyCovered = table.Column<bool>(type: "INTEGER", nullable: true),
                    InsuranceCovered = table.Column<bool>(type: "INTEGER", nullable: true),
                    AdminRemarks = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceIntakeItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceIntakeItems_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceIntakeItems_AssetMasters_AssetMasterId",
                        column: x => x.AssetMasterId,
                        principalTable: "AssetMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServiceIntakeItems_ServiceIntakes_ServiceIntakeId",
                        column: x => x.ServiceIntakeId,
                        principalTable: "ServiceIntakes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntakeItems_CompanyId",
                table: "ServiceIntakeItems",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntakeItems_AssetMasterId",
                table: "ServiceIntakeItems",
                column: "AssetMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntakeItems_ServiceIntakeId",
                table: "ServiceIntakeItems",
                column: "ServiceIntakeId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntakes_BranchId",
                table: "ServiceIntakes",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntakes_CompanyId",
                table: "ServiceIntakes",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntakes_ReportedById",
                table: "ServiceIntakes",
                column: "ReportedById");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntakes_ReviewedById",
                table: "ServiceIntakes",
                column: "ReviewedById");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServiceIntakeItems");

            migrationBuilder.DropTable(
                name: "ServiceIntakes");
        }
    }
}
