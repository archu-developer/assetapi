using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface ISparePartRequestService
    {
        // Branch user operations
        Task<SparePartRequestDto> CreateRequestAsync(int branchId, int userId, CreateSparePartRequestDto dto);
        Task<SparePartRequestDto?> UpdateRequestAsync(int requestId, int userId, UpdateSparePartRequestDto dto);
        Task<bool> SubmitRequestAsync(int requestId, int userId);
        Task<bool> CancelRequestAsync(int requestId, int userId);
        Task<IEnumerable<SparePartRequestDto>> GetMyBranchRequestsAsync(int branchId);
        Task<SparePartRequestDto?> GetRequestByIdAsync(int requestId);

        // Admin operations
        Task<IEnumerable<SparePartRequestDto>> GetAllRequestsAsync(string? status = null, int? branchId = null);
        Task<SparePartRequestDto?> ReviewRequestAsync(int requestId, int adminUserId, ReviewSparePartRequestDto dto);
        Task<List<TransferDto>> FulfillRequestAsync(int requestId, int adminUserId, FulfillRequestDto dto);
    }
}
