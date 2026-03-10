using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class FinancialService : IFinancialService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public FinancialService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }
        public async Task<decimal> GetInventoryValueAsync(int assetMasterId)
        {
            var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(assetMasterId);
            if (asset == null) return 0;

            var stocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.AssetMasterId == assetMasterId);
            var totalQty = stocks.Sum(s => s.AvailableQuantity + s.ReservedQuantity); // Current sellable/held inventory
            
            // Use SellingPrice for retail / MSRP valuation (consistent with catalog MSRP column)
            return totalQty * (asset?.SellingPrice ?? 0);
        }

        public async Task<decimal> GetPartProfitMarginAsync(int assetMasterId)
        {
            var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(assetMasterId);
            if (asset == null || asset.SellingPrice == 0) return 0;

            var margin = (asset.SellingPrice - asset.WeightedAverageCost) / asset.SellingPrice * 100;
            return Math.Round(margin, 2);
        }

        public async Task<bool> RecordPartScrappingAsync(int assetMasterId, int branchId, int quantity, string reason, int authorizedBy)
        {
            var stocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.AssetMasterId == assetMasterId && s.BranchId == branchId);
            var stock = stocks.FirstOrDefault();
            if (stock == null || stock.AvailableQuantity < quantity) return false;

            var companyId = _tenantService.GetCompanyId() ?? 0;
            var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(assetMasterId);
            
            // Decrease stock
            stock.AvailableQuantity -= quantity;
            await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);
            
            // Audit Trail
            await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
            {
                CompanyId = companyId,
                BranchId = branchId,
                AssetMasterId = assetMasterId,
                Quantity = -quantity,
                DeltaQuantity = -quantity,
                Type = TransactionType.Adjustment,
                TransactionDate = DateTime.UtcNow,
                Remarks = $"SCRAPPED: {reason}. Auth BY: {authorizedBy}",
                UnitCost = asset?.WeightedAverageCost ?? 0,
                UnitPrice = 0,
                CreatedById = authorizedBy
            });

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<object> GetFinancialSummaryAsync()
        {
            // 1. Inventory Stats
            var stocks = await _unitOfWork.Repository<BranchStock>().GetAllAsync();
            var totalQty = stocks.Sum(s => s.AvailableQuantity + s.ReservedQuantity);
            
            // 2. Fetch Assets and calculate valuations
            var assets = await _unitOfWork.Repository<AssetMaster>().GetAllAsync();
            decimal totalValuation = 0;
            var assetList = new List<object>();

            foreach(var asset in assets)
            {
                int partQty = stocks.Where(s => s.AssetMasterId == asset.Id).Sum(s => s.AvailableQuantity + s.ReservedQuantity);
                decimal partValuation = partQty * asset.WeightedAverageCost;
                totalValuation += partValuation;

                if (partQty > 0)
                {
                    assetList.Add(new { 
                        AssetId = asset.Id,
                        AssetCode = asset.AssetNumber,
                        Name = asset.AssetName,
                        OriginalCost = asset.WeightedAverageCost,
                        CurrentValue = asset.WeightedAverageCost,
                        TotalValue = partValuation,
                        StockLevel = partQty
                    });
                }
            }

            // Top 5 Assets by Valuation
            var topAssets = assetList
                .OrderByDescending(a => (decimal)((dynamic)a).TotalValue)
                .Take(5)
                .ToList();

            // 3. Sales Stats - Fetch Paid Invoices
            var paidInvoices = await _unitOfWork.Repository<SalesInvoice>()
                .GetAsync(i => i.Status == InvoiceStatus.Paid, includeProperties: "LineItems");

            var totalRevenue = paidInvoices.Sum(i => i.TotalAmount);
            var totalUnitsSold = paidInvoices.SelectMany(i => i.LineItems).Sum(item => item.Quantity);

            // 4. Revenue Chart (Last 7 Days)
            var endDate = DateTime.UtcNow.Date;
            var startDate = endDate.AddDays(-6); 

            var chartPoints = new List<object>();
            for (var day = startDate; day <= endDate; day = day.AddDays(1))
            {
                var revenue = paidInvoices
                    .Where(i => i.InvoiceDate.Date == day)
                    .Sum(i => i.TotalAmount);
                
                chartPoints.Add(new { Date = day.ToString("MMM dd"), Revenue = revenue });
            }

            decimal avgCost = totalQty > 0 ? assets.Where(p => assets.Any(asset => stocks.Any(s => s.AssetMasterId == asset.Id))).Average(p => p.WeightedAverageCost) : 0;
            // More resilient average cost calculation across all held stock
            decimal totalUnitAvgCost = totalQty > 0 ? totalValuation / totalQty : 0;

            var lowStockItems = assets.Select(p => new 
            {
                p.Id,
                p.AssetNumber,
                p.AssetName,
                StockLevel = stocks.Where(s => s.AssetMasterId == p.Id).Sum(s => s.AvailableQuantity + s.ReservedQuantity)
            }).Where(p => p.StockLevel < 10).ToList();

            return new
            {
                TotalUnitsInStock = totalQty,
                NetworkValuation = totalValuation, // totalCapitalEngaged
                TotalRevenue = totalRevenue,
                TotalUnitsSold = totalUnitsSold,
                RevenueChart = chartPoints,
                AvgWeightedCost = totalUnitAvgCost,
                TopAssets = topAssets,
                BranchCount = stocks.Select(s => s.BranchId).Distinct().Count(),
                LowStockCount = lowStockItems.Count,
                LowStockItems = lowStockItems
            };
        }

        public async Task<IEnumerable<Settlement>> GetDailySalesSummaryAsync(DateTime date)
        {
            var start = date.Date;
            var end = start.AddDays(1);
            return await _unitOfWork.Repository<Settlement>()
                .GetAsync(s => s.PaymentDate >= start && s.PaymentDate < end);
        }
    }
}
