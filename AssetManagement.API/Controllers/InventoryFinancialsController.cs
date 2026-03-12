using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/inventory-financials")]
    public class InventoryFinancialsController : ControllerBase
    {
        private readonly IFinancialService _financialService;
        private readonly IAssetMovementService _movementService;

        public InventoryFinancialsController(IFinancialService financialService, IAssetMovementService movementService)
        {
            _financialService = financialService;
            _movementService = movementService;
        }

        [HttpGet("asset/{assetMasterId}/valuation")]
        public async Task<IActionResult> GetPartValuation(int assetMasterId)
        {
            var value = await _financialService.GetInventoryValueAsync(assetMasterId);
            return Ok(new { InventoryValue = value });
        }

        [HttpGet("asset/{assetMasterId}/margin")]
        public async Task<IActionResult> GetProfitMargin(int assetMasterId)
        {
            var margin = await _financialService.GetPartProfitMarginAsync(assetMasterId);
            return Ok(new { ProfitMarginPercentage = margin });
        }

        [HttpPost("scrap")]
        public async Task<IActionResult> RecordScrapping([FromBody] ScrappingRequest request)
        {
            var success = await _financialService.RecordPartScrappingAsync(
                request.AssetMasterId, 
                request.BranchId,
                request.Quantity,
                request.Reason, 
                1 // Placeholder Auth User
            );
            
            if (!success) return BadRequest("Could not record scrapping.");
            return Ok(new { Message = "Asset scrapped successfully." });
        }

        [HttpGet("daily-sales")]
        public async Task<IActionResult> GetDailySales([FromQuery] DateTime date)
        {
            var sales = await _financialService.GetDailySalesSummaryAsync(date);
            return Ok(sales);
        }

        [HttpGet("dashboard-summary")]
        public async Task<IActionResult> GetDashboardSummary()
        {
            var summary = await _financialService.GetFinancialSummaryAsync();
            return Ok(summary);
        }

        [HttpGet("insurance-expiry-alerts")]
        public async Task<IActionResult> GetInsuranceExpiryAlerts()
        {
            var alerts = await _movementService.GetInsuranceExpiryAlertsAsync();
            return Ok(alerts);
        }
    }

    public class ScrappingRequest
    {
        public int AssetMasterId { get; set; }
        public int BranchId { get; set; }
        public int Quantity { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
