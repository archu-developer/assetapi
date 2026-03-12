using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetUnit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssetUnitId",
                table: "AssetTransferImages",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AssetUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    AssetMasterId = table.Column<int>(type: "INTEGER", nullable: false),
                    SerialNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    BranchId = table.Column<int>(type: "INTEGER", nullable: false),
                    InsurancePolicyNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    InsuranceStartDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    InsuranceEndDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    WarrantyStartDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    WarrantyEndDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetUnits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetUnits_AssetMasters_AssetMasterId",
                        column: x => x.AssetMasterId,
                        principalTable: "AssetMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetUnits_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssetUnits_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssetMovementRequestAssetUnit",
                columns: table => new
                {
                    AssetMovementRequestId = table.Column<int>(type: "INTEGER", nullable: false),
                    AssetUnitsId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetMovementRequestAssetUnit", x => new { x.AssetMovementRequestId, x.AssetUnitsId });
                    table.ForeignKey(
                        name: "FK_AssetMovementRequestAssetUnit_AssetUnits_AssetUnitsId",
                        column: x => x.AssetUnitsId,
                        principalTable: "AssetUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AssetMovementRequestAssetUnit_MovementRequests_AssetMovementRequestId",
                        column: x => x.AssetMovementRequestId,
                        principalTable: "MovementRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetTransferImages_AssetUnitId",
                table: "AssetTransferImages",
                column: "AssetUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetMovementRequestAssetUnit_AssetUnitsId",
                table: "AssetMovementRequestAssetUnit",
                column: "AssetUnitsId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetUnits_AssetMasterId",
                table: "AssetUnits",
                column: "AssetMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetUnits_BranchId",
                table: "AssetUnits",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetUnits_CompanyId_SerialNumber",
                table: "AssetUnits",
                columns: new[] { "CompanyId", "SerialNumber" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AssetTransferImages_AssetUnits_AssetUnitId",
                table: "AssetTransferImages",
                column: "AssetUnitId",
                principalTable: "AssetUnits",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AssetTransferImages_AssetUnits_AssetUnitId",
                table: "AssetTransferImages");

            migrationBuilder.DropTable(
                name: "AssetMovementRequestAssetUnit");

            migrationBuilder.DropTable(
                name: "AssetUnits");

            migrationBuilder.DropIndex(
                name: "IX_AssetTransferImages_AssetUnitId",
                table: "AssetTransferImages");

            migrationBuilder.DropColumn(
                name: "AssetUnitId",
                table: "AssetTransferImages");
        }
    }
}
