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
        public DbSet<District> Districts { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<CostCenter> CostCenters { get; set; }

        // Core & Lifecycle
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Asset> Assets { get; set; }
        public DbSet<AssetCategory> Categories { get; set; }
        public DbSet<Vendor> Vendors { get; set; }
        public DbSet<AssetEvent> AssetEvents { get; set; }
        public DbSet<ProcurementRequest> ProcurementRequests { get; set; }
        public DbSet<ApprovalStage> ApprovalStages { get; set; }
        public DbSet<MaintenanceTicket> MaintenanceTickets { get; set; }
        public DbSet<MaintenanceRecord> MaintenanceRecords { get; set; }
        public DbSet<AuditCycle> AuditCycles { get; set; }
        public DbSet<AuditVerification> AuditVerifications { get; set; }
        public DbSet<DepreciationSchedule> DepreciationSchedules { get; set; }
        public DbSet<DisposalRecord> DisposalRecords { get; set; }
        public DbSet<ApprovalRule> ApprovalRules { get; set; }
        public DbSet<MovementRequest> MovementRequests { get; set; }
        public DbSet<InsurancePolicy> InsurancePolicies { get; set; }
        public DbSet<AssetAlert> AssetAlerts { get; set; }
        public DbSet<HandoverDocument> HandoverDocuments { get; set; }

        // Leasing & Client Management
        public DbSet<Client> Clients { get; set; }
        public DbSet<ClientSite> ClientSites { get; set; }
        public DbSet<ServiceAgreement> ServiceAgreements { get; set; }
        public DbSet<AgreementLine> AgreementLines { get; set; }
        public DbSet<AgreementRateRevision> AgreementRateRevisions { get; set; }
        public DbSet<AgreementClosure> AgreementClosures { get; set; }
        public DbSet<LeaseAllocation> LeaseAllocations { get; set; }
        public DbSet<BillingSuspension> BillingSuspensions { get; set; }
        public DbSet<ServiceTicket> ServiceTickets { get; set; }
        public DbSet<AssetSwapRecord> AssetSwapRecords { get; set; }
        public DbSet<RefurbishmentRecord> RefurbishmentRecords { get; set; }
        public DbSet<LeaseInvoice> LeaseInvoices { get; set; }
        public DbSet<InvoiceLineItem> InvoiceLineItems { get; set; }
        
        // Operational Ledger (Single Source of Truth for Asset Status)
        public DbSet<AssetResponsibilityRecord> AssetResponsibilityRecords { get; set; }


        public DbSet<AssetReservation> AssetReservations { get; set; }
        public DbSet<AssetDispatch> AssetDispatches { get; set; }
        public DbSet<FinancialPeriod> FinancialPeriods { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.ConfigureWarnings(warnings => warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.DetachedLazyLoadingWarning));
            base.OnConfiguring(optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Global Query Filters (Tenant Isolation & Soft Delete)
            modelBuilder.Entity<Asset>().HasQueryFilter(a => (int?)a.CompanyId == _tenantService.GetCompanyId() && !a.IsDeleted);
            modelBuilder.Entity<Branch>().HasQueryFilter(b => (int?)b.CompanyId == _tenantService.GetCompanyId() && !b.IsDeleted);
            modelBuilder.Entity<User>().HasQueryFilter(u => (int?)u.CompanyId == _tenantService.GetCompanyId() && !u.IsDeleted);
            modelBuilder.Entity<Region>().HasQueryFilter(r => (int?)r.CompanyId == _tenantService.GetCompanyId() && !r.IsDeleted);
            // modelBuilder.Entity<District>().HasQueryFilter(d => (int?)d.Region.CompanyId == _tenantService.GetCompanyId() && !d.IsDeleted);
            modelBuilder.Entity<CostCenter>().HasQueryFilter(c => (int?)c.CompanyId == _tenantService.GetCompanyId() && !c.IsDeleted);
            // modelBuilder.Entity<Department>().HasQueryFilter(d => (int?)d.Branch.CompanyId == _tenantService.GetCompanyId() && !d.IsDeleted);
            // modelBuilder.Entity<Employee>().HasQueryFilter(e => (int?)e.Department.Branch.CompanyId == _tenantService.GetCompanyId() && !e.IsDeleted);
            modelBuilder.Entity<AssetEvent>().HasQueryFilter(e => (int?)e.CompanyId == _tenantService.GetCompanyId() && !e.IsDeleted);
            modelBuilder.Entity<ProcurementRequest>().HasQueryFilter(p => (int?)p.CompanyId == _tenantService.GetCompanyId() && !p.IsDeleted);
            modelBuilder.Entity<MaintenanceTicket>().HasQueryFilter(m => (int?)m.Asset.CompanyId == _tenantService.GetCompanyId() && !m.IsDeleted);
            modelBuilder.Entity<AuditCycle>().HasQueryFilter(a => (int?)a.CompanyId == _tenantService.GetCompanyId() && !a.IsDeleted);
            modelBuilder.Entity<DepreciationSchedule>().HasQueryFilter(d => (int?)d.CompanyId == _tenantService.GetCompanyId() && !d.IsDeleted);
            modelBuilder.Entity<DisposalRecord>().HasQueryFilter(d => (int?)d.CompanyId == _tenantService.GetCompanyId() && !d.IsDeleted);
            modelBuilder.Entity<ApprovalRule>().HasQueryFilter(a => (int?)a.CompanyId == _tenantService.GetCompanyId() && !a.IsDeleted);

            // Leasing Query Filters
            modelBuilder.Entity<Client>().HasQueryFilter(c => (int?)c.CompanyId == _tenantService.GetCompanyId() && !c.IsDeleted);
            modelBuilder.Entity<ServiceAgreement>().HasQueryFilter(s => (int?)s.CompanyId == _tenantService.GetCompanyId() && !s.IsDeleted);
            modelBuilder.Entity<MovementRequest>().HasQueryFilter(m => (int?)m.CompanyId == _tenantService.GetCompanyId() && !m.IsDeleted);
            modelBuilder.Entity<InsurancePolicy>().HasQueryFilter(p => (int?)p.CompanyId == _tenantService.GetCompanyId() && !p.IsDeleted);
            modelBuilder.Entity<AssetAlert>().HasQueryFilter(a => (int?)a.CompanyId == _tenantService.GetCompanyId() && !a.IsDeleted);
            modelBuilder.Entity<HandoverDocument>().HasQueryFilter(h => (int?)h.CompanyId == _tenantService.GetCompanyId() && !h.IsDeleted);

            // Hierarchical Mappings
            modelBuilder.Entity<Region>()
                .HasOne(r => r.Company)
                .WithMany(c => c.Regions)
                .HasForeignKey(r => r.CompanyId);

            modelBuilder.Entity<District>()
                .HasOne(d => d.Company)
                .WithMany()
                .HasForeignKey(d => d.CompanyId);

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

            modelBuilder.Entity<Department>()
                .HasOne(d => d.Branch)
                .WithMany(b => b.Departments)
                .HasForeignKey(d => d.BranchId);

            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId);

            modelBuilder.Entity<CostCenter>()
                .HasOne(c => c.Company)
                .WithMany()
                .HasForeignKey(c => c.CompanyId);

            // Asset Relationships
            modelBuilder.Entity<Asset>()
                .HasOne(a => a.Company)
                .WithMany(c => c.Assets)
                .HasForeignKey(a => a.CompanyId);

            modelBuilder.Entity<Asset>()
                .HasIndex(a => new { a.CompanyId, a.SerialNumber })
                .IsUnique();

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.AssetOwner)
                .WithMany()
                .HasForeignKey(a => a.AssetOwnerId)
                .IsRequired(false);

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.AssetCustodian)
                .WithMany()
                .HasForeignKey(a => a.AssetCustodianId)
                .IsRequired(false);

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.TechnicalOwner)
                .WithMany()
                .HasForeignKey(a => a.TechnicalOwnerId)
                .IsRequired(false);

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.CostCenter)
                .WithMany(cc => cc.Assets)
                .HasForeignKey(a => a.CostCenterId)
                .IsRequired(false);

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.CurrentEmployee)
                .WithMany(e => e.AssignedAssets)
                .HasForeignKey(a => a.CurrentEmployeeId)
                .IsRequired(false);

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.CurrentClient)
                .WithMany()
                .HasForeignKey(a => a.CurrentClientId)
                .IsRequired(false);

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.CurrentContract)
                .WithMany()
                .HasForeignKey(a => a.CurrentContractId)
                .IsRequired(false);

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.CurrentSite)
                .WithMany(s => s.DeployedAssets)
                .HasForeignKey(a => a.CurrentSiteId)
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

            // Maintenance
            modelBuilder.Entity<MaintenanceTicket>()
                .HasOne(t => t.Asset)
                .WithMany()
                .HasForeignKey(t => t.AssetId);

            modelBuilder.Entity<MaintenanceRecord>()
                .HasOne(r => r.Ticket)
                .WithMany(t => t.ServiceRecords)
                .HasForeignKey(r => r.TicketId)
                .IsRequired(false);

            // Physical Audit
            modelBuilder.Entity<AuditCycle>()
                .HasOne(c => c.Company)
                .WithMany()
                .HasForeignKey(c => c.CompanyId);

            modelBuilder.Entity<AuditVerification>()
                .HasOne(v => v.AuditCycle)
                .WithMany(c => c.Verifications)
                .HasForeignKey(v => v.AuditCycleId);

            modelBuilder.Entity<AuditVerification>()
                .HasOne(v => v.Asset)
                .WithMany()
                .HasForeignKey(v => v.AssetId);

            // Financial & Disposal
            modelBuilder.Entity<DepreciationSchedule>()
                .HasOne(d => d.Asset)
                .WithMany()
                .HasForeignKey(d => d.AssetId);

            modelBuilder.Entity<DisposalRecord>()
                .HasOne(d => d.Asset)
                .WithMany()
                .HasForeignKey(d => d.AssetId);

            modelBuilder.Entity<DisposalRecord>()
                .HasOne(d => d.AuthorizedBy)
                .WithMany()
                .HasForeignKey(d => d.AuthorizedById);

            // Operational Ledger - AssetResponsibilityRecord
            modelBuilder.Entity<AssetResponsibilityRecord>()
                .HasOne(r => r.Asset)
                .WithMany(a => a.ResponsibilityHistory)
                .HasForeignKey(r => r.AssetId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetResponsibilityRecord>()
                .HasOne(r => r.Branch)
                .WithMany()
                .HasForeignKey(r => r.BranchId)
                .IsRequired(false);

            modelBuilder.Entity<AssetResponsibilityRecord>()
                .HasOne(r => r.ClientSite)
                .WithMany()
                .HasForeignKey(r => r.ClientSiteId)
                .IsRequired(false);

            modelBuilder.Entity<AssetResponsibilityRecord>()
                .HasOne(r => r.Vendor)
                .WithMany()
                .HasForeignKey(r => r.VendorId)
                .IsRequired(false);

            modelBuilder.Entity<AssetResponsibilityRecord>()
                .HasOne(r => r.RecordedBy)
                .WithMany()
                .HasForeignKey(r => r.RecordedById);

            // CRITICAL: Unique constraint - only ONE active record per asset
            modelBuilder.Entity<AssetResponsibilityRecord>()
                .HasIndex(r => new { r.AssetId, r.EndDate })
                .IsUnique()
                .HasFilter("[EndDate] IS NULL");

            modelBuilder.Entity<AssetResponsibilityRecord>()
                .HasOne(r => r.Company)
                .WithMany()
                .HasForeignKey(r => r.CompanyId);

            // Financial Period Control
            modelBuilder.Entity<FinancialPeriod>()
                .HasOne(p => p.Company)
                .WithMany()
                .HasForeignKey(p => p.CompanyId);

            modelBuilder.Entity<FinancialPeriod>()
                .HasOne(p => p.ClosedBy)
                .WithMany()
                .HasForeignKey(p => p.ClosedById)
                .IsRequired(false);

            modelBuilder.Entity<FinancialPeriod>()
                .HasIndex(p => new { p.CompanyId, p.Year, p.Month })
                .IsUnique();

            // Procurement Rules
            modelBuilder.Entity<ApprovalRule>()
                .HasOne(r => r.Category)
                .WithMany()
                .HasForeignKey(r => r.CategoryId)
                .IsRequired(false);

            modelBuilder.Entity<ApprovalRule>()
                .HasOne(r => r.RequiredRole)
                .WithMany()
                .HasForeignKey(r => r.RequiredRoleId);

            // Movement
            modelBuilder.Entity<MovementRequest>().HasQueryFilter(m => m.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !m.IsDeleted);
            modelBuilder.Entity<MovementRequest>()
                .HasOne(m => m.Asset)
                .WithMany()
                .HasForeignKey(m => m.AssetId);

            // Governance
            modelBuilder.Entity<InsurancePolicy>().HasQueryFilter(p => p.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !p.IsDeleted);
            modelBuilder.Entity<AssetAlert>().HasQueryFilter(a => a.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !a.IsDeleted);
            modelBuilder.Entity<HandoverDocument>().HasQueryFilter(h => h.CompanyId == (_tenantService.GetCompanyId() ?? 0) && !h.IsDeleted);

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.InsurancePolicy)
                .WithMany(p => p.InsuredAssets)
                .HasForeignKey(a => a.InsurancePolicyId);

            // Leasing & Contracts
            modelBuilder.Entity<Client>()
                .HasOne(c => c.Company)
                .WithMany()
                .HasForeignKey(c => c.CompanyId);

            modelBuilder.Entity<ClientSite>()
                .HasOne(s => s.Client)
                .WithMany(c => c.Sites)
                .HasForeignKey(s => s.ClientId);

            modelBuilder.Entity<ServiceAgreement>()
                .HasOne(s => s.Company)
                .WithMany()
                .HasForeignKey(s => s.CompanyId);

            modelBuilder.Entity<ServiceAgreement>()
                .HasOne(s => s.Client)
                .WithMany(c => c.Agreements)
                .HasForeignKey(s => s.ClientId);

            // ContractLineItem replaced by AgreementLine



            modelBuilder.Entity<AgreementLine>()
                .HasOne(l => l.ServiceAgreement)
                .WithMany(s => s.LineItems)
                .HasForeignKey(l => l.ServiceAgreementId);

            modelBuilder.Entity<AssetReservation>()
                .HasOne(r => r.ServiceAgreement)
                .WithMany()
                .HasForeignKey(r => r.ServiceAgreementId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetDispatch>()
                .HasOne(d => d.Reservation)
                .WithMany()
                .HasForeignKey(d => d.ReservationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Service & Maintenance
            modelBuilder.Entity<ServiceTicket>()
                .HasOne(t => t.Company)
                .WithMany()
                .HasForeignKey(t => t.CompanyId);

            modelBuilder.Entity<ServiceTicket>()
                .HasOne(t => t.Client)
                .WithMany()
                .HasForeignKey(t => t.ClientId);

            modelBuilder.Entity<ServiceTicket>()
                .HasOne(t => t.ServiceAgreement)
                .WithMany()
                .HasForeignKey(t => t.ServiceAgreementId);

            modelBuilder.Entity<ServiceTicket>()
                .HasOne(t => t.Asset)
                .WithMany()
                .HasForeignKey(t => t.AssetId);

            modelBuilder.Entity<ServiceTicket>()
                .HasOne(t => t.TemporaryAsset)
                .WithMany()
                .HasForeignKey(t => t.TemporaryAssetId)
                .IsRequired(false);

            modelBuilder.Entity<AssetSwapRecord>()
                .HasOne(s => s.Ticket)
                .WithMany()
                .HasForeignKey(s => s.ServiceTicketId);

            modelBuilder.Entity<AssetSwapRecord>()
                .HasOne(s => s.OriginalAsset)
                .WithMany()
                .HasForeignKey(s => s.OriginalAssetId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssetSwapRecord>()
                .HasOne(s => s.ReplacementAsset)
                .WithMany()
                .HasForeignKey(s => s.ReplacementAssetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Refurbishment
            modelBuilder.Entity<RefurbishmentRecord>()
                .HasOne(r => r.Asset)
                .WithMany()
                .HasForeignKey(r => r.AssetId);

            // Billing
            modelBuilder.Entity<LeaseAllocation>()
                .HasOne(l => l.Company)
                .WithMany()
                .HasForeignKey(l => l.CompanyId);

            modelBuilder.Entity<LeaseAllocation>()
                .HasOne(l => l.AgreementLine)
                .WithMany()
                .HasForeignKey(l => l.AgreementLineId);

            modelBuilder.Entity<LeaseAllocation>()
                .HasOne(l => l.Asset)
                .WithMany(a => a.LeaseAllocations)
                .HasForeignKey(l => l.AssetId);

            modelBuilder.Entity<LeaseInvoice>()
                .HasOne(i => i.Company)
                .WithMany()
                .HasForeignKey(i => i.CompanyId);

            modelBuilder.Entity<LeaseInvoice>()
                .HasOne(i => i.ServiceAgreement)
                .WithMany()
                .HasForeignKey(i => i.ServiceAgreementId);

            modelBuilder.Entity<InvoiceLineItem>()
                .HasOne(l => l.Invoice)
                .WithMany(i => i.LineItems)
                .HasForeignKey(l => l.LeaseInvoiceId);

            // Seed Master Data
            /*
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, Name = "PlatformAdmin", Description = "Global Platform Administrator", AccessLevel = 100 },
                new Role { Id = 2, Name = "CompanyAdmin", Description = "Company Level Administrator", AccessLevel = 80 },
                new Role { Id = 3, Name = "BranchManager", Description = "Branch Administrator", AccessLevel = 50 },
                new Role { Id = 4, Name = "Employee", Description = "End User / Custodian", AccessLevel = 10 }
            );
            */

            /*
            modelBuilder.Entity<Company>().HasData(
                new Company { Id = 1, Name = "Enterprise Corp", RegistrationNumber = "77-8821-X", Industry = "Manufacturing", Domain = "ent-corp.com" }
            );
            */

            /*
            modelBuilder.Entity<Region>().HasData(
                new Region { Id = 1, Name = "North America", CompanyId = 1 }
            );
            */

            /*
            modelBuilder.Entity<District>().HasData(
                new District { Id = 1, Name = "New York Metro", RegionId = 1, CompanyId = 1 }
            );
            */

            /*
            modelBuilder.Entity<Branch>().HasData(
                new Branch { Id = 1, Name = "NY Main Node", Code = "NY-01", DistrictId = 1, CompanyId = 1, Location = "New York" }
            );
            */

            /*
            modelBuilder.Entity<CostCenter>().HasData(
                new CostCenter { Id = 1, Name = "IT Infrastructure", Code = "CC-IT-01", CompanyId = 1 },
                new CostCenter { Id = 2, Name = "HR & Admin", Code = "CC-HR-01", CompanyId = 1 }
            );
            */

            /*
            modelBuilder.Entity<AssetCategory>().HasData(
                new AssetCategory { Id = 1, Name = "Laptops", Description = "Portable Computers", CompanyId = 1, PrefixCode = "LPT" },
                new AssetCategory { Id = 2, Name = "Servers", Description = "Data Center Infrastructure", CompanyId = 1, PrefixCode = "SRV" },
                new AssetCategory { Id = 3, Name = "Mobile Devices", Description = "Smartphones & Tablets", CompanyId = 1, PrefixCode = "MOB" }
            );
            */

            /*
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
            */

            /*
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
                    WarrantyExpiryDate = DateTime.Now.AddYears(1),
                    RowVersion = new byte[8]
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
                    WarrantyExpiryDate = DateTime.Now.AddYears(3),
                    RowVersion = new byte[8]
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
                    WarrantyExpiryDate = DateTime.Now.AddYears(1),
                    RowVersion = new byte[8]
                }
            );
            */

            /*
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
            */
        }
    }
}
