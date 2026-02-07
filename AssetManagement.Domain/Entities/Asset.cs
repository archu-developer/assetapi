using System;
using System.Collections.Generic;

namespace AssetManagement.Domain.Entities
{
    public enum AssetStatus
    {
        Available,
        Allocated,
        UnderMaintenance,
        Disposed,
        WrittenOff
    }

    public enum AssetCondition
    {
        Excellent,
        Good,
        Fair,
        Poor,
        Damaged
    }

    public class Asset : BaseEntity
    {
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

        public int? CurrentEmployeeId { get; set; }
        public Employee? CurrentEmployee { get; set; }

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

        // Navigations
        public ICollection<AssetEvent> LifecycleEvents { get; set; } = new List<AssetEvent>();
        public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
    }
}
