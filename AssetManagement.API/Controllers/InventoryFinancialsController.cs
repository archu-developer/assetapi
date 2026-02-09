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

        public InventoryFinancialsController(IFinancialService financialService)
        {
            _financialService = financialService;
        }

        [HttpGet("part/{partMasterId}/valuation")]
        public async Task<IActionResult> GetPartValuation(int partMasterId)
        {
            var value = await _financialService.GetInventoryValueAsync(partMasterId);
            return Ok(new { InventoryValue = value });
        }

        [HttpGet("part/{partMasterId}/margin")]
        public async Task<IActionResult> GetProfitMargin(int partMasterId)
        {
            var margin = await _financialService.GetPartProfitMarginAsync(partMasterId);
            return Ok(new { ProfitMarginPercentage = margin });
        }

        [HttpPost("scrap")]
        public async Task<IActionResult> RecordScrapping([FromBody] ScrappingRequest request)
        {
            var success = await _financialService.RecordPartScrappingAsync(
                request.PartMasterId, 
                request.BranchId,
                request.Quantity,
                request.Reason, 
                1 // Placeholder Auth User
            );
            
            if (!success) return BadRequest("Could not record scrapping.");
            return Ok(new { Message = "Part scrapped successfully." });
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
    }

    public class ScrappingRequest
    {
        public int PartMasterId { get; set; }
        public int BranchId { get; set; }
        public int Quantity { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
