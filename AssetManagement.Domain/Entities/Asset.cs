using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public enum AssetStatus
    {
        Available,
        Reserved,
        Dispatched,
        Deployed,
        UnderRepair,
        Returned,
        Refurbishing,
        Scrapped
    }

    public enum AssetCondition
    {
        New,
        Good,
        Usable,
        RepairNeeded,
        Scrap
    }

    public enum AssetUsageType
    {
        Dedicated,
        Shared,
        Pool,
        Guest
    }


    public class Asset : BaseEntity
    {
        // Concurrency Guard
        [Timestamp]
        public byte[]? RowVersion { get; set; }

        // Tenant Isolation
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        // Identification
        public string AssetCode { get; set; } = string.Empty; 
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ModelNumber { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string? QRId { get; set; }
        public string? RFIDTag { get; set; }

        // Hierarchy & Current State
        public int RegionId { get; set; }
        public Region Region { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        public int? CostCenterId { get; set; }
        public CostCenter? CostCenter { get; set; }

        public int? AssetOwnerId { get; set; } // Financial Responsibility
        public User? AssetOwner { get; set; }

        public int? AssetCustodianId { get; set; } // Physical Possession
        public Employee? AssetCustodian { get; set; }

        public int? TechnicalOwnerId { get; set; } // Maintenance Responsibility
        public User? TechnicalOwner { get; set; }

        public string? Location { get; set; } // Building/Floor
        public string? SubLocation { get; set; } // Room/Cabin/Desktop
        public AssetUsageType UsageType { get; set; } = AssetUsageType.Dedicated;

        public int? CurrentEmployeeId { get; set; }
        public Employee? CurrentEmployee { get; set; }

        // Leasing & Client Deployment
        public int? CurrentClientId { get; set; }
        public Client? CurrentClient { get; set; }

        public int? CurrentContractId { get; set; }
        public ServiceAgreement? CurrentContract { get; set; }

        public int? CurrentSiteId { get; set; }
        public ClientSite? CurrentSite { get; set; }

        public AssetStatus Status { get; set; } = AssetStatus.Available;
        public AssetCondition Condition { get; set; } = AssetCondition.Good;

        // Procurement & Financial
        public string? PurchaseOrderNumber { get; set; }
        public string? GRNNumber { get; set; }
        public DateTime PurchaseDate { get; set; }
        public decimal PurchaseCost { get; set; }
        public decimal SalvageValue { get; set; }
        public string? DepreciationMethod { get; set; }
        
        public DateTime WarrantyExpiryDate { get; set; }
        public string? InvoiceNumber { get; set; }
        public string? ImageUrl { get; set; }

        // Foreign Keys
        public int CategoryId { get; set; }
        public AssetCategory Category { get; set; } = null!;
        
        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;

        // Compliance & Audit
        public DateTime? LastAuditDate { get; set; }
        public DateTime? NextAuditDate { get; set; }

        public int? InsurancePolicyId { get; set; }
        public InsurancePolicy? InsurancePolicy { get; set; }

        // Navigations
        public ICollection<AssetEvent> LifecycleEvents { get; set; } = new List<AssetEvent>();
        public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
        public ICollection<AssetResponsibilityRecord> ResponsibilityHistory { get; set; } = new List<AssetResponsibilityRecord>();
        public ICollection<LeaseAllocation> LeaseAllocations { get; set; } = new List<LeaseAllocation>();
    }
}
