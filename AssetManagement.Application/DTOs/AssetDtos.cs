using System;
using System.Collections.Generic;

namespace AssetManagement.Application.DTOs
{
    public class AssetCreationDto
    {
        public int AssetMasterId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        
        public string? WarrantyProvider { get; set; }
        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }

        public string? InsuranceProvider { get; set; }
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }
        
        public decimal? PurchaseCost { get; set; }
    }

    public class AssetTransferDto
    {
        public List<int> AssetIds { get; set; } = new List<int>();
        
        public int ToLocationType { get; set; } // Enum AssetLocationType
        public int ToLocationId { get; set; } // BranchId, EmployeeId, etc.
        
        public string? Remarks { get; set; }
    }

    public class UpdateAssetDto
    {
        public string? WarrantyProvider { get; set; }
        public DateTime? WarrantyStartDate { get; set; }
        public DateTime? WarrantyEndDate { get; set; }

        public string? InsuranceProvider { get; set; }
        public string? InsurancePolicyNumber { get; set; }
        public DateTime? InsuranceStartDate { get; set; }
        public DateTime? InsuranceEndDate { get; set; }
    }
}
