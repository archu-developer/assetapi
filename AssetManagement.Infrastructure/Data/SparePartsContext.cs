using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Data
{
    public class SparePartsContext : DbContext
    {
        private readonly ITenantService _tenantService;

        public SparePartsContext(DbContextOptions<SparePartsContext> options, ITenantService tenantService) : base(options)
        {
            _tenantService = tenantService;
        }

        // Tenants & Hierarchy
        public DbSet<Company> Companies { get; set; }
        public DbSet<Region> Regions { get; set; }
        public DbSet<District> Districts { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<CostCenter> CostCenters { get; set; }

        // Core & Lifecycle
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<PartMaster> PartMasters { get; set; }
        public DbSet<BranchStock> BranchStocks { get; set; }
        public DbSet<PartCategory> Categories { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        // public DbSet<SparePartEvent> SparePartEvents { get; set; } // Deprecated/Removed
        public DbSet<ProcurementRequest> ProcurementRequests { get; set; }
        public DbSet<ApprovalStage> ApprovalStages { get; set; }
        public DbSet<ApprovalRule> ApprovalRules { get; set; }
        public DbSet<PartMovementRequest> MovementRequests { get; set; }
        public DbSet<AssetAlert> AssetAlerts { get; set; }
        public DbSet<InsurancePolicy> InsurancePolicies { get; set; }
        public DbSet<HandoverDocument> HandoverDocuments { get; set; }
        
        // Sales, Service & Warranty Management
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<SalesInvoice> SalesInvoices { get; set; }
        public DbSet<SalesInvoiceItem> SalesInvoiceItems { get; set; }
        public DbSet<StockTransaction> StockTransactions { get; set; }
        public DbSet<ServiceJob> ServiceJobs { get; set; }
        public DbSet<ServiceJobLog> ServiceJobLogs { get; set; }
        public DbSet<ServiceJobItem> ServiceJobItems { get; set; }
        
        // Asset Tracking
        public DbSet<Asset> Assets { get; set; }
        public DbSet<AssetMovement> AssetMovements { get; set; }

        public DbSet<WarrantyClaim> WarrantyClaims { get; set; }
        public DbSet<Settlement> Settlements { get; set; }

        // Spare Part Requests (Pull Model)
        public DbSet<SparePartRequest> SparePartRequests { get; set; }
        public DbSet<SparePartRequestItem> SparePartRequestItems { get; set; }

        // Service Intakes (Damage Report & Replacement)
        public DbSet<ServiceIntake> ServiceIntakes { get; set; }
        public DbSet<ServiceIntakeItem> ServiceIntakeItems { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.ConfigureWarnings(warnings => 
                warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.DetachedLazyLoadingWarning)
                        .Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
            base.OnConfiguring(optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Global Query Filters (Tenant Isolation & Soft Delete)
            modelBuilder.Entity<PartMaster>().HasQueryFilter(a => (_tenantService.GetCompanyId() == null || (int?)a.CompanyId == _tenantService.GetCompanyId()) && !a.IsDeleted);
            modelBuilder.Entity<BranchStock>().HasQueryFilter(s => (_tenantService.GetCompanyId() == null || (int?)s.CompanyId == _tenantService.GetCompanyId()) && !s.IsDeleted);
            modelBuilder.Entity<Branch>().HasQueryFilter(b => (_tenantService.GetCompanyId() == null || (int?)b.CompanyId == _tenantService.GetCompanyId()) && !b.IsDeleted);
            modelBuilder.Entity<User>().HasQueryFilter(u => (int?)u.CompanyId == _tenantService.GetCompanyId() && !u.IsDeleted);
            modelBuilder.Entity<Region>().HasQueryFilter(r => (int?)r.CompanyId == _tenantService.GetCompanyId() && !r.IsDeleted);
            modelBuilder.Entity<CostCenter>().HasQueryFilter(c => (int?)c.CompanyId == _tenantService.GetCompanyId() && !c.IsDeleted);
            // modelBuilder.Entity<SparePartEvent>().HasQueryFilter(e => (int?)e.CompanyId == _tenantService.GetCompanyId() && !e.IsDeleted);
            modelBuilder.Entity<ProcurementRequest>().HasQueryFilter(p => (int?)p.CompanyId == _tenantService.GetCompanyId() && !p.IsDeleted);
            modelBuilder.Entity<ApprovalRule>().HasQueryFilter(r => (int?)r.CompanyId == _tenantService.GetCompanyId() && !r.IsDeleted);
            modelBuilder.Entity<Customer>().HasQueryFilter(c => (_tenantService.GetCompanyId() == null || (int?)c.CompanyId == _tenantService.GetCompanyId()) && !c.IsDeleted);
            modelBuilder.Entity<SalesInvoice>().HasQueryFilter(s => (int?)s.CompanyId == _tenantService.GetCompanyId() && !s.IsDeleted);
            modelBuilder.Entity<PartMovementRequest>().HasQueryFilter(m => (int?)m.CompanyId == _tenantService.GetCompanyId() && !m.IsDeleted);
            modelBuilder.Entity<ServiceJob>().HasQueryFilter(j => (_tenantService.GetCompanyId() == null || (int?)j.CompanyId == _tenantService.GetCompanyId()) && !j.IsDeleted);
            modelBuilder.Entity<StockTransaction>().HasQueryFilter(t => (int?)t.CompanyId == _tenantService.GetCompanyId() && !t.IsDeleted);
            modelBuilder.Entity<AssetAlert>().HasQueryFilter(a => (int?)a.CompanyId == _tenantService.GetCompanyId() && !a.IsDeleted);
            modelBuilder.Entity<InsurancePolicy>().HasQueryFilter(i => (int?)i.CompanyId == _tenantService.GetCompanyId() && !i.IsDeleted);
            modelBuilder.Entity<HandoverDocument>().HasQueryFilter(h => (int?)h.CompanyId == _tenantService.GetCompanyId() && !h.IsDeleted);

            // Spare Part Request Filters & Config
            modelBuilder.Entity<SparePartRequest>().HasQueryFilter(r => (int?)r.CompanyId == _tenantService.GetCompanyId() && !r.IsDeleted);
            modelBuilder.Entity<SparePartRequestItem>().HasQueryFilter(i => (int?)i.CompanyId == _tenantService.GetCompanyId() && !i.IsDeleted);

            modelBuilder.Entity<SparePartRequest>()
                .HasOne(r => r.Branch)
                .WithMany()
                .HasForeignKey(r => r.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SparePartRequest>()
                .HasOne(r => r.RequestedBy)
                .WithMany()
                .HasForeignKey(r => r.RequestedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SparePartRequest>()
                .HasOne(r => r.ReviewedBy)
                .WithMany()
                .HasForeignKey(r => r.ReviewedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SparePartRequestItem>()
                .HasOne(i => i.SparePartRequest)
                .WithMany(r => r.Items)
                .HasForeignKey(i => i.SparePartRequestId);

            modelBuilder.Entity<SparePartRequestItem>()
                .HasOne(i => i.PartMaster)
                .WithMany()
                .HasForeignKey(i => i.PartMasterId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SparePartRequest>()
                .Property(r => r.RowVersion)
                .ValueGeneratedNever();

            // Service Intake Filters & Config
            modelBuilder.Entity<ServiceIntake>().HasQueryFilter(r => (int?)r.CompanyId == _tenantService.GetCompanyId() && !r.IsDeleted);
            modelBuilder.Entity<ServiceIntakeItem>().HasQueryFilter(i => (int?)i.CompanyId == _tenantService.GetCompanyId() && !i.IsDeleted);

            modelBuilder.Entity<ServiceIntake>()
                .HasOne(r => r.Branch)
                .WithMany()
                .HasForeignKey(r => r.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceIntake>()
                .HasOne(r => r.ReportedBy)
                .WithMany()
                .HasForeignKey(r => r.ReportedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceIntake>()
                .HasOne(r => r.ReviewedBy)
                .WithMany()
                .HasForeignKey(r => r.ReviewedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceIntakeItem>()
                .HasOne(i => i.ServiceIntake)
                .WithMany(r => r.Items)
                .HasForeignKey(i => i.ServiceIntakeId);

            modelBuilder.Entity<ServiceIntakeItem>()
                .HasOne(i => i.PartMaster)
                .WithMany()
                .HasForeignKey(i => i.PartMasterId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceIntake>()
                .Property(r => r.RowVersion)
                .ValueGeneratedNever();

            // PartMovementRequest → SparePartRequestItem link
            modelBuilder.Entity<PartMovementRequest>()
                .HasOne(m => m.SparePartRequestItem)
                .WithMany()
                .HasForeignKey(m => m.SparePartRequestItemId)
                .OnDelete(DeleteBehavior.Restrict);

            // User → Branch direct link
            modelBuilder.Entity<User>()
                .HasOne(u => u.Branch)
                .WithMany(b => b.Users)
                .HasForeignKey(u => u.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            // PartMaster Index
            modelBuilder.Entity<PartMaster>()
                .HasIndex(a => new { a.CompanyId, a.PartNumber })
                .IsUnique();

            // BranchStock Configuration
            modelBuilder.Entity<BranchStock>()
                .HasOne(s => s.PartMaster)
                .WithMany(p => p.BranchStocks)
                .HasForeignKey(s => s.PartMasterId);

            modelBuilder.Entity<BranchStock>()
                .HasOne(s => s.Branch)
                .WithMany(b => b.Stocks)
                .HasForeignKey(s => s.BranchId);

            modelBuilder.Entity<BranchStock>()
                .Property(s => s.RowVersion)
                .ValueGeneratedNever();

            // Customer Relationships
            modelBuilder.Entity<Customer>()
                .HasOne(c => c.Company)
                .WithMany()
                .HasForeignKey(c => c.CompanyId);

            modelBuilder.Entity<Vehicle>()
                .HasOne(v => v.Customer)
                .WithMany(c => c.Vehicles)
                .HasForeignKey(v => v.CustomerId);

            modelBuilder.Entity<SalesInvoice>()
                .HasOne(i => i.Customer)
                .WithMany(c => c.Invoices)
                .HasForeignKey(i => i.CustomerId);

            modelBuilder.Entity<SalesInvoiceItem>()
                .HasOne(l => l.SalesInvoice)
                .WithMany(i => i.LineItems)
                .HasForeignKey(l => l.SalesInvoiceId);

            modelBuilder.Entity<StockTransaction>()
                .HasOne(t => t.PartMaster)
                .WithMany()
                .HasForeignKey(t => t.PartMasterId);

            modelBuilder.Entity<ServiceJob>()
                .HasOne(j => j.Vehicle)
                .WithMany(v => v.ServiceHistory)
                .HasForeignKey(j => j.VehicleId);

            modelBuilder.Entity<WarrantyClaim>()
                .HasOne(w => w.OriginalInvoice)
                .WithMany()
                .HasForeignKey(w => w.OriginalInvoiceId);

            modelBuilder.Entity<ServiceJob>()
                .HasOne(j => j.ReplacementAsset)
                .WithMany()
                .HasForeignKey(j => j.ReplacementAssetId);

            // District Relationships
            modelBuilder.Entity<District>()
                .HasOne(d => d.Region)
                .WithMany(r => r.Districts)
                .HasForeignKey(d => d.RegionId)
                .IsRequired(false);

            modelBuilder.Entity<Branch>()
                .HasOne(b => b.District)
                .WithMany(d => d.Branches)
                .HasForeignKey(b => b.DistrictId)
                .OnDelete(DeleteBehavior.Restrict);

            // Asset Management Configuration
            modelBuilder.Entity<Asset>().HasQueryFilter(a => (_tenantService.GetCompanyId() == null || a.CompanyId == _tenantService.GetCompanyId()) && !a.IsDeleted);
            modelBuilder.Entity<AssetMovement>().HasQueryFilter(m => m.CompanyId == _tenantService.GetCompanyId() && !m.IsDeleted);

            modelBuilder.Entity<Asset>()
                .HasIndex(a => new { a.CompanyId, a.SerialNumber }) // Unique per tenant
                .IsUnique();
            
            modelBuilder.Entity<Asset>()
                .HasIndex(a => new { a.CompanyId, a.AssetCode }) // Index for search, maybe unique too? Let's keep it indexed for now.
                .IsUnique();

            modelBuilder.Entity<AssetMovement>()
                .HasOne(m => m.Asset)
                .WithMany(a => a.Movements)
                .HasForeignKey(m => m.AssetId);
        }
    }
}
