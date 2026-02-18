using System;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Application.DTOs.Sales
{
    public class CreateJobCardDto
    {
        [Required]
        public int BranchId { get; set; }

        [Required]
        public int CustomerId { get; set; }

        public int? VehicleId { get; set; }

        public string? VehicleNumberInput { get; set; }

        public string? VehicleModelInput { get; set; }

        [Required]
        public string Complaint { get; set; } = string.Empty;

        public string? Diagnosis { get; set; }

        public DateTime ReportedDate { get; set; }

        public int Status { get; set; }
    }
}
