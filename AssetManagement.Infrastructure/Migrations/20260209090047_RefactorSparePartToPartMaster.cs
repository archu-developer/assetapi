using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RefactorSparePartToPartMaster : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MovementRequests_SpareParts_SparePartId",
                table: "MovementRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_SparePartEvents_SpareParts_SparePartId",
                table: "SparePartEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_WarrantyClaims_SpareParts_DefectivePartId",
                table: "WarrantyClaims");

            migrationBuilder.DropForeignKey(
                name: "FK_WarrantyClaims_SpareParts_ReplacementPartId",
                table: "WarrantyClaims");

            migrationBuilder.DropTable(
                name: "DefectivePartLogs");

            migrationBuilder.DropTable(
                name: "InvoiceLines");

            migrationBuilder.DropTable(
                name: "MaintenanceRecord");

            migrationBuilder.DropTable(
                name: "PartTransactions");

            migrationBuilder.DropTable(
                name: "MaintenanceTicket");

            migrationBuilder.DropTable(
                name: "JobCards");

            migrationBuilder.DropTable(
                name: "SpareParts");

            migrationBuilder.DropIndex(
                name: "IX_WarrantyClaims_DefectivePartId",
                table: "WarrantyClaims");

            migrationBuilder.DropIndex(
                name: "IX_WarrantyClaims_ReplacementPartId",
                table: "WarrantyClaims");

            migrationBuilder.DropIndex(
                name: "IX_MovementRequests_SparePartId",
                table: "MovementRequests");

            migrationBuilder.DropColumn(
                name: "ReplacementPartId",
                table: "WarrantyClaims");

            migrationBuilder.DropColumn(
                name: "ApprovedBy",
                table: "SparePartEvents");

            migrationBuilder.DropColumn(
                name: "AttachmentUrl",
                table: "SparePartEvents");

            migrationBuilder.DropColumn(
                name: "MetadataJson",
                table: "SparePartEvents");

            migrationBuilder.DropColumn(
                name: "SourceLocation",
                table: "SparePartEvents");

            migrationBuilder.DropColumn(
                name: "SourceUser",
                table: "SparePartEvents");

            migrationBuilder.DropColumn(
                name: "TargetLocation",
                table: "SparePartEvents");

            migrationBuilder.DropColumn(
                name: "TargetUser",
                table: "SparePartEvents");

            migrationBuilder.RenameColumn(
                name: "DefectivePartId",
                table: "WarrantyClaims",
                newName: "Quantity");

            migrationBuilder.RenameColumn(
                name: "SparePartId",
                table: "SparePartEvents",
                newName: "PartMasterId");

            migrationBuilder.RenameIndex(
                name: "IX_SparePartEvents_SparePartId",
                table: "SparePartEvents",
                newName: "IX_SparePartEvents_PartMasterId");

            migrationBuilder.RenameColumn(
                name: "SparePartId",
                table: "MovementRequests",
                newName: "Quantity");

            migrationBuilder.AddColumn<int>(
                name: "PartMasterId",
                table: "WarrantyClaims",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "SalesInvoices",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReservationExpiryDate",
                table: "SalesInvoices",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PartMasterId",
                table: "ProcurementRequests",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PartMasterId",
                table: "MovementRequests",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "PartMasters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    PartNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    PartName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    CompatibleModel = table.Column<string>(type: "TEXT", nullable: false),
                    WeightedAverageCost = table.Column<decimal>(type: "TEXT", nullable: false),
                    BaseSellingPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                    WarrantyMonths = table.Column<int>(type: "INTEGER", nullable: false),
                    CategoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    VendorId = table.Column<int>(type: "INTEGER", nullable: false),
                    ImageUrl = table.Column<string>(type: "TEXT", nullable: true),
                    CostCenterId = table.Column<int>(type: "INTEGER", nullable: true),
                    DepartmentId = table.Column<int>(type: "INTEGER", nullable: true),
                    EmployeeId = table.Column<int>(type: "INTEGER", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartMasters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartMasters_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PartMasters_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PartMasters_CostCenters_CostCenterId",
                        column: x => x.CostCenterId,
                        principalTable: "CostCenters",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PartMasters_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PartMasters_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PartMasters_Vendors_VendorId",
                        column: x => x.VendorId,
                        principalTable: "Vendors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ServiceJobCards",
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
                name: "BranchStocks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    PartMasterId = table.Column<int>(type: "INTEGER", nullable: false),
                    BranchId = table.Column<int>(type: "INTEGER", nullable: false),
                    AvailableQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    ReservedQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    DefectiveQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    MinimumStockLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    EarliestReservationExpiry = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Location = table.Column<string>(type: "TEXT", nullable: true),
                    SubLocation = table.Column<string>(type: "TEXT", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "BLOB", rowVersion: true, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BranchStocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BranchStocks_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BranchStocks_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BranchStocks_PartMasters_PartMasterId",
                        column: x => x.PartMasterId,
                        principalTable: "PartMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SalesInvoiceItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalesInvoiceId = table.Column<int>(type: "INTEGER", nullable: false),
                    PartMasterId = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                    CostAtSale = table.Column<decimal>(type: "TEXT", nullable: false),
                    TotalLineAmount = table.Column<decimal>(type: "TEXT", nullable: false),
                    IsServicePart = table.Column<bool>(type: "INTEGER", nullable: false),
                    ServiceJobCardId = table.Column<int>(type: "INTEGER", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesInvoiceItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SalesInvoiceItems_PartMasters_PartMasterId",
                        column: x => x.PartMasterId,
                        principalTable: "PartMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SalesInvoiceItems_SalesInvoices_SalesInvoiceId",
                        column: x => x.SalesInvoiceId,
                        principalTable: "SalesInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobCardParts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ServiceJobCardId = table.Column<int>(type: "INTEGER", nullable: false),
                    PartMasterId = table.Column<int>(type: "INTEGER", nullable: false),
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
                    table.PrimaryKey("PK_JobCardParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobCardParts_PartMasters_PartMasterId",
                        column: x => x.PartMasterId,
                        principalTable: "PartMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobCardParts_ServiceJobCards_ServiceJobCardId",
                        column: x => x.ServiceJobCardId,
                        principalTable: "ServiceJobCards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StockTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    BranchId = table.Column<int>(type: "INTEGER", nullable: false),
                    PartMasterId = table.Column<int>(type: "INTEGER", nullable: false),
                    SalesInvoiceId = table.Column<int>(type: "INTEGER", nullable: true),
                    ServiceJobCardId = table.Column<int>(type: "INTEGER", nullable: true),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Remarks = table.Column<string>(type: "TEXT", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "BLOB", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockTransactions_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StockTransactions_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StockTransactions_PartMasters_PartMasterId",
                        column: x => x.PartMasterId,
                        principalTable: "PartMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StockTransactions_SalesInvoices_SalesInvoiceId",
                        column: x => x.SalesInvoiceId,
                        principalTable: "SalesInvoices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StockTransactions_ServiceJobCards_ServiceJobCardId",
                        column: x => x.ServiceJobCardId,
                        principalTable: "ServiceJobCards",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_WarrantyClaims_PartMasterId",
                table: "WarrantyClaims",
                column: "PartMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoices_BranchId",
                table: "SalesInvoices",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementRequests_PartMasterId",
                table: "ProcurementRequests",
                column: "PartMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_MovementRequests_PartMasterId",
                table: "MovementRequests",
                column: "PartMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchStocks_BranchId",
                table: "BranchStocks",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchStocks_CompanyId",
                table: "BranchStocks",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchStocks_PartMasterId",
                table: "BranchStocks",
                column: "PartMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_JobCardParts_PartMasterId",
                table: "JobCardParts",
                column: "PartMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_JobCardParts_ServiceJobCardId",
                table: "JobCardParts",
                column: "ServiceJobCardId");

            migrationBuilder.CreateIndex(
                name: "IX_PartMasters_CategoryId",
                table: "PartMasters",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_PartMasters_CompanyId_PartNumber",
                table: "PartMasters",
                columns: new[] { "CompanyId", "PartNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PartMasters_CostCenterId",
                table: "PartMasters",
                column: "CostCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_PartMasters_DepartmentId",
                table: "PartMasters",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PartMasters_EmployeeId",
                table: "PartMasters",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PartMasters_VendorId",
                table: "PartMasters",
                column: "VendorId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceItems_PartMasterId",
                table: "SalesInvoiceItems",
                column: "PartMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoiceItems_SalesInvoiceId",
                table: "SalesInvoiceItems",
                column: "SalesInvoiceId");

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
                name: "IX_StockTransactions_BranchId",
                table: "StockTransactions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_CompanyId",
                table: "StockTransactions",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_PartMasterId",
                table: "StockTransactions",
                column: "PartMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_SalesInvoiceId",
                table: "StockTransactions",
                column: "SalesInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_ServiceJobCardId",
                table: "StockTransactions",
                column: "ServiceJobCardId");

            migrationBuilder.AddForeignKey(
                name: "FK_MovementRequests_PartMasters_PartMasterId",
                table: "MovementRequests",
                column: "PartMasterId",
                principalTable: "PartMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProcurementRequests_PartMasters_PartMasterId",
                table: "ProcurementRequests",
                column: "PartMasterId",
                principalTable: "PartMasters",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoices_Branches_BranchId",
                table: "SalesInvoices",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SparePartEvents_PartMasters_PartMasterId",
                table: "SparePartEvents",
                column: "PartMasterId",
                principalTable: "PartMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_WarrantyClaims_PartMasters_PartMasterId",
                table: "WarrantyClaims",
                column: "PartMasterId",
                principalTable: "PartMasters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MovementRequests_PartMasters_PartMasterId",
                table: "MovementRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ProcurementRequests_PartMasters_PartMasterId",
                table: "ProcurementRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoices_Branches_BranchId",
                table: "SalesInvoices");

            migrationBuilder.DropForeignKey(
                name: "FK_SparePartEvents_PartMasters_PartMasterId",
                table: "SparePartEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_WarrantyClaims_PartMasters_PartMasterId",
                table: "WarrantyClaims");

            migrationBuilder.DropTable(
                name: "BranchStocks");

            migrationBuilder.DropTable(
                name: "JobCardParts");

            migrationBuilder.DropTable(
                name: "SalesInvoiceItems");

            migrationBuilder.DropTable(
                name: "StockTransactions");

            migrationBuilder.DropTable(
                name: "PartMasters");

            migrationBuilder.DropTable(
                name: "ServiceJobCards");

            migrationBuilder.DropIndex(
                name: "IX_WarrantyClaims_PartMasterId",
                table: "WarrantyClaims");

            migrationBuilder.DropIndex(
                name: "IX_SalesInvoices_BranchId",
                table: "SalesInvoices");

            migrationBuilder.DropIndex(
                name: "IX_ProcurementRequests_PartMasterId",
                table: "ProcurementRequests");

            migrationBuilder.DropIndex(
                name: "IX_MovementRequests_PartMasterId",
                table: "MovementRequests");

            migrationBuilder.DropColumn(
                name: "PartMasterId",
                table: "WarrantyClaims");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "ReservationExpiryDate",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "PartMasterId",
                table: "ProcurementRequests");

            migrationBuilder.DropColumn(
                name: "PartMasterId",
                table: "MovementRequests");

            migrationBuilder.RenameColumn(
                name: "Quantity",
                table: "WarrantyClaims",
                newName: "DefectivePartId");

            migrationBuilder.RenameColumn(
                name: "PartMasterId",
                table: "SparePartEvents",
                newName: "SparePartId");

            migrationBuilder.RenameIndex(
                name: "IX_SparePartEvents_PartMasterId",
                table: "SparePartEvents",
                newName: "IX_SparePartEvents_SparePartId");

            migrationBuilder.RenameColumn(
                name: "Quantity",
                table: "MovementRequests",
                newName: "SparePartId");

            migrationBuilder.AddColumn<int>(
                name: "ReplacementPartId",
                table: "WarrantyClaims",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedBy",
                table: "SparePartEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentUrl",
                table: "SparePartEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetadataJson",
                table: "SparePartEvents",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SourceLocation",
                table: "SparePartEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceUser",
                table: "SparePartEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TargetLocation",
                table: "SparePartEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TargetUser",
                table: "SparePartEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "JobCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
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
                    table.PrimaryKey("PK_JobCards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobCards_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobCards_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobCards_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SpareParts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BranchId = table.Column<int>(type: "INTEGER", nullable: false),
                    CategoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    CostCenterId = table.Column<int>(type: "INTEGER", nullable: true),
                    CurrentCustomerId = table.Column<int>(type: "INTEGER", nullable: true),
                    CurrentInvoiceId = table.Column<int>(type: "INTEGER", nullable: true),
                    CurrentVehicleId = table.Column<int>(type: "INTEGER", nullable: true),
                    DepartmentId = table.Column<int>(type: "INTEGER", nullable: true),
                    RegionId = table.Column<int>(type: "INTEGER", nullable: false),
                    VendorId = table.Column<int>(type: "INTEGER", nullable: false),
                    CompatibleModel = table.Column<string>(type: "TEXT", nullable: false),
                    Condition = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    CurrentJobCardId = table.Column<int>(type: "INTEGER", nullable: true),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    EmployeeId = table.Column<int>(type: "INTEGER", nullable: true),
                    GRNNumber = table.Column<string>(type: "TEXT", nullable: true),
                    ImageUrl = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    LastStockAuditDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Location = table.Column<string>(type: "TEXT", nullable: true),
                    MinimumStockLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    NextStockAuditDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    PartName = table.Column<string>(type: "TEXT", nullable: false),
                    PartNumber = table.Column<string>(type: "TEXT", nullable: false),
                    PurchaseCost = table.Column<decimal>(type: "TEXT", nullable: false),
                    PurchaseDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PurchaseOrderNumber = table.Column<string>(type: "TEXT", nullable: true),
                    QRId = table.Column<string>(type: "TEXT", nullable: true),
                    QuantityInStock = table.Column<int>(type: "INTEGER", nullable: false),
                    RFIDTag = table.Column<string>(type: "TEXT", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "BLOB", rowVersion: true, nullable: true),
                    SellingPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                    SerialNumber = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    SubLocation = table.Column<string>(type: "TEXT", nullable: true),
                    UsageType = table.Column<int>(type: "INTEGER", nullable: false),
                    VendorInvoiceNumber = table.Column<string>(type: "TEXT", nullable: true),
                    WarrantyMonths = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpareParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpareParts_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SpareParts_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SpareParts_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SpareParts_CostCenters_CostCenterId",
                        column: x => x.CostCenterId,
                        principalTable: "CostCenters",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SpareParts_Customers_CurrentCustomerId",
                        column: x => x.CurrentCustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SpareParts_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SpareParts_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SpareParts_Regions_RegionId",
                        column: x => x.RegionId,
                        principalTable: "Regions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SpareParts_SalesInvoices_CurrentInvoiceId",
                        column: x => x.CurrentInvoiceId,
                        principalTable: "SalesInvoices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SpareParts_Vehicles_CurrentVehicleId",
                        column: x => x.CurrentVehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SpareParts_Vendors_VendorId",
                        column: x => x.VendorId,
                        principalTable: "Vendors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DefectivePartLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SparePartId = table.Column<int>(type: "INTEGER", nullable: false),
                    ConditionNotes = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsResolved = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    Resolution = table.Column<string>(type: "TEXT", nullable: false),
                    ReturnDate = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DefectivePartLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DefectivePartLogs_SpareParts_SparePartId",
                        column: x => x.SparePartId,
                        principalTable: "SpareParts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalesInvoiceId = table.Column<int>(type: "INTEGER", nullable: false),
                    SparePartId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsServicePart = table.Column<bool>(type: "INTEGER", nullable: false),
                    JobCardId = table.Column<int>(type: "INTEGER", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalLineAmount = table.Column<decimal>(type: "TEXT", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceLines_SalesInvoices_SalesInvoiceId",
                        column: x => x.SalesInvoiceId,
                        principalTable: "SalesInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InvoiceLines_SpareParts_SparePartId",
                        column: x => x.SparePartId,
                        principalTable: "SpareParts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceTicket",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ReportedById = table.Column<int>(type: "INTEGER", nullable: true),
                    SparePartId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    DowntimeHours = table.Column<double>(type: "REAL", nullable: false),
                    IsBreakdown = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    IssueDescription = table.Column<string>(type: "TEXT", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    ReportedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ResolvedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Severity = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    TicketNumber = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceTicket", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenanceTicket_SpareParts_SparePartId",
                        column: x => x.SparePartId,
                        principalTable: "SpareParts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MaintenanceTicket_Users_ReportedById",
                        column: x => x.ReportedById,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PartTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    JobCardId = table.Column<int>(type: "INTEGER", nullable: true),
                    SalesInvoiceId = table.Column<int>(type: "INTEGER", nullable: true),
                    SparePartId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    Remarks = table.Column<string>(type: "TEXT", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "BLOB", rowVersion: true, nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartTransactions_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PartTransactions_JobCards_JobCardId",
                        column: x => x.JobCardId,
                        principalTable: "JobCards",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PartTransactions_SalesInvoices_SalesInvoiceId",
                        column: x => x.SalesInvoiceId,
                        principalTable: "SalesInvoices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PartTransactions_SpareParts_SparePartId",
                        column: x => x.SparePartId,
                        principalTable: "SpareParts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceRecord",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SparePartId = table.Column<int>(type: "INTEGER", nullable: false),
                    TicketId = table.Column<int>(type: "INTEGER", nullable: true),
                    Cost = table.Column<decimal>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "TEXT", nullable: true),
                    MaintenanceDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    NextMaintenanceDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ServiceProvider = table.Column<string>(type: "TEXT", nullable: false),
                    SparePartsUsed = table.Column<string>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceRecord", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenanceRecord_MaintenanceTicket_TicketId",
                        column: x => x.TicketId,
                        principalTable: "MaintenanceTicket",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MaintenanceRecord_SpareParts_SparePartId",
                        column: x => x.SparePartId,
                        principalTable: "SpareParts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WarrantyClaims_DefectivePartId",
                table: "WarrantyClaims",
                column: "DefectivePartId");

            migrationBuilder.CreateIndex(
                name: "IX_WarrantyClaims_ReplacementPartId",
                table: "WarrantyClaims",
                column: "ReplacementPartId");

            migrationBuilder.CreateIndex(
                name: "IX_MovementRequests_SparePartId",
                table: "MovementRequests",
                column: "SparePartId");

            migrationBuilder.CreateIndex(
                name: "IX_DefectivePartLogs_SparePartId",
                table: "DefectivePartLogs",
                column: "SparePartId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceLines_SalesInvoiceId",
                table: "InvoiceLines",
                column: "SalesInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceLines_SparePartId",
                table: "InvoiceLines",
                column: "SparePartId");

            migrationBuilder.CreateIndex(
                name: "IX_JobCards_CompanyId",
                table: "JobCards",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_JobCards_CustomerId",
                table: "JobCards",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_JobCards_VehicleId",
                table: "JobCards",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRecord_SparePartId",
                table: "MaintenanceRecord",
                column: "SparePartId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRecord_TicketId",
                table: "MaintenanceRecord",
                column: "TicketId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceTicket_ReportedById",
                table: "MaintenanceTicket",
                column: "ReportedById");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceTicket_SparePartId",
                table: "MaintenanceTicket",
                column: "SparePartId");

            migrationBuilder.CreateIndex(
                name: "IX_PartTransactions_CompanyId",
                table: "PartTransactions",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_PartTransactions_JobCardId",
                table: "PartTransactions",
                column: "JobCardId");

            migrationBuilder.CreateIndex(
                name: "IX_PartTransactions_SalesInvoiceId",
                table: "PartTransactions",
                column: "SalesInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_PartTransactions_SparePartId",
                table: "PartTransactions",
                column: "SparePartId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_BranchId",
                table: "SpareParts",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_CategoryId",
                table: "SpareParts",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_CompanyId_SerialNumber",
                table: "SpareParts",
                columns: new[] { "CompanyId", "SerialNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_CostCenterId",
                table: "SpareParts",
                column: "CostCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_CurrentCustomerId",
                table: "SpareParts",
                column: "CurrentCustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_CurrentInvoiceId",
                table: "SpareParts",
                column: "CurrentInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_CurrentVehicleId",
                table: "SpareParts",
                column: "CurrentVehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_DepartmentId",
                table: "SpareParts",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_EmployeeId",
                table: "SpareParts",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_RegionId",
                table: "SpareParts",
                column: "RegionId");

            migrationBuilder.CreateIndex(
                name: "IX_SpareParts_VendorId",
                table: "SpareParts",
                column: "VendorId");

            migrationBuilder.AddForeignKey(
                name: "FK_MovementRequests_SpareParts_SparePartId",
                table: "MovementRequests",
                column: "SparePartId",
                principalTable: "SpareParts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SparePartEvents_SpareParts_SparePartId",
                table: "SparePartEvents",
                column: "SparePartId",
                principalTable: "SpareParts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_WarrantyClaims_SpareParts_DefectivePartId",
                table: "WarrantyClaims",
                column: "DefectivePartId",
                principalTable: "SpareParts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_WarrantyClaims_SpareParts_ReplacementPartId",
                table: "WarrantyClaims",
                column: "ReplacementPartId",
                principalTable: "SpareParts",
                principalColumn: "Id");
        }
    }
}
