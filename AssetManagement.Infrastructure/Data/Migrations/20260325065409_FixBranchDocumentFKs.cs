using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixBranchDocumentFKs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BranchDocuments_Branches_BranchId",
                table: "BranchDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_BranchDocuments_Companies_CompanyId",
                table: "BranchDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_BranchDocuments_Users_UploadedById",
                table: "BranchDocuments");

            migrationBuilder.DropIndex(
                name: "IX_BranchDocuments_UploadedById",
                table: "BranchDocuments");

            migrationBuilder.DropColumn(
                name: "UploadedById",
                table: "BranchDocuments");

            migrationBuilder.CreateIndex(
                name: "IX_BranchDocuments_UploadedByUserId",
                table: "BranchDocuments",
                column: "UploadedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_BranchDocuments_Branches_BranchId",
                table: "BranchDocuments",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BranchDocuments_Companies_CompanyId",
                table: "BranchDocuments",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BranchDocuments_Users_UploadedByUserId",
                table: "BranchDocuments",
                column: "UploadedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BranchDocuments_Branches_BranchId",
                table: "BranchDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_BranchDocuments_Companies_CompanyId",
                table: "BranchDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_BranchDocuments_Users_UploadedByUserId",
                table: "BranchDocuments");

            migrationBuilder.DropIndex(
                name: "IX_BranchDocuments_UploadedByUserId",
                table: "BranchDocuments");

            migrationBuilder.AddColumn<int>(
                name: "UploadedById",
                table: "BranchDocuments",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_BranchDocuments_UploadedById",
                table: "BranchDocuments",
                column: "UploadedById");

            migrationBuilder.AddForeignKey(
                name: "FK_BranchDocuments_Branches_BranchId",
                table: "BranchDocuments",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_BranchDocuments_Companies_CompanyId",
                table: "BranchDocuments",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BranchDocuments_Users_UploadedById",
                table: "BranchDocuments",
                column: "UploadedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
