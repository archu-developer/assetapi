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
    }
    
    public class RefreshTokenRequestDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class AssetDto
    {
        public int Id { get; set; }
        public string AssetCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Condition { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public decimal PurchaseCost { get; set; }
    }
    
    public class CreateAssetDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public int VendorId { get; set; }
        public int BranchId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string ModelNumber { get; set; } = string.Empty;
        public decimal PurchaseCost { get; set; }
        public DateTime PurchaseDate { get; set; }
    }

    public class AssetValuationDto
    {
        public int AssetId { get; set; }
        public string AssetCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal OriginalCost { get; set; }
        public decimal CurrentValue { get; set; }
        public decimal AccumulatedDepreciation { get; set; }
        public decimal DepreciationRate { get; set; }
        public string Method { get; set; } = string.Empty;
    }

    public class FinancialDashboardDto
    {
        public decimal TotalAssetValue { get; set; }
        public decimal TotalInvestment { get; set; }
        public decimal YTDDepreciation { get; set; }
        public List<AssetValuationDto> TopAssets { get; set; } = new();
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

    public class CreateBranchDto
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int DistrictId { get; set; }
    }
}

