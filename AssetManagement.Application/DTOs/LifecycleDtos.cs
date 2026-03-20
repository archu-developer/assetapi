using System;
using System.Collections.Generic;

namespace AssetManagement.Application.DTOs
{
    // ── Asset Unit Detail DTO (Full Lifecycle View) ──

    public class AssetUnitDetailDto
    {
        public int Id { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public int AssetMasterId { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public string AssetNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string PurchaseType { get; set; } = string.Empty;

        // Current Location
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;

        // Insurance
        public string? InsuranceProvider { get; set; }
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }
        public int? InsuranceRemainingDays { get; set; }

        // Warranty
        public string? WarrantyProvider { get; set; }
        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }
        public int? WarrantyRemainingDays { get; set; }

        public DateTime CreatedAt { get; set; }

        // Related data
        public List<TransferImageDto> TransferImages { get; set; } = new();
        public List<AssetLifecycleEventDto> LifecycleEvents { get; set; } = new();
        public List<RentalAgreementDto> RentalHistory { get; set; } = new();
        public List<EmiScheduleDto> EmiSchedules { get; set; } = new();
        public List<ServiceHistoryDto> ServiceHistory { get; set; } = new();
        public List<AssetUnitInsuranceHistoryDto> InsuranceHistories { get; set; } = new();
        public List<AssetUnitWarrantyHistoryDto> WarrantyHistories { get; set; } = new();
    }

