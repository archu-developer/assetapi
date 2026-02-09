using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class BranchStock : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        // Quantity Buckets
        public int AvailableQuantity { get; set; } 
        public int ReservedQuantity { get; set; }
        public int DefectiveQuantity { get; set; }
        public int MinimumStockLevel { get; set; }

        public DateTime? EarliestReservationExpiry { get; set; } // Flag for background worker cleanup
        
        public string? Location { get; set; } // Aisle/Shelf
        public string? SubLocation { get; set; } // Bin Number

        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}
