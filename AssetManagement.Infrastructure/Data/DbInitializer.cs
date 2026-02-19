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
            Company company = null;


            // Look for any Companies.
            if (!context.Companies.Any())
            {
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
                company = new Company 
                { 
                    Name = "Default Organization", 
                    RegistrationNumber = "ORG-001", 
                    Industry = "General", 
                    Domain = "portal.local" 
                };
                context.Companies.Add(company);
                context.SaveChanges();

                // 5. Region & District
                if (!context.Regions.Any())
                {
                    var region = new Region { Name = "Default Region", CompanyId = company.Id };
                    context.Regions.Add(region);
                    context.SaveChanges();

                    var district = new District { Name = "Default District", CompanyId = company.Id, RegionId = region.Id };
                    context.Districts.Add(district);
                    context.SaveChanges();

                    // 6. Branch
                    var branch = new Branch 
                    { 
                        Name = "Main Branch", 
                        Code = "BR-001", 
                        Location = "Headquarters", 
                        CompanyId = company.Id, 
                        DistrictId = district.Id,
                        ContactPerson = "Manager",
                        PhoneNumber = "1234567890",
                        Email = "branch@portal.local"
                    };
                    context.Branches.Add(branch);
                    context.SaveChanges();

                    // 7. Department
                    var dept = new Department { Name = "Procurement", BranchId = branch.Id };
                    context.Departments.Add(dept);
                    context.SaveChanges();
                }

                // 9. User
                var user = new User 
                { 
                    Username = "admin", 
                    Email = "admin@portal.local", 
                    PasswordHash = "XohImNooBHFR0OVvjcYpJ3NgPQ1qq73WKhHvch0VQtg=", // Password: password
                    RoleId = platformRole.Id, 
                    CompanyId = company.Id,
                    Scope = "GLOBAL"
                };
                if (!context.Users.Any(u => u.Username == "admin"))
                {
                    context.Users.Add(user);
                    context.SaveChanges();
                }
            }

            if (company == null)
            {
               company = context.Companies.First();
            }

            // 10. Part Category & Part Master
            if (!context.Categories.Any())
            {
                var category = new PartCategory { Name = "Engine Parts", CompanyId = company.Id };
                context.Categories.Add(category);
                context.SaveChanges();

                var part = new PartMaster
                {
                    CompanyId = company.Id,
                    CategoryId = category.Id,
                    PartNumber = "BK-ENG-001",
                    PartName = "Engine Block",
                    Description = "Main Engine Block for Pulsar 150",
                    CompatibleModels = "Pulsar 150",
                    SellingPrice = 5000,
                    WeightedAverageCost = 3500,
                    IsActive = true
                };
                context.PartMasters.Add(part);
                context.SaveChanges();

                // 11. Asset
                var asset = new Asset
                {
                    CompanyId = company.Id,
                    AssetCode = "BJ-AST-001",
                    PartMasterId = part.Id,
                    SerialNumber = "SN-ENG-12345",
                    PurchaseDate = DateTime.UtcNow.AddMonths(-6),
                    Status = AssetStatus.InStock,
                    CurrentLocationType = AssetLocationType.Branch,
                    CurrentLocationId = context.Branches.First().Id
                };
                context.Assets.Add(asset);
                context.SaveChanges();
            }

            // 12. Customer
            if (!context.Customers.Any())
            {
                var customer = new Customer
                {
                    CompanyId = company.Id,
                    Name = "Test Customer",
                    Email = "test@customer.com",
                    Phone = "9876543210"
                };
                context.Customers.Add(customer);
                context.SaveChanges();
            }
        }
    }
}
