using System;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class Notification : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int? UserId { get; set; }
        public User? User { get; set; }

        /// <summary>
        /// Target scope: GLOBAL (admin), BRANCH (specific branch users), USER (specific user)
        /// </summary>
        [Required]
        [MaxLength(20)]
        public string TargetScope { get; set; } = "GLOBAL";

        public int? TargetBranchId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Message { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Type { get; set; } = string.Empty;
        // AssetRequest, ServiceIntake, InsuranceExpiry, EmiOverdue, TransferApproved,
        // ServiceUpdate, InsuranceExtension, RentalExpiry

        public int? ReferenceId { get; set; }
        public string? ReferenceType { get; set; }

        public bool IsRead { get; set; } = false;
        public DateTime? ReadAt { get; set; }
    }
}
