using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ERP_Domain_Transformation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AssetMasters_Vendors_VendorId",
                table: "AssetMasters");

            migrationBuilder.DropForeignKey(
                name: "FK_ProcurementRequests_Vendors_VendorId",
                table: "ProcurementRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransactions_ServiceJobCards_ServiceJobCardId",
                table: "StockTransactions");

            migrationBuilder.DropTable(
                name: "JobCardParts");

            migrationBuilder.DropTable(
                name: "AssetEvents");

            migrationBuilder.DropTable(
                name: "Vendors");

            migrationBuilder.DropTable(
                name: "ServiceJobCards");

            migrationBuilder.DropIndex(
                name: "IX_AssetMasters_VendorId",
                table: "AssetMasters");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "BaseSellingPrice",
                table: "AssetMasters");

            migrationBuilder.DropColumn(
                name: "EarliestReservationExpiry",
                table: "BranchStocks");

            migrationBuilder.RenameColumn(
                name: "ServiceJobCardId",
                table: "StockTransactions",
                newName: "ServiceJobId");

            migrationBuilder.RenameIndex(
                name: "IX_StockTransactions_ServiceJobCardId",
                table: "StockTransactions",
                newName: "IX_StockTransactions_ServiceJobId");

            migrationBuilder.RenameColumn(
                name: "ServiceJobCardId",
                table: "SalesInvoiceItems",
                newName: "ServiceJobId");

            migrationBuilder.RenameColumn(
                name: "VendorId",
                table: "ProcurementRequests",
                newName: "SupplierId");

            migrationBuilder.RenameIndex(
                name: "IX_ProcurementRequests_VendorId",
                table: "ProcurementRequests",
                newName: "IX_ProcurementRequests_SupplierId");

            migrationBuilder.RenameColumn(
                name: "WarrantyMonths",
                table: "AssetMasters",
                newName: "MinimumStockLevel");

            migrationBuilder.RenameColumn(
                name: "VendorId",
                table: "AssetMasters",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "CompatibleModel",
                table: "AssetMasters",
                newName: "CompatibleModels");

            migrationBuilder.AddColumn<int>(
                name: "CreatedById",
                table: "StockTransactions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DeltaQuantity",
                table: "StockTransactions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PurchaseId",
                table: "StockTransactions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "StockTransactions",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitPrice",
                table: "StockTransactions",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<decimal>(
                name: "WeightedAverageCost",
                table: "AssetMasters",
                type: "decimal(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT");

            migrationBuilder.AddColumn<int>(
                name: "PreferredSupplierId",
                table: "AssetMasters",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SellingPrice",
                table: "AssetMasters",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<byte[]>(
                name: "RowVersion",
                table: "BranchStocks",
                type: "BLOB",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0],
                oldClrType: typeof(byte[]),
                oldType: "BLOB",
                oldRowVersion: true,
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "ServiceJobs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    BranchId = table.Column<int>(type: "INTEGER", nullable: false),
                    CustomerId = table.Column<int>(type: "INTEGER", nullable: false),
                    VehicleId = table.Column<int>(type: "INTEGER", nullable: false),
                    Complaint = table.Column<string>(type: "TEXT", nullable: false),
                    Diagnosis = table.Column<string>(type: "TEXT", nullable: true),
                    WorkDone = table.Column<string>(type: "TEXT", nullable: true),
                    ReportedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    LaborCharges = table.Column<decimal>(type: "TEXT", nullable: false),
                    PartsTotal = table.Column<decimal>(type: "TEXT", nullable: false),
                    PromisedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CompletedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceJobs_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceJobs_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceJobs_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceJobs_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Suppliers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    SupplierCode = table.Column<string>(type: "TEXT", nullable: false),
                    ContactPerson = table.Column<string>(type: "TEXT", nullable: false),
                    Phone = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    Address = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Suppliers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Suppliers_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ServiceJobItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ServiceJobId = table.Column<int>(type: "INTEGER", nullable: false),
                    AssetMasterId = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                    CostAtUsage = table.Column<decimal>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceJobItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceJobItems_AssetMasters_AssetMasterId",
                        column: x => x.AssetMasterId,
                        principalTable: "AssetMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceJobItems_ServiceJobs_ServiceJobId",
                        column: x => x.ServiceJobId,
                        principalTable: "ServiceJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetMasters_PreferredSupplierId",
                table: "AssetMasters",
                column: "PreferredSupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobItems_AssetMasterId",
                table: "ServiceJobItems",
                column: "AssetMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobItems_ServiceJobId",
                table: "ServiceJobItems",
                column: "ServiceJobId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobs_BranchId",
                table: "ServiceJobs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobs_CompanyId",
                table: "ServiceJobs",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobs_CustomerId",
                table: "ServiceJobs",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobs_VehicleId",
                table: "ServiceJobs",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_CompanyId",
                table: "Suppliers",
                column: "CompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_AssetMasters_Suppliers_PreferredSupplierId",
                table: "AssetMasters",
                column: "PreferredSupplierId",
                principalTable: "Suppliers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProcurementRequests_Suppliers_SupplierId",
                table: "ProcurementRequests",
                column: "SupplierId",
                principalTable: "Suppliers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransactions_ServiceJobs_ServiceJobId",
                table: "StockTransactions",
                column: "ServiceJobId",
                principalTable: "ServiceJobs",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AssetMasters_Suppliers_PreferredSupplierId",
                table: "AssetMasters");

            migrationBuilder.DropForeignKey(
                name: "FK_ProcurementRequests_Suppliers_SupplierId",
                table: "ProcurementRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransactions_ServiceJobs_ServiceJobId",
                table: "StockTransactions");

            migrationBuilder.DropTable(
                name: "ServiceJobItems");

            migrationBuilder.DropTable(
                name: "Suppliers");

            migrationBuilder.DropTable(
                name: "ServiceJobs");

            migrationBuilder.DropIndex(
                name: "IX_AssetMasters_PreferredSupplierId",
                table: "AssetMasters");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "DeltaQuantity",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "PurchaseId",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "UnitCost",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "UnitPrice",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "PreferredSupplierId",
                table: "AssetMasters");

            migrationBuilder.DropColumn(
                name: "SellingPrice",
                table: "AssetMasters");

            migrationBuilder.RenameColumn(
                name: "ServiceJobId",
                table: "StockTransactions",
                newName: "ServiceJobCardId");

            migrationBuilder.RenameIndex(
                name: "IX_StockTransactions_ServiceJobId",
                table: "StockTransactions",
                newName: "IX_StockTransactions_ServiceJobCardId");

            migrationBuilder.RenameColumn(
                name: "ServiceJobId",
                table: "SalesInvoiceItems",
                newName: "ServiceJobCardId");

            migrationBuilder.RenameColumn(
                name: "SupplierId",
                table: "ProcurementRequests",
                newName: "VendorId");

            migrationBuilder.RenameIndex(
                name: "IX_ProcurementRequests_SupplierId",
                table: "ProcurementRequests",
                newName: "IX_ProcurementRequests_VendorId");

            migrationBuilder.RenameColumn(
                name: "MinimumStockLevel",
                table: "AssetMasters",
                newName: "WarrantyMonths");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "AssetMasters",
                newName: "VendorId");

            migrationBuilder.RenameColumn(
                name: "CompatibleModels",
                table: "AssetMasters",
                newName: "CompatibleModel");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "StockTransactions",
                type: "BLOB",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AlterColumn<decimal>(
                name: "WeightedAverageCost",
                table: "AssetMasters",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)");

            migrationBuilder.AddColumn<decimal>(
                name: "BaseSellingPrice",
                table: "AssetMasters",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<byte[]>(
                name: "RowVersion",
                table: "BranchStocks",
                type: "BLOB",
                rowVersion: true,
                nullable: true,
                oldClrType: typeof(byte[]),
                oldType: "BLOB",
                oldRowVersion: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EarliestReservationExpiry",
                table: "BranchStocks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ServiceJobCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BranchId = table.Column<int>(type: "INTEGER", nullable: false),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    CustomerId = table.Column<int>(type: "INTEGER", nullable: false),
                    VehicleId = table.Column<int>(type: "INTEGER", nullable: false),
                    Complaint = table.Column<string>(type: "TEXT", nullable: false),
                    CompletedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    Diagnosis = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    LaborCharges = table.Column<decimal>(type: "TEXT", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    PartsTotal = table.Column<decimal>(type: "TEXT", nullable: false),
                    PromisedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ReportedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    WorkDone = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceJobCards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceJobCards_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceJobCards_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceJobCards_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceJobCards_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssetEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    AssetMasterId = table.Column<int>(type: "INTEGER", nullable: false),
                    ActionType = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    DeviceInfo = table.Column<string>(type: "TEXT", nullable: false),
                    IPAddress = table.Column<string>(type: "TEXT", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    PerformedBy = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetEvents_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AssetEvents_AssetMasters_AssetMasterId",
                        column: x => x.AssetMasterId,
                        principalTable: "AssetMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Vendors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    Address = table.Column<string>(type: "TEXT", nullable: false),
                    ContactPerson = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Phone = table.Column<string>(type: "TEXT", nullable: false),
                    VendorCode = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vendors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Vendors_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobCardParts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AssetMasterId = table.Column<int>(type: "INTEGER", nullable: false),
                    ServiceJobCardId = table.Column<int>(type: "INTEGER", nullable: false),
                    CostAtUsage = table.Column<decimal>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobCardParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobCardParts_AssetMasters_AssetMasterId",
                        column: x => x.AssetMasterId,
                        principalTable: "AssetMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobCardParts_ServiceJobCards_ServiceJobCardId",
                        column: x => x.ServiceJobCardId,
                        principalTable: "ServiceJobCards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetMasters_VendorId",
                table: "AssetMasters",
                column: "VendorId");

            migrationBuilder.CreateIndex(
                name: "IX_JobCardParts_AssetMasterId",
                table: "JobCardParts",
                column: "AssetMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_JobCardParts_ServiceJobCardId",
                table: "JobCardParts",
                column: "ServiceJobCardId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobCards_BranchId",
                table: "ServiceJobCards",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobCards_CompanyId",
                table: "ServiceJobCards",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobCards_CustomerId",
                table: "ServiceJobCards",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceJobCards_VehicleId",
                table: "ServiceJobCards",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetEvents_CompanyId",
                table: "AssetEvents",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetEvents_AssetMasterId",
                table: "AssetEvents",
                column: "AssetMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_Vendors_CompanyId",
                table: "Vendors",
                column: "CompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_AssetMasters_Vendors_VendorId",
                table: "AssetMasters",
                column: "VendorId",
                principalTable: "Vendors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProcurementRequests_Vendors_VendorId",
                table: "ProcurementRequests",
                column: "VendorId",
                principalTable: "Vendors",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransactions_ServiceJobCards_ServiceJobCardId",
                table: "StockTransactions",
                column: "ServiceJobCardId",
                principalTable: "ServiceJobCards",
                principalColumn: "Id");
        }
    }
}
