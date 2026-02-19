using System;
using System.Collections.Generic;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.DTOs.ServiceJob
{
    public class ServiceJobIntakeDto
    {
        public int BranchId { get; set; }
        public int CustomerId { get; set; }
        public int? VehicleId { get; set; }
        public int AssetId { get; set; } // The defective part

        // Complaint Details
        public string Complaint { get; set; } = string.Empty;
        public FailureCategory FailureCategory { get; set; }
        public string PhysicalCondition { get; set; } = string.Empty;
        public string? VehicleNumberInput { get; set; } // Fallback if regular vehicle not found
    }

    public class ServiceJobDto
    {
        public int Id { get; set; }
        public string ProtocolNumber { get; set; } = string.Empty;
        
        public string BranchName { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string VehicleNumber { get; set; } = string.Empty;
        
        public string AssetName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;

        public string Complaint { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        
        public DateTime ReportedDate { get; set; }
    }

    public class ServiceJobDetailDto
    {
        public int Id { get; set; }
        public string ProtocolNumber { get; set; } = string.Empty;

        // Location & People
        public string BranchName { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string VehicleNumber { get; set; } = string.Empty;

        // Asset Info
        public string AssetCode { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;

        // Complaint & Diagnosis
        public string Complaint { get; set; } = string.Empty;
        public string FailureCategory { get; set; } = string.Empty;
        public string PhysicalCondition { get; set; } = string.Empty;
        public string? Diagnosis { get; set; }
        public string? WorkDone { get; set; }
        public string ClaimType { get; set; } = string.Empty;

        // Status & Dates
        public string Status { get; set; } = string.Empty;
        public DateTime ReportedDate { get; set; }
        public DateTime? PromisedDate { get; set; }
        public DateTime? CompletedDate { get; set; }
        public DateTime? ClosedDate { get; set; }

        // Costs
        public decimal LaborCharges { get; set; }
        public decimal PartsTotal { get; set; }
        public decimal TotalCost => LaborCharges + PartsTotal;

        // Audit Trail
        public List<ServiceJobLogDto> Logs { get; set; } = new();
    }

    public class ServiceJobLogDto
    {
        public string OldStatus { get; set; } = string.Empty;
        public string NewStatus { get; set; } = string.Empty;
        public string? Remarks { get; set; }
        public DateTime ChangedDate { get; set; }
    }
}
