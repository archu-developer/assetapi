using System;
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

        [MaxLength(100)]
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }

        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Available"; // Available / Transferred / Maintenance

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigations
        public ICollection<AssetTransferImage> TransferImages { get; set; } = new List<AssetTransferImage>();
    }
}
