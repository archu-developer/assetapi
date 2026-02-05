using System;

namespace AssetManagement.Domain.Entities
{
    public class MaintenanceRecord : BaseEntity
    {
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;
        
        public DateTime MaintenanceDate { get; set; }
        public string Type { get; set; } = string.Empty; // Preventive, Corrective
        public string Description { get; set; } = string.Empty;
        public decimal Cost { get; set; }
        public string ServiceProvider { get; set; } = string.Empty;
        
        public DateTime NextMaintenanceDate { get; set; }
        public string Status { get; set; } = "Completed"; // Scheduled, InProgress, Completed
    }

    public class AMCContract : BaseEntity
    {
        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;
        
        public string ContractNumber { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal Cost { get; set; }
        public string Description { get; set; } = string.Empty;
        
        public bool IsActiveContract { get; set; } = true;
    }

    public class Disposal : BaseEntity
    {
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;
        
        public DateTime DisposalDate { get; set; }
        public string Method { get; set; } = string.Empty; // Sale, Scrap, Donation
        public decimal SaleValue { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class DepreciationRecord : BaseEntity
    {
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;
        
        public int Year { get; set; }
        public decimal OpeningValue { get; set; }
        public decimal DepreciationAmount { get; set; }
        public decimal ClosingValue { get; set; }
        public DateTime CalculationDate { get; set; }
    }

    public class AuditLog : BaseEntity
    {
        public string Action { get; set; } = string.Empty; // Create, Update, Delete, Login
        public string EntityName { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string OldValues { get; set; } = string.Empty; // JSON
        public string NewValues { get; set; } = string.Empty; // JSON
        public string IPAddress { get; set; } = string.Empty;
    }
    
    public class Approval : BaseEntity
    {
        public string ReferenceType { get; set; } = string.Empty; // Allocation, Transfer, Disposal
        public int ReferenceId { get; set; }
        
        public int ApproverId { get; set; } // UserID
        public User Approver { get; set; } = null!;
        
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
        public string Comments { get; set; } = string.Empty;
        public DateTime ActionDate { get; set; }
    }
}

