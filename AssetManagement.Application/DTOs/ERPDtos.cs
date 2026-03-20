using System;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Application.DTOs
{
    // ─── Vendor ───────────────────────────────────────────────────────────────
    public class VendorDto
    {
        public int Id { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public string VendorCategory { get; set; } = string.Empty;
        public string ContactPerson { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string? GSTNumber { get; set; }
        public string Status { get; set; } = "Active";
        public DateTime CreatedAt { get; set; }
    }

    public class CreateVendorDto
    {
        [Required][MaxLength(200)]
        public string VendorName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string VendorCategory { get; set; } = string.Empty;

        [MaxLength(150)]
        public string ContactPerson { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? GSTNumber { get; set; }
    }

    public class UpdateVendorDto
    {
        [Required][MaxLength(200)]
        public string VendorName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string VendorCategory { get; set; } = string.Empty;

        [MaxLength(150)]
        public string ContactPerson { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? GSTNumber { get; set; }
    }

    // ─── VendorContract ───────────────────────────────────────────────────────
    public class VendorContractDto
    {
        public int Id { get; set; }
        public int VendorId { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public string ContractName { get; set; } = string.Empty;
        public string ContractNumber { get; set; } = string.Empty;
        public DateTime ContractStartDate { get; set; }
        public DateTime ContractEndDate { get; set; }
        public decimal ContractAmount { get; set; }
        public string BillingCycle { get; set; } = string.Empty;
        public int? CustomIntervalDays { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewRemarks { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateVendorContractDto
    {
        [Required]
        public int VendorId { get; set; }

        [Required][MaxLength(200)]
        public string ContractName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string ContractNumber { get; set; } = string.Empty;

        [Required]
        public DateTime ContractStartDate { get; set; }

        [Required]
        public DateTime ContractEndDate { get; set; }

        public decimal ContractAmount { get; set; }

        [MaxLength(30)]
        public string BillingCycle { get; set; } = string.Empty;

        public int? CustomIntervalDays { get; set; }
        public string? Notes { get; set; }
    }

    public class ReviewVendorContractDto
    {
        [Required]
        public string Action { get; set; } = string.Empty; // Approved, Rejected

        public string? ReviewRemarks { get; set; }
    }

    public class RejectContractReasonDto
    {
        public string? Reason { get; set; }
    }

    public class VendorContractPaymentScheduleDto
    {
        public int Id { get; set; }
        public int VendorContractId { get; set; }
        public string ContractName { get; set; } = string.Empty;
        public string VendorName { get; set; } = string.Empty;
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime? PaidDate { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class GenerateContractScheduleDto
    {
        [Required]
        public int NumberOfInstallments { get; set; }
    }

    // ─── VendorAsset ──────────────────────────────────────────────────────────
    public class VendorAssetDto
    {
        public int Id { get; set; }
        public int VendorId { get; set; }
        public int AssetMasterId { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public string AssetNumber { get; set; } = string.Empty;
        public decimal? UnitPrice { get; set; }
        public string? Notes { get; set; }
    }

    public class AddVendorAssetDto
    {
        [Required]
        public int AssetMasterId { get; set; }
        public decimal? UnitPrice { get; set; }
        public string? Notes { get; set; }
    }

    // ─── AssetProcurement ─────────────────────────────────────────────────────
    public class AssetProcurementDto
    {
        public int Id { get; set; }
        public string ProcurementNumber { get; set; } = string.Empty;
        public int VendorId { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public int AssetMasterId { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public DateTime PurchaseDate { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string ProcuredByName { get; set; } = string.Empty;
        public string DeliveryStatus { get; set; } = "Pending";
        public DateTime CreatedAt { get; set; }
    }

    public class CreateAssetProcurementDto
    {
        [Required]
        public int VendorId { get; set; }

        [Required]
        public int AssetMasterId { get; set; }

        [Required]
        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }
        public DateTime PurchaseDate { get; set; }

        [MaxLength(100)]
        public string InvoiceNumber { get; set; } = string.Empty;

        public string? Notes { get; set; }
    }

    public class UpdatePaymentDto
    {
        public decimal AdditionalPayment { get; set; }

        [MaxLength(30)]
        public string PaymentStatus { get; set; } = string.Empty;

        public string? Notes { get; set; }
    }

    public class AssetProcurementInvoiceDto
    {
        public int Id { get; set; }
        public string ProcurementNumber { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        // Vendor details
        public string VendorName { get; set; } = string.Empty;
        public string? VendorEmail { get; set; }
        public string? VendorPhone { get; set; }
        public string? VendorAddress { get; set; }
        public string? VendorGST { get; set; }
        // Asset details
        public string AssetName { get; set; } = string.Empty;
        public string? AssetCategory { get; set; }
        // Amounts
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }

    public class ProcurementPaymentHistoryDto
    {
        public int Id { get; set; }
        public int ProcurementId { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal TotalPaidAfter { get; set; }
        public decimal RemainingAfter { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string RecordedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    // ─── AMCContract ──────────────────────────────────────────────────────────
    public class AMCContractDto
    {
        public int Id { get; set; }
        public string AMCNumber { get; set; } = string.Empty;
        public int AssetUnitId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public int VendorId { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public DateTime AMCStartDate { get; set; }
        public DateTime AMCEndDate { get; set; }
        public decimal AMCAmount { get; set; }
        public string BillingCycle { get; set; } = "Yearly";
        public string? ContractDocument { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public int DaysUntilExpiry { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateAMCContractDto
    {
        [Required]
        public int AssetUnitId { get; set; }

        [Required]
        public int VendorId { get; set; }

        [MaxLength(50)]
        public string AMCNumber { get; set; } = string.Empty;

        [Required]
        public DateTime AMCStartDate { get; set; }

        [Required]
        public DateTime AMCEndDate { get; set; }

        public decimal AMCAmount { get; set; }

        [MaxLength(30)]
        public string BillingCycle { get; set; } = "Yearly";

        public string? ContractDocument { get; set; }
        public string? Notes { get; set; }
    }

    public class AmcPaymentScheduleDto
    {
        public int Id { get; set; }
        public int AMCContractId { get; set; }
        public string AMCNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string VendorName { get; set; } = string.Empty;
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime? PaidDate { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ─── PreventiveMaintenanceSchedule ────────────────────────────────────────
    public class PreventiveMaintenanceScheduleDto
    {
        public int Id { get; set; }
        public int AssetUnitId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string MaintenanceFrequency { get; set; } = string.Empty;
        public int? CustomIntervalDays { get; set; }
        public DateTime? LastServiceDate { get; set; }
        public DateTime NextServiceDate { get; set; }
        public int? VendorId { get; set; }
        public string? VendorName { get; set; }
        public string? AssignedTechnician { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal ServiceCost { get; set; }
        public string? Notes { get; set; }
        public int DaysUntilDue { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreatePMScheduleDto
    {
        [Required]
        public int AssetUnitId { get; set; }

        [Required][MaxLength(30)]
        public string MaintenanceFrequency { get; set; } = string.Empty;

        public int? CustomIntervalDays { get; set; }
        public DateTime? LastServiceDate { get; set; }
        public DateTime? NextServiceDate { get; set; }

        public int? VendorId { get; set; }

        [MaxLength(200)]
        public string? AssignedTechnician { get; set; }

        public decimal ServiceCost { get; set; }

        public string? Notes { get; set; }
    }

    public class CompleteMaintenanceDto
    {
        [Required]
        public DateTime ServiceDate { get; set; }

        public int? VendorId { get; set; }

        [MaxLength(200)]
        public string? TechnicianName { get; set; }

        public decimal Cost { get; set; }

        [MaxLength(30)]
        public string ServiceType { get; set; } = "Preventive";

        public string? Remarks { get; set; }
    }

    // ─── MaintenanceHistory ───────────────────────────────────────────────────
    public class MaintenanceHistoryDto
    {
        public int Id { get; set; }
        public int AssetUnitId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public DateTime ServiceDate { get; set; }
        public int? VendorId { get; set; }
        public string? VendorName { get; set; }
        public string? TechnicianName { get; set; }
        public string ServiceType { get; set; } = string.Empty;
        public decimal Cost { get; set; }
        public string? Remarks { get; set; }
        public int? ScheduleId { get; set; }
        public string RecordedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    // ─── AssetDepreciation ────────────────────────────────────────────────────
    public class AssetDepreciationDto
    {
        public int Id { get; set; }
        public int AssetUnitId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public decimal PurchaseValue { get; set; }
        public decimal ResidualValue { get; set; }
        public int UsefulLifeYears { get; set; }
        public string DepreciationMethod { get; set; } = string.Empty;
        public decimal CurrentBookValue { get; set; }
        public DateTime LastCalculatedDate { get; set; }
        public decimal DepreciationRate { get; set; }
        public string? Notes { get; set; }
        public decimal AnnualDepreciation { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateDepreciationDto
    {
        [Required]
        public int AssetUnitId { get; set; }

        public decimal PurchaseValue { get; set; }
        public decimal ResidualValue { get; set; }

        [Required]
        public int UsefulLifeYears { get; set; }

        [MaxLength(30)]
        public string DepreciationMethod { get; set; } = "StraightLine";

        public decimal DepreciationRate { get; set; }
        public string? Notes { get; set; }
    }

    // ─── AssetAuditRecord ─────────────────────────────────────────────────────
    public class AssetAuditRecordDto
    {
        public int Id { get; set; }
        public int AssetUnitId { get; set; }
        public string AssetCode { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public DateTime AuditDate { get; set; }
        public string VerifiedBy { get; set; } = string.Empty;
        public string ConditionStatus { get; set; } = string.Empty;
        public string? Remarks { get; set; }
        public string AuditedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class CreateAuditRecordDto
    {
        [Required]
        public int AssetUnitId { get; set; }

        [Required]
        public DateTime AuditDate { get; set; }

        [Required][MaxLength(200)]
        public string VerifiedBy { get; set; } = string.Empty;

        [Required][MaxLength(50)]
        public string ConditionStatus { get; set; } = string.Empty;

        public string? Remarks { get; set; }
    }

    // ─── ProcurementPaymentSchedule ───────────────────────────────────────────
    public class ProcurementPaymentScheduleDto
    {
        public int Id { get; set; }
        public int ProcurementId { get; set; }
        public string ProcurementNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Pending";
        public string? Notes { get; set; }
        public DateTime? PaidDate { get; set; }
        public int DaysUntilDue { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class GeneratePaymentScheduleDto
    {
        [Required]
        public int NumberOfInstallments { get; set; }

        [Required]
        public DateTime FirstDueDate { get; set; }

        public string? Notes { get; set; }
    }

    // ─── MaintenanceBillingSchedule ───────────────────────────────────────────
    public class MaintenanceBillingScheduleDto
    {
        public int Id { get; set; }
        public int MaintenanceScheduleId { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime? PaidDate { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class GenerateMaintenanceBillingDto
    {
        [Required]
        public int NumberOfInstallments { get; set; }
    }

    // ─── Maintenance Report ───────────────────────────────────────────────────
    public class MaintenanceReportDto
    {
        public List<MaintenanceReportServicedItem> ServicedThisMonth { get; set; } = new();
        public List<MaintenanceReportScheduleItem> UpcomingSchedule { get; set; } = new();
        public List<MaintenanceReportScheduleItem> OverdueTasks { get; set; } = new();
        public List<MaintenanceReportCostItem> CostPerAsset { get; set; } = new();
        public decimal TotalCost { get; set; }
    }

    public class MaintenanceReportServicedItem
    {
        public string AssetName { get; set; } = string.Empty;
        public string AssetCode { get; set; } = string.Empty;
        public DateTime ServiceDate { get; set; }
        public string ServiceType { get; set; } = string.Empty;
        public string? TechnicianName { get; set; }
        public decimal Cost { get; set; }
    }

    public class MaintenanceReportScheduleItem
    {
        public string AssetName { get; set; } = string.Empty;
        public string AssetCode { get; set; } = string.Empty;
        public string MaintenanceFrequency { get; set; } = string.Empty;
        public DateTime NextServiceDate { get; set; }
        public string? AssignedTechnician { get; set; }
        public int DaysOverdue { get; set; }
    }

    public class MaintenanceReportCostItem
    {
        public string AssetName { get; set; } = string.Empty;
        public string AssetCode { get; set; } = string.Empty;
        public decimal TotalCost { get; set; }
        public int ServicesCount { get; set; }
        public decimal AvgCost { get; set; }
    }

    // ─── Dashboard Alerts ─────────────────────────────────────────────────────
    public class MaintenanceDashboardAlertDto
    {
        public int AssetUnitId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string AlertType { get; set; } = string.Empty; // Overdue, DueToday, DueSoon, AMCExpiring
        public DateTime DueDate { get; set; }
        public int DaysOverdueOrRemaining { get; set; }
        public string? VendorName { get; set; }
        public int? ScheduleId { get; set; }
        public int? AMCContractId { get; set; }
    }
}
