using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IRentalService
    {
        Task<RentalAgreementDto> CreateRentalAsync(CreateRentalAgreementDto dto, int adminUserId);
        Task<RentalAgreementDto?> ReturnRentalAsync(int rentalId, ReturnRentalDto dto, int adminUserId);
        Task<RentalAgreementDto?> RequestReturnAsync(int rentalId, RequestReturnDto dto, int branchUserId);
        Task<List<TransferImageDto>> SaveReturnImagesAsync(int rentalId, List<string> imageUrls, int uploadedById);
        Task<IEnumerable<RentalAgreementDto>> GetAllRentalsAsync(string? status = null);
        Task<IEnumerable<RentalAgreementDto>> GetBranchRentalsAsync(int branchId);
        Task<RentalAgreementDto?> GetRentalByIdAsync(int rentalId);
        Task<IEnumerable<RentalAgreementDto>> GetExpiringRentalsAsync(int daysThreshold = 30);

        // Rental Extension
        Task<RentalExtensionRequestDto> CreateExtensionRequestAsync(int rentalId, int branchUserId, CreateRentalExtensionRequestDto dto);
        Task<RentalExtensionRequestDto?> ApproveExtensionRequestAsync(int extensionRequestId, int adminUserId, ApproveRentalExtensionRequestDto dto);
        Task<IEnumerable<RentalExtensionRequestDto>> GetExtensionRequestsAsync(string? status = null);
        Task<IEnumerable<RentalExtensionRequestDto>> GetBranchExtensionRequestsAsync(int branchId);
    }
}
