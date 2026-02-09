using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IComplianceService
    {
        Task<bool> ScheduleAuditAsync(int assetId, DateTime nextAuditDate);
        Task<bool> RecordVerificationAsync(int assetId, int userId, bool isVerified, string notes);
        Task<IEnumerable<Asset>> GetNonCompliantAssetsAsync();

        // Level 1 mandatory: Structured Audit Governance
        Task<AuditCycle> CreateAuditCycleAsync(string name, int? branchId, DateTime startDate, DateTime endDate);
        Task<IEnumerable<AuditCycle>> GetActiveAuditCyclesAsync();
        Task<AuditCycle?> GetAuditCycleByIdAsync(int id);
        Task<bool> RecordAuditVerificationAsync(AuditVerification verification);
    }
}
