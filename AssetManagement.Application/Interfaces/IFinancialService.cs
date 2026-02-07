using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IFinancialService
    {
        Task<FinancialDashboardDto> GetFinancialDashboardAsync();
        Task<AssetValuationDto?> GetAssetValuationAsync(int assetId);
        Task<IEnumerable<AssetValuationDto>> GetDepreciationReportAsync();
    }
}
