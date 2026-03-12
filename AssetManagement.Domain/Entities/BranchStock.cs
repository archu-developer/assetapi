using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    // Inventory Ledger - Read Only for Users, Updated only by StockTransaction
    public class BranchStock : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company? Company { get; set; }

        public int AssetMasterId { get; set; }
        public AssetMaster? AssetMaster { get; set; }

        public int BranchId { get; set; }
        public Branch? Branch { get; set; }

        // Quantity Buckets - STRICT ACCOUNTING
        public int AvailableQuantity { get; set; }  // Sellable
        public int ReservedQuantity { get; set; }   // Locked for Invoice/Job
        public int DefectiveQuantity { get; set; }  // Returns/Damaged

        public int MinimumStockLevel { get; set; } // Per branch override

        // Shelf Location
        public string? Location { get; set; } // Aisle/Shelf
        public string? SubLocation { get; set; } // Bin Number

        public byte[] RowVersion { get; set; } = new byte[8];

    }
}
