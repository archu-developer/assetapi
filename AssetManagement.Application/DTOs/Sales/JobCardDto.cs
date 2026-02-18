using System;

namespace AssetManagement.Application.DTOs.Sales
{
    public class JobCardDto
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;

        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;

        public int? VehicleId { get; set; }
        public string VehicleNumber { get; set; } = string.Empty;
        public string VehicleModel { get; set; } = string.Empty;

        public string Complaint { get; set; } = string.Empty;
        public string? Diagnosis { get; set; }
        public string? WorkDone { get; set; }

        public DateTime ReportedDate { get; set; }
        public string Status { get; set; } = string.Empty; // Enum as String

        public decimal LaborCharges { get; set; }
        public decimal PartsTotal { get; set; }
        
        public DateTime? PromisedDate { get; set; }
        public DateTime? CompletedDate { get; set; }
    }
}
