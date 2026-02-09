using System;

namespace AssetManagement.Domain.Entities
{
    public class ApprovalRule : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string RuleName { get; set; } = string.Empty;
        public decimal MinAmount { get; set; }
        public decimal MaxAmount { get; set; }
        public int? CategoryId { get; set; }
        public AssetCategory? Category { get; set; }
        
        public int RequiredRoleId { get; set; }
        public Role RequiredRole { get; set; } = null!;
        
        public int SequenceOrder { get; set; } // Sequence in the approval chain
        public bool IsActive { get; set; } = true;
    }
}
