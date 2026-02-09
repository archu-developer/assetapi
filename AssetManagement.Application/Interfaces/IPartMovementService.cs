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
    }
}
