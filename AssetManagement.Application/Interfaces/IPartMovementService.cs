using AssetManagement.Application.DTOs;
using AssetManagement.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AssetManagement.Application.Interfaces
{
    public interface IPartMovementService
    {
        Task<PartMovementRequest> RequestTransferAsync(PartMovementRequest request);
        Task<PartMovementRequest?> ApproveTransferAsync(int requestId, int userId);
        Task<PartMovementRequest?> DispatchPartsAsync(int requestId);
        Task<PartMovementRequest?> AcknowledgeReceiptAsync(int requestId, int userId);
        Task<IEnumerable<PartMovementRequest>> GetPendingMovementsAsync();
        Task<IEnumerable<StockTransaction>> GetMovementHistoryAsync(int partMasterId);

        // Phase 2: Admin-initiated transfer (push model)
        Task<List<TransferDto>> CreateAdminTransferAsync(int adminUserId, CreateTransferDto dto);
        Task<IEnumerable<TransferDto>> GetAllTransfersAsync();
        Task<IEnumerable<TransferDto>> GetBranchTransfersAsync(int branchId);
        Task<IEnumerable<StockTransaction>> GetBranchTransferHistoryAsync(int branchId);
    }
}
