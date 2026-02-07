using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Infrastructure.Services
{
    public class FinancialService : IFinancialService
    {
        private readonly IUnitOfWork _unitOfWork;
        private const int DefaultUsefulLifeYears = 5;

        public FinancialService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<FinancialDashboardDto> GetFinancialDashboardAsync()
        {
            var assets = await _unitOfWork.Repository<Asset>().GetAllAsync();
            var valuationTasks = assets.Select(CalculateValuation).ToList();
            var valuations = valuationTasks; // Since CalculateValuation is synchronous in this context

            var totalInvestment = valuations.Sum(v => v.OriginalCost);
            var currentValue = valuations.Sum(v => v.CurrentValue);
            var ytdDepreciation = valuations.Sum(v => v.AccumulatedDepreciation); // Simplified YTD logic for demo

            return new FinancialDashboardDto
            {
                TotalInvestment = totalInvestment,
                TotalAssetValue = currentValue,
                YTDDepreciation = ytdDepreciation,
                TopAssets = valuations.OrderByDescending(v => v.CurrentValue).Take(5).ToList()
            };
        }

        public async Task<AssetValuationDto?> GetAssetValuationAsync(int assetId)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(assetId);
            if (asset == null) return null;

            return CalculateValuation(asset);
        }

        public async Task<IEnumerable<AssetValuationDto>> GetDepreciationReportAsync()
        {
            var assets = await _unitOfWork.Repository<Asset>().GetAllAsync();
            return assets.Select(CalculateValuation).OrderByDescending(a => a.AccumulatedDepreciation);
        }

        private AssetValuationDto CalculateValuation(Asset asset)
        {
            var usefulLifeMonths = DefaultUsefulLifeYears * 12;
            var ageMonths = (DateTime.Now - asset.PurchaseDate).TotalDays / 30.44; // Approx months
            
            if (ageMonths < 0) ageMonths = 0;

            decimal depreciationPerMonth = 0;
            decimal accumulatedDepreciation = 0;
            decimal currentValue = asset.PurchaseCost;

            // Straight Line Depreciation
            // (Cost - Salvage) / Life
            var depreciableBase = asset.PurchaseCost - asset.SalvageValue;
            if (depreciableBase > 0)
            {
                depreciationPerMonth = depreciableBase / usefulLifeMonths;
                accumulatedDepreciation = depreciationPerMonth * (decimal)ageMonths;
                
                if (accumulatedDepreciation > depreciableBase)
                    accumulatedDepreciation = depreciableBase;

                currentValue = asset.PurchaseCost - accumulatedDepreciation;
            }

            return new AssetValuationDto
            {
                AssetId = asset.Id,
                AssetCode = asset.AssetCode,
                Name = asset.Name,
                OriginalCost = asset.PurchaseCost,
                CurrentValue = Math.Round(currentValue, 2),
                AccumulatedDepreciation = Math.Round(accumulatedDepreciation, 2),
                DepreciationRate = Math.Round(depreciationPerMonth, 2),
                Method = "Straight-Line"
            };
        }
    }
}
