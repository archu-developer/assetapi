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
    }
}
