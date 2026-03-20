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
    public class AMCController : ControllerBase
    {
        private readonly IAMCService _amcService;

        public AMCController(IAMCService amcService)
        {
            _amcService = amcService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? assetUnitId, [FromQuery] string? status)
        {
            var list = await _amcService.GetAllAMCContractsAsync(assetUnitId, status);
            return Ok(list);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _amcService.GetAMCContractByIdAsync(id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpGet("expiring")]
        public async Task<IActionResult> GetExpiring([FromQuery] int daysAhead = 30)
        {
            var list = await _amcService.GetExpiringAMCContractsAsync(daysAhead);
            return Ok(list);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateAMCContractDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetUserId();
            var item = await _amcService.CreateAMCContractAsync(dto, userId);
            return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] CreateAMCContractDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var item = await _amcService.UpdateAMCContractAsync(id, dto);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _amcService.DeleteAMCContractAsync(id);
            if (!result) return NotFound();
            return NoContent();
        }

        // ── AMC Payment Schedules ──

        [HttpGet("{id}/payment-schedules")]
        public async Task<IActionResult> GetPaymentSchedules(int id)
        {
            var schedules = await _amcService.GetAmcPaymentSchedulesAsync(id);
            return Ok(schedules);
        }

        [HttpPost("{id}/generate-schedule")]
        public async Task<IActionResult> GenerateSchedule(int id)
        {
            try
            {
                var schedules = await _amcService.GenerateAmcPaymentScheduleAsync(id);
                return Ok(schedules);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("payment-schedules/{scheduleId}/mark-paid")]
        public async Task<IActionResult> MarkPaid(int scheduleId)
        {
            var result = await _amcService.MarkAmcPaymentPaidAsync(scheduleId);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpGet("upcoming-payments")]
        public async Task<IActionResult> GetUpcomingPayments([FromQuery] int daysAhead = 30)
        {
            var payments = await _amcService.GetUpcomingAmcPaymentsAsync(daysAhead);
            return Ok(payments);
        }

        [HttpGet("payment-history")]
        public async Task<IActionResult> GetPaymentHistory(
            [FromQuery] int? vendorId,
            [FromQuery] int? assetUnitId,
            [FromQuery] string? status,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var history = await _amcService.GetAmcPaymentHistoryAsync(vendorId, assetUnitId, status, fromDate, toDate);
            return Ok(history);
        }

        private int GetUserId()
        {
            var claim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)
                        ?? User.FindFirst("sub")
                        ?? User.FindFirst("id");
            return int.TryParse(claim?.Value, out var id) ? id : 0;
        }
    }
}
