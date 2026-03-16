using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    public class AssetMaster : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string AssetNumber { get; set; } = string.Empty; // Unique SKU

        [Required]
        [MaxLength(200)]
        public string AssetName { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string? ModelNumber { get; set; }

        [MaxLength(100)]
        public string? Brand { get; set; }

        public int? DefaultWarrantyPeriodMonths { get; set; }

        public int? DefaultInsurancePeriodMonths { get; set; }

        [MaxLength(30)]
        public string? DepreciationMethod { get; set; }

        // CSV or JSON of compatible models e.g. "Pulsar 150, Avenger 220"
        public string CompatibleModels { get; set; } = string.Empty; 

        // Pricing & Costing
        [Column(TypeName = "decimal(18,2)")]
        public decimal SellingPrice { get; set; } // MRP

        [Column(TypeName = "decimal(18,4)")]
        public decimal WeightedAverageCost { get; set; } // WAC - Recalculated on Purchase

        // Inventory Control
        public int MinimumStockLevel { get; set; } // Reorder point
        public bool IsActive { get; set; } = true;

        public int CategoryId { get; set; }
        public AssetCategory Category { get; set; } = null!;

        public int? PreferredSupplierId { get; set; }
        public Supplier? PreferredSupplier { get; set; }

        public string? ImageUrl { get; set; }

        // Navigations
        public ICollection<BranchStock> BranchStocks { get; set; } = new List<BranchStock>();
    }
}
