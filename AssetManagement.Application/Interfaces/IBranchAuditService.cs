using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IBranchAuditService
    {
        Task<BranchAuditDto> CreateAuditAsync(int branchId, int userId, CreateBranchAuditDto dto);
        Task<bool> SubmitAuditAsync(int auditId, int userId);
        Task<IEnumerable<BranchAuditDto>> GetMyAuditsAsync(int branchId);
        Task<BranchAuditDto?> GetAuditByIdAsync(int auditId);
        Task<IEnumerable<BranchAuditDto>> GetAllAuditsAsync(string? status = null, int? branchId = null);
        Task<BranchAuditDto?> ReviewAuditAsync(int auditId, int adminUserId, ReviewBranchAuditDto dto);
    }
}
