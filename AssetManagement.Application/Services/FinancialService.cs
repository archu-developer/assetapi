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

        public async Task<decimal> GetNetBookValueAsync(int assetId)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(assetId);
            if (asset == null) return 0;

            var schedules = await _unitOfWork.Repository<DepreciationSchedule>()
                .GetAsync(s => s.AssetId == assetId && s.IsBooked);

            decimal totalDepreciation = schedules.Sum(s => s.DepreciationAmount);
            return asset.PurchaseCost - totalDepreciation;
        }

        public async Task<IEnumerable<DepreciationSchedule>> GenerateDepreciationScheduleAsync(int assetId)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(assetId);
            if (asset == null) return new List<DepreciationSchedule>();

            var companyId = _tenantService.GetCompanyId() ?? 0;
            var schedules = new List<DepreciationSchedule>();

            // Assume 5 years for default if not specified
            int years = 5; 
            int totalMonths = years * 12;
            decimal depreciableAmount = asset.PurchaseCost - asset.SalvageValue;
            
            if (depreciableAmount <= 0) return schedules;

            decimal monthlyDepreciation = depreciableAmount / totalMonths;
            decimal currentBookValue = asset.PurchaseCost;

            for (int i = 1; i <= totalMonths; i++)
            {
                var postingDate = asset.PurchaseDate.AddMonths(i);
                var schedule = new DepreciationSchedule
                {
                    AssetId = assetId,
                    CompanyId = companyId,
                    Year = postingDate.Year,
                    Month = postingDate.Month,
                    OpeningBookValue = currentBookValue,
                    DepreciationAmount = monthlyDepreciation,
                    ClosingBookValue = currentBookValue - monthlyDepreciation,
                    IsBooked = false
                };
                schedules.Add(schedule);
                currentBookValue -= monthlyDepreciation;

                await _unitOfWork.Repository<DepreciationSchedule>().AddAsync(schedule);
            }

            await _unitOfWork.CompleteAsync();
            return schedules;
        }

        public async Task<bool> RecordDisposalAsync(int assetId, DisposalMethod method, decimal saleValue, string comments, int authorizedBy)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(assetId);
            if (asset == null) return false;

            decimal currentNBV = await GetNetBookValueAsync(assetId);
            var companyId = _tenantService.GetCompanyId() ?? 0;

            var disposal = new DisposalRecord
            {
                AssetId = assetId,
                CompanyId = companyId,
                Method = method,
                DisposalDate = DateTime.UtcNow,
                SaleValue = saleValue,
                BookValueAtDisposal = currentNBV,
                PnLAmount = saleValue - currentNBV,
                Comments = comments,
                AuthorizedById = authorizedBy
            };

            asset.Status = AssetStatus.Scrapped;
            asset.LastModifiedAt = DateTime.UtcNow;

            await _unitOfWork.Repository<DisposalRecord>().AddAsync(disposal);
            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            
            // Add Lifecycle Event
            var assetEvent = new AssetEvent
            {
                CompanyId = companyId,
                AssetId = assetId,
                ActionType = "DISPOSAL",
                Description = $"Asset disposed via {method}. Sale Value: {saleValue}. P&L: {disposal.PnLAmount}",
                PerformedBy = "System",
                ApprovedBy = authorizedBy.ToString(),
                DeviceInfo = "Server Node",
                IPAddress = "127.0.0.1"
            };
            await _unitOfWork.Repository<AssetEvent>().AddAsync(assetEvent);

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<DepreciationSchedule>> GetPendingDepreciationBookingsAsync()
        {
            return await _unitOfWork.Repository<DepreciationSchedule>()
                .GetAsync(s => !s.IsBooked && (s.Year < DateTime.UtcNow.Year || (s.Year == DateTime.UtcNow.Year && s.Month <= DateTime.UtcNow.Month)));
        }

        public async Task<bool> BookDepreciationAsync(int scheduleId)
        {
            var schedule = await _unitOfWork.Repository<DepreciationSchedule>().GetByIdAsync(scheduleId);
            if (schedule == null) return false;

            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(schedule.AssetId);
            if (asset == null || asset.Status == AssetStatus.Scrapped)
            {
                return false;
            }

            schedule.IsBooked = true;
            schedule.PostingDate = DateTime.UtcNow;

            await _unitOfWork.Repository<DepreciationSchedule>().UpdateAsync(schedule);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<object> GetFinancialSummaryAsync()
        {
            var assets = await _unitOfWork.Repository<Asset>().GetAsync(a => a.Status != AssetStatus.Scrapped);
            var totalInvestment = assets.Sum(a => a.PurchaseCost);
            
            decimal totalNBV = 0;
            foreach (var asset in assets)
            {
                totalNBV += await GetNetBookValueAsync(asset.Id);
            }

            return new
            {
                TotalInvestment = totalInvestment,
                TotalAssetValue = totalNBV,
                AssetCount = assets.Count()
            };
        }
    }
}
