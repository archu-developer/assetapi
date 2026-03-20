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
    public class InsuranceExtensionService : IInsuranceExtensionService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;
        private readonly IAssetLifecycleService _lifecycleService;

        public InsuranceExtensionService(IUnitOfWork unitOfWork, ITenantService tenantService, IAssetLifecycleService lifecycleService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
            _lifecycleService = lifecycleService;
        }

        public async Task<InsuranceExtensionRequestDto> CreateAsync(CreateInsuranceExtensionRequestDto dto, int requestedById, int branchId)
        {
            var companyId = _tenantService.GetCompanyId() ?? 1;

            var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(dto.AssetUnitId);
            if (unit == null) throw new InvalidOperationException("Asset unit not found.");

            var request = new InsuranceExtensionRequest
            {
                CompanyId = companyId,
                RequestNumber = $"IER-{Guid.NewGuid().ToString()[..6].ToUpper()}",
                AssetUnitId = dto.AssetUnitId,
                BranchId = branchId,
                RequestedById = requestedById,
                CurrentInsuranceEndDate = unit.InsuranceEndDate,
                CurrentPolicyNumber = unit.InsurancePolicyNumber,
                RequestedNewEndDate = dto.RequestedNewEndDate,
                NewPolicyNumber = dto.NewPolicyNumber,
                InsuranceProvider = dto.InsuranceProvider,
                Notes = dto.Notes,
                Status = "SUBMITTED"
            };

            await _unitOfWork.Repository<InsuranceExtensionRequest>().AddAsync(request);
            await _unitOfWork.CompleteAsync();

            return await MapToDto(request);
        }

        public async Task<IEnumerable<InsuranceExtensionRequestDto>> GetMyRequestsAsync(int branchId)
        {
            var requests = await _unitOfWork.Repository<InsuranceExtensionRequest>()
                .GetAsync(r => r.BranchId == branchId);
            var result = new List<InsuranceExtensionRequestDto>();
            foreach (var r in requests.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<IEnumerable<InsuranceExtensionRequestDto>> GetAllAsync(string? status = null)
        {
            var requests = string.IsNullOrEmpty(status)
                ? await _unitOfWork.Repository<InsuranceExtensionRequest>().GetAllAsync()
                : await _unitOfWork.Repository<InsuranceExtensionRequest>().GetAsync(r => r.Status == status);
            var result = new List<InsuranceExtensionRequestDto>();
            foreach (var r in requests.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<InsuranceExtensionRequestDto?> GetByIdAsync(int id)
        {
            var request = await _unitOfWork.Repository<InsuranceExtensionRequest>().GetByIdAsync(id);
            if (request == null) return null;
            return await MapToDto(request);
        }

        public async Task<InsuranceExtensionRequestDto?> ReviewAsync(int id, ReviewInsuranceExtensionDto dto, int adminUserId)
        {
            var request = await _unitOfWork.Repository<InsuranceExtensionRequest>().GetByIdAsync(id);
            if (request == null) return null;
            if (request.Status != "SUBMITTED")
                throw new InvalidOperationException("Only SUBMITTED requests can be reviewed.");

            request.Status = dto.Decision; // APPROVED or REJECTED
            request.ReviewedById = adminUserId;
            request.ReviewedAt = DateTime.UtcNow;
            request.ReviewRemarks = dto.ReviewRemarks;
            if (dto.PremiumAmount.HasValue)
                request.PremiumAmount = dto.PremiumAmount.Value;

            if (dto.Decision == "APPROVED")
            {
                // Apply extension to AssetUnit
                var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(request.AssetUnitId);
                if (unit != null)
                {
                    unit.InsuranceEndDate = request.RequestedNewEndDate;
                    if (!string.IsNullOrEmpty(request.NewPolicyNumber))
                        unit.InsurancePolicyNumber = request.NewPolicyNumber;
                    if (!string.IsNullOrEmpty(request.InsuranceProvider))
                    {
                        unit.InsuranceProvider = request.InsuranceProvider;
                        // Also update Asset insurance fields to keep them in sync
                        var matchingAssets = await _unitOfWork.Repository<Asset>()
                            .GetAsync(a => a.SerialNumber == unit.SerialNumber && a.AssetMasterId == unit.AssetMasterId);
                        var asset = matchingAssets.FirstOrDefault();
                        if (asset != null)
                        {
                            asset.InsuranceEndDate = request.RequestedNewEndDate;
                            if (!string.IsNullOrEmpty(request.NewPolicyNumber))
                                asset.InsurancePolicyNumber = request.NewPolicyNumber;
                            asset.InsuranceProvider = request.InsuranceProvider;
                            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
                        }
                    }
                    await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

                    // Log lifecycle event
                    await _lifecycleService.LogEventAsync(
                        request.AssetUnitId,
                        "InsuranceExtended",
                        $"Insurance extended to {request.RequestedNewEndDate:yyyy-MM-dd}. Policy: {request.NewPolicyNumber ?? request.CurrentPolicyNumber}. Premium: {request.PremiumAmount:C}.",
                        request.BranchId,
                        adminUserId);
                }
            }

            await _unitOfWork.Repository<InsuranceExtensionRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();

            return await MapToDto(request);
        }

        private async Task<InsuranceExtensionRequestDto> MapToDto(InsuranceExtensionRequest r)
        {
            var units = await _unitOfWork.Repository<AssetUnit>().GetAsync(u => u.Id == r.AssetUnitId, false, "AssetMaster");
            var unit = units.FirstOrDefault();
            var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(r.BranchId);
            var requestedBy = await _unitOfWork.Repository<User>().GetByIdAsync(r.RequestedById);
            User? reviewedBy = r.ReviewedById.HasValue ? await _unitOfWork.Repository<User>().GetByIdAsync(r.ReviewedById.Value) : null;

            return new InsuranceExtensionRequestDto
            {
                Id = r.Id,
                RequestNumber = r.RequestNumber,
                AssetUnitId = r.AssetUnitId,
                SerialNumber = unit?.SerialNumber ?? "",
                AssetName = unit?.AssetMaster?.AssetName ?? "",
                BranchId = r.BranchId,
                BranchName = branch?.Name ?? "",
                RequestedByName = requestedBy?.Username ?? "",
                CurrentInsuranceEndDate = r.CurrentInsuranceEndDate,
                CurrentPolicyNumber = r.CurrentPolicyNumber,
                RequestedNewEndDate = r.RequestedNewEndDate,
                NewPolicyNumber = r.NewPolicyNumber,
                InsuranceProvider = r.InsuranceProvider,
                PremiumAmount = r.PremiumAmount,
                Notes = r.Notes,
                Status = r.Status,
                ReviewRemarks = r.ReviewRemarks,
                ReviewedByName = reviewedBy?.Username,
                ReviewedAt = r.ReviewedAt,
                CreatedAt = r.CreatedAt
            };
        }
    }
}
