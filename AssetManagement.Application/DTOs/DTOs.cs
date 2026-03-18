using System;
using System.Collections.Generic;

namespace AssetManagement.Application.DTOs
{
    public class LoginRequestDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginResponseDto
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Scope { get; set; } = string.Empty;
        public int? ScopeTargetId { get; set; }
        public int? BranchId { get; set; }
        public string? BranchName { get; set; }
        public bool MustChangePassword { get; set; }
    }
    
    public class RefreshTokenRequestDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class AssetDto
    {
        public int Id { get; set; }
        public string AssetNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Condition { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public decimal SellingPrice { get; set; }
        public int QuantityInStock { get; set; }
        public string CompatibleModel { get; set; } = string.Empty;
    }
    
    public class AssetMasterCreateDto
    {
        public string AssetNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string CompatibleModels { get; set; } = string.Empty;
        public decimal SellingPrice { get; set; }
        public decimal WeightedAverageCost { get; set; }
        public int MinimumStockLevel { get; set; } = 5;
        public int InitialQuantity { get; set; }
        public int? InitialBranchId { get; set; }
    }

    public class AssetMasterUpdateDto : AssetMasterCreateDto
    {
        public int Id { get; set; }
    }

    public class CreateAssetDto
    {
        public string AssetName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public int VendorId { get; set; }
        public int BranchId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string CompatibleModel { get; set; } = string.Empty;
        public decimal PurchaseCost { get; set; }
        public decimal SellingPrice { get; set; }
        public DateTime PurchaseDate { get; set; }
        public int MinimumStockLevel { get; set; }
    }

    public class InventoryValuationDto
    {
        public int AssetId { get; set; }
        public string AssetNumber { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public decimal PurchaseCost { get; set; }
        public decimal SellingPrice { get; set; }
        public int StockQuantity { get; set; }
        public decimal TotalStockValue { get; set; }
        public decimal PotentialProfit { get; set; }
    }

    public class InventoryFinancialsDto
    {
        public decimal TotalInventoryValue { get; set; }
        public decimal TotalInvestment { get; set; }
        public decimal PotentialTotalProfit { get; set; }
        public List<InventoryValuationDto> HighValueParts { get; set; } = new();
    }

    public class CreateRegionDto
    {
        public string Name { get; set; } = string.Empty;
    }

    public class CreateDistrictDto
    {
        public string Name { get; set; } = string.Empty;
        public int? RegionId { get; set; }
    }

    public class SetBranchCredentialsDto
    {
        public string LoginEmail { get; set; } = string.Empty;
        public string LoginPassword { get; set; } = string.Empty;
    }

    public class CreateBranchDto
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string DistrictId { get; set; } = string.Empty; // Changed to string to accept district name
        public string? ContactPerson { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? SecondaryContact { get; set; }
        public string? OrganizationType { get; set; }
        public string? Notes { get; set; }
        // Login credentials — auto-create a BRANCH user when provided
        public string? LoginEmail { get; set; }
        public string? LoginPassword { get; set; }
    }

    public class UpdateBranchDto
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string DistrictId { get; set; } = string.Empty;
        public string? ContactPerson { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? SecondaryContact { get; set; }
        public string? OrganizationType { get; set; }
        public string? Notes { get; set; }
    }

    public class CreateProcurementRequestDto
    {
        public int? AssetMasterId { get; set; }
        public string ItemDescription { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal EstimatedCost { get; set; }
        public int? DepartmentId { get; set; }
    }
}
