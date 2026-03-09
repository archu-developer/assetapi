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
    }
}
