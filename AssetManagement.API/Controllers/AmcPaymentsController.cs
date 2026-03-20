using System;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/amc-payments")]
    public class AmcPaymentsController : ControllerBase
    {
        private readonly IAMCService _amcService;

        public AmcPaymentsController(IAMCService amcService)
        {
            _amcService = amcService;
        }

        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcoming([FromQuery] int daysAhead = 30)
        {
            var payments = await _amcService.GetUpcomingAmcPaymentsAsync(daysAhead);
            return Ok(payments);
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetHistory(
            [FromQuery] int? vendorId,
            [FromQuery] int? assetUnitId,
            [FromQuery] string? status,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var history = await _amcService.GetAmcPaymentHistoryAsync(vendorId, assetUnitId, status, fromDate, toDate);
            return Ok(history);
        }

        [HttpPut("{id}/mark-paid")]
        public async Task<IActionResult> MarkPaid(int id)
        {
            var result = await _amcService.MarkAmcPaymentPaidAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }
    }
}