    public class AssetUnitInsuranceHistoryDto
    {
        public int Id { get; set; }
        public string? InsuranceProvider { get; set; }
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }
        public DateTime ArchivedAt { get; set; }
        public string? Remarks { get; set; }
    }

    public class AssetUnitWarrantyHistoryDto
    {
        public int Id { get; set; }
        public string? WarrantyProvider { get; set; }
        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }
        public DateTime ArchivedAt { get; set; }
        public string? Remarks { get; set; }
    }

    public class AssetUnitListDto
    {
        public int Id { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public int AssetMasterId { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public string AssetNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string PurchaseType { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string? InsuranceProvider { get; set; }
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }
        public string? WarrantyProvider { get; set; }
        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }
        public decimal UnitCost { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ── Lifecycle Event DTOs ──

    public class AssetLifecycleEventDto
    {
        public int Id { get; set; }
        public int AssetUnitId { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int? BranchId { get; set; }
        public string? BranchName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ServiceHistoryDto
    {
        public int IntakeId { get; set; }
        public string IntakeNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? FailureCategory { get; set; }
        public string? DamageDescription { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ── Rental Agreement DTOs ──

    public class RentalAgreementDto
    {
        public int Id { get; set; }
        public int AssetUnitId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public int VendorId { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public DateTime RentalStartDate { get; set; }
        public DateTime RentalEndDate { get; set; }
        public decimal MonthlyAmount { get; set; }
        public decimal PenaltyAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public int RemainingDays { get; set; }
        public string? InspectionNotes { get; set; }
        public DateTime? ReturnedAt { get; set; }
        public DateTime? ReturnRequestedAt { get; set; }
        public string? ReturnRequestNotes { get; set; }
        public List<TransferImageDto> ReturnImages { get; set; } = new();
        public DateTime CreatedAt { get; set; }
    }

    public class CreateRentalAgreementDto
    {
        public int AssetUnitId { get; set; }
        public int VendorId { get; set; }
        public DateTime RentalStartDate { get; set; }
        public DateTime RentalEndDate { get; set; }
        public decimal MonthlyAmount { get; set; }
    }

    public class ReturnRentalDto
    {
        public string? InspectionNotes { get; set; }
        public decimal PenaltyAmount { get; set; }
    }

    public class RequestReturnDto
    {
        public string? ReturnRequestNotes { get; set; }
    }

    // ── EMI DTOs ──

    public class EmiScheduleDto
    {
        public int Id { get; set; }
        public int AssetUnitId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public int VendorId { get; set; }
        public string VendorName { get; set; } = string.Empty;
        public int TotalInstallments { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal MonthlyAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public int PaidCount { get; set; }
        public int OverdueCount { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalPending { get; set; }
        public List<EmiPaymentDto> Payments { get; set; } = new();
        public DateTime CreatedAt { get; set; }
    }

    public class EmiPaymentDto
    {
        public int Id { get; set; }
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public decimal PenaltyAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? PaidAt { get; set; }
    }

    public class UpcomingEmiPaymentDto
    {
        public int Id { get; set; }
        public int EmiScheduleId { get; set; }
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public decimal PenaltyAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string VendorName { get; set; } = string.Empty;
    }

    public class CreateEmiScheduleDto
    {
        public int AssetUnitId { get; set; }
        public int VendorId { get; set; }
        public int TotalInstallments { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class RecordEmiPaymentDto
    {
        public int PaymentId { get; set; }
        public decimal? PenaltyAmount { get; set; }
    }

    // ── Notification DTOs ──

    public class NotificationDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public int? ReferenceId { get; set; }
        public string? ReferenceType { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ── Dashboard DTOs ──

    public class AdminDashboardDto
    {
        public int NewAssetRequests { get; set; }
        public int PendingTransfers { get; set; }
        public int ServiceIntakeRequests { get; set; }
        public int InsuranceExpiryAlerts { get; set; }
        public int EmiDueAlerts { get; set; }
        public int RentalExpiryAlerts { get; set; }
        public decimal TotalRevenue { get; set; }

        // Revenue breakdown
        public decimal AssetSalesRevenue { get; set; }
        public decimal EmiPaymentsRevenue { get; set; }
        public decimal RentalPaymentsRevenue { get; set; }
        public decimal InsuranceExtensionsRevenue { get; set; }
        public decimal PenaltyChargesRevenue { get; set; }

        public int TotalAssetUnits { get; set; }
        public int AvailableUnits { get; set; }
        public int TransferredUnits { get; set; }
        public int InServiceUnits { get; set; }
        public int RetiredUnits { get; set; }
    }

    // ── Insurance Extension DTO ──

    public class ExtendInsuranceDto
    {
        public DateTime NewEndDate { get; set; }
        public string? NewPolicyNumber { get; set; }
        public string? InsuranceProvider { get; set; }
        public decimal? ExtensionCost { get; set; }
    }

    public class UpdateAssetUnitStatusDto
    {
        public string Status { get; set; } = string.Empty; // Retired, Available, InService, etc.
        public string Reason { get; set; } = string.Empty;
    }

    public class UpdateAssetUnitInsuranceDto
    {
        public string? InsuranceProvider { get; set; }
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }
        public string? WarrantyProvider { get; set; }
        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }
    }

    // ── Insurance Extension Request DTOs ──

    public class CreateInsuranceExtensionRequestDto
    {
        public int AssetUnitId { get; set; }
        public DateTime RequestedNewEndDate { get; set; }
        public string? NewPolicyNumber { get; set; }
        public string? InsuranceProvider { get; set; }
        public string? Notes { get; set; }
    }

    public class ReviewInsuranceExtensionDto
    {
        public string Decision { get; set; } = string.Empty; // APPROVED or REJECTED
        public string? ReviewRemarks { get; set; }
        public decimal? PremiumAmount { get; set; }
    }

    public class InsuranceExtensionRequestDto
    {
        public int Id { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public int AssetUnitId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string RequestedByName { get; set; } = string.Empty;
        public DateTime? CurrentInsuranceEndDate { get; set; }
        public string? CurrentPolicyNumber { get; set; }
        public DateTime RequestedNewEndDate { get; set; }
        public string? NewPolicyNumber { get; set; }
        public string? InsuranceProvider { get; set; }
        public decimal? PremiumAmount { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ReviewRemarks { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ── Rental Extension DTOs ──

    public class CreateRentalExtensionRequestDto
    {
        public DateTime RequestedNewEndDate { get; set; }
        public decimal ExtensionAmount { get; set; }
        public string? Notes { get; set; }
    }

    public class ApproveRentalExtensionRequestDto
    {
        public string Decision { get; set; } = string.Empty; // APPROVED or REJECTED
        public string? ReviewRemarks { get; set; }
    }

    public class RentalExtensionRequestDto
    {
        public int Id { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public int RentalAgreementId { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string RequestedByName { get; set; } = string.Empty;
        public DateTime CurrentRentalEndDate { get; set; }
        public DateTime RequestedNewEndDate { get; set; }
        public decimal ExtensionAmount { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ReviewRemarks { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
