using System;
using System.Collections.Generic;

namespace AssetManagement.Application.DTOs
{
    public class CreateBranchAuditDto
    {
        public string? Notes { get; set; }
        public List<CreateBranchAuditItemDto> Items { get; set; } = new();
    }

    public class CreateBranchAuditItemDto
    {
        public int AssetMasterId { get; set; }
        public int SystemQuantity { get; set; }
        public int ActualQuantity { get; set; }
        public string Condition { get; set; } = "Good";
        public string? Remarks { get; set; }
    }

    public class ReviewBranchAuditDto
    {
        public string Decision { get; set; } = string.Empty;
        public string? ReviewRemarks { get; set; }
    }

    public class BranchAuditDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string AuditedByName { get; set; } = string.Empty;
        public int Month { get; set; }
        public int Year { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewRemarks { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<BranchAuditItemDto> Items { get; set; } = new();
        public int TotalSystemQty { get; set; }
        public int TotalActualQty { get; set; }
        public int DiscrepancyCount { get; set; }
    }

    public class BranchAuditItemDto
    {
        public int Id { get; set; }
        public int AssetMasterId { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public string AssetNumber { get; set; } = string.Empty;
        public int SystemQuantity { get; set; }
        public int ActualQuantity { get; set; }
        public string Condition { get; set; } = string.Empty;
        public string? Remarks { get; set; }
        public int Difference { get; set; }
    }
}
