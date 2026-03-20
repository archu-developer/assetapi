using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IAssetLifecycleService
    {
        // Asset Unit queries
        Task<IEnumerable<AssetUnitListDto>> GetAllAssetUnitsAsync(int? branchId = null, string? status = null, int? assetMasterId = null);
        Task<AssetUnitDetailDto?> GetAssetUnitDetailAsync(int assetUnitId);
        Task<IEnumerable<AssetUnitListDto>> GetBranchAssetUnitsAsync(int branchId);

        // Lifecycle events
        Task LogEventAsync(int assetUnitId, string eventType, string description, int? branchId = null, int? performedById = null);
        Task<IEnumerable<AssetLifecycleEventDto>> GetLifecycleEventsAsync(int assetUnitId);

        // Insurance management
        Task<AssetUnitDetailDto?> ExtendInsuranceAsync(int assetUnitId, ExtendInsuranceDto dto, int adminUserId);
        Task<AssetUnitDetailDto?> UpdateAssetUnitInsuranceAsync(int assetUnitId, UpdateAssetUnitInsuranceDto dto);

        // Status management
        Task<bool> UpdateAssetUnitStatusAsync(int assetUnitId, string status, string reason, int adminUserId);

        // Dashboard
        Task<AdminDashboardDto> GetAdminDashboardAsync();
    }
}
