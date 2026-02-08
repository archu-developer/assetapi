using AssetManagement.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AssetManagement.Application.Interfaces
{
    public interface IProcurementService
    {
        Task<ProcurementRequest> CreateRequestAsync(ProcurementRequest request);
        Task<ProcurementRequest?> ApproveStageAsync(int requestId, int userId, string comments);
        Task<ProcurementRequest?> GetRequestByIdAsync(int id);
        Task<IEnumerable<ProcurementRequest>> GetPendingRequestsAsync();
        Task<bool> RecordGRNAsync(int requestId, string grnNumber, List<string> serialNumbers);
    }
}
