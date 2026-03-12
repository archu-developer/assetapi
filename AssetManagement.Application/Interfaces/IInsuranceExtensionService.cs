using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IInsuranceExtensionService
    {
        Task<InsuranceExtensionRequestDto> CreateAsync(CreateInsuranceExtensionRequestDto dto, int requestedById, int branchId);
        Task<IEnumerable<InsuranceExtensionRequestDto>> GetMyRequestsAsync(int branchId);
        Task<IEnumerable<InsuranceExtensionRequestDto>> GetAllAsync(string? status = null);
        Task<InsuranceExtensionRequestDto?> GetByIdAsync(int id);
        Task<InsuranceExtensionRequestDto?> ReviewAsync(int id, ReviewInsuranceExtensionDto dto, int adminUserId);
    }
}
