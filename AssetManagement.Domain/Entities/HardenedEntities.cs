using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    // --- Phase 1: Responsibility Ledger (Single Source of Truth for Asset Status) ---

    /// <summary>
    /// Operational state of an asset - where it physically is and who is responsible.
    /// This is the SINGLE SOURCE OF TRUTH for asset location and status.
    /// Asset.Status should be DERIVED from this table, never stored directly.
    /// </summary>
    public enum ResponsibilityType
    {
        Warehouse,          // In company warehouse (available for dispatch)
        Reserved,           // Reserved for specific client dispatch
        InTransit,          // Being moved between locations
        ClientSite,         // Deployed at client location (operational)
        VendorService,      // At vendor for repair/warranty service
        Refurbishment,      // Being refurbished/cleaned for reuse
        Lost,               // Lost or stolen
        WrittenOff          // Permanently removed from inventory
    }

    public class AssetResponsibilityRecord : BaseEntity
    {
        /// <summary>
        /// Concurrency control - prevents lost updates
        /// </summary>
        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;

        // Tenant Isolation
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        // Asset Reference
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        /// <summary>
        /// Current operational state of the asset
        /// </summary>
        public ResponsibilityType Type { get; set; }

        // Operational Location (where the asset physically is)
        public int? BranchId { get; set; }
        public Branch? Branch { get; set; }

        public int? ClientSiteId { get; set; }
        public ClientSite? ClientSite { get; set; }

        public int? VendorId { get; set; }
        public Vendor? Vendor { get; set; }

        // Lifecycle Tracking
        /// <summary>
        /// When this responsibility period started
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// When this responsibility period ended.
        /// NULL = currently active record.
        /// INVARIANT: Only ONE record per asset can have EndDate = NULL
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

    public class AssetReservation : BaseEntity
    {
        public int ServiceAgreementId { get; set; }
        public ServiceAgreement ServiceAgreement { get; set; } = null!;

        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;
        
        public DateTime ReservedAt { get; set; }
        public DateTime ReservedUntil { get; set; } // Auto-expire
        
        public int AllocationPriority { get; set; }
        public bool IsFulfilled { get; set; }
    }

    public class AssetSpecification
    {
        // Value Object for JSON storage, not an Entity
        public string Processor { get; set; } = string.Empty;
        public string Ram { get; set; } = string.Empty;
        public string Storage { get; set; } = string.Empty;
        public string ScreenSize { get; set; } = string.Empty;
    }

    // --- Phase 3: Agreement Hardening ---

    public class AgreementRateRevision : BaseEntity
    {
        public int AgreementLineId { get; set; }
        public AgreementLine AgreementLine { get; set; } = null!;

        public decimal NewUnitPrice { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class AgreementClosure : BaseEntity
    {
        public int ServiceAgreementId { get; set; }
        public ServiceAgreement ServiceAgreement { get; set; } = null!;
        
        public decimal FinalBillingAmount { get; set; }
        public decimal UnrecoveredAssetCost { get; set; }
        public decimal DamagePenalties { get; set; }
        public decimal SecurityDepositRefund { get; set; }
        
        public bool IsSettled { get; set; }
        public DateTime SettlementDate { get; set; }
    }

    // --- Phase 4: Production Controls ---

    public class BillingSuspension : BaseEntity
    {
        public int LeaseAllocationId { get; set; }
        public LeaseAllocation LeaseAllocation { get; set; } = null!;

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

    public class AssetDispatch : BaseEntity
    {
        public int ServiceAgreementId { get; set; }
        public int AssetId { get; set; }
        public int ReservationId { get; set; }
        public AssetReservation Reservation { get; set; } = null!;
        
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
