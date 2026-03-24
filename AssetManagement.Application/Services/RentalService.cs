using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class RentalService : IRentalService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;
        private readonly IAssetLifecycleService _lifecycleService;

        public RentalService(IUnitOfWork unitOfWork, ITenantService tenantService, IAssetLifecycleService lifecycleService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
            _lifecycleService = lifecycleService;
        }

        public async Task<RentalAgreementDto> CreateRentalAsync(CreateRentalAgreementDto dto, int adminUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? 1;
            var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(dto.AssetUnitId);
            if (unit == null) throw new InvalidOperationException("Asset unit not found.");
            if (unit.Status != "Available") throw new InvalidOperationException("Asset unit is not available for rental.");

            var rental = new RentalAgreement
            {
                CompanyId = companyId,
                AssetUnitId = dto.AssetUnitId,
                VendorId = dto.VendorId,
                RentalStartDate = dto.RentalStartDate,
                RentalEndDate = dto.RentalEndDate,
                MonthlyAmount = dto.MonthlyAmount,
                Status = "Active"
            };

            await _unitOfWork.Repository<RentalAgreement>().AddAsync(rental);

            // Update asset unit
            unit.PurchaseType = "Rental";
            unit.Status = "Assigned";
            await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

            await _unitOfWork.CompleteAsync();

            // Log lifecycle event
            await _lifecycleService.LogEventAsync(dto.AssetUnitId, "Rented",
                $"Rental agreement created. Monthly: {dto.MonthlyAmount:C}. Period: {dto.RentalStartDate:yyyy-MM-dd} to {dto.RentalEndDate:yyyy-MM-dd}",
                null, adminUserId);

            return await MapToDto(rental);
        }

        public async Task<RentalAgreementDto?> ReturnRentalAsync(int rentalId, ReturnRentalDto dto, int adminUserId)
        {
            var rental = await _unitOfWork.Repository<RentalAgreement>().GetByIdAsync(rentalId);
            if (rental == null) return null;

            // Get the main warehouse branch (RK GROUPS)
            var branches = await _unitOfWork.Repository<Branch>().GetAsync(
                b => b.OrganizationType != null &&
                     (b.OrganizationType.Equals("MainBranch", StringComparison.OrdinalIgnoreCase) ||
                      b.OrganizationType.Equals("Main", StringComparison.OrdinalIgnoreCase)));
            var mainBranch = branches.FirstOrDefault();
            int returnBranchId = mainBranch?.Id ?? 1;

            rental.Status = dto.PenaltyAmount > 0 ? "PenaltyApplied" : "Returned";
            rental.PenaltyAmount = dto.PenaltyAmount;
            rental.InspectionNotes = dto.InspectionNotes;
            rental.ReturnedAt = DateTime.UtcNow;
            rental.InspectedById = adminUserId;
            await _unitOfWork.Repository<RentalAgreement>().UpdateAsync(rental);

            // Return asset to main warehouse
            var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(rental.AssetUnitId);
            if (unit != null)
            {
                int subBranchId = unit.BranchId;
                unit.BranchId = returnBranchId;
                unit.Status = "Available";
                unit.PurchaseType = "FullPurchase";
                await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

                // Sync Asset record so branch stock view reflects the return
                var matchingAssets = await _unitOfWork.Repository<Asset>().GetAsync(
                    a => a.SerialNumber == unit.SerialNumber && a.AssetMasterId == unit.AssetMasterId);
                var asset = matchingAssets.FirstOrDefault();
                if (asset != null)
                {
                    asset.CurrentLocationId = returnBranchId;
                    asset.CurrentLocationType = AssetLocationType.Branch;
                    await _unitOfWork.Repository<Asset>().UpdateAsync(asset);

                    // Decrease sub-branch stock
                    var subStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(
                        s => s.AssetMasterId == unit.AssetMasterId && s.BranchId == subBranchId);
                    var subStock = subStocks.FirstOrDefault();
                    if (subStock != null && subStock.AvailableQuantity > 0)
                    {
                        subStock.AvailableQuantity--;
                        await _unitOfWork.Repository<BranchStock>().UpdateAsync(subStock);
                    }

                    // Increase main branch stock (create if missing)
                    var mainStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(
                        s => s.AssetMasterId == unit.AssetMasterId && s.BranchId == returnBranchId);
                    var mainStock = mainStocks.FirstOrDefault();
                    if (mainStock != null)
                    {
                        mainStock.AvailableQuantity++;
                        await _unitOfWork.Repository<BranchStock>().UpdateAsync(mainStock);
                    }
                    else
                    {
                        await _unitOfWork.Repository<BranchStock>().AddAsync(new BranchStock
                        {
                            CompanyId = rental.CompanyId,
                            AssetMasterId = unit.AssetMasterId,
                            BranchId = returnBranchId,
                            AvailableQuantity = 1,
                            MinimumStockLevel = 0
                        });
                    }
                }
            }

            await _unitOfWork.CompleteAsync();

            // Log lifecycle event
            await _lifecycleService.LogEventAsync(rental.AssetUnitId, "Returned",
                $"Rental returned. Penalty: {dto.PenaltyAmount:C}. Notes: {dto.InspectionNotes}",
                returnBranchId, adminUserId);

            return await MapToDto(rental);
        }

        public async Task<RentalAgreementDto?> RequestReturnAsync(int rentalId, RequestReturnDto dto, int branchUserId)
        {
            var rental = await _unitOfWork.Repository<RentalAgreement>().GetByIdAsync(rentalId);
            if (rental == null) return null;
            if (rental.Status != "Active")
                throw new InvalidOperationException("Only active rentals can be submitted for return.");

            rental.Status = "PendingReturn";
            rental.ReturnRequestedAt = DateTime.UtcNow;
            rental.ReturnRequestNotes = dto.ReturnRequestNotes;
            rental.ReturnRequestedById = branchUserId;
            await _unitOfWork.Repository<RentalAgreement>().UpdateAsync(rental);
            await _unitOfWork.CompleteAsync();

            await _lifecycleService.LogEventAsync(rental.AssetUnitId, "ReturnRequested",
                $"Return requested. Notes: {dto.ReturnRequestNotes}",
                null, branchUserId);

            return await MapToDto(rental);
        }

        public async Task<List<TransferImageDto>> SaveReturnImagesAsync(int rentalId, List<string> imageUrls, int uploadedById)
        {
            var rental = await _unitOfWork.Repository<RentalAgreement>().GetByIdAsync(rentalId);
            if (rental == null) throw new InvalidOperationException("Rental not found.");

            var companyId = _tenantService.GetCompanyId() ?? 1;
            var images = new List<AssetTransferImage>();
            foreach (var url in imageUrls)
            {
                var img = new AssetTransferImage
                {
                    CompanyId = companyId,
                    RentalAgreementId = rentalId,
                    ImageUrl = url,
                    UploadedById = uploadedById,
                    UploadedAt = DateTime.UtcNow
                };
                await _unitOfWork.Repository<AssetTransferImage>().AddAsync(img);
                images.Add(img);
            }
            await _unitOfWork.CompleteAsync();

            return images.Select(i => new TransferImageDto
            {
                Id = i.Id,
                ImageUrl = i.ImageUrl,
                Caption = i.Caption,
                UploadedAt = i.UploadedAt
            }).ToList();
        }

        public async Task<IEnumerable<RentalAgreementDto>> GetAllRentalsAsync(string? status = null)
        {
            var rentals = string.IsNullOrEmpty(status)
                ? await _unitOfWork.Repository<RentalAgreement>().GetAllAsync()
                : await _unitOfWork.Repository<RentalAgreement>().GetAsync(r => r.Status == status);

            var result = new List<RentalAgreementDto>();
            foreach (var r in rentals.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<IEnumerable<RentalAgreementDto>> GetBranchRentalsAsync(int vendorId)
        {
            var rentals = await _unitOfWork.Repository<RentalAgreement>().GetAsync(r => r.VendorId == vendorId);
            var result = new List<RentalAgreementDto>();
            foreach (var r in rentals.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<RentalAgreementDto?> GetRentalByIdAsync(int rentalId)
        {
            var rental = await _unitOfWork.Repository<RentalAgreement>().GetByIdAsync(rentalId);
            if (rental == null) return null;
            return await MapToDto(rental);
        }

        public async Task<IEnumerable<RentalAgreementDto>> GetExpiringRentalsAsync(int daysThreshold = 30)
        {
            var cutoff = DateTime.UtcNow.Date.AddDays(daysThreshold);
            var rentals = await _unitOfWork.Repository<RentalAgreement>()
                .GetAsync(r => r.Status == "Active" && r.RentalEndDate <= cutoff);
            var result = new List<RentalAgreementDto>();
            foreach (var r in rentals.OrderBy(r => r.RentalEndDate))
                result.Add(await MapToDto(r));
            return result;
        }

        // ── Rental Extension ──

        public async Task<RentalExtensionRequestDto> CreateExtensionRequestAsync(int rentalId, int branchUserId, CreateRentalExtensionRequestDto dto)
        {
            var rental = await _unitOfWork.Repository<RentalAgreement>().GetByIdAsync(rentalId);
            if (rental == null) throw new InvalidOperationException("Rental agreement not found.");
            if (rental.Status != "Active" && rental.Status != "Expired")
                throw new InvalidOperationException("Only active or expired rentals can be extended.");

            var companyId = _tenantService.GetCompanyId() ?? 1;
            var requestNumber = $"RER-{Guid.NewGuid().ToString().Substring(0, 6).ToUpper()}";

            var requestingUser = await _unitOfWork.Repository<User>().GetByIdAsync(branchUserId);
            int requestingBranchId = requestingUser?.BranchId ?? 1;

            var extensionRequest = new RentalExtensionRequest
            {
                CompanyId = companyId,
                RequestNumber = requestNumber,
                RentalAgreementId = rentalId,
                BranchId = requestingBranchId,
                RequestedById = branchUserId,
                CurrentRentalEndDate = rental.RentalEndDate,
                RequestedNewEndDate = dto.RequestedNewEndDate,
                ExtensionAmount = dto.ExtensionAmount,
                Notes = dto.Notes,
                Status = "SUBMITTED"
            };

            await _unitOfWork.Repository<RentalExtensionRequest>().AddAsync(extensionRequest);
            await _unitOfWork.CompleteAsync();

            return await MapExtensionToDto(extensionRequest);
        }

        public async Task<RentalExtensionRequestDto?> ApproveExtensionRequestAsync(int extensionRequestId, int adminUserId, ApproveRentalExtensionRequestDto dto)
        {
            var extensionRequest = await _unitOfWork.Repository<RentalExtensionRequest>().GetByIdAsync(extensionRequestId);
            if (extensionRequest == null) return null;
            if (extensionRequest.Status != "SUBMITTED")
                throw new InvalidOperationException("Only submitted extension requests can be reviewed.");

            extensionRequest.Status = dto.Decision; // APPROVED or REJECTED
            extensionRequest.ReviewedById = adminUserId;
            extensionRequest.ReviewedAt = DateTime.UtcNow;
            extensionRequest.ReviewRemarks = dto.ReviewRemarks;
            await _unitOfWork.Repository<RentalExtensionRequest>().UpdateAsync(extensionRequest);

            if (dto.Decision == "APPROVED")
            {
                var rental = await _unitOfWork.Repository<RentalAgreement>().GetByIdAsync(extensionRequest.RentalAgreementId);
                if (rental != null)
                {
                    rental.RentalEndDate = extensionRequest.RequestedNewEndDate;
                    if (rental.Status == "Expired") rental.Status = "Active";
                    await _unitOfWork.Repository<RentalAgreement>().UpdateAsync(rental);

                    await _lifecycleService.LogEventAsync(rental.AssetUnitId, "RentalExtended",
                        $"Rental agreement extended to {extensionRequest.RequestedNewEndDate:yyyy-MM-dd}. Extension amount: {extensionRequest.ExtensionAmount:C}",
                        null, adminUserId);
                }
            }

            await _unitOfWork.CompleteAsync();
            return await MapExtensionToDto(extensionRequest);
        }

        public async Task<IEnumerable<RentalExtensionRequestDto>> GetExtensionRequestsAsync(string? status = null)
        {
            var requests = string.IsNullOrEmpty(status)
                ? await _unitOfWork.Repository<RentalExtensionRequest>().GetAllAsync()
                : await _unitOfWork.Repository<RentalExtensionRequest>().GetAsync(r => r.Status == status);

            var result = new List<RentalExtensionRequestDto>();
            foreach (var r in requests.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapExtensionToDto(r));
            return result;
        }

        public async Task<IEnumerable<RentalExtensionRequestDto>> GetBranchExtensionRequestsAsync(int branchId)
        {
            var requests = await _unitOfWork.Repository<RentalExtensionRequest>().GetAsync(r => r.BranchId == branchId);
            var result = new List<RentalExtensionRequestDto>();
            foreach (var r in requests.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapExtensionToDto(r));
            return result;
        }

        private async Task<RentalExtensionRequestDto> MapExtensionToDto(RentalExtensionRequest req)
        {
            var rental = await _unitOfWork.Repository<RentalAgreement>().GetByIdAsync(req.RentalAgreementId);
            var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(req.BranchId);
            var requestedBy = await _unitOfWork.Repository<User>().GetByIdAsync(req.RequestedById);
            string? reviewedByName = null;
            if (req.ReviewedById.HasValue)
            {
                var reviewer = (await _unitOfWork.Repository<User>().GetAsync(u => u.Id == req.ReviewedById.Value)).FirstOrDefault();
                reviewedByName = reviewer?.Username;
            }

            string assetName = "", serialNumber = "";
            if (rental != null)
            {
                var units = await _unitOfWork.Repository<AssetUnit>().GetAsync(u => u.Id == rental.AssetUnitId, false, "AssetMaster");
                var unit = units.FirstOrDefault();
                assetName = unit?.AssetMaster?.AssetName ?? "";
                serialNumber = unit?.SerialNumber ?? "";
            }

            return new RentalExtensionRequestDto
            {
                Id = req.Id,
                RequestNumber = req.RequestNumber,
                RentalAgreementId = req.RentalAgreementId,
                AssetName = assetName,
                SerialNumber = serialNumber,
                BranchId = req.BranchId,
                BranchName = branch?.Name ?? "",
                RequestedByName = requestedBy?.Username ?? "",
                CurrentRentalEndDate = req.CurrentRentalEndDate,
                RequestedNewEndDate = req.RequestedNewEndDate,
                ExtensionAmount = req.ExtensionAmount,
                Notes = req.Notes,
                Status = req.Status,
                ReviewRemarks = req.ReviewRemarks,
                ReviewedByName = reviewedByName,
                ReviewedAt = req.ReviewedAt,
                CreatedAt = req.CreatedAt
            };
        }

        private async Task<RentalAgreementDto> MapToDto(RentalAgreement rental)
        {
            var unit = await _unitOfWork.Repository<AssetUnit>().GetAsync(
                u => u.Id == rental.AssetUnitId, false, "AssetMaster");
            var assetUnit = unit.FirstOrDefault();
            var vendor = await _unitOfWork.Repository<Vendor>().GetByIdAsync(rental.VendorId);
            var today = DateTime.UtcNow.Date;

            var returnImages = await _unitOfWork.Repository<AssetTransferImage>()
                .GetAsync(i => i.RentalAgreementId == rental.Id);

            return new RentalAgreementDto
            {
                Id = rental.Id,
                AssetUnitId = rental.AssetUnitId,
                SerialNumber = assetUnit?.SerialNumber ?? "",
                AssetName = assetUnit?.AssetMaster?.AssetName ?? "",
                VendorId = rental.VendorId,
                VendorName = vendor?.VendorName ?? "",
                RentalStartDate = rental.RentalStartDate,
                RentalEndDate = rental.RentalEndDate,
                MonthlyAmount = rental.MonthlyAmount,
                PenaltyAmount = rental.PenaltyAmount,
                Status = rental.Status,
                RemainingDays = (rental.RentalEndDate.Date - today).Days,
                InspectionNotes = rental.InspectionNotes,
                ReturnedAt = rental.ReturnedAt,
                ReturnRequestedAt = rental.ReturnRequestedAt,
                ReturnRequestNotes = rental.ReturnRequestNotes,
                ReturnImages = returnImages.Select(i => new TransferImageDto
                {
                    Id = i.Id,
                    ImageUrl = i.ImageUrl,
                    Caption = i.Caption,
                    UploadedAt = i.UploadedAt
                }).ToList(),
                CreatedAt = rental.CreatedAt
            };
        }
    }
}
