using AssetManagement.Application.DTOs;
using AssetManagement.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AssetManagement.Application.Interfaces
{
    public interface IProcurementService
    {
        Task<ProcurementRequest> CreateRequestAsync(CreateProcurementRequestDto dto);
        Task<ProcurementRequest?> ApproveStageAsync(int requestId, int userId, string comments);
        Task<ProcurementRequest?> GetRequestByIdAsync(int id);
        Task<IEnumerable<ProcurementRequest>> GetAllRequestsAsync();
        Task<bool> RecordGRNAsync(int requestId, string grnNumber);
        Task<bool> DeclineRequestAsync(int requestId, string reason);
    }
}
