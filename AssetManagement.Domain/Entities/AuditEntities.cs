using System;
using System.Collections.Generic;

namespace AssetManagement.Domain.Entities
{
    public class AuditCycle : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string Name { get; set; } = string.Empty; 
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = "Planned"; 
        
        public int? TargetBranchId { get; set; }
        public Branch? TargetBranch { get; set; }

        public ICollection<AuditVerification> Verifications { get; set; } = new List<AuditVerification>();
    }

    public class AuditVerification : BaseEntity
    {
        public int AuditCycleId { get; set; }
        public AuditCycle AuditCycle { get; set; } = null!;

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        public int AuditorId { get; set; }
        public User Auditor { get; set; } = null!;

        public DateTime VerificationDate { get; set; }
        
        public int ExpectedQuantity { get; set; }
        public int FoundQuantity { get; set; }
        
        public string? PhotoProofUrl { get; set; }
        public string? GPSLocation { get; set; }
        
        public string? DiscrepancyNotes { get; set; }
        public bool IsResolved { get; set; }
        public string? ResolutionNotes { get; set; }
    }
}
