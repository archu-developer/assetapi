using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IFinancialService
    {
        Task<decimal> GetNetBookValueAsync(int assetId);
        Task<IEnumerable<DepreciationSchedule>> GenerateDepreciationScheduleAsync(int assetId);
        Task<bool> RecordDisposalAsync(int assetId, DisposalMethod method, decimal saleValue, string comments, int authorizedBy);
        Task<IEnumerable<DepreciationSchedule>> GetPendingDepreciationBookingsAsync();
        Task<bool> BookDepreciationAsync(int scheduleId);
        Task<object> GetFinancialSummaryAsync();
    }
}
