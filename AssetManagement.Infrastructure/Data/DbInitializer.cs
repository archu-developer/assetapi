using AssetManagement.Domain.Entities;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Data
{
    public static class DbInitializer
    {
        public static void Initialize(AssetContext context)
        {
            // Apply any pending migrations
            context.Database.Migrate();

            // Look for any Companies.
            if (context.Companies.Any())
            {
                return;   // DB has been seeded
            }

            // 1. Roles
            var roles = new Role[]
            {
                new Role { Name = "PlatformAdmin", Description = "Global Platform Administrator", AccessLevel = 100 },
                new Role { Name = "CompanyAdmin", Description = "Company Level Administrator", AccessLevel = 80 },
                new Role { Name = "BranchManager", Description = "Branch Administrator", AccessLevel = 50 },
                new Role { Name = "Employee", Description = "End User / Custodian", AccessLevel = 10 }
            };
            context.Roles.AddRange(roles);
            context.SaveChanges();

            var platformRole = context.Roles.First(r => r.Name == "PlatformAdmin");

            // 2. Company
            var company = new Company 
            { 
                Name = "Enterprise Corp", 
                RegistrationNumber = "77-8821-X", 
                Industry = "Manufacturing", 
                Domain = "ent-corp.com" 
            };
            context.Companies.Add(company);
            context.SaveChanges();

            // 3. Region
            var region = new Region { Name = "North America", CompanyId = company.Id };
            context.Regions.Add(region);
            context.SaveChanges();

            // 4. District
            var district = new District { Name = "New York Metro", RegionId = region.Id, CompanyId = company.Id };
            context.Districts.Add(district);
            context.SaveChanges();

            // 5. Branch
            var branch = new Branch 
            { 
                Name = "NY Main Node", 
                Code = "NY-01", 
                DistrictId = district.Id, 
                CompanyId = company.Id, 
                Location = "New York" 
            };
            context.Branches.Add(branch);
            context.SaveChanges();

            // 6. Cost Centers
            var costCenters = new CostCenter[]
            {
                new CostCenter { Name = "IT Infrastructure", Code = "CC-IT-01", CompanyId = company.Id },
                new CostCenter { Name = "HR & Admin", Code = "CC-HR-01", CompanyId = company.Id }
            };
            context.CostCenters.AddRange(costCenters);
            context.SaveChanges();

            // 7. Asset Categories
            var categories = new AssetCategory[]
            {
                new AssetCategory { Name = "Laptops", Description = "Portable Computers", CompanyId = company.Id, PrefixCode = "LPT" },
                new AssetCategory { Name = "Servers", Description = "Data Center Infrastructure", CompanyId = company.Id, PrefixCode = "SRV" },
                new AssetCategory { Name = "Mobile Devices", Description = "Smartphones & Tablets", CompanyId = company.Id, PrefixCode = "MOB" }
            };
            context.Categories.AddRange(categories);
            context.SaveChanges();

            var laptopCat = categories.First(c => c.Name == "Laptops");
            var serverCat = categories.First(c => c.Name == "Servers");
            var mobileCat = categories.First(c => c.Name == "Mobile Devices");

            // 8. Vendors
            var vendor = new Vendor 
            { 
                Name = "Enterprise Supplies Ltd", 
                VendorCode = "VND-001", 
                CompanyId = company.Id,
                Email = "sales@enterprise-supplies.com",
                ContactPerson = "John Vendor",
                Phone = "123-456-7890",
                Address = "123 Vendor Lane"
            };
            context.Vendors.Add(vendor);
            context.SaveChanges();

            // 9. Assets
            var assets = new Asset[]
            {
                 new Asset 
                { 
                    Name = "MacBook Pro M3", 
                    AssetCode = "AST-001", 
                    CategoryId = laptopCat.Id, 
                    CompanyId = company.Id, 
                    BranchId = branch.Id, 
                    RegionId = region.Id,
                    VendorId = vendor.Id,
                    Status = AssetStatus.Available, 
                    PurchaseCost = 2499.00m, 
                    PurchaseDate = DateTime.Now.AddMonths(-1),
                    ModelNumber = "MacBook Pro 16",
                    SerialNumber = "XYZ123ABC",
                    CurrentEmployeeId = null,
                    WarrantyExpiryDate = DateTime.Now.AddYears(1),
                    RowVersion = new byte[8]
                },
                new Asset 
                { 
                    Name = "Dell PowerEdge R750", 
                    AssetCode = "AST-002", 
                    CategoryId = serverCat.Id, 
                    CompanyId = company.Id, 
                    BranchId = branch.Id, 
                    RegionId = region.Id,
                    VendorId = vendor.Id,
                    Status = AssetStatus.Available, 
                    PurchaseCost = 8500.00m, 
                    PurchaseDate = DateTime.Now.AddMonths(-6),
                    ModelNumber = "PowerEdge R750",
                    SerialNumber = "SRV-998877",
                    CurrentEmployeeId = null,
                    WarrantyExpiryDate = DateTime.Now.AddYears(3),
                    RowVersion = new byte[8]
                },
                new Asset 
                { 
                    Name = "iPhone 15 Pro", 
                    AssetCode = "AST-003", 
                    CategoryId = mobileCat.Id, 
                    CompanyId = company.Id, 
                    BranchId = branch.Id, 
                    RegionId = region.Id,
                    VendorId = vendor.Id,
                    Status = AssetStatus.Available, 
                    PurchaseCost = 999.00m, 
                    PurchaseDate = DateTime.Now.AddDays(-10),
                    ModelNumber = "iPhone 15 Pro",
                    SerialNumber = "IMEI-882211",
                    CurrentEmployeeId = null,
                    WarrantyExpiryDate = DateTime.Now.AddYears(1),
                    RowVersion = new byte[8]
                }
            };
            context.Assets.AddRange(assets);
            context.SaveChanges();

            // 10. User
            var user = new User 
            { 
                Username = "sys_admin", 
                Email = "admin@gmail.com", 
                PasswordHash = "l8lOvl12ejU7d/PAzi1Cl0Hy6MmUc8PBUOL6o9FMnaY=", 
                RoleId = platformRole.Id, 
                CompanyId = company.Id,
                Scope = "GLOBAL"
            };
            context.Users.Add(user);
            context.SaveChanges();
        }
    }
}
