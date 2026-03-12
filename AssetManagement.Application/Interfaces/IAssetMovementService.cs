using AssetManagement.Application.DTOs;
using AssetManagement.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AssetManagement.Application.Interfaces
{
    public interface IAssetMovementService
    {
        Task<AssetMovementRequest> RequestTransferAsync(AssetMovementRequest request);
        Task<AssetMovementRequest?> ApproveTransferAsync(int requestId, int userId);
        Task<AssetMovementRequest?> DispatchPartsAsync(int requestId);
        Task<AssetMovementRequest?> AcknowledgeReceiptAsync(int requestId, int userId);
        Task<IEnumerable<AssetMovementRequest>> GetPendingMovementsAsync();
        Task<IEnumerable<StockTransaction>> GetMovementHistoryAsync(int assetMasterId);

        // Phase 2: Admin-initiated transfer (push model)
        Task<List<TransferDto>> CreateAdminTransferAsync(int adminUserId, CreateTransferDto dto);
        Task<IEnumerable<TransferDto>> GetAllTransfersAsync();
        Task<IEnumerable<TransferDto>> GetBranchTransfersAsync(int branchId);
        Task<IEnumerable<StockTransaction>> GetBranchTransferHistoryAsync(int branchId);

        // Transfer Condition Images
        Task<List<TransferImageDto>> SaveTransferImagesAsync(int transferId, List<string> imageUrls, int uploadedById, int? assetUnitId = null);
        Task<List<TransferImageDto>> GetTransferImagesAsync(int transferId);
        Task<List<TransferImageDto>> SaveAssetUnitImagesAsync(int assetUnitId, List<string> imageUrls, int uploadedById);
        Task<List<TransferImageDto>> GetAssetUnitImagesAsync(int assetUnitId);

        // Insurance Expiry Alerts (sub-branch transferred assets only)
        Task<List<InsuranceExpiryAlertDto>> GetInsuranceExpiryAlertsAsync();
    }
}
