using AssetManagement.Domain.Entities;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Data
{
    public static class DbInitializer
    {
        public static void Initialize(SparePartsContext context)
        {
            // Apply any pending migrations
            context.Database.Migrate();

            // Look for any Companies.
            if (context.Companies.Any())
            {
                return;   // DB has been seeded
            }

            // 1. Roles
            if (!context.Roles.Any())
            {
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
            }

            var platformRole = context.Roles.FirstOrDefault(r => r.Name == "PlatformAdmin");
            if (platformRole == null)
            {
                 // Should not happen if seeding worked, but failsafe
                 platformRole = new Role { Name = "PlatformAdmin", Description = "Global Platform Administrator", AccessLevel = 100 };
                 context.Roles.Add(platformRole);
                 context.SaveChanges();
            }

            // 2. Company
            var company = new Company 
            { 
                Name = "Bajaj Spare Parts Distributor", 
                RegistrationNumber = "GST-BAJAJ-5544", 
                Industry = "Automotive", 
                Domain = "bajaj-parts.in" 
            };
            context.Companies.Add(company);
            context.SaveChanges();

            // 3. Region
            var region = new Region { Name = "Maharashtra", CompanyId = company.Id };
            context.Regions.Add(region);
            context.SaveChanges();

            // 4. District
            var district = new District { Name = "Pune Region", RegionId = region.Id, CompanyId = company.Id };
            context.Districts.Add(district);
            context.SaveChanges();

            // 5. Branch
            var branch = new Branch 
            { 
                Name = "Pune Central Hub", 
                Code = "B-PUNE-01", 
                DistrictId = district.Id, 
                CompanyId = company.Id, 
                Location = "Chakan, Pune" 
            };
            context.Branches.Add(branch);
            context.SaveChanges();

            // 6. Part Categories
            var categories = new PartCategory[]
            {
                new PartCategory { Name = "Engine", Description = "Pistons, Valves, Crankshafts", CompanyId = company.Id, PrefixCode = "ENG" },
                new PartCategory { Name = "Braking", Description = "Disc Pads, Brake Fluid, Drums", CompanyId = company.Id, PrefixCode = "BRK" },
                new PartCategory { Name = "Electrical", Description = "Spark Plugs, Batteries, Wiring", CompanyId = company.Id, PrefixCode = "ELE" },
                new PartCategory { Name = "Body", Description = "Mirrors, Fairings, Seats", CompanyId = company.Id, PrefixCode = "BDY" }
            };
            context.Categories.AddRange(categories);
            context.SaveChanges();

            var engineCat = categories.First(c => c.Name == "Engine");
            var brakeCat = categories.First(c => c.Name == "Braking");
            var elecCat = categories.First(c => c.Name == "Electrical");

            // 7. Vendors
            var vendor = new Vendor 
            { 
                Name = "Bajaj Auto Ltd (Master Plant)", 
                VendorCode = "BAJAJ-OEM-01", 
                CompanyId = company.Id,
                Email = "oem-sales@bajajauto.com",
                ContactPerson = "Rahul Bajaj",
                Phone = "020-27472851",
                Address = "Akurdi, Pune"
            };
            context.Vendors.Add(vendor);
            context.SaveChanges();

            // 8. Part Masters
            var parts = new PartMaster[]
            {
                 new PartMaster 
                { 
                    PartName = "Pulsar 220 Piston Kit", 
                    PartNumber = "ENG-P220-001", 
                    CategoryId = engineCat.Id, 
                    CompanyId = company.Id, 
                    VendorId = vendor.Id,
                    WeightedAverageCost = 1250.00m, 
                    BaseSellingPrice = 1850.00m,
                    CompatibleModel = "Pulsar 220F, Pulsar 220S",
                    Description = "High quality piston kit for Pulsar 220",
                    WarrantyMonths = 6
                },
                new PartMaster 
                { 
                    PartName = "Disc Brake Pad Front", 
                    PartNumber = "BRK-DBP-002", 
                    CategoryId = brakeCat.Id, 
                    CompanyId = company.Id, 
                    VendorId = vendor.Id,
                    WeightedAverageCost = 350.00m, 
                    BaseSellingPrice = 580.00m,
                    CompatibleModel = "Pulsar (All Models), Dominar",
                    Description = "Front disc brake pads",
                    WarrantyMonths = 3
                },
                new PartMaster 
                { 
                    PartName = "NGK Spark Plug", 
                    PartNumber = "ELE-SPK-003", 
                    CategoryId = elecCat.Id, 
                    CompanyId = company.Id, 
                    VendorId = vendor.Id,
                    WeightedAverageCost = 85.00m, 
                    BaseSellingPrice = 150.00m,
                    CompatibleModel = "CT100, Platina, Pulsar 150",
                    Description = "NGK spark plug for various models",
                    WarrantyMonths = 0
                }
            };
            context.PartMasters.AddRange(parts);
            context.SaveChanges();

            // 9. User
            var user = new User 
            { 
                Username = "bajaj_admin", 
                Email = "admin@bajaj-parts.in", 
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
