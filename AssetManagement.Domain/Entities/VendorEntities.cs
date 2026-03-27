using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    public class Vendor : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Required][MaxLength(200)]
        public string VendorName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string VendorCategory { get; set; } = string.Empty; // Electronics, Furniture, Maintenance, etc.

        [MaxLength(150)]
        public string ContactPerson { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? GSTNumber { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Active"; // Active, Inactive

        public ICollection<VendorContract> Contracts { get; set; } = new List<VendorContract>();
        public ICollection<AssetProcurement> Procurements { get; set; } = new List<AssetProcurement>();
        public ICollection<AMCContract> AMCContracts { get; set; } = new List<AMCContract>();
        public ICollection<PreventiveMaintenanceSchedule> MaintenanceSchedules { get; set; } = new List<PreventiveMaintenanceSchedule>();
        public ICollection<MaintenanceHistory> MaintenanceHistories { get; set; } = new List<MaintenanceHistory>();
        public ICollection<VendorAsset> VendorAssets { get; set; } = new List<VendorAsset>();
    }

    public class VendorAsset : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal? UnitPrice { get; set; }

        public string? Notes { get; set; }
    }

    public class VendorContract : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;

        [Required][MaxLength(200)]
        public string ContractName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string ContractNumber { get; set; } = string.Empty; // VC-XXXXXX

        public DateTime ContractStartDate { get; set; }
        public DateTime ContractEndDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ContractAmount { get; set; }

        [MaxLength(30)]
        public string BillingCycle { get; set; } = string.Empty; // Monthly, Quarterly, HalfYearly, Yearly, Custom

        public int? CustomIntervalDays { get; set; } // Used when BillingCycle = Custom

        [MaxLength(30)]
        public string Status { get; set; } = "Submitted"; // Submitted, Pending, Approved, Rejected, Active, Expired

        public string? Notes { get; set; }

        // Approval
        public int? ReviewedById { get; set; }
        public User? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewRemarks { get; set; }

        public ICollection<VendorContractPaymentSchedule> PaymentSchedules { get; set; } = new List<VendorContractPaymentSchedule>();
    }

    public class VendorContractPaymentSchedule : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int VendorContractId { get; set; }
        public VendorContract VendorContract { get; set; } = null!;

        public DateTime DueDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Paid, Overdue

        public int InstallmentNumber { get; set; }

        public DateTime? PaidDate { get; set; }

        public string? Notes { get; set; }
    }

    public class AssetProcurement : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [MaxLength(50)]
        public string ProcurementNumber { get; set; } = string.Empty; // PROC-XXXXXX

        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;

        public int AssetMasterId { get; set; }
        public AssetMaster AssetMaster { get; set; } = null!;

        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [MaxLength(30)]
        public string PaymentStatus { get; set; } = "PendingPayment"; // FullyPaid, PartiallyPaid, OnHold, PendingPayment

        [Column(TypeName = "decimal(18,2)")]
        public decimal PaidAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal RemainingAmount { get; set; }

        public DateTime PurchaseDate { get; set; }

        [MaxLength(100)]
        public string InvoiceNumber { get; set; } = string.Empty;

        public string? Notes { get; set; }

        public int ProcuredById { get; set; }
        public User ProcuredBy { get; set; } = null!;

        [MaxLength(20)]
        public string DeliveryStatus { get; set; } = "Pending"; // Pending, Received

        public ICollection<ProcurementPaymentHistory> PaymentHistories { get; set; } = new List<ProcurementPaymentHistory>();
        public ICollection<ProcurementPaymentSchedule> PaymentSchedules { get; set; } = new List<ProcurementPaymentSchedule>();
    }

    public class ProcurementPaymentSchedule : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int ProcurementId { get; set; }
        public AssetProcurement Procurement { get; set; } = null!;

        public DateTime DueDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Paid, Overdue

        public string? Notes { get; set; }

        public int InstallmentNumber { get; set; }

        public DateTime? PaidDate { get; set; }
    }

    public class ProcurementPaymentHistory : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int ProcurementId { get; set; }
        public AssetProcurement Procurement { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountPaid { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPaidAfter { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal RemainingAfter { get; set; }

        [MaxLength(30)]
        public string PaymentStatus { get; set; } = string.Empty;

        public string? Notes { get; set; }

        public int RecordedByUserId { get; set; }
        public User? RecordedBy { get; set; }
    }

    public class AMCContract : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [MaxLength(50)]
        public string AMCNumber { get; set; } = string.Empty; // AMC-XXXXXX

        public int AssetUnitId { get; set; }
        public AssetUnit AssetUnit { get; set; } = null!;

        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;

        public DateTime AMCStartDate { get; set; }
        public DateTime AMCEndDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal AMCAmount { get; set; }

        [MaxLength(30)]
        public string BillingCycle { get; set; } = "Yearly"; // Monthly, Quarterly, HalfYearly, Yearly

        [MaxLength(500)]
        public string? ContractDocument { get; set; } // File URL

        [MaxLength(30)]
        public string Status { get; set; } = "Active"; // Active, Expired, Cancelled

        public string? Notes { get; set; }

        public ICollection<AmcPaymentSchedule> PaymentSchedules { get; set; } = new List<AmcPaymentSchedule>();
    }

    public class AmcPaymentSchedule : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AMCContractId { get; set; }
        public AMCContract AMCContract { get; set; } = null!;

        public int InstallmentNumber { get; set; }

        public DateTime DueDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Paid, Overdue

        public DateTime? PaidDate { get; set; }

        public string? Notes { get; set; }
    }

    public class PreventiveMaintenanceSchedule : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetUnitId { get; set; }
        public AssetUnit AssetUnit { get; set; } = null!;

        [MaxLength(30)]
        public string MaintenanceFrequency { get; set; } = string.Empty; // Monthly, Every2Months, Every3Months, Every6Months, Yearly, Custom

        public int? CustomIntervalDays { get; set; }

        public DateTime? LastServiceDate { get; set; }
        public DateTime NextServiceDate { get; set; }

        public int? VendorId { get; set; }
        public Vendor? Vendor { get; set; }

        [MaxLength(200)]
        public string? AssignedTechnician { get; set; }

        [MaxLength(30)]
        public string Status { get; set; } = "Upcoming"; // Upcoming, Due, Completed, Overdue

        [Column(TypeName = "decimal(18,2)")]
        public decimal ServiceCost { get; set; } = 0;

        public string? Notes { get; set; }

        public ICollection<MaintenanceBillingSchedule> BillingSchedules { get; set; } = new List<MaintenanceBillingSchedule>();
    }

    public class MaintenanceBillingSchedule : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int MaintenanceScheduleId { get; set; }
        public PreventiveMaintenanceSchedule MaintenanceSchedule { get; set; } = null!;

        public int InstallmentNumber { get; set; }

        public DateTime DueDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Paid, Overdue

        public DateTime? PaidDate { get; set; }

        public string? Notes { get; set; }
    }

    public class MaintenanceHistory : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetUnitId { get; set; }
        public AssetUnit AssetUnit { get; set; } = null!;

        public DateTime ServiceDate { get; set; }

        public int? VendorId { get; set; }
        public Vendor? Vendor { get; set; }

        [MaxLength(200)]
        public string? TechnicianName { get; set; }

        [MaxLength(30)]
        public string ServiceType { get; set; } = "Preventive"; // Preventive, Corrective

        [Column(TypeName = "decimal(18,2)")]
        public decimal Cost { get; set; }

        public string? Remarks { get; set; }

        public int? ScheduleId { get; set; }
        public PreventiveMaintenanceSchedule? Schedule { get; set; }

        public int RecordedById { get; set; }
        public User RecordedBy { get; set; } = null!;
    }

    // ─── Document Management ─────────────────────────────────────────────────
    public class BranchDocument : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        [Required][MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required][MaxLength(500)]
        public string FileUrl { get; set; } = string.Empty;

        [Required][MaxLength(100)]
        public string FileType { get; set; } = string.Empty; // Water Bill, Electricity Bill, Rental Agreement, etc.

        [MaxLength(10)]
        public string FileExtension { get; set; } = string.Empty; // pdf, jpg, png

        public long FileSize { get; set; } // in bytes

        public int? BranchId { get; set; }
        public Branch? Branch { get; set; }

        public int UploadedByUserId { get; set; }
        public User UploadedBy { get; set; } = null!;

        [MaxLength(50)]
        public string RelatedEntityType { get; set; } = "Branch"; // Branch, Procurement, Asset

        public int? RelatedEntityId { get; set; } // ProcurementId or AssetId

        public string? Description { get; set; }
    }

    // ─── Document Type Management ────────────────────────────────────────────
    public class DocumentType : BaseEntity
    {
        public int CompanyId { get; set; }

        [Required][MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool IsSystem { get; set; } = false; // true for default types
    }
}
