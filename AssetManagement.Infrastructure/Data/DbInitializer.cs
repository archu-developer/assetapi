using AssetManagement.Application.Services;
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
            // Smart Migration Fallback for Local Transition
            var conn = context.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) conn.Open();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Users';";
                var tableExists = (long)cmd.ExecuteScalar() > 0;

                cmd.CommandText = "CREATE TABLE IF NOT EXISTS \"__EFMigrationsHistory\" (\"MigrationId\" TEXT NOT NULL CONSTRAINT \"PK___EFMigrationsHistory\" PRIMARY KEY, \"ProductVersion\" TEXT NOT NULL);";
                cmd.ExecuteNonQuery();

                cmd.CommandText = "SELECT COUNT(*) FROM \"__EFMigrationsHistory\";";
                var historyCount = (long)cmd.ExecuteScalar();

                // If it's the local organically built DB, skip InitialCreate DDL. 
                // If it's a completely new DB (no Users table), Migrate() will build it cleanly!
                if (tableExists && historyCount == 0)
                {
                    var pending = context.Database.GetPendingMigrations().ToList();
                    var initialMigration = pending.FirstOrDefault(m => m.Contains("InitialCreate"));
                    if (initialMigration != null)
                    {
                        cmd.CommandText = $"INSERT INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ('{initialMigration}', '9.0.4')";
                        cmd.ExecuteNonQuery();
                    }
                }
            }

            // Apply any pending migrations
            context.Database.Migrate();

            // Check if our specific seed data exists or if forced
            bool companyExists = context.Companies.Any(c => c.Name == "RK Groups Enterprise Group");
            if (!force && companyExists)
            {
                // Even if company exists, ensure new roles and main branch are seeded
                EnsureRolesSeeded(context);
                EnsureMainBranchSeeded(context);
                FixBranchUserScopes(context);
                return;
            }

            if (force && companyExists)
            {
                // Full re-seed: remove existing seed data carefully
                context.Users.RemoveRange(context.Users.IgnoreQueryFilters().ToList());
                context.Branches.RemoveRange(context.Branches.IgnoreQueryFilters().ToList());
                context.Districts.RemoveRange(context.Districts.IgnoreQueryFilters().ToList());
                context.Regions.RemoveRange(context.Regions.IgnoreQueryFilters().ToList());
                context.Roles.RemoveRange(context.Roles.ToList());
                context.Companies.RemoveRange(context.Companies.IgnoreQueryFilters().ToList());
                context.SaveChanges();
            }

            // 1. Roles
            var roles = new Role[]
            {
                // Main Branch Roles (GLOBAL scope)
                new Role { Name = "Admin",         Description = "Full system administrator — access to all branches and operations", AccessLevel = 100 },
                new Role { Name = "StaffManager",  Description = "Main branch staff manager — manages users and operations",          AccessLevel = 70  },
                new Role { Name = "TechnicalStaff",Description = "Main branch technical staff — asset and maintenance operations",   AccessLevel = 50  },
                new Role { Name = "Finance",        Description = "Main branch finance — procurement and financial operations",       AccessLevel = 60  },
                // Sub-Branch Role (BRANCH scope)
                new Role { Name = "SubBranchManager", Description = "Sub-branch manager — access limited to own branch only",       AccessLevel = 40  },
            };
            context.Roles.AddRange(roles);
            context.SaveChanges();

            var adminRole = context.Roles.First(r => r.Name == "Admin");

            // 2. Company
            var company = new Company
            {
                Name = "RK Groups Enterprise Group",
                RegistrationNumber = "BAJAJ-IND-001",
                Industry = "Automotive",
                Domain = "rkbajaj.com"
            };
            context.Companies.Add(company);
            context.SaveChanges();

            // 3. Default Region + District for main branch
            var region = new Region
            {
                Name = "Headquarters",
                CompanyId = company.Id,
                CreatedAt = DateTime.UtcNow
            };
            context.Regions.Add(region);
            context.SaveChanges();

            var district = new District
            {
                Name = "Main District",
                CompanyId = company.Id,
                RegionId = region.Id,
                CreatedAt = DateTime.UtcNow
            };
            context.Districts.Add(district);
            context.SaveChanges();

            // 4. RK GROUPS Main Branch (pre-seeded, cannot be deleted)
            var mainBranch = new Branch
            {
                Name = "RK GROUPS",
                Code = "RKBAJAJ-HQ",
                Location = "Central Warehouse — Headquarters",
                DistrictId = district.Id,
                CompanyId = company.Id,
                OrganizationType = "MAIN",
                Notes = "Default main branch — all vendor stock arrives here. Cannot be removed.",
                CreatedAt = DateTime.UtcNow
            };
            context.Branches.Add(mainBranch);
            context.SaveChanges();

            // 5. Admin User
            var adminUser = new User
            {
                Username = "admin",
                Email = "admin@gmail.com",
                PasswordHash = "l8lOvl12ejU7d/PAzi1Cl0Hy6MmUc8PBUOL6o9FMnaY=", // Password: Pa$$w0rd
                RoleId = adminRole.Id,
                CompanyId = company.Id,
                BranchId = mainBranch.Id,
                Scope = "GLOBAL",
                ScopeTargetId = null,
                MustChangePassword = false
            };
            context.Users.Add(adminUser);
            context.SaveChanges();
        }

        /// <summary>
        /// Ensures all required roles exist without wiping existing data.
        /// Called on every startup so new roles are added to existing deployments.
        /// </summary>
        private static void EnsureRolesSeeded(AssetsContext context)
        {
            var requiredRoles = new[]
            {
                new { Name = "Admin",            Description = "Full system administrator — access to all branches and operations", AccessLevel = 100 },
                new { Name = "StaffManager",     Description = "Main branch staff manager — manages users and operations",          AccessLevel = 70  },
                new { Name = "TechnicalStaff",   Description = "Main branch technical staff — asset and maintenance operations",   AccessLevel = 50  },
                new { Name = "Finance",           Description = "Main branch finance — procurement and financial operations",       AccessLevel = 60  },
                new { Name = "SubBranchManager", Description = "Sub-branch manager — access limited to own branch only",           AccessLevel = 40  },
            };

            foreach (var r in requiredRoles)
            {
                if (!context.Roles.Any(x => x.Name == r.Name))
                {
                    context.Roles.Add(new Role
                    {
                        Name = r.Name,
                        Description = r.Description,
                        AccessLevel = r.AccessLevel
                    });
                }
            }
            context.SaveChanges();
        }

        /// <summary>
        /// Ensures the RK GROUPS main branch exists. Uses OrganizationType = "MAIN" as marker.
        /// </summary>
        private static void EnsureMainBranchSeeded(AssetsContext context)
        {
            bool mainBranchExists = context.Branches
                .IgnoreQueryFilters()
                .Any(b => b.OrganizationType == "MAIN");

            if (mainBranchExists) return;

            var company = context.Companies
                .IgnoreQueryFilters()
                .FirstOrDefault(c => c.Name == "RK Groups Enterprise Group");
            if (company == null) return;

            // Get or create district
            var district = context.Districts
                .IgnoreQueryFilters()
                .FirstOrDefault(d => d.CompanyId == company.Id)
                ?? CreateDefaultDistrict(context, company);

            var mainBranch = new Branch
            {
                Name = "RK GROUPS",
                Code = "RKBAJAJ-HQ",
                Location = "Central Warehouse — Headquarters",
                DistrictId = district.Id,
                CompanyId = company.Id,
                OrganizationType = "MAIN",
                Notes = "Default main branch — all vendor stock arrives here.",
                CreatedAt = DateTime.UtcNow
            };
            context.Branches.Add(mainBranch);
            context.SaveChanges();

            // Update admin user to be linked to main branch
            var adminUser = context.Users
                .IgnoreQueryFilters()
                .FirstOrDefault(u => u.Email == "admin@gmail.com");
            if (adminUser != null && adminUser.BranchId == null)
            {
                adminUser.BranchId = mainBranch.Id;
                context.SaveChanges();
            }
        }

        /// <summary>
        /// Fixes branch users that were incorrectly created with GLOBAL scope due to the StoreKeeper/Finance role bug.
        /// Any user with a BranchId set but Scope = "GLOBAL" is a branch user that needs to be corrected.
        /// Sets their Scope = "BRANCH", ScopeTargetId = BranchId, and role to SubBranchManager.
        /// </summary>
        private static void FixBranchUserScopes(AssetsContext context)
        {
            var subBranchManagerRole = context.Roles.FirstOrDefault(r => r.Name == "SubBranchManager");
            if (subBranchManagerRole == null) return;

            // Find branch users that were incorrectly assigned GLOBAL scope
            var brokenUsers = context.Users
                .IgnoreQueryFilters()
                .Where(u => u.BranchId != null && u.Scope == "GLOBAL" && u.Email != "admin@gmail.com")
                .ToList();

            if (!brokenUsers.Any()) return;

            foreach (var user in brokenUsers)
            {
                user.Scope = "BRANCH";
                user.ScopeTargetId = user.BranchId;
                user.RoleId = subBranchManagerRole.Id;
            }

            context.SaveChanges();
            Console.WriteLine($"[DbInitializer] Fixed {brokenUsers.Count} branch user(s) with incorrect GLOBAL scope.");
        }

        private static District CreateDefaultDistrict(AssetsContext context, Company company)
        {
            var region = context.Regions
                .IgnoreQueryFilters()
                .FirstOrDefault(r => r.CompanyId == company.Id);

            if (region == null)
            {
                region = new Region { Name = "Headquarters", CompanyId = company.Id, CreatedAt = DateTime.UtcNow };
                context.Regions.Add(region);
                context.SaveChanges();
            }

            var district = new District
            {
                Name = "Main District",
                CompanyId = company.Id,
                RegionId = region.Id,
                CreatedAt = DateTime.UtcNow
            };
            context.Districts.Add(district);
            context.SaveChanges();
            return district;
        }
    }
}
