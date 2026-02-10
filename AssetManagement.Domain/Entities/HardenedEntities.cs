using System;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    // --- Phase 1: Responsibility Ledger (Single Source of Truth for Part Status) ---

    /// <summary>
    /// Operational state of a spare part - where it physically is and who is responsible.
    /// This is the SINGLE SOURCE OF TRUTH for part location and status.
    /// Part.Status should be DERIVED from this table, never stored directly.
    /// </summary>
    public enum ResponsibilityType
    {
        Warehouse,          // In company warehouse (available for dispatch)
        Reserved,           // Reserved for specific client dispatch
        InTransit,          // Being moved between locations
        Vehicle,            // Deployed at vehicle/client location (operational)
        VendorService,      // At vendor for repair/warranty service
        Refurbishment,      // Being refurbished/cleaned for reuse
        Lost,               // Lost or stolen
        WrittenOff          // Permanently removed from inventory
    }

    public class InventoryResponsibilityRecord : BaseEntity
    {
        /// <summary>
        /// Concurrency control - prevents lost updates
        /// </summary>
        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;

        // Tenant Isolation
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        // Part Reference
        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;

        /// <summary>
        /// Current operational state of the part
        /// </summary>
        public ResponsibilityType Type { get; set; }

        // Operational Location (where the part physically is)
        public int? BranchId { get; set; }
        public Branch? Branch { get; set; }

        public int? VehicleId { get; set; }
        // public Vehicle? Vehicle { get; set; } // Assuming Vehicle entity or simpler ID ref

        public int? SupplierId { get; set; }
        public Supplier? Supplier { get; set; }

        // Lifecycle Tracking
        /// <summary>
        /// When this responsibility period started
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// When this responsibility period ended.
        /// NULL = currently active record.
        /// INVARIANT: Only ONE record per part can have EndDate = NULL
        /// </summary>
        public DateTime? EndDate { get; set; }

        // Audit Trail
        public string? Notes { get; set; }
        
        public int RecordedById { get; set; }
        public User RecordedBy { get; set; } = null!;

        /// <summary>
        /// Checks if this is the currently active responsibility record
        /// </summary>
        public bool IsActive => EndDate == null;
    }

    // --- Phase 2: Reservation & specifications ---

    public class PartReservation : BaseEntity
    {
        public int SalesInvoiceId { get; set; }
        // public SalesInvoice SalesInvoice { get; set; } = null!;

        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;
        
        public DateTime ReservedAt { get; set; }
        public DateTime ReservedUntil { get; set; } // Auto-expire
        
        public int AllocationPriority { get; set; }
        public bool IsFulfilled { get; set; }
    }

    public class PartSpecification
    {
        // Value Object for JSON storage, not an Entity
        public string Material { get; set; } = string.Empty;
        public string Dimensions { get; set; } = string.Empty;
        public string Weight { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
    }

    // --- Phase 3: Agreement Hardening ---

    public class InvoiceLineRevision : BaseEntity
    {
        public int InvoiceLineId { get; set; }
        // public InvoiceLine InvoiceLine { get; set; } = null!;

        public decimal NewUnitPrice { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class JobClosure : BaseEntity
    {
        public int JobCardId { get; set; }
        // public JobCard JobCard { get; set; } = null!;
        
        public decimal FinalBillingAmount { get; set; }
        public decimal UnrecoveredPartCost { get; set; }
        public decimal DamagePenalties { get; set; }
        public decimal SecurityDepositRefund { get; set; }
        
        public bool IsSettled { get; set; }
        public DateTime SettlementDate { get; set; }
    }

    // --- Phase 4: Production Controls ---

    public class BillingSuspension : BaseEntity
    {
        public int PartTransactionId { get; set; }
        // public PartTransaction PartTransaction { get; set; } = null!;

        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        
        public int ApprovedByUserId { get; set; }
    }

    public enum DispatchStatus
    {
        Prepared,
        Shipped,
        Delivered,
        Acknowledged, // Billing Start
        Rejected
    }

    public class PartDispatch : BaseEntity
    {
        public int SalesInvoiceId { get; set; }
        public int PartMasterId { get; set; }
        public int ReservationId { get; set; }
        public PartReservation Reservation { get; set; } = null!;
        
        public DispatchStatus Status { get; set; }
        
        public DateTime? ShippedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public DateTime? AcknowledgedDate { get; set; }
        
        public string? CourierTrackingId { get; set; }
        public string? VerifiedSpecsJson { get; set; } // Audit snapshot
    }

    public enum PeriodStatus { Open, SoftClosed, HardClosed, Audited }

    public class FinancialPeriod : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
        
        public int Year { get; set; }
        public int Month { get; set; }
        
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        
        public PeriodStatus Status { get; set; } = PeriodStatus.Open;
        
        public DateTime? ClosedDate { get; set; }
        public int? ClosedById { get; set; }
        public User? ClosedBy { get; set; }
    }
}
