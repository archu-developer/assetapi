using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    public class AssetUnit : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string SerialNumber { get; set; } = string.Empty;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Available"; // Available, Assigned, InService, Returned, Retired

        [Required]
        [MaxLength(50)]
        public string PurchaseType { get; set; } = "FullPurchase"; // FullPurchase, EMI, Rental

        [MaxLength(200)]
        public string? InsuranceProvider { get; set; }

        [MaxLength(100)]
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }

        [MaxLength(200)]
        public string? WarrantyProvider { get; set; }

        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }

        // Navigations
        public ICollection<AssetTransferImage> TransferImages { get; set; } = new List<AssetTransferImage>();
        public ICollection<AssetLifecycleEvent> LifecycleEvents { get; set; } = new List<AssetLifecycleEvent>();
        public ICollection<RentalAgreement> RentalAgreements { get; set; } = new List<RentalAgreement>();
        public ICollection<EmiSchedule> EmiSchedules { get; set; } = new List<EmiSchedule>();
    }
}
