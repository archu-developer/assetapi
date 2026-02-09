using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IFinancialService
    {
        Task<decimal> GetInventoryValueAsync(int partMasterId);
        Task<decimal> GetPartProfitMarginAsync(int partMasterId);
        Task<bool> RecordPartScrappingAsync(int partMasterId, int branchId, int quantity, string reason, int authorizedBy);
        Task<object> GetFinancialSummaryAsync();
        Task<IEnumerable<Settlement>> GetDailySalesSummaryAsync(DateTime date);
    }
}
