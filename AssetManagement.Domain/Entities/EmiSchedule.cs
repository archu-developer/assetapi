using System;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class EmiSchedule : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetUnitId { get; set; }
        public AssetUnit AssetUnit { get; set; } = null!;

        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;

        public int TotalInstallments { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal MonthlyAmount { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Active"; // Active, Completed, Defaulted

        public ICollection<EmiPayment> Payments { get; set; } = new List<EmiPayment>();
    }

    public class EmiPayment : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int EmiScheduleId { get; set; }
        public EmiSchedule EmiSchedule { get; set; } = null!;

        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public decimal PenaltyAmount { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Pending"; // Pending, Paid, Overdue

        public DateTime? PaidAt { get; set; }
    }
}
