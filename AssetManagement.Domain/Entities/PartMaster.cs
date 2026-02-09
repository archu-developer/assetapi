using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class PartMaster : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string PartNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string PartName { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;
        public string CompatibleModel { get; set; } = string.Empty;

        public decimal WeightedAverageCost { get; set; }
        public decimal BaseSellingPrice { get; set; }
        public int WarrantyMonths { get; set; }

        public int CategoryId { get; set; }
        public PartCategory Category { get; set; } = null!;

        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;

        public string? ImageUrl { get; set; }

        // Navigations
        public ICollection<BranchStock> BranchStocks { get; set; } = new List<BranchStock>();
    }
}
