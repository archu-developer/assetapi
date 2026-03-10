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

        }
    }
}
