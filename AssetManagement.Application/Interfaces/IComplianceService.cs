using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IComplianceService
    {
        Task<bool> ScheduleAuditAsync(int assetId, DateTime nextAuditDate);
        Task<bool> RecordVerificationAsync(int assetId, int userId, bool isVerified, string notes);
        Task<IEnumerable<Asset>> GetNonCompliantAssetsAsync();
    }
}
