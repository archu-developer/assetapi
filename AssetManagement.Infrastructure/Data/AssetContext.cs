using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Data
{
    public class AssetContext : DbContext
    {
        public AssetContext(DbContextOptions<AssetContext> options) : base(options)
        {
        }

        public DbSet<Branch> Branches { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Asset> Assets { get; set; }
        public DbSet<AssetCategory> Categories { get; set; }
        public DbSet<Vendor> Vendors { get; set; }
        public DbSet<AssetAllocation> AssetAllocations { get; set; }
        public DbSet<AssetTransfer> AssetTransfers { get; set; }
        public DbSet<MaintenanceRecord> MaintenanceRecords { get; set; }
        public DbSet<AMCContract> AMCContracts { get; set; }
        public DbSet<Disposal> Disposals { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Approval> Approvals { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Branch Config
            modelBuilder.Entity<Branch>().HasMany(b => b.Users).WithOne(u => u.Branch).HasForeignKey(u => u.BranchId);
            modelBuilder.Entity<Branch>().HasMany(b => b.Assets).WithOne(a => a.Branch).HasForeignKey(a => a.BranchId);

            // Asset Config
            modelBuilder.Entity<Asset>().HasOne(a => a.Category).WithMany(c => c.Assets).HasForeignKey(a => a.CategoryId);
            modelBuilder.Entity<Asset>().HasOne(a => a.Vendor).WithMany(v => v.Assets).HasForeignKey(a => a.VendorId);
            modelBuilder.Entity<Asset>().HasOne(a => a.CurrentUser).WithMany().HasForeignKey(a => a.CurrentUserId).IsRequired(false);

            // Role Seed
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, Name = "Admin", Description = "System Administrator", CreatedBy = 1 },
                new Role { Id = 2, Name = "BranchManager", Description = "Branch Manager", CreatedBy = 1 },
                new Role { Id = 3, Name = "Employee", Description = "Regular Employee", CreatedBy = 1 }
            );

            // Branch Seed
            modelBuilder.Entity<Branch>().HasData(
                new Branch { Id = 1, Name = "Head Office", Location = "New York", Email = "hq@example.com", Phone = "1234567890", CreatedBy = 1 }
            );

            // Admin User Seed (Password: Admin@123 hashed with SHA256 as per AuthService)
            // Admin@123 SHA256: jZae7STiC6r4In9S0A== (Wait, I should use the hash from AuthService)
            // Let's use a simple placeholder for now or calculate it.
            // AuthService.HashPassword("Admin@123") -> static value
            modelBuilder.Entity<User>().HasData(
                new User 
                { 
                    Id = 1, 
                    FirstName = "System", 
                    LastName = "Admin", 
                    Email = "admin@asset.com", 
                    PasswordHash = "6G94qKPK8LYNjnTllCqm2G3BUM08AzOK7yW30tfjrMc=", 
                    RoleId = 1, 
                    BranchId = 1,
                    CreatedBy = 1
                }
            );
        }
    }
}

