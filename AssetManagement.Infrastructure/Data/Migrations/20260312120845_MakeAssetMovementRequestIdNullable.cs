using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class MakeAssetMovementRequestIdNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AssetTransferImages_MovementRequests_AssetMovementRequestId",
                table: "AssetTransferImages");

            migrationBuilder.AlterColumn<int>(
                name: "AssetMovementRequestId",
                table: "AssetTransferImages",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddForeignKey(
                name: "FK_AssetTransferImages_MovementRequests_AssetMovementRequestId",
                table: "AssetTransferImages",
                column: "AssetMovementRequestId",
                principalTable: "MovementRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AssetTransferImages_MovementRequests_AssetMovementRequestId",
                table: "AssetTransferImages");

            migrationBuilder.AlterColumn<int>(
                name: "AssetMovementRequestId",
                table: "AssetTransferImages",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AssetTransferImages_MovementRequests_AssetMovementRequestId",
                table: "AssetTransferImages",
                column: "AssetMovementRequestId",
                principalTable: "MovementRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
