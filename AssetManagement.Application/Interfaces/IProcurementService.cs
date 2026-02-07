using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IProcurementService
    {
        Task<ProcurementRequest> CreateRequestAsync(ProcurementRequest request);
        Task<ProcurementRequest?> ApproveStageAsync(int requestId, int userId, string comments);
        Task<ProcurementRequest?> GetRequestByIdAsync(int id);
        Task<IEnumerable<ProcurementRequest>> GetPendingRequestsAsync();
    }
}
