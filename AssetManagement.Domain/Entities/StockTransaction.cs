using System;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public enum TransactionType 
    { 
        OpeningBalance = 1,
        Purchase = 2,           // In (+Available, Re-calc WAC)
        Sale = 3,               // Out (-Reserved)
        ServiceConsumption = 4, // Out (-Available or -Reserved)
        TransferOut = 5,        // Out (-Available, -> Transit)
        TransferIn = 6,         // In (+Available)
        Return = 7,             // In (+Defective usually)
        WriteOff = 8,           // Out (-Defective or -Available)
        Adjustment = 9          // Correction (+/- Any)
    }

    public class StockTransaction : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        // Reference Links (Polymorphic-ish)
        public int? SalesInvoiceId { get; set; }
        public SalesInvoice? SalesInvoice { get; set; }

        public int? ServiceJobId { get; set; }
        public ServiceJob? ServiceJob { get; set; }
        
        // Purchase Reference? (Maybe just a string or ref to Procurement entity if kept)
        public int? PurchaseId { get; set; } 

        public int Quantity { get; set; } // Signed check (Negative for Out, Positive for In usually handled by Type logic, but stored absolute or signed?) 
                                          // Convention: Store ABSOLUTE quantity here, logic depends on Type. 
                                          // OR Store Signed. 
                                          // Let's stick to Requirements: "Single Source of Truth". 
                                          // Best practice: Store Delta (+/-). 
        public int DeltaQuantity { get; set; } 

        public TransactionType Type { get; set; }
        
        public DateTime TransactionDate { get; set; }
        public string? Remarks { get; set; }

        // Financial Snapshot for Audit
        public decimal UnitCost { get; set; } // WAC at moment of transaction
        public decimal UnitPrice { get; set; } // Selling Price (if applicable)

        public int CreatedById { get; set; }
        // public User CreatedBy { get; set; } // Navigation often causes cycles, keep ID
    }
}
