using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class AssetEvent : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;
        
        public string ActionType { get; set; } = string.Empty; // PROCUREMENT, ALLOCATION, MOVEMENT, MAINTENANCE, AUDIT, RETIREMENT
        public string Description { get; set; } = string.Empty;
        
        public string? SourceLocation { get; set; }
        public string? TargetLocation { get; set; }
        
        public string? SourceUser { get; set; }
        public string? TargetUser { get; set; }
        
        public string PerformedBy { get; set; } = string.Empty;
        public string? ApprovedBy { get; set; }
        
        public string DeviceInfo { get; set; } = string.Empty;
        public string IPAddress { get; set; } = string.Empty;
        
        public string? AttachmentUrl { get; set; }
        public string MetadataJson { get; set; } = "{}"; // Store before/after state snapshots
    }

    public class ProcurementRequest : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;

        public string RequestNumber { get; set; } = string.Empty;
        public string ItemDescription { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal EstimatedCost { get; set; }
        
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;
        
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

    public class MovementRequest : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;

        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public int SourceBranchId { get; set; }
        public int TargetBranchId { get; set; }
        public int? TargetDepartmentId { get; set; }
        public int? TargetEmployeeId { get; set; }

        public string Status { get; set; } = "REQUESTED"; // REQUESTED, APPROVED, DISPATCHED, RECEIVED, LOST_RISK
        public string Reason { get; set; } = string.Empty;

        public DateTime? DispatchDate { get; set; }
        public DateTime? ReceivedDate { get; set; }
        
        public int RequestedById { get; set; }
        public User RequestedBy { get; set; } = null!;
    }
}
