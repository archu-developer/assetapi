using System;
using System.Collections.Generic;

namespace AssetManagement.Domain.Entities
{
    public class AuditCycle : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string Name { get; set; } = string.Empty; // e.g., Annual IT Audit 2026
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = "Planned"; // Planned, InProgress, Completed, Archived
        
        public int? TargetBranchId { get; set; }
        public Branch? TargetBranch { get; set; }

        public ICollection<AuditVerification> Verifications { get; set; } = new List<AuditVerification>();
    }

    public class AuditVerification : BaseEntity
    {
        public int AuditCycleId { get; set; }
        public AuditCycle AuditCycle { get; set; } = null!;

        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public int AuditorId { get; set; }
        public User Auditor { get; set; } = null!;

        public DateTime VerificationDate { get; set; }
        public bool IsFound { get; set; }
        public string ConditionAtAudit { get; set; } = string.Empty; // Match AssetCondition enum names
        
        public string? ScannedQRId { get; set; }
        public string? PhotoProofUrl { get; set; }
        public string? GPSLocation { get; set; }
        
        public string? DiscrepancyNotes { get; set; }
        public bool IsResolved { get; set; }
        public string? ResolutionNotes { get; set; }
    }
}
