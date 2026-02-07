using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class ComplianceService : IComplianceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public ComplianceService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<bool> ScheduleAuditAsync(int assetId, DateTime nextAuditDate)
        {
            var requests = await _unitOfWork.Repository<Asset>().GetAsync(a => a.Id == assetId);
            var asset = requests.FirstOrDefault();
            if (asset == null) return false;

            asset.NextAuditDate = nextAuditDate;
            asset.LastModifiedAt = DateTime.UtcNow;

            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            await _unitOfWork.CompleteAsync();

            return true;
        }

        public async Task<bool> RecordVerificationAsync(int assetId, int userId, bool isVerified, string notes)
        {
            var requests = await _unitOfWork.Repository<Asset>().GetAsync(a => a.Id == assetId);
            var asset = requests.FirstOrDefault();
            if (asset == null) return false;

            var companyId = _tenantService.GetCompanyId() ?? 0;

            // Update Asset
            asset.LastAuditDate = DateTime.UtcNow;
            if (isVerified) asset.Status = 0; // Verified/Stable
            asset.LastModifiedAt = DateTime.UtcNow;

            // Log Verification Event
            var auditEvent = new AssetEvent
            {
                CompanyId = companyId,
                AssetId = assetId,
                ActionType = "AUDIT",
                Description = $"Physical Verification: {(isVerified ? "PASSED" : "FAILED")} - {notes}",
                PerformedBy = userId.ToString(),
                DeviceInfo = "Mobile/Handheld",
                IPAddress = "127.0.0.1",
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            await _unitOfWork.Repository<AssetEvent>().AddAsync(auditEvent);
            await _unitOfWork.CompleteAsync();

            return true;
        }

        public async Task<IEnumerable<Asset>> GetNonCompliantAssetsAsync()
        {
            return await _unitOfWork.Repository<Asset>().GetAsync(a => a.NextAuditDate < DateTime.UtcNow || a.Status != 0);
        }
    }
}
