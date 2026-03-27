using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Data
{
    public class AssetsContext : DbContext
    {
        private readonly ITenantService _tenantService;

        public AssetsContext(DbContextOptions<AssetsContext> options, ITenantService tenantService) : base(options)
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
        public DbSet<AssetMaster> AssetMasters { get; set; }
        public DbSet<BranchStock> BranchStocks { get; set; }
        public DbSet<AssetCategory> Categories { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        // public DbSet<AssetEvent> AssetEvents { get; set; } // Deprecated/Removed
        public DbSet<ProcurementRequest> ProcurementRequests { get; set; }
        public DbSet<ApprovalStage> ApprovalStages { get; set; }
        public DbSet<ApprovalRule> ApprovalRules { get; set; }
        public DbSet<AssetMovementRequest> MovementRequests { get; set; }
        public DbSet<AssetAlert> AssetAlerts { get; set; }
        public DbSet<InsurancePolicy> InsurancePolicies { get; set; }
        public DbSet<HandoverDocument> HandoverDocuments { get; set; }
        public DbSet<AssetInsurancePolicy> AssetInsurancePolicies { get; set; }
        public DbSet<AssetWarrantyPolicy> AssetWarrantyPolicies { get; set; }
        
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
        public DbSet<AssetUnit> AssetUnits { get; set; }
        public DbSet<AssetMovement> AssetMovements { get; set; }
        public DbSet<AssetTransferImage> AssetTransferImages { get; set; }

        public DbSet<WarrantyClaim> WarrantyClaims { get; set; }
        public DbSet<Settlement> Settlements { get; set; }

        // Asset Requests (Pull Model)
        public DbSet<AssetRequest> AssetRequests { get; set; }
        public DbSet<AssetRequestItem> AssetRequestItems { get; set; }

        // Service Intakes (Damage Report & Replacement)
        public DbSet<ServiceIntake> ServiceIntakes { get; set; }
        public DbSet<ServiceIntakeItem> ServiceIntakeItems { get; set; }

        // Asset Lifecycle Management
        public DbSet<AssetLifecycleEvent> AssetLifecycleEvents { get; set; }
        public DbSet<RentalAgreement> RentalAgreements { get; set; }
        public DbSet<EmiSchedule> EmiSchedules { get; set; }
        public DbSet<EmiPayment> EmiPayments { get; set; }
        public DbSet<AssetUnitInsuranceHistory> AssetUnitInsuranceHistories { get; set; }
        public DbSet<AssetUnitWarrantyHistory> AssetUnitWarrantyHistories { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<InsuranceExtensionRequest> InsuranceExtensionRequests { get; set; }
        public DbSet<RentalExtensionRequest> RentalExtensionRequests { get; set; }

        // ERP Module: Vendor Management
        public DbSet<Vendor> Vendors { get; set; }
        public DbSet<VendorAsset> VendorAssets { get; set; }
        public DbSet<VendorContract> VendorContracts { get; set; }
        public DbSet<AssetProcurement> AssetProcurements { get; set; }
        public DbSet<AMCContract> AMCContracts { get; set; }
        public DbSet<PreventiveMaintenanceSchedule> PreventiveMaintenanceSchedules { get; set; }
        public DbSet<MaintenanceHistory> MaintenanceHistories { get; set; }
        public DbSet<AssetDepreciation> AssetDepreciations { get; set; }
        public DbSet<AssetAuditRecord> AssetAuditRecords { get; set; }
        public DbSet<ProcurementPaymentHistory> ProcurementPaymentHistories { get; set; }
        public DbSet<ProcurementPaymentSchedule> ProcurementPaymentSchedules { get; set; }
        public DbSet<VendorContractPaymentSchedule> VendorContractPaymentSchedules { get; set; }
        public DbSet<MaintenanceBillingSchedule> MaintenanceBillingSchedules { get; set; }
        public DbSet<AmcPaymentSchedule> AmcPaymentSchedules { get; set; }

        // Technician Management
        public DbSet<Technician> Technicians { get; set; }

        // Branch Audit
        public DbSet<BranchAudit> BranchAudits { get; set; }
        public DbSet<BranchAuditItem> BranchAuditItems { get; set; }

        // Document Management
        public DbSet<BranchDocument> BranchDocuments { get; set; }
        public DbSet<DocumentType> DocumentTypes { get; set; }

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
            modelBuilder.Entity<AssetMaster>().HasQueryFilter(a => (_tenantService.GetCompanyId() == null || (int?)a.CompanyId == _tenantService.GetCompanyId()) && !a.IsDeleted);
            modelBuilder.Entity<BranchStock>().HasQueryFilter(s => (_tenantService.GetCompanyId() == null || (int?)s.CompanyId == _tenantService.GetCompanyId()) && !s.IsDeleted);
            modelBuilder.Entity<Branch>().HasQueryFilter(b => (_tenantService.GetCompanyId() == null || (int?)b.CompanyId == _tenantService.GetCompanyId()) && !b.IsDeleted);
            modelBuilder.Entity<User>().HasQueryFilter(u => (_tenantService.GetCompanyId() == null || (int?)u.CompanyId == _tenantService.GetCompanyId()) && !u.IsDeleted);
            modelBuilder.Entity<Region>().HasQueryFilter(r => (int?)r.CompanyId == _tenantService.GetCompanyId() && !r.IsDeleted);
            modelBuilder.Entity<CostCenter>().HasQueryFilter(c => (int?)c.CompanyId == _tenantService.GetCompanyId() && !c.IsDeleted);
            // modelBuilder.Entity<AssetEvent>().HasQueryFilter(e => (int?)e.CompanyId == _tenantService.GetCompanyId() && !e.IsDeleted);
            modelBuilder.Entity<ProcurementRequest>().HasQueryFilter(p => (int?)p.CompanyId == _tenantService.GetCompanyId() && !p.IsDeleted);
            modelBuilder.Entity<ApprovalRule>().HasQueryFilter(r => (int?)r.CompanyId == _tenantService.GetCompanyId() && !r.IsDeleted);
            modelBuilder.Entity<Customer>().HasQueryFilter(c => (_tenantService.GetCompanyId() == null || (int?)c.CompanyId == _tenantService.GetCompanyId()) && !c.IsDeleted);
            modelBuilder.Entity<SalesInvoice>().HasQueryFilter(s => (int?)s.CompanyId == _tenantService.GetCompanyId() && !s.IsDeleted);
            modelBuilder.Entity<AssetMovementRequest>().HasQueryFilter(m => (int?)m.CompanyId == _tenantService.GetCompanyId() && !m.IsDeleted);
            modelBuilder.Entity<ServiceJob>().HasQueryFilter(j => (_tenantService.GetCompanyId() == null || (int?)j.CompanyId == _tenantService.GetCompanyId()) && !j.IsDeleted);
            modelBuilder.Entity<StockTransaction>().HasQueryFilter(t => (int?)t.CompanyId == _tenantService.GetCompanyId() && !t.IsDeleted);
            modelBuilder.Entity<AssetAlert>().HasQueryFilter(a => (int?)a.CompanyId == _tenantService.GetCompanyId() && !a.IsDeleted);
            modelBuilder.Entity<InsurancePolicy>().HasQueryFilter(i => (int?)i.CompanyId == _tenantService.GetCompanyId() && !i.IsDeleted);
            modelBuilder.Entity<HandoverDocument>().HasQueryFilter(h => (int?)h.CompanyId == _tenantService.GetCompanyId() && !h.IsDeleted);
            modelBuilder.Entity<AssetUnit>().HasQueryFilter(u => (_tenantService.GetCompanyId() == null || u.CompanyId == _tenantService.GetCompanyId()) && !u.IsDeleted);
            modelBuilder.Entity<BranchDocument>().HasQueryFilter(d => (_tenantService.GetCompanyId() == null || d.CompanyId == _tenantService.GetCompanyId()) && !d.IsDeleted);
            modelBuilder.Entity<DocumentType>().HasQueryFilter(d => (_tenantService.GetCompanyId() == null || d.CompanyId == _tenantService.GetCompanyId()) && !d.IsDeleted);
            modelBuilder.Entity<Technician>().HasQueryFilter(t => (_tenantService.GetCompanyId() == null || t.CompanyId == _tenantService.GetCompanyId()) && !t.IsDeleted);
            modelBuilder.Entity<BranchDocument>()
                .HasOne(d => d.UploadedBy)
                .WithMany()
                .HasForeignKey(d => d.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<BranchDocument>()
                .HasOne(d => d.Branch)
                .WithMany()
                .HasForeignKey(d => d.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<BranchDocument>()
                .HasOne(d => d.Company)
                .WithMany()
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Asset Request Filters & Config
            modelBuilder.Entity<AssetRequest>().HasQueryFilter(r => (int?)r.CompanyId == _tenantService.GetCompanyId() && !r.IsDeleted);
            modelBuilder.Entity<AssetRequestItem>().HasQueryFilter(i => (int?)i.CompanyId == _tenantService.GetCompanyId() && !i.IsDeleted);

            modelBuilder.Entity<AssetRequest>()
                .HasOne(r => r.Branch)
                .WithMany()
                .HasForeignKey(r => r.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetRequest>()
                .HasOne(r => r.RequestedBy)
                .WithMany()
                .HasForeignKey(r => r.RequestedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetRequest>()
                .HasOne(r => r.ReviewedBy)
                .WithMany()
                .HasForeignKey(r => r.ReviewedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetRequestItem>()
                .HasOne(i => i.AssetRequest)
                .WithMany(r => r.Items)
                .HasForeignKey(i => i.AssetRequestId);

            modelBuilder.Entity<AssetRequestItem>()
                .HasOne(i => i.AssetMaster)
                .WithMany()
                .HasForeignKey(i => i.AssetMasterId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetRequest>()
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
                .HasOne(i => i.AssetMaster)
                .WithMany()
                .HasForeignKey(i => i.AssetMasterId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceIntakeItem>()
                .HasOne(i => i.DamagedAssetUnit)
                .WithMany()
                .HasForeignKey(i => i.DamagedAssetUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceIntake>()
                .Property(r => r.RowVersion)
                .ValueGeneratedNever();

            // AssetMovementRequest → AssetRequestItem link
            modelBuilder.Entity<AssetMovementRequest>()
                .HasOne(m => m.AssetRequestItem)
                .WithMany()
                .HasForeignKey(m => m.AssetRequestItemId)
                .OnDelete(DeleteBehavior.Restrict);

            // User → Branch direct link
            modelBuilder.Entity<User>()
                .HasOne(u => u.Branch)
                .WithMany(b => b.Users)
                .HasForeignKey(u => u.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            // AssetMaster Index
            modelBuilder.Entity<AssetMaster>()
                .HasIndex(a => new { a.CompanyId, a.AssetNumber })
                .IsUnique();

            // BranchStock Configuration
            modelBuilder.Entity<BranchStock>()
                .HasOne(s => s.AssetMaster)
                .WithMany(p => p.BranchStocks)
                .HasForeignKey(s => s.AssetMasterId);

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
                .HasOne(t => t.AssetMaster)
                .WithMany()
                .HasForeignKey(t => t.AssetMasterId);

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

            modelBuilder.Entity<AssetInsurancePolicy>()
                .HasOne(p => p.Asset)
                .WithMany(a => a.InsuranceHistories)
                .HasForeignKey(p => p.AssetId);

            modelBuilder.Entity<AssetWarrantyPolicy>()
                .HasOne(p => p.Asset)
                .WithMany(a => a.WarrantyHistories)
                .HasForeignKey(p => p.AssetId);

            // AssetUnit Configurations
            modelBuilder.Entity<AssetUnit>()
                .HasIndex(u => new { u.CompanyId, u.SerialNumber })
                .IsUnique();

            modelBuilder.Entity<AssetUnit>()
                .HasOne(u => u.AssetMaster)
                .WithMany()
                .HasForeignKey(u => u.AssetMasterId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetUnit>()
                .HasOne(u => u.Branch)
                .WithMany()
                .HasForeignKey(u => u.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            // AssetTransferImage → AssetMovementRequest (nullable — images can be uploaded directly for asset units)
            modelBuilder.Entity<AssetTransferImage>()
                .HasOne(i => i.AssetMovementRequest)
                .WithMany(m => m.TransferImages)
                .HasForeignKey(i => i.AssetMovementRequestId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<AssetTransferImage>()
                .HasOne(i => i.AssetUnit)
                .WithMany(u => u.TransferImages)
                .HasForeignKey(i => i.AssetUnitId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<AssetTransferImage>()
                .HasOne(i => i.RentalAgreement)
                .WithMany(r => r.ReturnImages)
                .HasForeignKey(i => i.RentalAgreementId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<AssetMovementRequest>()
                .HasMany(m => m.AssetUnits)
                .WithMany(); // Many-to-many through a join table for simplicity of current tracking?
                             // Wait, requirement says "Transfers must move specific AssetUnit records".
                             // So a movement request can involve multiple units.
                             // EF will create a join table for AssetMovementRequestAssetUnit.

            // ── Asset Lifecycle Event ──
            modelBuilder.Entity<AssetLifecycleEvent>().HasQueryFilter(e => (_tenantService.GetCompanyId() == null || e.CompanyId == _tenantService.GetCompanyId()) && !e.IsDeleted);
            modelBuilder.Entity<AssetLifecycleEvent>()
                .HasOne(e => e.AssetUnit)
                .WithMany(u => u.LifecycleEvents)
                .HasForeignKey(e => e.AssetUnitId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<AssetLifecycleEvent>()
                .HasOne(e => e.Branch)
                .WithMany()
                .HasForeignKey(e => e.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            // ── Rental Agreement ──
            modelBuilder.Entity<RentalAgreement>().HasQueryFilter(r => (_tenantService.GetCompanyId() == null || r.CompanyId == _tenantService.GetCompanyId()) && !r.IsDeleted);
            modelBuilder.Entity<RentalAgreement>()
                .HasOne(r => r.AssetUnit)
                .WithMany(u => u.RentalAgreements)
                .HasForeignKey(r => r.AssetUnitId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<RentalAgreement>()
                .HasOne(r => r.Vendor)
                .WithMany()
                .HasForeignKey(r => r.VendorId)
                .OnDelete(DeleteBehavior.Restrict);

            // ── EMI Schedule ──
            modelBuilder.Entity<EmiSchedule>().HasQueryFilter(e => (_tenantService.GetCompanyId() == null || e.CompanyId == _tenantService.GetCompanyId()) && !e.IsDeleted);
            modelBuilder.Entity<EmiSchedule>()
                .HasOne(e => e.AssetUnit)
                .WithMany(u => u.EmiSchedules)
                .HasForeignKey(e => e.AssetUnitId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<EmiSchedule>()
                .HasOne(e => e.Vendor)
                .WithMany()
                .HasForeignKey(e => e.VendorId)
                .OnDelete(DeleteBehavior.Restrict);

            // ── EMI Payment ──
            modelBuilder.Entity<EmiPayment>().HasQueryFilter(p => (_tenantService.GetCompanyId() == null || p.CompanyId == _tenantService.GetCompanyId()) && !p.IsDeleted);
            modelBuilder.Entity<EmiPayment>()
                .HasOne(p => p.EmiSchedule)
                .WithMany(s => s.Payments)
                .HasForeignKey(p => p.EmiScheduleId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── AssetUnit Insurance/Warranty History ──
            modelBuilder.Entity<AssetUnitInsuranceHistory>().HasQueryFilter(h => (_tenantService.GetCompanyId() == null || h.CompanyId == _tenantService.GetCompanyId()) && !h.IsDeleted);
            modelBuilder.Entity<AssetUnitInsuranceHistory>()
                .HasOne(h => h.AssetUnit)
                .WithMany(u => u.InsuranceHistories)
                .HasForeignKey(h => h.AssetUnitId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AssetUnitWarrantyHistory>().HasQueryFilter(h => (_tenantService.GetCompanyId() == null || h.CompanyId == _tenantService.GetCompanyId()) && !h.IsDeleted);
            modelBuilder.Entity<AssetUnitWarrantyHistory>()
                .HasOne(h => h.AssetUnit)
                .WithMany(u => u.WarrantyHistories)
                .HasForeignKey(h => h.AssetUnitId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── Notification ──
            modelBuilder.Entity<Notification>().HasQueryFilter(n => (_tenantService.GetCompanyId() == null || n.CompanyId == _tenantService.GetCompanyId()) && !n.IsDeleted);

            // ── Insurance Extension Request ──
            modelBuilder.Entity<InsuranceExtensionRequest>().HasQueryFilter(r => (_tenantService.GetCompanyId() == null || r.CompanyId == _tenantService.GetCompanyId()) && !r.IsDeleted);
            modelBuilder.Entity<InsuranceExtensionRequest>()
                .HasOne(r => r.AssetUnit).WithMany().HasForeignKey(r => r.AssetUnitId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<InsuranceExtensionRequest>()
                .HasOne(r => r.Branch).WithMany().HasForeignKey(r => r.BranchId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<InsuranceExtensionRequest>()
                .HasOne(r => r.RequestedBy).WithMany().HasForeignKey(r => r.RequestedById).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<InsuranceExtensionRequest>()
                .HasOne(r => r.ReviewedBy).WithMany().HasForeignKey(r => r.ReviewedById).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ERP Module Query Filters
            modelBuilder.Entity<Vendor>().HasQueryFilter(v => (int?)v.CompanyId == _tenantService.GetCompanyId() && !v.IsDeleted);
            modelBuilder.Entity<VendorAsset>().HasQueryFilter(va => (int?)va.CompanyId == _tenantService.GetCompanyId() && !va.IsDeleted);
            modelBuilder.Entity<VendorContract>().HasQueryFilter(v => (int?)v.CompanyId == _tenantService.GetCompanyId() && !v.IsDeleted);
            modelBuilder.Entity<AssetProcurement>().HasQueryFilter(p => (int?)p.CompanyId == _tenantService.GetCompanyId() && !p.IsDeleted);
            modelBuilder.Entity<AMCContract>().HasQueryFilter(a => (int?)a.CompanyId == _tenantService.GetCompanyId() && !a.IsDeleted);
            modelBuilder.Entity<PreventiveMaintenanceSchedule>().HasQueryFilter(m => (int?)m.CompanyId == _tenantService.GetCompanyId() && !m.IsDeleted);
            modelBuilder.Entity<MaintenanceHistory>().HasQueryFilter(m => (int?)m.CompanyId == _tenantService.GetCompanyId() && !m.IsDeleted);
            modelBuilder.Entity<AssetDepreciation>().HasQueryFilter(d => (int?)d.CompanyId == _tenantService.GetCompanyId() && !d.IsDeleted);
            modelBuilder.Entity<AssetAuditRecord>().HasQueryFilter(a => (int?)a.CompanyId == _tenantService.GetCompanyId() && !a.IsDeleted);
            modelBuilder.Entity<ProcurementPaymentHistory>().HasQueryFilter(h => (int?)h.CompanyId == _tenantService.GetCompanyId() && !h.IsDeleted);

            // ERP FK Configurations (prevent multiple cascade paths)
            modelBuilder.Entity<VendorContract>()
                .HasOne(vc => vc.ReviewedBy)
                .WithMany()
                .HasForeignKey(vc => vc.ReviewedById)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetProcurement>()
                .HasOne(p => p.ProcuredBy)
                .WithMany()
                .HasForeignKey(p => p.ProcuredById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetProcurement>()
                .HasOne(p => p.AssetMaster)
                .WithMany()
                .HasForeignKey(p => p.AssetMasterId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AMCContract>()
                .HasOne(a => a.AssetUnit)
                .WithMany()
                .HasForeignKey(a => a.AssetUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PreventiveMaintenanceSchedule>()
                .HasOne(s => s.AssetUnit)
                .WithMany()
                .HasForeignKey(s => s.AssetUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MaintenanceHistory>()
                .HasOne(h => h.AssetUnit)
                .WithMany()
                .HasForeignKey(h => h.AssetUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MaintenanceHistory>()
                .HasOne(h => h.RecordedBy)
                .WithMany()
                .HasForeignKey(h => h.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MaintenanceHistory>()
                .HasOne(h => h.Schedule)
                .WithMany()
                .HasForeignKey(h => h.ScheduleId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetDepreciation>()
                .HasOne(d => d.AssetUnit)
                .WithMany()
                .HasForeignKey(d => d.AssetUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetAuditRecord>()
                .HasOne(r => r.AssetUnit)
                .WithMany()
                .HasForeignKey(r => r.AssetUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetAuditRecord>()
                .HasOne(r => r.AuditedBy)
                .WithMany()
                .HasForeignKey(r => r.AuditedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProcurementPaymentHistory>()
                .HasOne(h => h.Procurement)
                .WithMany(p => p.PaymentHistories)
                .HasForeignKey(h => h.ProcurementId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ProcurementPaymentHistory>()
                .HasOne(h => h.RecordedBy)
                .WithMany()
                .HasForeignKey(h => h.RecordedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ── VendorContractPaymentSchedule ──
            modelBuilder.Entity<VendorContractPaymentSchedule>().HasQueryFilter(s => (int?)s.CompanyId == _tenantService.GetCompanyId() && !s.IsDeleted);
            modelBuilder.Entity<VendorContractPaymentSchedule>()
                .HasOne(s => s.VendorContract)
                .WithMany(c => c.PaymentSchedules)
                .HasForeignKey(s => s.VendorContractId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── MaintenanceBillingSchedule ──
            modelBuilder.Entity<MaintenanceBillingSchedule>().HasQueryFilter(b => (int?)b.CompanyId == _tenantService.GetCompanyId() && !b.IsDeleted);
            modelBuilder.Entity<MaintenanceBillingSchedule>()
                .HasOne(b => b.MaintenanceSchedule)
                .WithMany(s => s.BillingSchedules)
                .HasForeignKey(b => b.MaintenanceScheduleId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── AmcPaymentSchedule ──
            modelBuilder.Entity<AmcPaymentSchedule>().HasQueryFilter(s => (int?)s.CompanyId == _tenantService.GetCompanyId() && !s.IsDeleted);
            modelBuilder.Entity<AmcPaymentSchedule>()
                .HasOne(s => s.AMCContract)
                .WithMany(a => a.PaymentSchedules)
                .HasForeignKey(s => s.AMCContractId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── Branch Audit ──
            modelBuilder.Entity<BranchAudit>().HasQueryFilter(d => (_tenantService.GetCompanyId() == null || d.CompanyId == _tenantService.GetCompanyId()) && !d.IsDeleted);
            modelBuilder.Entity<BranchAuditItem>().HasQueryFilter(d => (_tenantService.GetCompanyId() == null || d.CompanyId == _tenantService.GetCompanyId()) && !d.IsDeleted);

            modelBuilder.Entity<BranchAudit>()
                .HasOne(a => a.Branch)
                .WithMany()
                .HasForeignKey(a => a.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BranchAudit>()
                .HasOne(a => a.AuditedBy)
                .WithMany()
                .HasForeignKey(a => a.AuditedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BranchAudit>()
                .HasOne(a => a.ReviewedBy)
                .WithMany()
                .HasForeignKey(a => a.ReviewedById)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BranchAuditItem>()
                .HasOne(i => i.BranchAudit)
                .WithMany(a => a.Items)
                .HasForeignKey(i => i.BranchAuditId);

            modelBuilder.Entity<BranchAuditItem>()
                .HasOne(i => i.AssetMaster)
                .WithMany()
                .HasForeignKey(i => i.AssetMasterId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
