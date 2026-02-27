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

    // ── Spare Part Request DTOs ──

    public class CreateSparePartRequestDto
    {
        public string Priority { get; set; } = "NORMAL";
        public string? Notes { get; set; }
        public List<CreateSparePartRequestItemDto> Items { get; set; } = new();
    }

    public class CreateSparePartRequestItemDto
    {
        public int PartMasterId { get; set; }
        public int RequestedQuantity { get; set; }
    }

    public class UpdateSparePartRequestDto
    {
        public string? Priority { get; set; }
        public string? Notes { get; set; }
        public List<CreateSparePartRequestItemDto>? Items { get; set; }
    }

    public class ReviewSparePartRequestDto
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
    }

    public class SparePartRequestDto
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
        public List<SparePartRequestItemDto> Items { get; set; } = new();
    }

    public class SparePartRequestItemDto
    {
        public int Id { get; set; }
        public int PartMasterId { get; set; }
        public string PartNumber { get; set; } = string.Empty;
        public string PartName { get; set; } = string.Empty;
        public int RequestedQuantity { get; set; }
        public int ApprovedQuantity { get; set; }
        public int FulfilledQuantity { get; set; }
        public string ItemStatus { get; set; } = string.Empty;
        public string? AdminRemarks { get; set; }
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
        public int PartMasterId { get; set; }
        public int Quantity { get; set; }
    }

    public class TransferDto
    {
        public int Id { get; set; }
        public int PartMasterId { get; set; }
        public string PartNumber { get; set; } = string.Empty;
        public string PartName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string SourceBranchName { get; set; } = string.Empty;
        public string TargetBranchName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string TransferType { get; set; } = string.Empty;
        public int? SparePartRequestItemId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTime? DispatchDate { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public DateTime CreatedAt { get; set; }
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
        public int PartMasterId { get; set; }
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
        public DateTime? ReviewedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ServiceIntakeItemDto> Items { get; set; } = new();
    }

    public class ServiceIntakeItemDto
    {
        public int Id { get; set; }
        public int PartMasterId { get; set; }
        public string PartNumber { get; set; } = string.Empty;
        public string PartName { get; set; } = string.Empty;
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
    }
}
