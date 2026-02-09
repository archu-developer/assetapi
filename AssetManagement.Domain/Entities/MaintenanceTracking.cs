using System;

namespace AssetManagement.Domain.Entities
{
    public class MaintenanceTicket : BaseEntity
    {
        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;
        
        public string TicketNumber { get; set; } = string.Empty;
        public string IssueDescription { get; set; } = string.Empty;
        public string Severity { get; set; } = "Medium"; // Low, Medium, High, Critical
        public string Status { get; set; } = "Open"; // Open, Assigned, InProgress, Resolved, Closed
        
        public int? ReportedById { get; set; }
        public User? ReportedBy { get; set; }
        
        public DateTime ReportedDate { get; set; }
        public DateTime? ResolvedDate { get; set; }
        
        public bool IsBreakdown { get; set; }
        public double DowntimeHours { get; set; }
        
        public ICollection<MaintenanceRecord> ServiceRecords { get; set; } = new List<MaintenanceRecord>();
    }

    public class MaintenanceRecord : BaseEntity
    {
        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;
        
        public int? TicketId { get; set; }
        public MaintenanceTicket? Ticket { get; set; }
        
        public DateTime MaintenanceDate { get; set; }
        public string Type { get; set; } = string.Empty; // Preventive, Corrective, Repair
        public string Description { get; set; } = string.Empty;
        public decimal Cost { get; set; }
        public string ServiceProvider { get; set; } = string.Empty;
        
        public string? SparePartsUsed { get; set; } // Simplified for now
        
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
        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;
        
        public DateTime DisposalDate { get; set; }
        public string Method { get; set; } = string.Empty; // Sale, Scrap, Donation
        public decimal SaleValue { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class DepreciationRecord : BaseEntity
    {
        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;
        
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
