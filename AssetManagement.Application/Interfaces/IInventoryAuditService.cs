using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IInventoryAuditService
    {
        Task<bool> RecordStockVerificationAsync(int partMasterId, int branchId, int verifiedQuantity, string notes);
        Task<IEnumerable<BranchStock>> GetLowStockPartsAsync();

        // Structured Audit Governance for Inventory
        Task<AuditCycle> CreateAuditCycleAsync(string name, int? branchId, DateTime startDate, DateTime endDate);
        Task<IEnumerable<AuditCycle>> GetActiveAuditCyclesAsync();
        Task<AuditCycle?> GetAuditCycleByIdAsync(int id);
        Task<bool> RecordAuditVerificationAsync(AuditVerification verification);
        Task<object> VerifyReconciliationAsync(int partMasterId, int branchId);
    }
}
