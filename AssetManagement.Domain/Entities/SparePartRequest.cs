using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public static class SparePartRequestStatuses
    {
        public const string Draft = "DRAFT";
        public const string Submitted = "SUBMITTED";
        public const string UnderReview = "UNDER_REVIEW";
        public const string Approved = "APPROVED";
        public const string PartiallyApproved = "PARTIALLY_APPROVED";
        public const string Rejected = "REJECTED";
        public const string Fulfilled = "FULFILLED";
        public const string PartiallyFulfilled = "PARTIALLY_FULFILLED";
        public const string Cancelled = "CANCELLED";
    }

    public static class SparePartRequestItemStatuses
    {
        public const string Pending = "PENDING";
        public const string Approved = "APPROVED";
        public const string Rejected = "REJECTED";
        public const string Fulfilled = "FULFILLED";
        public const string PartiallyFulfilled = "PARTIALLY_FULFILLED";
    }

    public static class TransferTypes
    {
        public const string AdminAllocation = "ADMIN_ALLOCATION";
        public const string BranchRequest = "BRANCH_REQUEST";
    }

    public class SparePartRequest : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [ConcurrencyCheck]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public string RequestNumber { get; set; } = string.Empty; // SPR-XXXXXX

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int RequestedById { get; set; }
        public User RequestedBy { get; set; } = null!;

        public string Status { get; set; } = SparePartRequestStatuses.Draft;
        public string Priority { get; set; } = "NORMAL"; // NORMAL, URGENT, CRITICAL
        public string? Notes { get; set; }

        // Review fields (set by admin)
        public int? ReviewedById { get; set; }
        public User? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewRemarks { get; set; }

        public ICollection<SparePartRequestItem> Items { get; set; } = new List<SparePartRequestItem>();
    }

    public class SparePartRequestItem : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int SparePartRequestId { get; set; }
        public SparePartRequest SparePartRequest { get; set; } = null!;

        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;

        public int RequestedQuantity { get; set; }
        public int ApprovedQuantity { get; set; }
        public int FulfilledQuantity { get; set; }

        public string ItemStatus { get; set; } = SparePartRequestItemStatuses.Pending;
        public string? AdminRemarks { get; set; }
    }
}
