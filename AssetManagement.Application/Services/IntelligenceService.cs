using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class IntelligenceService : IIntelligenceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;
        private readonly IFinancialService _financialService;

        public IntelligenceService(IUnitOfWork unitOfWork, ITenantService tenantService, IFinancialService financialService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
            _financialService = financialService;
        }

        public async Task RunWarrantyWatchAsync()
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var thresholdDate = DateTime.UtcNow.AddDays(30);
            
            var assets = await _unitOfWork.Repository<Asset>().GetAsync(a => 
                a.WarrantyExpiryDate <= thresholdDate && 
                a.WarrantyExpiryDate > DateTime.UtcNow &&
                a.Status != AssetStatus.Scrapped);

            foreach (var asset in assets)
            {
                // Check if alert already exists
                var existing = await _unitOfWork.Repository<AssetAlert>().GetAsync(a => 
                    a.AssetId == asset.Id && a.AlertType == "WARRANTY" && !a.IsResolved);
                
                if (!existing.Any())
                {
                    await _unitOfWork.Repository<AssetAlert>().AddAsync(new AssetAlert
                    {
                        CompanyId = companyId,
                        AssetId = asset.Id,
                        AlertType = "WARRANTY",
                        Title = "Warranty Expiring Soon",
                        Message = $"Warranty for asset {asset.AssetCode} ({asset.Name}) expires on {asset.WarrantyExpiryDate:yyyy-MM-dd}.",
                        Severity = "Medium"
                    });
                }
            }
            await _unitOfWork.CompleteAsync();
        }

        public async Task RunHoardingDetectionAsync()
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var thresholdDate = DateTime.UtcNow.AddDays(-60);

            var assets = await _unitOfWork.Repository<Asset>().GetAsync(a => 
                a.Status == AssetStatus.Available && 
                (!a.LastModifiedAt.HasValue || a.LastModifiedAt <= thresholdDate));

            foreach (var asset in assets)
            {
                var existing = await _unitOfWork.Repository<AssetAlert>().GetAsync(a => 
                    a.AssetId == asset.Id && a.AlertType == "HOARDING" && !a.IsResolved);

                if (!existing.Any())
                {
                    await _unitOfWork.Repository<AssetAlert>().AddAsync(new AssetAlert
                    {
                        CompanyId = companyId,
                        AssetId = asset.Id,
                        AlertType = "HOARDING",
                        Title = "Potential Asset Hoarding",
                        Message = $"Asset {asset.AssetCode} has been 'Available' but inactive for over 60 days at {asset.Location ?? "Unknown location"}.",
                        Severity = "Low"
                    });
                }
            }
            await _unitOfWork.CompleteAsync();
        }

        public async Task RunStaleMovementDetectionAsync()
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var thresholdDate = DateTime.UtcNow.AddDays(-5);

            var staleMovements = await _unitOfWork.Repository<MovementRequest>().GetAsync(m => 
                m.Status == "DISPATCHED" && 
                m.DispatchDate <= thresholdDate);

            foreach (var movement in staleMovements)
            {
                var existing = await _unitOfWork.Repository<AssetAlert>().GetAsync(a => 
                    a.AssetId == movement.AssetId && a.AlertType == "STALE_MOVEMENT" && !a.IsResolved);

                if (!existing.Any())
                {
                    await _unitOfWork.Repository<AssetAlert>().AddAsync(new AssetAlert
                    {
                        CompanyId = companyId,
                        AssetId = movement.AssetId,
                        AlertType = "STALE_MOVEMENT",
                        Title = "Critical Logistics Discrepancy",
                        Message = $"Asset in transit for > 5 days without target node acknowledgment. Last seen: {movement.SourceBranchId} -> {movement.TargetBranchId}.",
                        Severity = "High"
                    });
                }
            }
            await _unitOfWork.CompleteAsync();
        }

        public async Task<string> GetReplacementRecommendationAsync(int assetId)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(assetId);
            if (asset == null) return "Asset not found.";

            var nbv = await _financialService.GetNetBookValueAsync(assetId);
            
            // Analyze maintenance history
            var maintenance = await _unitOfWork.Repository<MaintenanceRecord>().GetAsync(m => m.AssetId == assetId);
            var totalRepairCost = maintenance.Sum(m => m.Cost);

            // Policy: If repair cost > 40% of NBV, recommend replacement
            if (nbv > 0 && totalRepairCost > (nbv * 0.4m))
            {
                return "REPLACE: Cumulative repair costs have exceeded 40% of the current Net Book Value. Economic life exhausted.";
            }

            if (asset.WarrantyExpiryDate < DateTime.UtcNow)
            {
                return "WATCH: Warranty expired. High maintenance risk.";
            }

            return "MAINTAIN: Asset remains economically viable.";
        }

        public async Task<IEnumerable<AssetAlert>> GetActiveAlertsAsync()
        {
            return await _unitOfWork.Repository<AssetAlert>().GetAsync(a => !a.IsResolved);
        }

        public async Task ResolveAlertAsync(int alertId)
        {
            var alert = await _unitOfWork.Repository<AssetAlert>().GetByIdAsync(alertId);
            if (alert != null)
            {
                alert.IsResolved = true;
                alert.ResolvedAt = DateTime.UtcNow;
                await _unitOfWork.Repository<AssetAlert>().UpdateAsync(alert);
                await _unitOfWork.CompleteAsync();
            }
        }
    }
}
