using System;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public class AssetLifecycleEvent : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetUnitId { get; set; }
        public AssetUnit AssetUnit { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string EventType { get; set; } = string.Empty;
        // Procured, Transferred, Rented, Returned, Serviced, Replaced, InsuranceExtended, EmiPayment, Retired

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        public int? BranchId { get; set; }
        public Branch? Branch { get; set; }

        public int? PerformedById { get; set; }
    }
}
