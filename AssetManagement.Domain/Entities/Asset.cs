using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    public enum AssetLocationType
    {
        Warehouse = 1,
        Branch = 2,
        Employee = 3,
        Vendor = 4,
        Scrap = 5,
        Customer = 6,
        ServiceCenter = 7 // Central Service Center
    }

    public enum AssetStatus
    {
        InStock = 1,
        Transferred = 2, // In Transit
        Assigned = 3,
        Repair = 4,
        Scrap = 5,
        Sold = 6,
        UnderInspection = 7, // At Service Center for intake/claim
        Replaced = 8
    }

    public class Asset : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string AssetCode { get; set; } = string.Empty; // Human Friendly ID, e.g., BJ-CHN-LAP-000234

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string SerialNumber { get; set; } = string.Empty;

        // Origin
        public int? ProcurementRequestId { get; set; }
        public ProcurementRequest? ProcurementRequest { get; set; }
        
        public DateTime PurchaseDate { get; set; }

        // Warranty
        public string? WarrantyProvider { get; set; }
        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }

        // Insurance
        public string? InsuranceProvider { get; set; }
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }

        // Location Tracking (Polymorphic)
        public AssetLocationType CurrentLocationType { get; set; }
        public int CurrentLocationId { get; set; } // ID of Branch, Employee, Vendor, etc.

        // Status
        public AssetStatus Status { get; set; }
        
        [MaxLength(250)]
        public string? StatusReason { get; set; } // e.g., "Motherboard failure", "Screen broken"

        public bool IsLockedForService { get; set; }

        // Navigations
        public ICollection<AssetMovement> Movements { get; set; } = new List<AssetMovement>();
        public ICollection<AssetInsurancePolicy> InsuranceHistories { get; set; } = new List<AssetInsurancePolicy>();
        public ICollection<AssetWarrantyPolicy> WarrantyHistories { get; set; } = new List<AssetWarrantyPolicy>();
    }
}
