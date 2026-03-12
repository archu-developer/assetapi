using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IAssetRequestService
    {
        // Branch user operations
        Task<AssetRequestDto> CreateRequestAsync(int branchId, int userId, CreateAssetRequestDto dto);
        Task<AssetRequestDto?> UpdateRequestAsync(int requestId, int userId, UpdateAssetRequestDto dto);
        Task<bool> SubmitRequestAsync(int requestId, int userId);
        Task<bool> CancelRequestAsync(int requestId, int userId);
        Task<IEnumerable<AssetRequestDto>> GetMyBranchRequestsAsync(int branchId);
        Task<AssetRequestDto?> GetRequestByIdAsync(int requestId);

        // Admin operations
        Task<IEnumerable<AssetRequestDto>> GetAllRequestsAsync(string? status = null, int? branchId = null);
        Task<AssetRequestDto?> ReviewRequestAsync(int requestId, int adminUserId, ReviewAssetRequestDto dto);
        Task<List<TransferDto>> FulfillRequestAsync(int requestId, int adminUserId, FulfillRequestDto dto);
    }
}
