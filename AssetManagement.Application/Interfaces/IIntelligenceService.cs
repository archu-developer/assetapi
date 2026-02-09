using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IIntelligenceService
    {
        Task RunWarrantyWatchAsync();
        Task RunHoardingDetectionAsync();
        Task RunStaleMovementDetectionAsync();
        Task<string> GetReplacementRecommendationAsync(int assetId);
        Task<IEnumerable<AssetAlert>> GetActiveAlertsAsync();
        Task ResolveAlertAsync(int alertId);
    }
}
