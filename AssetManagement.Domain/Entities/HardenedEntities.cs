using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    // --- Phase 1: Responsibility Ledger ---

    public enum ResponsibilityType
    {
        CompanyInventory,   // In Warehouse (Available/Stock)
        ReservedForContract,// Soft lock for a specific agreement
        DispatchInTransit,  // Handed to logistics/courier
        ClientActiveLease,  // At client site (Billable state usually)
        ClientUnderService, // At client but broken/ticketed
        VendorService,      // RMA / Warranty with Vendor
        Refurbishment,      // Internal repair/QA
        WrittenOff          // Retired/lost
    }

    public class AssetResponsibilityRecord : BaseEntity
    {
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        // Contexts - The "Why" and "Where"
        public int? ServiceAgreementId { get; set; }
        public ServiceAgreement? ServiceAgreement { get; set; }

        public int? ClientId { get; set; }
        public Client? Client { get; set; }

        public int? SiteId { get; set; } // For physical location tracking
        
        public ResponsibilityType Type { get; set; }
        
        // Ownership
        public int? FinancialLiabilityOwnerId { get; set; } // Who pays if lost?
        public int? PhysicalCustodianId { get; set; } // Who physically has it?

        // Validity Period
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool IsCurrent { get; set; }

        public string TriggerEvent { get; set; } = string.Empty; // e.g., "DISPATCH_ORD_001"

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;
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
        public string Name { get; set; } = string.Empty; // "Jan-2026"
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public PeriodStatus Status { get; set; }
    }
}
