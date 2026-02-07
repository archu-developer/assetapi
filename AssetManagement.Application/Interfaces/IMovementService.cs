using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IMovementService
    {
        Task<Asset?> TransferAssetAsync(int assetId, int? targetBranchId, int? targetDeptId, int? targetEmployeeId, string reason);
        Task<IEnumerable<AssetEvent>> GetMovementHistoryAsync(int assetId);
    }
}
