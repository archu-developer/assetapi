using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IRentalService
    {
        Task<RentalAgreementDto> CreateRentalAsync(CreateRentalAgreementDto dto, int adminUserId);
        Task<RentalAgreementDto?> ReturnRentalAsync(int rentalId, ReturnRentalDto dto, int adminUserId);
        Task<IEnumerable<RentalAgreementDto>> GetAllRentalsAsync(string? status = null);
        Task<IEnumerable<RentalAgreementDto>> GetBranchRentalsAsync(int branchId);
        Task<RentalAgreementDto?> GetRentalByIdAsync(int rentalId);
        Task<IEnumerable<RentalAgreementDto>> GetExpiringRentalsAsync(int daysThreshold = 30);
    }
}
