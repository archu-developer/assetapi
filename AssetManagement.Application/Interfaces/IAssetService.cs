using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IAssetService
    {
        Task<List<Asset>> CreateAssetsFromProcurementAsync(int procurementRequestId, List<AssetCreationDto> assets, int receivedById);
        Task TransferAssetsAsync(AssetTransferDto transferDto, int performedById);
        Task<Asset?> GetAssetByCodeAsync(string assetCode);
        Task<Asset?> GetAssetByIdAsync(int id);
        Task<List<Asset>> GetAssetsAsync(int? locationType, int? locationId, int? assetMasterId = null);
        Task<IEnumerable<Asset>> GetExpiringAssetsAsync(int days);
        Task<Asset> UpdateAssetAsync(int id, UpdateAssetDto dto);
        Task<List<Asset>> GetUnitsByAssetMasterAsync(int assetMasterId);
        Task<List<AssetUnit>> GetAssetUnitsWithImagesAsync(int assetMasterId, int branchId);
    }
}
