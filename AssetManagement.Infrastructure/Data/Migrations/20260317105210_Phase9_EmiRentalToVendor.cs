using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase9_EmiRentalToVendor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmiSchedules_Branches_BranchId",
                table: "EmiSchedules");

            migrationBuilder.DropForeignKey(
                name: "FK_RentalAgreements_Branches_BranchId",
                table: "RentalAgreements");

            migrationBuilder.RenameColumn(
                name: "BranchId",
                table: "RentalAgreements",
                newName: "VendorId");

            migrationBuilder.RenameIndex(
                name: "IX_RentalAgreements_BranchId",
                table: "RentalAgreements",
                newName: "IX_RentalAgreements_VendorId");

            migrationBuilder.RenameColumn(
                name: "BranchId",
                table: "EmiSchedules",
                newName: "VendorId");

            migrationBuilder.RenameIndex(
                name: "IX_EmiSchedules_BranchId",
                table: "EmiSchedules",
                newName: "IX_EmiSchedules_VendorId");

            migrationBuilder.AddForeignKey(
                name: "FK_EmiSchedules_Vendors_VendorId",
                table: "EmiSchedules",
                column: "VendorId",
                principalTable: "Vendors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RentalAgreements_Vendors_VendorId",
                table: "RentalAgreements",
                column: "VendorId",
                principalTable: "Vendors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmiSchedules_Vendors_VendorId",
                table: "EmiSchedules");

            migrationBuilder.DropForeignKey(
                name: "FK_RentalAgreements_Vendors_VendorId",
                table: "RentalAgreements");

            migrationBuilder.RenameColumn(
                name: "VendorId",
                table: "RentalAgreements",
                newName: "BranchId");

            migrationBuilder.RenameIndex(
                name: "IX_RentalAgreements_VendorId",
                table: "RentalAgreements",
                newName: "IX_RentalAgreements_BranchId");

            migrationBuilder.RenameColumn(
                name: "VendorId",
                table: "EmiSchedules",
                newName: "BranchId");

            migrationBuilder.RenameIndex(
                name: "IX_EmiSchedules_VendorId",
                table: "EmiSchedules",
                newName: "IX_EmiSchedules_BranchId");

            migrationBuilder.AddForeignKey(
                name: "FK_EmiSchedules_Branches_BranchId",
                table: "EmiSchedules",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RentalAgreements_Branches_BranchId",
                table: "RentalAgreements",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
