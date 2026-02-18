using System;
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

    public class ServiceJobLogDto
    {
        public string OldStatus { get; set; } = string.Empty;
        public string NewStatus { get; set; } = string.Empty;
        public string? Remarks { get; set; }
        public DateTime ChangedDate { get; set; }
    }
}
