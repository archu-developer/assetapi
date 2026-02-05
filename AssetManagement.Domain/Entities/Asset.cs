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
        public string AssetCode { get; set; } = string.Empty; // Unique Code e.g. LAP-001
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ModelNumber { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public decimal PurchaseCost { get; set; }
        public DateTime WarrantyExpiryDate { get; set; }
        
        public AssetStatus Status { get; set; } = AssetStatus.Available;
        public AssetCondition Condition { get; set; } = AssetCondition.Good;
        
        // Foreign Keys
        public int CategoryId { get; set; }
        public AssetCategory Category { get; set; } = null!;
        
        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;
        
        public int BranchId { get; set; } // Current Location
        public Branch Branch { get; set; } = null!;
        
        public int? CurrentUserId { get; set; } // Currently allocated to
        public User? CurrentUser { get; set; }

        public string ImageUrl { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;

        // Navigations
        public ICollection<AssetAllocation> Allocations { get; set; } = new List<AssetAllocation>();
        public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
        public ICollection<DepreciationRecord> DepreciationRecords { get; set; } = new List<DepreciationRecord>();
    }
}

