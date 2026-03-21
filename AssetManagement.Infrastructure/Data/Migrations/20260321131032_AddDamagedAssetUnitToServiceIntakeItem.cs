using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDamagedAssetUnitToServiceIntakeItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DamagedAssetUnitId",
                table: "ServiceIntakeItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntakeItems_DamagedAssetUnitId",
                table: "ServiceIntakeItems",
                column: "DamagedAssetUnitId");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceIntakeItems_AssetUnits_DamagedAssetUnitId",
                table: "ServiceIntakeItems",
                column: "DamagedAssetUnitId",
                principalTable: "AssetUnits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceIntakeItems_AssetUnits_DamagedAssetUnitId",
                table: "ServiceIntakeItems");

            migrationBuilder.DropIndex(
                name: "IX_ServiceIntakeItems_DamagedAssetUnitId",
                table: "ServiceIntakeItems");

            migrationBuilder.DropColumn(
                name: "DamagedAssetUnitId",
                table: "ServiceIntakeItems");
        }
    }
}
