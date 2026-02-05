using System;

namespace AssetManagement.Domain.Entities
{
    public abstract class BaseEntity
    {
        public int Id { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedDate { get; set; }
        public int CreatedBy { get; set; } // UserId
        public int? UpdatedBy { get; set; }
        public bool IsActive { get; set; } = true;
    }
}

