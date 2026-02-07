using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FinancialController : ControllerBase
    {
        private readonly IFinancialService _financialService;

        public FinancialController(IFinancialService financialService)
        {
            _financialService = financialService;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var dashboard = await _financialService.GetFinancialDashboardAsync();
            return Ok(dashboard);
        }

        [HttpGet("valuation/{assetId}")]
        public async Task<IActionResult> GetAssetValuation(int assetId)
        {
            var valuation = await _financialService.GetAssetValuationAsync(assetId);
            if (valuation == null) return NotFound();
            return Ok(valuation);
        }

        [HttpGet("depreciation-report")]
        public async Task<IActionResult> GetDepreciationReport()
        {
            var report = await _financialService.GetDepreciationReportAsync();
            return Ok(report);
        }
    }
}
