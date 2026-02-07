using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Data
{
    public class AssetContext : DbContext
    {
        private readonly ITenantService _tenantService;

        public AssetContext(DbContextOptions<AssetContext> options, ITenantService tenantService) : base(options)
        {
            _tenantService = tenantService;
        }

        // Tenants & Hierarchy
        public DbSet<Company> Companies { get; set; }
        public DbSet<Region> Regions { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Employee> Employees { get; set; }

        // Core & Lifecycle
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Asset> Assets { get; set; }
        public DbSet<AssetCategory> Categories { get; set; }
        public DbSet<Vendor> Vendors { get; set; }
        public DbSet<AssetEvent> AssetEvents { get; set; }
        public DbSet<ProcurementRequest> ProcurementRequests { get; set; }
        public DbSet<ApprovalStage> ApprovalStages { get; set; }
        public DbSet<MaintenanceRecord> MaintenanceRecords { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Global Query Filters (Tenant Isolation & Soft Delete)
            // Use EF.Property or direct access in lambda to ensure dynamic evaluation per query
            modelBuilder.Entity<Asset>().HasQueryFilter(a => a.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !a.IsDeleted);
            modelBuilder.Entity<Branch>().HasQueryFilter(b => b.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !b.IsDeleted);
            modelBuilder.Entity<User>().HasQueryFilter(u => u.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !u.IsDeleted);
            modelBuilder.Entity<Region>().HasQueryFilter(r => r.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !r.IsDeleted);
            modelBuilder.Entity<Department>().HasQueryFilter(d => d.Branch.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !d.IsDeleted);
            modelBuilder.Entity<Employee>().HasQueryFilter(e => e.Department.Branch.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !e.IsDeleted);
            modelBuilder.Entity<AssetEvent>().HasQueryFilter(e => e.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !e.IsDeleted);
            modelBuilder.Entity<ProcurementRequest>().HasQueryFilter(p => p.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !p.IsDeleted);

            // Hierarchical Mappings
            modelBuilder.Entity<Region>()
                .HasOne(r => r.Company)
                .WithMany(c => c.Regions)
                .HasForeignKey(r => r.CompanyId);

            modelBuilder.Entity<Branch>()
                .HasOne(b => b.Region)
                .WithMany(r => r.Branches)
                .HasForeignKey(b => b.RegionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Department>()
                .HasOne(d => d.Branch)
                .WithMany(b => b.Departments)
                .HasForeignKey(d => d.BranchId);

            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId);

            // Asset Relationships
            modelBuilder.Entity<Asset>()
                .HasOne(a => a.Company)
                .WithMany(c => c.Assets)
                .HasForeignKey(a => a.CompanyId);

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.CurrentEmployee)
                .WithMany(e => e.AssignedAssets)
                .HasForeignKey(a => a.CurrentEmployeeId)
                .IsRequired(false);

            // Audit & History
            modelBuilder.Entity<AssetEvent>()
                .HasOne(e => e.Asset)
                .WithMany(a => a.LifecycleEvents)
                .HasForeignKey(e => e.AssetId);

            // Workflow
            modelBuilder.Entity<ProcurementRequest>()
                .HasMany(p => p.ApprovalStages)
                .WithOne(s => s.ProcurementRequest)
                .HasForeignKey(s => s.ProcurementRequestId);

            // Seed Master Data
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, Name = "PlatformAdmin", Description = "Global Platform Administrator", AccessLevel = 100 },
                new Role { Id = 2, Name = "CompanyAdmin", Description = "Company Level Administrator", AccessLevel = 80 },
                new Role { Id = 3, Name = "BranchManager", Description = "Branch Administrator", AccessLevel = 50 },
                new Role { Id = 4, Name = "Employee", Description = "End User / Custodian", AccessLevel = 10 }
            );

            modelBuilder.Entity<Company>().HasData(
                new Company { Id = 1, Name = "Enterprise Corp", RegistrationNumber = "77-8821-X", Industry = "Manufacturing", Domain = "ent-corp.com" }
            );

            modelBuilder.Entity<Region>().HasData(
                new Region { Id = 1, Name = "North America", CompanyId = 1 }
            );

            modelBuilder.Entity<Branch>().HasData(
                new Branch { Id = 1, Name = "NY Main Node", Code = "NY-01", RegionId = 1, CompanyId = 1, Location = "New York" }
            );

            modelBuilder.Entity<AssetCategory>().HasData(
                new AssetCategory { Id = 1, Name = "Laptops", Description = "Portable Computers", CompanyId = 1, PrefixCode = "LPT" },
                new AssetCategory { Id = 2, Name = "Servers", Description = "Data Center Infrastructure", CompanyId = 1, PrefixCode = "SRV" },
                new AssetCategory { Id = 3, Name = "Mobile Devices", Description = "Smartphones & Tablets", CompanyId = 1, PrefixCode = "MOB" }
            );

            modelBuilder.Entity<Vendor>().HasData(
                new Vendor 
                { 
                    Id = 1, 
                    Name = "Enterprise Supplies Ltd", 
                    VendorCode = "VND-001", 
                    CompanyId = 1,
                    Email = "sales@enterprise-supplies.com",
                    ContactPerson = "John Vendor",
                    Phone = "123-456-7890",
                    Address = "123 Vendor Lane"
                }
            );

            modelBuilder.Entity<Asset>().HasData(
                new Asset 
                { 
                    Id = 1, 
                    Name = "MacBook Pro M3", 
                    AssetCode = "AST-001", 
                    CategoryId = 1, 
                    CompanyId = 1, 
                    BranchId = 1, 
                    RegionId = 1,
                    VendorId = 1,
                    Status = AssetStatus.Available, 
                    PurchaseCost = 2499.00m, 
                    PurchaseDate = DateTime.Now.AddMonths(-1),
                    ModelNumber = "MacBook Pro 16",
                    SerialNumber = "XYZ123ABC",
                    CurrentEmployeeId = null,
                    WarrantyExpiryDate = DateTime.Now.AddYears(1)
                },
                new Asset 
                { 
                    Id = 2, 
                    Name = "Dell PowerEdge R750", 
                    AssetCode = "AST-002", 
                    CategoryId = 2, 
                    CompanyId = 1, 
                    BranchId = 1, 
                    RegionId = 1,
                    VendorId = 1,
                    Status = AssetStatus.Available, 
                    PurchaseCost = 8500.00m, 
                    PurchaseDate = DateTime.Now.AddMonths(-6),
                    ModelNumber = "PowerEdge R750",
                    SerialNumber = "SRV-998877",
                    CurrentEmployeeId = null,
                    WarrantyExpiryDate = DateTime.Now.AddYears(3)
                },
                new Asset 
                { 
                    Id = 3, 
                    Name = "iPhone 15 Pro", 
                    AssetCode = "AST-003", 
                    CategoryId = 3, 
                    CompanyId = 1, 
                    BranchId = 1, 
                    RegionId = 1,
                    VendorId = 1,
                    Status = AssetStatus.Available, 
                    PurchaseCost = 999.00m, 
                    PurchaseDate = DateTime.Now.AddDays(-10),
                    ModelNumber = "iPhone 15 Pro",
                    SerialNumber = "IMEI-882211",
                    CurrentEmployeeId = null,
                    WarrantyExpiryDate = DateTime.Now.AddYears(1)
                }
            );

            modelBuilder.Entity<User>().HasData(
                new User 
                { 
                    Id = 1, 
                    Username = "sys_admin", 
                    Email = "admin@gmail.com", 
                    PasswordHash = "l8lOvl12ejU7d/PAzi1Cl0Hy6MmUc8PBUOL6o9FMnaY=", 
                    RoleId = 1, 
                    CompanyId = 1,
                    Scope = "GLOBAL"
                }
            );
        }
    }
}
