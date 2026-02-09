using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class InventoryIntelligenceService : IIntelligenceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public InventoryIntelligenceService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task RunWarrantyWatchAsync()
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            
            // Low Stock Detection across all branches
            var stocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => 
                s.AvailableQuantity <= s.MinimumStockLevel);

            foreach (var stock in stocks)
            {
                var existing = await _unitOfWork.Repository<AssetAlert>().GetAsync(a => 
                    a.PartMasterId == stock.PartMasterId && a.BranchId == stock.BranchId && a.AlertType == "LOW_STOCK" && !a.IsResolved);
                
                if (!existing.Any())
                {
                    await _unitOfWork.Repository<AssetAlert>().AddAsync(new AssetAlert
                    {
                        CompanyId = companyId,
                        PartMasterId = stock.PartMasterId,
                        BranchId = stock.BranchId,
                        AlertType = "LOW_STOCK",
                        Title = "Reorder Required",
                        Message = $"Stock at Branch {stock.BranchId} is at {stock.AvailableQuantity}, below minimum level of {stock.MinimumStockLevel}.",
                        Severity = "High"
                    });
                }
            }
            await _unitOfWork.CompleteAsync();
        }

        public async Task RunHoardingDetectionAsync()
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var thresholdDate = DateTime.UtcNow.AddDays(-90);

            // Detection of "Dead Stock" (No transactions for 90 days)
            var stocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.AvailableQuantity > 0);

            foreach (var stock in stocks)
            {
                var lastTrans = await _unitOfWork.Repository<StockTransaction>().GetAsync(t => 
                    t.PartMasterId == stock.PartMasterId && t.BranchId == stock.BranchId);
                
                var lastDate = lastTrans.OrderByDescending(t => t.TransactionDate).FirstOrDefault()?.TransactionDate ?? stock.CreatedAt;

                if (lastDate <= thresholdDate)
                {
                    var existing = await _unitOfWork.Repository<AssetAlert>().GetAsync(a => 
                        a.PartMasterId == stock.PartMasterId && a.BranchId == stock.BranchId && a.AlertType == "DEAD_STOCK" && !a.IsResolved);

                    if (!existing.Any())
                    {
                        await _unitOfWork.Repository<AssetAlert>().AddAsync(new AssetAlert
                        {
                            CompanyId = companyId,
                            PartMasterId = stock.PartMasterId,
                            BranchId = stock.BranchId,
                            AlertType = "DEAD_STOCK",
                            Title = "Dead Stock Alert",
                            Message = $"No movement for over 90 days at Branch {stock.BranchId}. Current Available: {stock.AvailableQuantity}.",
                            Severity = "Low"
                        });
                    }
                }
            }
            await _unitOfWork.CompleteAsync();
        }

        public async Task RunStaleMovementDetectionAsync()
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var thresholdDate = DateTime.UtcNow.AddDays(-7);

            var staleMovements = await _unitOfWork.Repository<PartMovementRequest>().GetAsync(m => 
                m.Status == "DISPATCHED" && 
                m.DispatchDate <= thresholdDate);

            foreach (var movement in staleMovements)
            {
                var existing = await _unitOfWork.Repository<AssetAlert>().GetAsync(a => 
                    a.PartMasterId == movement.PartMasterId && a.AlertType == "STALE_TRANSIT" && !a.IsResolved);

                if (!existing.Any())
                {
                    await _unitOfWork.Repository<AssetAlert>().AddAsync(new AssetAlert
                    {
                        CompanyId = companyId,
                        PartMasterId = movement.PartMasterId,
                        AlertType = "STALE_TRANSIT",
                        Title = "Transit Delay",
                        Message = $"Qty {movement.Quantity} in transit for > 7 days. Trip: {movement.SourceBranchId} -> {movement.TargetBranchId}.",
                        Severity = "Medium"
                    });
                }
            }
            await _unitOfWork.CompleteAsync();
        }

        public async Task<string> GetReplacementRecommendationAsync(int partMasterId)
        {
            var stocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == partMasterId);
            var totalAvailable = stocks.Sum(s => s.AvailableQuantity);
            var minLimit = stocks.FirstOrDefault()?.MinimumStockLevel ?? 5;

            if (totalAvailable <= minLimit)
            {
                return "REORDER: Total network stock is below safety threshold.";
            }

            return "OPTIMAL: Stock levels are healthy.";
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
