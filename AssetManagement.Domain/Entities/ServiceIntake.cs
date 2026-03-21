using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public static class ServiceIntakeStatuses
    {
        public const string Draft = "DRAFT";
        public const string Submitted = "SUBMITTED";
        public const string UnderReview = "UNDER_REVIEW";
        public const string Approved = "APPROVED";
        public const string PartiallyApproved = "PARTIALLY_APPROVED";
        public const string Rejected = "REJECTED";
        public const string Replaced = "REPLACED";
        public const string PartiallyReplaced = "PARTIALLY_REPLACED";
        public const string Cancelled = "CANCELLED";
    }

    public static class ServiceIntakeItemStatuses
    {
        public const string Pending = "PENDING";
        public const string Replace = "REPLACE";
        public const string Rejected = "REJECTED";
        public const string Replaced = "REPLACED";
        public const string PartiallyReplaced = "PARTIALLY_REPLACED";
    }

    public class ServiceIntake : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [ConcurrencyCheck]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public string IntakeNumber { get; set; } = string.Empty;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int ReportedById { get; set; }
        public User ReportedBy { get; set; } = null!;

        public string Status { get; set; } = ServiceIntakeStatuses.Draft;
        public string Priority { get; set; } = "NORMAL";
        public string? Notes { get; set; }

        public int? ReviewedById { get; set; }
        public User? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewRemarks { get; set; }

        public ICollection<ServiceIntakeItem> Items { get; set; } = new List<ServiceIntakeItem>();
    }

    public class ServiceIntakeItem : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int ServiceIntakeId { get; set; }
        public ServiceIntake ServiceIntake { get; set; } = null!;

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        public int? DamagedAssetUnitId { get; set; }
        public AssetUnit? DamagedAssetUnit { get; set; }

        public int DamagedQuantity { get; set; }
        public int ApprovedQuantity { get; set; }
        public int ReplacedQuantity { get; set; }

        public string FailureCategory { get; set; } = "Other";
        public string? DamageDescription { get; set; }

        public string ItemStatus { get; set; } = ServiceIntakeItemStatuses.Pending;
        public string? InspectionNotes { get; set; }
        public bool? WarrantyCovered { get; set; }
        public bool? InsuranceCovered { get; set; }
        public string? AdminRemarks { get; set; }
    }
}
