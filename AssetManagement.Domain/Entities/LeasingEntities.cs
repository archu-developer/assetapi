using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class Client : BaseEntity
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

        public ICollection<ClientSite> Sites { get; set; } = new List<ClientSite>();
        public ICollection<ServiceAgreement> Agreements { get; set; } = new List<ServiceAgreement>();
    }

    public class ClientSite : BaseEntity
    {
        public int ClientId { get; set; }
        public Client Client { get; set; } = null!;

        [Required]
        [MaxLength(200)]
        public string SiteName { get; set; } = string.Empty;
        
        public string? Address { get; set; }
        
        public string? GPSLocation { get; set; }

        public ICollection<Asset> DeployedAssets { get; set; } = new List<Asset>();
    }

    public enum AgreementStatus
    {
        Draft,
        Active,
        Blocked,
        Completed,
        Expired
    }

    public class ServiceAgreement : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string ContractNumber { get; set; } = string.Empty;
        
        public int ClientId { get; set; }
        public Client Client { get; set; } = null!;

        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        
        public AgreementStatus Status { get; set; } = AgreementStatus.Draft;
        
        [MaxLength(50)]
        public string BillingCycle { get; set; } = "Monthly"; // Monthly, Quarterly, Annual
        
        public int SLA_ResponseHours { get; set; }
        public int SLA_ResolutionHours { get; set; }
        
        public decimal BaseRentalRate { get; set; }
        public decimal SecurityDeposit { get; set; }
        
        public string? TermsAndConditions { get; set; }

        public ICollection<AgreementLine> LineItems { get; set; } = new List<AgreementLine>();
        public ICollection<LeaseAllocation> Allocations { get; set; } = new List<LeaseAllocation>();
    }

    public class AgreementLine : BaseEntity
    {
        public int ServiceAgreementId { get; set; }
        public ServiceAgreement ServiceAgreement { get; set; } = null!;

        public int AssetCategoryId { get; set; }
        public AssetCategory Category { get; set; } = null!;

        // Commercial Terms
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string BillingFrequency { get; set; } = "Monthly";

        // Fulfillment Tracking
        public int FulfilledQuantity { get; set; }
        public int ReturnedQuantity { get; set; }

        // Hardening: Specification Enforcement
        public string RequiredSpecsJson { get; set; } = "{}";
        public bool AllowSubstitutes { get; set; }

        public ICollection<AgreementRateRevision> RateRevisions { get; set; } = new List<AgreementRateRevision>();
    }

    public enum AllocationChangeType { Initial, SwapSameSpec, Upgrade, Downgrade, TempSubstitute }

    public class LeaseAllocation : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AgreementLineId { get; set; }
        public AgreementLine AgreementLine { get; set; } = null!;

        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public int? ClientSiteId { get; set; }
        public ClientSite? ClientSite { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
       
        // Delivery Tracking (Phase 2)
        public DateTime? DispatchedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public DateTime? AcknowledgedDate { get; set; } // Billing Trigger
        
        // Billing Control
        public DateTime? BillingStartDate { get; set; }
        public DateTime? BillingEndDate { get; set; }
        public bool IsBillable { get; set; } = true;
        public decimal CurrentRate { get; set; }
        
        public AllocationChangeType ChangeType { get; set; }
        
        public bool IsBillingSuspended { get; set; }
        public DateTime? SuspensionStartDate { get; set; }
        public string? SuspensionReason { get; set; }

        // Return Inspection (Phase 2)
        public DateTime? ReturnedDate { get; set; }
        public AssetCondition? ReturnCondition { get; set; }
        public string? ReturnGrade { get; set; } // A/B/C/D
        public decimal DamagePenalty { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class ServiceTicket : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int ClientId { get; set; }
        public Client Client { get; set; } = null!;

        public int ServiceAgreementId { get; set; }
        public ServiceAgreement ServiceAgreement { get; set; } = null!;

        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        [Required]
        public string IssueDescription { get; set; } = string.Empty;
        
        public DateTime ReportedDate { get; set; }
        public string Severity { get; set; } = "Medium"; // Low, Medium, High, Critical
        public string Status { get; set; } = "Reported"; // Reported, Assigned, InProgress, Repaired, Returned, Closed
        
        public int? TemporaryAssetId { get; set; }
        public Asset? TemporaryAsset { get; set; }

        public DateTime? ResolvedDate { get; set; }
    }

    public class AssetSwapRecord : BaseEntity
    {
        public int ServiceTicketId { get; set; }
        public ServiceTicket Ticket { get; set; } = null!;

        public int OriginalAssetId { get; set; }
        public Asset OriginalAsset { get; set; } = null!;

        public int ReplacementAssetId { get; set; }
        public Asset ReplacementAsset { get; set; } = null!;

        public DateTime SwapDate { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class RefurbishmentRecord : BaseEntity
    {
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public DateTime InspectionDate { get; set; }
        public AssetCondition ConditionAfterReturn { get; set; }
        public string? TechnicianNotes { get; set; }
        public decimal RefurbishmentCost { get; set; }
        
        public bool IsReadyForReuse { get; set; }
    }

    public class LeaseInvoice : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int ServiceAgreementId { get; set; }
        public ServiceAgreement ServiceAgreement { get; set; } = null!;

        public DateTime BillingPeriodStart { get; set; }
        public DateTime BillingPeriodEnd { get; set; }
        
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Draft"; // Draft, Sent, Paid, Overdue

        public ICollection<InvoiceLineItem> LineItems { get; set; } = new List<InvoiceLineItem>();
    }

    public class InvoiceLineItem : BaseEntity
    {
        public int LeaseInvoiceId { get; set; }
        public LeaseInvoice Invoice { get; set; } = null!;

        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = "Rental"; // Rental, DamagePenalty, ReplacementCharge
        public decimal Amount { get; set; }
    }
}
