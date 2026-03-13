using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    // Replacement for AssetEvent: StockTransaction used for quantity auditing. 
    // This entity can be removed once migration is complete.
    public class AssetEvent : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;
        
        public string ActionType { get; set; } = string.Empty; 
        public string Description { get; set; } = string.Empty;
        
        public string PerformedBy { get; set; } = string.Empty;
        public string DeviceInfo { get; set; } = string.Empty;
        public string IPAddress { get; set; } = string.Empty;
    }

    public class ProcurementRequest : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [ConcurrencyCheck]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public int? AssetMasterId { get; set; }
        public AssetMaster? AssetMaster { get; set; }

        public string RequestNumber { get; set; } = string.Empty;
        public string ItemDescription { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal EstimatedCost { get; set; }
        
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        public int? SupplierId { get; set; }
        public Supplier? Supplier { get; set; }
        
        public int RequestedById { get; set; }
        public User RequestedBy { get; set; } = null!;
        
        public string Status { get; set; } = "PENDING"; // PENDING, APPROVED_MANAGER, APPROVED_FINANCE, ORDERED, RECEIVED, REJECTED
        
        public ICollection<ApprovalStage> ApprovalStages { get; set; } = new List<ApprovalStage>();
    }

    public class ApprovalStage : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int ProcurementRequestId { get; set; }
        public ProcurementRequest ProcurementRequest { get; set; } = null!;
        
        public string StageName { get; set; } = string.Empty; // MANAGER, FINANCE, PROCUREMENT
        public int ApproverId { get; set; }
        public User Approver { get; set; } = null!;
        
        public string Decision { get; set; } = "PENDING"; // PENDING, APPROVED, REJECTED
        public string? Comments { get; set; }
        public DateTime? DecisionDate { get; set; }
    }

    public class AssetMovementRequest : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [ConcurrencyCheck]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        public int Quantity { get; set; }

        public int SourceBranchId { get; set; }
        public int TargetBranchId { get; set; }
        public int? TargetDepartmentId { get; set; }
        public int? TargetEmployeeId { get; set; }

        public string Status { get; set; } = "REQUESTED"; // REQUESTED, APPROVED, DISPATCHED, RECEIVED, LOST_RISK
        public string Reason { get; set; } = string.Empty;

        // Transfer origin tracking
        public string TransferType { get; set; } = "ADMIN_ALLOCATION"; // ADMIN_ALLOCATION, BRANCH_REQUEST
        public int? AssetRequestItemId { get; set; }
        public AssetRequestItem? AssetRequestItem { get; set; }

        public DateTime? DispatchDate { get; set; }
        public DateTime? ReceivedDate { get; set; }

        public int RequestedById { get; set; }
        public User RequestedBy { get; set; } = null!;

        public ICollection<AssetUnit> AssetUnits { get; set; } = new List<AssetUnit>();

        // Condition images uploaded at the time of transfer
        public ICollection<AssetTransferImage> TransferImages { get; set; } = new List<AssetTransferImage>();
    }

    /// <summary>
    /// Stores image URLs documenting the physical condition of assets at the time of transfer.
    /// Maximum 5 images per AssetMovementRequest.
    /// </summary>
    public class AssetTransferImage : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int? AssetMovementRequestId { get; set; }
        public AssetMovementRequest? AssetMovementRequest { get; set; }

        public int? AssetUnitId { get; set; }
        public AssetUnit? AssetUnit { get; set; }

        public int? RentalAgreementId { get; set; }
        public RentalAgreement? RentalAgreement { get; set; }

        [MaxLength(500)]
        public string ImageUrl { get; set; } = string.Empty; // Relative URL, e.g. /uploads/transfer-images/abc.jpg

        public string? Caption { get; set; } // Optional note about the image (e.g. "scratch on lid")

        public int UploadedById { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }

    public class AssetInsurancePolicy : BaseEntity
    {
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string? InsuranceProvider { get; set; }
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }
        
        public DateTime ArchivedAt { get; set; } = DateTime.UtcNow;
        public string? Remarks { get; set; }
    }

    public class AssetWarrantyPolicy : BaseEntity
    {
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string? WarrantyProvider { get; set; }
        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }

        public DateTime ArchivedAt { get; set; } = DateTime.UtcNow;
        public string? Remarks { get; set; }
    }

    /// <summary>
    /// Branch-initiated request to extend a rental agreement.
    /// Admin reviews, confirms payment received, then approves which extends the rental end date.
    /// </summary>
    public class RentalExtensionRequest : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [MaxLength(30)]
        public string RequestNumber { get; set; } = string.Empty; // RER-XXXXXX

        public int RentalAgreementId { get; set; }
        public RentalAgreement RentalAgreement { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int RequestedById { get; set; }
        public User RequestedBy { get; set; } = null!;

        // Current rental end date at time of request
        public DateTime CurrentRentalEndDate { get; set; }

        // Requested new end date
        public DateTime RequestedNewEndDate { get; set; }

        // Extension amount (monthly rate × extension months)
        public decimal ExtensionAmount { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        // Status: SUBMITTED, APPROVED, REJECTED
        [MaxLength(30)]
        public string Status { get; set; } = "SUBMITTED";

        // Admin review
        public int? ReviewedById { get; set; }
        public User? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        [MaxLength(500)]
        public string? ReviewRemarks { get; set; }
    }

    /// <summary>
    /// Branch-initiated request to extend insurance coverage on a specific AssetUnit.
    /// Admin reviews, confirms payment received, then approves which updates the AssetUnit.
    /// </summary>
    public class InsuranceExtensionRequest : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [MaxLength(30)]
        public string RequestNumber { get; set; } = string.Empty; // IER-XXXXXX

        public int AssetUnitId { get; set; }
        public AssetUnit AssetUnit { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int RequestedById { get; set; }
        public User RequestedBy { get; set; } = null!;

        // Snapshot of current policy at time of request
        public DateTime? CurrentInsuranceEndDate { get; set; }
        [MaxLength(100)]
        public string? CurrentPolicyNumber { get; set; }

        // Requested extension details
        public DateTime RequestedNewEndDate { get; set; }
        [MaxLength(100)]
        public string? NewPolicyNumber { get; set; }
        [MaxLength(150)]
        public string? InsuranceProvider { get; set; }
        public decimal? PremiumAmount { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        // Status: SUBMITTED, APPROVED, REJECTED
        [MaxLength(30)]
        public string Status { get; set; } = "SUBMITTED";

        // Admin review
        public int? ReviewedById { get; set; }
        public User? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        [MaxLength(500)]
        public string? ReviewRemarks { get; set; }
    }
}
