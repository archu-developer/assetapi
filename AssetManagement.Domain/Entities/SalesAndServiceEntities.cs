using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class Customer : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(50)]
        public string? TaxId { get; set; }
        
        public string? BillingAddress { get; set; }
        
        [MaxLength(100)]
        public string? ContactPerson { get; set; }
        
        [MaxLength(200)]
        public string? Email { get; set; }
        
        [MaxLength(50)]
        public string? Phone { get; set; }

        public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
        public ICollection<SalesInvoice> Invoices { get; set; } = new List<SalesInvoice>();
    }

    public class Vehicle : BaseEntity
    {
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string VehicleNumber { get; set; } = string.Empty; // Plate Number
        
        [MaxLength(100)]
        public string Model { get; set; } = string.Empty; 
        
        public string? ChassisNumber { get; set; }
        public string? EngineNumber { get; set; }

        public ICollection<ServiceJobCard> ServiceHistory { get; set; } = new List<ServiceJobCard>();
    }

    public enum InvoiceStatus
    {
        Draft,
        Paid,
        PartiallyPaid,
        Cancelled,
        Refunded
    }

    public class SalesInvoice : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string InvoiceNumber { get; set; } = string.Empty;
        
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;

        public int BranchId { get; set; } // Track where the sale happened
        public Branch Branch { get; set; } = null!;

        public DateTime InvoiceDate { get; set; }
        
        public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
        
        public decimal TotalAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        
        public DateTime? ReservationExpiryDate { get; set; }
        public string? Notes { get; set; }

        public ICollection<SalesInvoiceItem> LineItems { get; set; } = new List<SalesInvoiceItem>();
        public ICollection<StockTransaction> Transactions { get; set; } = new List<StockTransaction>();
    }

    public class SalesInvoiceItem : BaseEntity
    {
        public int SalesInvoiceId { get; set; }
        public SalesInvoice SalesInvoice { get; set; } = null!;

        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;

        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; } 
        public decimal CostAtSale { get; set; } // Financial Snapshot for Gross Profit reporting
        public decimal TotalLineAmount { get; set; }
        
        public bool IsServicePart { get; set; }
        public int? ServiceJobCardId { get; set; }
    }

    public enum TransactionType 
    { 
        StockPurchaseIncoming, // Increase Qty, Recalculate WAC
        SalesCustomerOutgoing, // Decrease Qty, Snapshot WAC to CostAtSale
        ServiceUsageOutgoing, // Decrease Qty, Snapshot WAC
        WarrantyReturnIncoming, // Increase Defective Qty, DO NOT Recalculate WAC
        BranchTransferOutgoing, // Decrease Source Qty, DO NOT Recalculate WAC
        BranchTransferIncoming, // Increase Target Qty, DO NOT Recalculate WAC
        StockAdjustmentPositive, // Manual Correction (In)
        StockAdjustmentNegative, // Manual Correction (Out)
        OpeningBalance // Migration/Initial Setup
    }

    public class StockTransaction : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;

        public int? SalesInvoiceId { get; set; }
        public SalesInvoice? SalesInvoice { get; set; }

        public int? ServiceJobCardId { get; set; }
        public ServiceJobCard? ServiceJobCard { get; set; }

        public int Quantity { get; set; } // Auditable signed quantity
        public TransactionType Type { get; set; }
        
        public DateTime TransactionDate { get; set; }
        public string? Remarks { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;
    }

    public enum JobStatus { Reported, InProgress, AwaitingParts, Completed, Delivered, Cancelled }

    public class ServiceJobCard : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;

        public int VehicleId { get; set; }
        public Vehicle Vehicle { get; set; } = null!;

        [Required]
        public string Complaint { get; set; } = string.Empty;
        
        public string? Diagnosis { get; set; }
        public string? WorkDone { get; set; }
        
        public DateTime ReportedDate { get; set; }
        public JobStatus Status { get; set; } = JobStatus.Reported;
        
        public decimal LaborCharges { get; set; }
        public decimal PartsTotal { get; set; }
        
        public DateTime? PromisedDate { get; set; }
        public DateTime? CompletedDate { get; set; }

        public ICollection<JobCardPart> UsedParts { get; set; } = new List<JobCardPart>();
        public ICollection<StockTransaction> PartTransactions { get; set; } = new List<StockTransaction>();
    }

    public class JobCardPart : BaseEntity
    {
        public int ServiceJobCardId { get; set; }
        public ServiceJobCard ServiceJobCard { get; set; } = null!;

        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;

        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal CostAtUsage { get; set; } // Financial Snapshot
    }

    public class WarrantyClaim : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int OriginalInvoiceId { get; set; }
        public SalesInvoice OriginalInvoice { get; set; } = null!;

        public int PartMasterId { get; set; } // Which part is being claimed
        public PartMaster PartMaster { get; set; } = null!;

        public int Quantity { get; set; }

        public DateTime ClaimDate { get; set; }
        public string FailureReason { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected, Completed
    }

    public class Settlement : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int SalesInvoiceId { get; set; }
        public SalesInvoice SalesInvoice { get; set; } = null!;

        public decimal AmountPaid { get; set; }
        public string PaymentMethod { get; set; } = "Cash"; 
        public string ReferenceNumber { get; set; } = string.Empty;
        
        public DateTime PaymentDate { get; set; }
    }
}
