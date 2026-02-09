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
    [Route("api/[controller]")]
    public class FinancialController : ControllerBase
    {
        private readonly IFinancialService _financialService;

        public FinancialController(IFinancialService financialService)
        {
            _financialService = financialService;
        }

        [HttpGet("asset/{assetId}/nbv")]
        public async Task<IActionResult> GetNetBookValue(int assetId)
        {
            var nbv = await _financialService.GetNetBookValueAsync(assetId);
            return Ok(new { NetBookValue = nbv });
        }

        [HttpPost("asset/{assetId}/depreciation-schedule")]
        public async Task<IActionResult> GenerateSchedule(int assetId)
        {
            var schedule = await _financialService.GenerateDepreciationScheduleAsync(assetId);
            return Ok(schedule);
        }

        [HttpPost("disposal")]
        public async Task<IActionResult> RecordDisposal([FromBody] DisposalRequest request)
        {
            var success = await _financialService.RecordDisposalAsync(
                request.AssetId, 
                request.Method, 
                request.SaleValue, 
                request.Comments, 
                1 // Placeholder: Auth User ID
            );
            
            if (!success) return BadRequest("Unauthorized or Asset not found.");
            return Ok(new { Message = "Asset disposed successfully." });
        }

        [HttpGet("pending-depreciation")]
        public async Task<IActionResult> GetPendingDepreciation()
        {
            var pending = await _financialService.GetPendingDepreciationBookingsAsync();
            return Ok(pending);
        }

        [HttpPost("book-depreciation/{id}")]
        public async Task<IActionResult> BookDepreciation(int id)
        {
            var success = await _financialService.BookDepreciationAsync(id);
            return success ? Ok() : NotFound();
        }

        [HttpGet("dashboard-summary")]
        public async Task<IActionResult> GetDashboardSummary()
        {
            var summary = await _financialService.GetFinancialSummaryAsync();
            return Ok(summary);
        }
    }

    public class DisposalRequest
    {
        public int AssetId { get; set; }
        public DisposalMethod Method { get; set; }
        public decimal SaleValue { get; set; }
        public string Comments { get; set; } = string.Empty;
    }
}
