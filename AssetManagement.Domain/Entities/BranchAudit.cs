using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public static class BranchAuditStatuses
    {
        public const string Draft = "DRAFT";
        public const string Submitted = "SUBMITTED";
        public const string Approved = "APPROVED";
        public const string Rejected = "REJECTED";
    }

    public static class AuditConditions
    {
        public const string Good = "Good";
        public const string Damaged = "Damaged";
        public const string Missing = "Missing";
    }

    public class BranchAudit : BaseEntity
    {
        public int CompanyId { get; set; }

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int AuditedById { get; set; }
        public User AuditedBy { get; set; } = null!;

        public int Month { get; set; }
        public int Year { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = BranchAuditStatuses.Draft;

        public string? Notes { get; set; }

        // Admin review
        public int? ReviewedById { get; set; }
        public User? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewRemarks { get; set; }

        public ICollection<BranchAuditItem> Items { get; set; } = new List<BranchAuditItem>();
    }

    public class BranchAuditItem : BaseEntity
    {
        public int CompanyId { get; set; }

        public int BranchAuditId { get; set; }
        public BranchAudit BranchAudit { get; set; } = null!;

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        public int SystemQuantity { get; set; }
        public int ActualQuantity { get; set; }

        [MaxLength(20)]
        public string Condition { get; set; } = AuditConditions.Good;

        public string? Remarks { get; set; }
    }
}
