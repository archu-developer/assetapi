using AssetManagement.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AssetManagement.Application.Interfaces
{
    public interface IMovementService
    {
        Task<MovementRequest> RequestTransferAsync(MovementRequest request);
        Task<MovementRequest?> ApproveTransferAsync(int requestId, int userId);
        Task<MovementRequest?> DispatchAssetAsync(int requestId);
        Task<MovementRequest?> AcknowledgeReceiptAsync(int requestId, int userId);
        Task<IEnumerable<MovementRequest>> GetPendingMovementsAsync();
        Task<IEnumerable<AssetEvent>> GetMovementHistoryAsync(int assetId);
    }
}
