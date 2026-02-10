using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    // Inventory Ledger - Read Only for Users, Updated only by StockTransaction
    public class BranchStock : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        // Quantity Buckets - STRICT ACCOUNTING
        public int AvailableQuantity { get; set; }  // Sellable
        public int ReservedQuantity { get; set; }   // Locked for Invoice/Job
        public int DefectiveQuantity { get; set; }  // Returns/Damaged

        public int MinimumStockLevel { get; set; } // Per branch override

        // Shelf Location
        public string? Location { get; set; } // Aisle/Shelf
        public string? SubLocation { get; set; } // Bin Number

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;
    }
}
