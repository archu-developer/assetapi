using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    public class AssetDepreciation : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetUnitId { get; set; }
        public AssetUnit AssetUnit { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal PurchaseValue { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ResidualValue { get; set; }

        public int UsefulLifeYears { get; set; }

        [MaxLength(30)]
        public string DepreciationMethod { get; set; } = "StraightLine"; // StraightLine, DecliningBalance

        [Column(TypeName = "decimal(18,2)")]
        public decimal CurrentBookValue { get; set; }

        public DateTime LastCalculatedDate { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal DepreciationRate { get; set; } // Annual rate %

        public string? Notes { get; set; }
    }

    public class AssetAuditRecord : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetUnitId { get; set; }
        public AssetUnit AssetUnit { get; set; } = null!;

        public DateTime AuditDate { get; set; }

        [MaxLength(200)]
        public string VerifiedBy { get; set; } = string.Empty;

        [MaxLength(50)]
        public string ConditionStatus { get; set; } = string.Empty; // Good, Fair, Poor, Damaged, Missing

        public string? Remarks { get; set; }

        public int AuditedById { get; set; }
        public User AuditedBy { get; set; } = null!;
    }
}
