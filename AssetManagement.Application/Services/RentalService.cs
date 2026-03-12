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
                BranchId = dto.BranchId,
                RentalStartDate = dto.RentalStartDate,
                RentalEndDate = dto.RentalEndDate,
                MonthlyAmount = dto.MonthlyAmount,
                Status = "Active"
            };

            await _unitOfWork.Repository<RentalAgreement>().AddAsync(rental);

            // Update asset unit
            unit.PurchaseType = "Rental";
            unit.Status = "Assigned";
            unit.BranchId = dto.BranchId;
            await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

            await _unitOfWork.CompleteAsync();

            // Log lifecycle event
            await _lifecycleService.LogEventAsync(dto.AssetUnitId, "Rented",
                $"Rental agreement created. Monthly: {dto.MonthlyAmount:C}. Period: {dto.RentalStartDate:yyyy-MM-dd} to {dto.RentalEndDate:yyyy-MM-dd}",
                dto.BranchId, adminUserId);

            return await MapToDto(rental);
        }

        public async Task<RentalAgreementDto?> ReturnRentalAsync(int rentalId, ReturnRentalDto dto, int adminUserId)
        {
            var rental = await _unitOfWork.Repository<RentalAgreement>().GetByIdAsync(rentalId);
            if (rental == null) return null;

            // Get the main warehouse branch (RK BAJAJ)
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
                $"Branch requested return. Notes: {dto.ReturnRequestNotes}",
                rental.BranchId, branchUserId);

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

        public async Task<IEnumerable<RentalAgreementDto>> GetBranchRentalsAsync(int branchId)
        {
            var rentals = await _unitOfWork.Repository<RentalAgreement>().GetAsync(r => r.BranchId == branchId);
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

        private async Task<RentalAgreementDto> MapToDto(RentalAgreement rental)
        {
            var unit = await _unitOfWork.Repository<AssetUnit>().GetAsync(
                u => u.Id == rental.AssetUnitId, false, "AssetMaster");
            var assetUnit = unit.FirstOrDefault();
            var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(rental.BranchId);
            var today = DateTime.UtcNow.Date;

            var returnImages = await _unitOfWork.Repository<AssetTransferImage>()
                .GetAsync(i => i.RentalAgreementId == rental.Id);

            return new RentalAgreementDto
            {
                Id = rental.Id,
                AssetUnitId = rental.AssetUnitId,
                SerialNumber = assetUnit?.SerialNumber ?? "",
                AssetName = assetUnit?.AssetMaster?.AssetName ?? "",
                BranchId = rental.BranchId,
                BranchName = branch?.Name ?? "",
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
