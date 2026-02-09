using System;

namespace AssetManagement.Domain.Entities
{
    public enum AllocationType
    {
        Temporary,
        Permanent
    }

    public enum ReturnStatus
    {
        Pending,
        Returned,
        Damaged
    }

    public class PartAllocation : BaseEntity
    {
        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;
        
        public int UserId { get; set; } // Allocate To
        public User User { get; set; } = null!;
        
        public DateTime AllocationDate { get; set; }
        public DateTime? ReturnDate { get; set; } // Expected or Actual
        public AllocationType Type { get; set; }
        
        public string Purpose { get; set; } = string.Empty;
        
        public bool IsReturned { get; set; } = false;
        public DateTime? ActualReturnDate { get; set; }
        public string ReturnRemarks { get; set; } = string.Empty;
    }

    public enum TransferStatus
    {
        Pending,
        Approved,
        Rejected,
        Completed
    }

    public class PartTransfer : BaseEntity
    {
        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;
        
        public int SourceBranchId { get; set; }
        public Branch SourceBranch { get; set; } = null!;
        
        public int DestinationBranchId { get; set; }
        public Branch DestinationBranch { get; set; } = null!;
        
        public DateTime TransferDate { get; set; }
        public TransferStatus Status { get; set; }
        
        public string Reason { get; set; } = string.Empty;
        public string? AdminRemarks { get; set; }
    }
}
