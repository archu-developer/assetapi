using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IServiceIntakeService
    {
        // Branch user operations
        Task<ServiceIntakeDto> CreateIntakeAsync(int branchId, int userId, CreateServiceIntakeDto dto);
        Task<ServiceIntakeDto?> UpdateIntakeAsync(int intakeId, int userId, UpdateServiceIntakeDto dto);
        Task<bool> SubmitIntakeAsync(int intakeId, int userId);
        Task<bool> CancelIntakeAsync(int intakeId, int userId);
        Task<IEnumerable<ServiceIntakeDto>> GetMyBranchIntakesAsync(int branchId);
        Task<ServiceIntakeDto?> GetIntakeByIdAsync(int intakeId);

        // Admin operations
        Task<IEnumerable<ServiceIntakeDto>> GetAllIntakesAsync(string? status = null, int? branchId = null);
        Task<ServiceIntakeDto?> ReviewIntakeAsync(int intakeId, int adminUserId, ReviewServiceIntakeDto dto);
        Task<ServiceIntakeDto?> ReplaceIntakeItemsAsync(int intakeId, int adminUserId, ReplaceServiceIntakeDto dto);
        Task<IEnumerable<ReplacedAssetDto>> GetReplacedAssetsAsync();

        // Repair & Return
        Task<ServiceIntakeDto?> UpdateRepairStatusAsync(int intakeId, UpdateRepairStatusDto dto);

        // On-Site Repair
        Task<ServiceIntakeDto?> AssignTechnicianAsync(int intakeId, AssignTechnicianDto dto);
        Task<ServiceIntakeDto?> UpdateOnSiteRepairAsync(int intakeId, UpdateOnSiteRepairDto dto);

        // Technician CRUD
        Task<IEnumerable<TechnicianDto>> GetTechniciansAsync();
        Task<TechnicianDto> CreateTechnicianAsync(CreateTechnicianDto dto);
        Task<TechnicianDto?> UpdateTechnicianAsync(int id, CreateTechnicianDto dto);
        Task<bool> DeleteTechnicianAsync(int id);
    }
}
