using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class Customer : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company? Company { get; set; }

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
        public Customer? Customer { get; set; }

        [Required]
        [MaxLength(50)]
        public string VehicleNumber { get; set; } = string.Empty; // Plate Number
        
        [MaxLength(100)]
        public string Model { get; set; } = string.Empty; 
        
        public string? ChassisNumber { get; set; }
        public string? EngineNumber { get; set; }

        public ICollection<ServiceJob> ServiceHistory { get; set; } = new List<ServiceJob>();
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
        public Company? Company { get; set; }

        [Required]
        [MaxLength(50)]
        public string InvoiceNumber { get; set; } = string.Empty;
        
        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public int BranchId { get; set; } // Track where the sale happened
        public Branch? Branch { get; set; }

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
        public SalesInvoice? SalesInvoice { get; set; }

        public int AssetMasterId { get; set; }
        public AssetMaster? AssetMaster { get; set; }

        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; } 
        public decimal CostAtSale { get; set; } // Financial Snapshot for Gross Profit reporting
        public decimal TotalLineAmount { get; set; }
        
        public bool IsServicePart { get; set; }
        public int? ServiceJobId { get; set; } // Updated reference
    }

    // StockTransaction moved to StockTransaction.cs

    public enum ServiceJobStatus
    {
        Requested,
        Received,
        Inspecting,
        DecisionPending,
        Approved,
        Rejected,
        Replaced,
        Scrapped,
        Returned,
        Completed // For legacy support
    }

    public enum ClaimType
    {
        Inspection,
        Warranty,
        Insurance,
        Paid
    }

    public enum FailureCategory
    {
        WearAndTear,
        ManufacturingDefect,
        AccidentalDamage,
        SoftwareIssue,
        ElectricalFailure,
        Other
    }

    public class ServiceJob : BaseEntity 
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        [Required]
        [MaxLength(20)]
        public string ProtocolNumber { get; set; } = string.Empty; // Auto-generated: SJ-0001
        
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;

        public int? VehicleId { get; set; }
        public Vehicle Vehicle { get; set; } = null!;

        public int? AssetId { get; set; } // The serialized asset being serviced
        public Asset? Asset { get; set; }

        [Required]
        public string Complaint { get; set; } = string.Empty;
        
        public FailureCategory FailureCategory { get; set; }

        [MaxLength(200)]
        public string PhysicalCondition { get; set; } = string.Empty;

        public ClaimType ClaimType { get; set; }

        public string? Diagnosis { get; set; }
        public string? WorkDone { get; set; }
        
        public DateTime ReportedDate { get; set; }
        public DateTime? ClosedDate { get; set; }

        public ServiceJobStatus Status { get; set; } = ServiceJobStatus.Requested;
        
        // Extended Workflow Fields
        public string? InspectionNotes { get; set; }
        public string? RootCause { get; set; }
        
        [MaxLength(20)]
        public string? Decision { get; set; } // Pending | Approved | Rejected | Replaced | Scrapped
        public string? DecisionRemarks { get; set; }
        public DateTime? DecisionDate { get; set; }
        
        public int? ReplacementAssetId { get; set; }
        public Asset? ReplacementAsset { get; set; }

        public bool IsLockedForService { get; set; }
        
        // Costs & Timeline
        public decimal LaborCharges { get; set; }
        public decimal PartsTotal { get; set; }
        
        public DateTime? PromisedDate { get; set; }
        public DateTime? CompletedDate { get; set; }

        public int? TechnicianId { get; set; }

        public ICollection<ServiceJobItem> UsedParts { get; set; } = new List<ServiceJobItem>();
        public ICollection<StockTransaction> PartTransactions { get; set; } = new List<StockTransaction>();
        public ICollection<ServiceJobLog> Logs { get; set; } = new List<ServiceJobLog>();

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public string? VehicleNumberInput { get; set; }

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public string? VehicleModelInput { get; set; }
    }

    public class ServiceJobLog : BaseEntity
    {
        public int ServiceJobId { get; set; }
        public ServiceJob ServiceJob { get; set; } = null!;

        public ServiceJobStatus OldStatus { get; set; }
        public ServiceJobStatus NewStatus { get; set; }

        public string? Remarks { get; set; }
        public DateTime ChangedDate { get; set; } = DateTime.UtcNow;
    }

    public class ServiceJobItem : BaseEntity 
    {
        public int ServiceJobId { get; set; }
        public ServiceJob ServiceJob { get; set; } = null!;

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal CostAtUsage { get; set; } 
    }

    public class WarrantyClaim : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int OriginalInvoiceId { get; set; }
        public SalesInvoice OriginalInvoice { get; set; } = null!;

        public int AssetMasterId { get; set; } // Which asset is being claimed
        public AssetMaster AssetMaster { get; set; } = null!;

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
