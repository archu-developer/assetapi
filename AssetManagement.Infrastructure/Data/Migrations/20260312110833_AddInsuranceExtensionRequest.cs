using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInsuranceExtensionRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InsuranceExtensionRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    RequestNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    AssetUnitId = table.Column<int>(type: "INTEGER", nullable: false),
                    BranchId = table.Column<int>(type: "INTEGER", nullable: false),
                    RequestedById = table.Column<int>(type: "INTEGER", nullable: false),
                    CurrentInsuranceEndDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CurrentPolicyNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    RequestedNewEndDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    NewPolicyNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    InsuranceProvider = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    PremiumAmount = table.Column<decimal>(type: "TEXT", nullable: true),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    ReviewedById = table.Column<int>(type: "INTEGER", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ReviewRemarks = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InsuranceExtensionRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InsuranceExtensionRequests_AssetUnits_AssetUnitId",
                        column: x => x.AssetUnitId,
                        principalTable: "AssetUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InsuranceExtensionRequests_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InsuranceExtensionRequests_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InsuranceExtensionRequests_Users_RequestedById",
                        column: x => x.RequestedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InsuranceExtensionRequests_Users_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InsuranceExtensionRequests_AssetUnitId",
                table: "InsuranceExtensionRequests",
                column: "AssetUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_InsuranceExtensionRequests_BranchId",
                table: "InsuranceExtensionRequests",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_InsuranceExtensionRequests_CompanyId",
                table: "InsuranceExtensionRequests",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_InsuranceExtensionRequests_RequestedById",
                table: "InsuranceExtensionRequests",
                column: "RequestedById");

            migrationBuilder.CreateIndex(
                name: "IX_InsuranceExtensionRequests_ReviewedById",
                table: "InsuranceExtensionRequests",
                column: "ReviewedById");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InsuranceExtensionRequests");
        }
    }
}
