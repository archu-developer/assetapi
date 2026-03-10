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
        }
    }
}
