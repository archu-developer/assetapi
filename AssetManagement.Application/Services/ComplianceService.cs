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

        public async Task<AuditCycle> CreateAuditCycleAsync(string name, int? branchId, DateTime startDate, DateTime endDate)
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var cycle = new AuditCycle
            {
                CompanyId = companyId,
                Name = name,
                TargetBranchId = branchId,
                StartDate = startDate,
                EndDate = endDate,
                Status = "InProgress",
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<AuditCycle>().AddAsync(cycle);
            await _unitOfWork.CompleteAsync();
            return cycle;
        }

        public async Task<IEnumerable<AuditCycle>> GetActiveAuditCyclesAsync()
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            return await _unitOfWork.Repository<AuditCycle>().GetAsync(c => c.CompanyId == companyId && (c.Status == "InProgress" || c.Status == "Planned"));
        }

        public async Task<AuditCycle?> GetAuditCycleByIdAsync(int id)
        {
            var cycles = await _unitOfWork.Repository<AuditCycle>().GetAsync(c => c.Id == id);
            return cycles.FirstOrDefault();
        }

        public async Task<bool> RecordAuditVerificationAsync(AuditVerification verification)
        {
            var cycle = await GetAuditCycleByIdAsync(verification.AuditCycleId);
            if (cycle == null) return false;

            var assetRows = await _unitOfWork.Repository<Asset>().GetAsync(a => a.Id == verification.AssetId);
            var asset = assetRows.FirstOrDefault();
            if (asset == null) return false;

            verification.VerificationDate = DateTime.UtcNow;
            verification.CreatedAt = DateTime.UtcNow;

            // Maintain Asset State
            asset.LastAuditDate = DateTime.UtcNow;
            if (verification.IsFound)
            {
                // Update condition if provided
                // asset.Condition = ... (if we had a direct mapping)
            }
            
            await _unitOfWork.Repository<AuditVerification>().AddAsync(verification);
            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);

            // Log high-fidelity event
            var auditEvent = new AssetEvent
            {
                CompanyId = asset.CompanyId,
                AssetId = asset.Id,
                ActionType = "SECURE_AUDIT",
                Description = $"Structured Audit: {cycle.Name}. Result: {(verification.IsFound ? "Found" : "Missing")}. Scanner: {verification.ScannedQRId ?? "Manual"}",
                PerformedBy = verification.AuditorId.ToString(),
                DeviceInfo = "Handheld Node",
                IPAddress = verification.GPSLocation ?? "0.0.0.0",
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<AssetEvent>().AddAsync(auditEvent);
            await _unitOfWork.CompleteAsync();

            return true;
        }
    }
}
