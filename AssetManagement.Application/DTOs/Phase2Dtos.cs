using System;
using System.Collections.Generic;

namespace AssetManagement.Application.DTOs
{
    // ── User Management DTOs ──

    public class CreateUserDto
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public int? BranchId { get; set; }
    }

    public class UpdateUserDto
    {
        public string? Username { get; set; }
        public string? Email { get; set; }
        public int? RoleId { get; set; }
        public int? BranchId { get; set; }
    }

    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Scope { get; set; } = string.Empty;
        public int? BranchId { get; set; }
        public string? BranchName { get; set; }
        public bool MustChangePassword { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ChangePasswordDto
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    // ── Asset Request DTOs ──

    public class CreateAssetRequestDto
    {
        public string Priority { get; set; } = "NORMAL";
        public string? Notes { get; set; }
        public List<CreateAssetRequestItemDto> Items { get; set; } = new();
    }

    public class CreateAssetRequestItemDto
    {
        public int AssetMasterId { get; set; }
        public int RequestedQuantity { get; set; }
    }

    public class UpdateAssetRequestDto
    {
        public string? Priority { get; set; }
        public string? Notes { get; set; }
        public List<CreateAssetRequestItemDto>? Items { get; set; }
    }

    public class ReviewAssetRequestDto
    {
        public string Decision { get; set; } = string.Empty; // APPROVED, PARTIALLY_APPROVED, REJECTED
        public string? ReviewRemarks { get; set; }
        public List<ReviewItemDto> Items { get; set; } = new();
    }

    public class ReviewItemDto
    {
        public int ItemId { get; set; }
        public int ApprovedQuantity { get; set; }
        public string? AdminRemarks { get; set; }
    }

    public class FulfillRequestDto
    {
        public int SourceBranchId { get; set; }
        public List<FulfillItemDto> Items { get; set; } = new();
    }

    public class FulfillItemDto
    {
        public int ItemId { get; set; }
        public int Quantity { get; set; }
        public List<int>? AssetUnitIds { get; set; }
    }

    public class AssetRequestDto
    {
        public int Id { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string RequestedByName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? ReviewRemarks { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<AssetRequestItemDto> Items { get; set; } = new();
    }

    public class AssetRequestItemDto
    {
        public int Id { get; set; }
        public int AssetMasterId { get; set; }
        public string AssetNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public int RequestedQuantity { get; set; }
        public int ApprovedQuantity { get; set; }
        public int FulfilledQuantity { get; set; }
        public string ItemStatus { get; set; } = string.Empty;
        public string? AdminRemarks { get; set; }
        public decimal SellingPrice { get; set; }
        public List<TransferImageDto> TransferImages { get; set; } = new();
    }

    // ── Transfer DTOs ──

    public class CreateTransferDto
    {
        public int SourceBranchId { get; set; }
        public int TargetBranchId { get; set; }
        public string? Remarks { get; set; }
        public List<TransferItemDto> Items { get; set; } = new();
    }

    public class TransferItemDto
    {
        public int AssetMasterId { get; set; }
        public int Quantity { get; set; }
        public List<int>? AssetUnitIds { get; set; }
    }

    public class TransferDto
    {
        public int Id { get; set; }
        public int AssetMasterId { get; set; }
        public string AssetNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string SourceBranchName { get; set; } = string.Empty;
        public string TargetBranchName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string TransferType { get; set; } = string.Empty;
        public int? AssetRequestItemId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTime? DispatchDate { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<TransferImageDto> Images { get; set; } = new();
    }

    public class TransferImageDto
    {
        public int Id { get; set; }
        public int? AssetMovementRequestId { get; set; }
        public int? AssetUnitId { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string? Caption { get; set; }
        public DateTime UploadedAt { get; set; }
    }

    // ── Insurance Expiry Alert DTO (Dashboard Widget) ──

    public class InsuranceExpiryAlertDto
    {
        public int AssetId { get; set; }
        public string AssetCode { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty; // From AssetMaster
        public string SubBranchName { get; set; } = string.Empty;
        public DateTime InsuranceEndDate { get; set; }
        public int RemainingDays { get; set; }
        public string InsuranceProvider { get; set; } = string.Empty;
        public string? InsurancePolicyNumber { get; set; }
    }

    // ── Service Intake DTOs ──

    public class CreateServiceIntakeDto
    {
        public string Priority { get; set; } = "NORMAL";
        public string? Notes { get; set; }
        public List<CreateServiceIntakeItemDto> Items { get; set; } = new();
    }

    public class CreateServiceIntakeItemDto
    {
        public int AssetMasterId { get; set; }
        public int? DamagedAssetUnitId { get; set; }
        public int DamagedQuantity { get; set; }
        public string FailureCategory { get; set; } = "Other";
        public string? DamageDescription { get; set; }
    }

    public class UpdateServiceIntakeDto
    {
        public string? Priority { get; set; }
        public string? Notes { get; set; }
        public List<CreateServiceIntakeItemDto>? Items { get; set; }
    }

    public class ReviewServiceIntakeDto
    {
        public string Decision { get; set; } = string.Empty;
        public string? ReviewRemarks { get; set; }
        public List<ReviewServiceIntakeItemDto> Items { get; set; } = new();
    }

    public class ReviewServiceIntakeItemDto
    {
        public int ItemId { get; set; }
        public int ApprovedQuantity { get; set; }
        public string? InspectionNotes { get; set; }
        public bool WarrantyCovered { get; set; }
        public bool InsuranceCovered { get; set; }
        public string? AdminRemarks { get; set; }
        public string ServiceType { get; set; } = "REPLACEMENT";
    }

    public class ReplaceServiceIntakeDto
    {
        public int SourceBranchId { get; set; }
        public List<ReplaceServiceIntakeItemDto> Items { get; set; } = new();
    }

    public class ReplaceServiceIntakeItemDto
    {
        public int ItemId { get; set; }
        public int Quantity { get; set; }
        public List<int>? AssetUnitIds { get; set; }
    }

    public class ServiceIntakeDto
    {
        public int Id { get; set; }
        public string IntakeNumber { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string ReportedByName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? ReviewRemarks { get; set; }
        public string? ReviewedByName { get; set; }
        public string? ReportedByEmail { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ServiceIntakeItemDto> Items { get; set; } = new();
    }

    public class ServiceIntakeItemDto
    {
        public int Id { get; set; }
        public int AssetMasterId { get; set; }
        public string AssetNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public int? DamagedAssetUnitId { get; set; }
        public string? DamagedSerialNumber { get; set; }
        public int DamagedQuantity { get; set; }
        public int ApprovedQuantity { get; set; }
        public int ReplacedQuantity { get; set; }
        public string FailureCategory { get; set; } = string.Empty;
        public string? DamageDescription { get; set; }
        public string ItemStatus { get; set; } = string.Empty;
        public string? InspectionNotes { get; set; }
        public bool? WarrantyCovered { get; set; }
        public bool? InsuranceCovered { get; set; }
        public string? AdminRemarks { get; set; }
        public string ServiceType { get; set; } = "REPLACEMENT";
        public string? RepairNotes { get; set; }
        public DateTime? SentForRepairDate { get; set; }
        public DateTime? RepairCompletedDate { get; set; }
        public DateTime? ReturnedDate { get; set; }
        public int? TechnicianId { get; set; }
        public string? TechnicianName { get; set; }
        public DateTime? ScheduledVisitDate { get; set; }
        public DateTime? ActualVisitDate { get; set; }
        public string? TechnicianNotes { get; set; }
        public List<TransferImageDto> TransferImages { get; set; } = new();
    }

    public class ReplacedAssetDto
    {
        public int ServiceIntakeItemId { get; set; }
        public int ServiceIntakeId { get; set; }
        public string IntakeNumber { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public int AssetMasterId { get; set; }
        public string AssetName { get; set; } = string.Empty;
        public string AssetNumber { get; set; } = string.Empty;
        public int? DamagedAssetUnitId { get; set; }
        public string? DamagedSerialNumber { get; set; }
        public string FailureCategory { get; set; } = string.Empty;
        public string? DamageDescription { get; set; }
        public string? InspectionNotes { get; set; }
        public bool? WarrantyCovered { get; set; }
        public bool? InsuranceCovered { get; set; }
        public string? AdminRemarks { get; set; }
        public DateTime ReplacedAt { get; set; }
    }

    // ── Repair & On-Site Repair DTOs ──

    public class UpdateRepairStatusDto
    {
        public int ItemId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? RepairNotes { get; set; }
    }

    public class AssignTechnicianDto
    {
        public int ItemId { get; set; }
        public int TechnicianId { get; set; }
        public DateTime? ScheduledVisitDate { get; set; }
    }

    public class UpdateOnSiteRepairDto
    {
        public int ItemId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? TechnicianNotes { get; set; }
        public DateTime? ActualVisitDate { get; set; }
    }

    public class CreateTechnicianDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Specialization { get; set; }
    }

    public class TechnicianDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Specialization { get; set; }
        public bool IsActive { get; set; }
    }
}
