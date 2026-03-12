using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExposeTransferImagesToAssetUnit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssetUnitId1",
                table: "AssetTransferImages",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssetTransferImages_AssetUnitId1",
                table: "AssetTransferImages",
                column: "AssetUnitId1");

            migrationBuilder.AddForeignKey(
                name: "FK_AssetTransferImages_AssetUnits_AssetUnitId1",
                table: "AssetTransferImages",
                column: "AssetUnitId1",
                principalTable: "AssetUnits",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AssetTransferImages_AssetUnits_AssetUnitId1",
                table: "AssetTransferImages");

            migrationBuilder.DropIndex(
                name: "IX_AssetTransferImages_AssetUnitId1",
                table: "AssetTransferImages");

            migrationBuilder.DropColumn(
                name: "AssetUnitId1",
                table: "AssetTransferImages");
        }
    }
}
