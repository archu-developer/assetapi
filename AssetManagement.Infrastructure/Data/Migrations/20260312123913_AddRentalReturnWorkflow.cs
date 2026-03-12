using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalReturnWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReturnRequestNotes",
                table: "RentalAgreements",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnRequestedAt",
                table: "RentalAgreements",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnRequestedById",
                table: "RentalAgreements",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RentalAgreementId",
                table: "AssetTransferImages",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssetTransferImages_RentalAgreementId",
                table: "AssetTransferImages",
                column: "RentalAgreementId");

            migrationBuilder.AddForeignKey(
                name: "FK_AssetTransferImages_RentalAgreements_RentalAgreementId",
                table: "AssetTransferImages",
                column: "RentalAgreementId",
                principalTable: "RentalAgreements",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AssetTransferImages_RentalAgreements_RentalAgreementId",
                table: "AssetTransferImages");

            migrationBuilder.DropIndex(
                name: "IX_AssetTransferImages_RentalAgreementId",
                table: "AssetTransferImages");

            migrationBuilder.DropColumn(
                name: "ReturnRequestNotes",
                table: "RentalAgreements");

            migrationBuilder.DropColumn(
                name: "ReturnRequestedAt",
                table: "RentalAgreements");

            migrationBuilder.DropColumn(
                name: "ReturnRequestedById",
                table: "RentalAgreements");

            migrationBuilder.DropColumn(
                name: "RentalAgreementId",
                table: "AssetTransferImages");
        }
    }
}
