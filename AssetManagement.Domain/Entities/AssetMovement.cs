using System;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Domain.Entities
{
    public enum AssetMovementAction
    {
        Procured = 1,
        Transferred = 2,       // Branch to Branch
        Assigned = 3,          // Branch to Employee
        Returned = 4,          // Employee to Branch
        SentForRepair = 5,     // Branch to Vendor
        ReceivedFromRepair = 6,// Vendor to Branch
        Scrapped = 7,
        AuditAdjustment = 8,
        Sold = 9,
        ServiceIntake = 10, // Branch to Service Center
        Replaced = 11
    }

    public class AssetMovement : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        // From
        public AssetLocationType FromLocationType { get; set; }
        public int FromLocationId { get; set; }

        // To
        public AssetLocationType ToLocationType { get; set; }
        public int ToLocationId { get; set; }

        public DateTime MovementDate { get; set; }
        
        public AssetMovementAction ActionType { get; set; }

        // Context
        public string? ReferenceType { get; set; } // Procurement, TransferRequest, ServiceJob
        public int? ReferenceId { get; set; }

        public string? Remarks { get; set; }
        
        public int CreatedById { get; set; }
        // User navigation omitted to avoid cycles, or keep if needed
    }
}
