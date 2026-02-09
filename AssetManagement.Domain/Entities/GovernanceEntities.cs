using System;
using System.Collections.Generic;

namespace AssetManagement.Domain.Entities
{
    public class InsurancePolicy : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string PolicyNumber { get; set; } = string.Empty;
        public string Carrier { get; set; } = string.Empty;
        public decimal CoverageLimit { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<Asset> InsuredAssets { get; set; } = new List<Asset>();
    }

    public class AssetAlert : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public string AlertType { get; set; } = string.Empty; // WARRANTY, COMPLIANCE, MOVEMENT, HOARDING, REPLACEMENT
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Severity { get; set; } = "Low"; // Low, Medium, High, Critical
        public bool IsResolved { get; set; }
        public DateTime? ResolvedAt { get; set; }
    }

    public class HandoverDocument : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public string DocumentUrl { get; set; } = string.Empty;
        public string DigitalSignatureThumbprint { get; set; } = string.Empty;
        public DateTime SignedAt { get; set; }
    }
}
