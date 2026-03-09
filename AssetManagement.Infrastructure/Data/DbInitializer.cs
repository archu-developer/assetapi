using AssetManagement.Domain.Entities;
using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Data
{
    public static class DbInitializer
    {
        public static void Initialize(AssetsContext context, bool force = false)
        {
            // Apply any pending migrations
            context.Database.Migrate();

            // Check if our specific seed data exists or if forced
            if (!force && context.Companies.Any(c => c.Name == "RK Bajaj Enterprise Group")) return;

            // 1. Roles
            var roles = new Role[]
            {
                new Role { Name = "PlatformAdmin", Description = "Global Platform Administrator", AccessLevel = 100 },
                new Role { Name = "CompanyAdmin", Description = "Distributor Level Administrator", AccessLevel = 80 },
                new Role { Name = "BranchManager", Description = "Branch / Store Manager", AccessLevel = 50 },
                new Role { Name = "StoreKeeper", Description = "Inventory In-charge", AccessLevel = 30 },
                new Role { Name = "Technician", Description = "Service Center Mechanic", AccessLevel = 10 }
            };
            context.Roles.AddRange(roles);
            context.SaveChanges();

            var adminRole = context.Roles.First(r => r.Name == "PlatformAdmin");

            // 2. Company
            var company = new Company 
            { 
                Name = "RK Bajaj Enterprise Group", 
                RegistrationNumber = "BAJAJ-IND-001", 
                Industry = "Automotive", 
                Domain = "rkbajaj.com" 
            };
            context.Companies.Add(company);
            context.SaveChanges();

            // 3. Admin User
            var adminUser = new User
            {
                Username = "admin",
                Email = "admin@gmail.com",
                PasswordHash = "l8lOvl12ejU7d/PAzi1Cl0Hy6MmUc8PBUOL6o9FMnaY=", // Password: Pa$$w0rd
                RoleId = adminRole.Id,
                CompanyId = company.Id,
                Scope = "GLOBAL",
                MustChangePassword = false
            };
            context.Users.Add(adminUser);
            context.SaveChanges();

            // 4. Region & District
            var region = new Region { Name = "South India", CompanyId = company.Id };
            context.Regions.Add(region);
            context.SaveChanges();

            var district = new District { Name = "Tamil Nadu", CompanyId = company.Id, RegionId = region.Id };
            context.Districts.Add(district);
            context.SaveChanges();

            // 5. Branches (Organizations)
            var branchNames = new[] { "Chennai Central", "Madurai Hub", "Trichy Square", "Namakkal Depot", "Vellore Fort" };
            var branches = new List<Branch>();
            int bCode = 1;
            foreach (var name in branchNames)
            {
                var b = new Branch 
                { 
                    Name = name, 
                    Code = $"BR-{bCode:D3}", 
                    Location = name.Split(' ')[0], 
                    CompanyId = company.Id, 
                    DistrictId = district.Id,
                    ContactPerson = "Regional Manager",
                    PhoneNumber = $"900000000{bCode}",
                    Email = $"{name.ToLower().Replace(" ", ".")}@rkbajaj.com"
                };
                branches.Add(b);
                bCode++;
            }
            context.Branches.AddRange(branches);
            context.SaveChanges();

            // 5b. Branch Users (one StoreKeeper per branch)
            var storeKeeperRole = context.Roles.First(r => r.Name == "StoreKeeper");
            for (int i = 0; i < branches.Count; i++)
            {
                var branchUser = new User
                {
                    Username = branches[i].Name.ToLower().Replace(" ", "."),
                    Email = $"store.{branches[i].Code.ToLower()}@rkbajaj.com",
                    PasswordHash = "l8lOvl12ejU7d/PAzi1Cl0Hy6MmUc8PBUOL6o9FMnaY=", // Password: Pa$$w0rd
                    RoleId = storeKeeperRole.Id,
                    CompanyId = company.Id,
                    BranchId = branches[i].Id,
                    Scope = "BRANCH",
                    ScopeTargetId = branches[i].Id,
                    MustChangePassword = true
                };
                context.Users.Add(branchUser);
            }
            context.SaveChanges();

            // 5c. Branch Stock (initial inventory at head branch)
            for (int i = 0; i < 5; i++)
            {
                // Give head branch (Chennai Central) initial stock for each asset
                // We'll add stock in step 8 after assets are created
            }

            // 6. Departments
            foreach (var b in branches)
            {
                context.Departments.Add(new Department { Name = "Sales & Service", BranchId = b.Id });
            }
            context.SaveChanges();

            // 7. Customers & Vehicles
            var customers = new List<Customer>();
            for (int i = 1; i <= 5; i++)
            {
                var c = new Customer
                {
                    CompanyId = company.Id,
                    Name = $"Customer {i}",
                    Email = $"customer{i}@gmail.com",
                    Phone = $"987654321{i-1}",
                    BillingAddress = $"{i * 10}, Main Street, {branches[i-1].Location}"
                };
                customers.Add(c);
            }
            context.Customers.AddRange(customers);
            context.SaveChanges();

            var vehicles = new List<Vehicle>();
            for (int i = 0; i < 5; i++)
            {
                var v = new Vehicle
                {
                    CustomerId = customers[i].Id,
                    VehicleNumber = $"TN-0{i+1}-BJ-{1234+i}",
                    Model = i % 2 == 0 ? "Pulsar 150" : "Dominar 400",
                    ChassisNumber = $"CH-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}",
                    EngineNumber = $"ENG-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}"
                };
                vehicles.Add(v);
            }
            context.Vehicles.AddRange(vehicles);
            context.SaveChanges();

            // 8. Asset Category & Asset Masters
            var category = new AssetCategory { Name = "Genuine Spares", CompanyId = company.Id };
            context.Categories.Add(category);
            context.SaveChanges();

            var assetMasters = new List<AssetMaster>();
            var assetNames = new[] { "Engine Oil 4T", "Brake Pad Front", "Spark Plug", "Chain Kit", "Air Filter" };
            for (int i = 0; i < 5; i++)
            {
                var p = new AssetMaster
                {
                    CompanyId = company.Id,
                    CategoryId = category.Id,
                    AssetNumber = $"BJ-PRT-{i+1:D3}",
                    AssetName = assetNames[i],
                    Description = $"{assetNames[i]} for Bajaj Motorcycles",
                    SellingPrice = 500 + (i * 200),
                    WeightedAverageCost = 350 + (i * 150),
                    IsActive = true
                };
                assetMasters.Add(p);
            }
            context.AssetMasters.AddRange(assetMasters);
            context.SaveChanges();

            // 8b. Branch Stock (Head Branch gets initial inventory)
            for (int i = 0; i < assetMasters.Count; i++)
            {
                var stock = new BranchStock
                {
                    CompanyId = company.Id,
                    AssetMasterId = assetMasters[i].Id,
                    BranchId = branches[0].Id, // Chennai Central = Head Branch
                    AvailableQuantity = 100 + (i * 20),
                    MinimumStockLevel = 10,
                    RowVersion = new byte[8]
                };
                context.BranchStocks.Add(stock);

                // Also create StockTransaction for audit trail
                context.StockTransactions.Add(new StockTransaction
                {
                    CompanyId = company.Id,
                    BranchId = branches[0].Id,
                    AssetMasterId = assetMasters[i].Id,
                    Quantity = 100 + (i * 20),
                    DeltaQuantity = 100 + (i * 20),
                    Type = TransactionType.OpeningBalance,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = "Initial stock at Head Branch",
                    UnitCost = assetMasters[i].WeightedAverageCost,
                    CreatedById = adminUser.Id
                });
            }
            context.SaveChanges();

            // 9. Assets (Stock)
            var assets = new List<Asset>();
            for (int i = 0; i < 5; i++)
            {
                var a = new Asset
                {
                    CompanyId = company.Id,
                    AssetCode = $"BJ-AST-{i+1:D6}",
                    AssetMasterId = assetMasters[i].Id,
                    SerialNumber = $"SN-{Guid.NewGuid().ToString().Substring(0, 10).ToUpper()}",
                    PurchaseDate = DateTime.UtcNow.AddDays(-i * 10),
                    Status = AssetStatus.InStock,
                    CurrentLocationType = AssetLocationType.Branch,
                    CurrentLocationId = branches[i].Id,
                    WarrantyProvider = "Bajaj Auto",
                    WarrantyEndDate = DateTime.UtcNow.AddYears(1),
                    InsuranceProvider = "Reliance General",
                    InsurancePolicyNumber = $"POL-{1000 + i}",
                    InsuranceEndDate = DateTime.UtcNow.AddYears(1)
                };
                assets.Add(a);
            }
            context.Assets.AddRange(assets);
            context.SaveChanges();

            // 10. Asset Movements (Transfers)
            for (int i = 0; i < 5; i++)
            {
                var move = new AssetMovement
                {
                    CompanyId = company.Id,
                    AssetId = assets[i].Id,
                    FromLocationType = AssetLocationType.Vendor,
                    FromLocationId = 0,
                    ToLocationType = AssetLocationType.Branch,
                    ToLocationId = branches[i].Id,
                    MovementDate = DateTime.UtcNow.AddDays(-i * 5),
                    ActionType = AssetMovementAction.Procured,
                    Remarks = "Initial Induction",
                    CreatedById = adminUser.Id
                };
                context.AssetMovements.Add(move);
            }
            context.SaveChanges();

            // 11. Procurement Requests
            for (int i = 0; i < 5; i++)
            {
                var req = new ProcurementRequest
                {
                    CompanyId = company.Id,
                    RequestNumber = $"PR-{20260001 + i}",
                    ItemDescription = assetMasters[i].AssetName,
                    Quantity = 10 + (i * 5),
                    EstimatedCost = assetMasters[i].WeightedAverageCost * (10 + (i * 5)),
                    Status = i % 2 == 0 ? "APPROVED" : "PENDING",
                    RequestedById = adminUser.Id,
                    AssetMasterId = assetMasters[i].Id
                };
                context.ProcurementRequests.Add(req);
            }
            context.SaveChanges();

            // 12. Service Jobs
            for (int i = 0; i < 5; i++)
            {
                var job = new ServiceJob
                {
                    CompanyId = company.Id,
                    BranchId = branches[i].Id,
                    ProtocolNumber = $"SJ-{1001 + i}",
                    CustomerId = customers[i].Id,
                    VehicleId = vehicles[i].Id,
                    Complaint = i % 2 == 0 ? "Engine making noise" : "Brakes not effective",
                    ReportedDate = DateTime.UtcNow.AddDays(-i),
                    Status = ServiceJobStatus.Requested,
                    ClaimType = ClaimType.Paid,
                    PhysicalCondition = "Good"
                };
                context.ServiceJobs.Add(job);
            }
            context.SaveChanges();

            // 13. Sales Invoices
            for (int i = 0; i < 5; i++)
            {
                var inv = new SalesInvoice
                {
                    CompanyId = company.Id,
                    BranchId = branches[i].Id,
                    InvoiceNumber = $"INV-{20260001 + i}",
                    CustomerId = customers[i].Id,
                    InvoiceDate = DateTime.UtcNow.AddDays(-i),
                    Status = InvoiceStatus.Paid,
                    TotalAmount = assetMasters[i].SellingPrice,
                    TaxAmount = assetMasters[i].SellingPrice * 0.18m
                };
                context.SalesInvoices.Add(inv);
                context.SaveChanges(); // Save to get inv.Id

                var item = new SalesInvoiceItem
                {
                    SalesInvoiceId = inv.Id,
                    AssetMasterId = assetMasters[i].Id,
                    Quantity = 1,
                    UnitPrice = assetMasters[i].SellingPrice,
                    TotalLineAmount = assetMasters[i].SellingPrice,
                    CostAtSale = assetMasters[i].WeightedAverageCost
                };
                context.SalesInvoiceItems.Add(item);
            }
            context.SaveChanges();
        }
    }
}
