using System;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class RentalAgreement : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetUnitId { get; set; }
        public AssetUnit AssetUnit { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public DateTime RentalStartDate { get; set; }
        public DateTime RentalEndDate { get; set; }

        public decimal MonthlyAmount { get; set; }
        public decimal PenaltyAmount { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Active"; // Active, Expired, Returned, Terminated, PenaltyApplied

        public string? InspectionNotes { get; set; }
        public DateTime? ReturnedAt { get; set; }
        public int? InspectedById { get; set; }

        // Branch return request fields
        public DateTime? ReturnRequestedAt { get; set; }
        public string? ReturnRequestNotes { get; set; }
        public int? ReturnRequestedById { get; set; }

        public ICollection<AssetTransferImage> ReturnImages { get; set; } = new List<AssetTransferImage>();
    }
}
