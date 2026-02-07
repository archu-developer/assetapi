using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class MovementService : IMovementService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public MovementService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<Asset?> TransferAssetAsync(int assetId, int? targetBranchId, int? targetDeptId, int? targetEmployeeId, string reason)
        {
            var requests = await _unitOfWork.Repository<Asset>().GetAsync(a => a.Id == assetId);
            var asset = requests.FirstOrDefault();
            if (asset == null) return null;

            var companyId = _tenantService.GetCompanyId() ?? 0;
            
            // Capture Source State
            var sourceBranch = asset.BranchId;
            var sourceDept = asset.DepartmentId;
            var sourceUser = asset.CurrentEmployeeId;

            // Update Asset State
            if (targetBranchId.HasValue) asset.BranchId = targetBranchId.Value;
            if (targetDeptId.HasValue) asset.DepartmentId = targetDeptId.Value;
            if (targetEmployeeId.HasValue) asset.CurrentEmployeeId = targetEmployeeId.Value;

            asset.LastModifiedAt = DateTime.UtcNow;
            
            // Create Immutable Lifecycle Event
            var movementEvent = new AssetEvent
            {
                CompanyId = companyId,
                AssetId = assetId,
                ActionType = "MOVEMENT",
                Description = reason,
                SourceLocation = $"Branch: {sourceBranch}, Dept: {sourceDept}",
                TargetLocation = $"Branch: {targetBranchId}, Dept: {targetDeptId}",
                SourceUser = sourceUser?.ToString(),
                TargetUser = targetEmployeeId?.ToString(),
                PerformedBy = "System", // Should be actual user from claims
                DeviceInfo = "API Node",
                IPAddress = "127.0.0.1",
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            await _unitOfWork.Repository<AssetEvent>().AddAsync(movementEvent);
            await _unitOfWork.CompleteAsync();

            return asset;
        }

        public async Task<IEnumerable<AssetEvent>> GetMovementHistoryAsync(int assetId)
        {
            return await _unitOfWork.Repository<AssetEvent>().GetAsync(e => e.AssetId == assetId && e.ActionType == "MOVEMENT");
        }
    }
}
