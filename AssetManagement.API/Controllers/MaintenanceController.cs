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
    public class MaintenanceController : ControllerBase
    {
        private readonly IMaintenanceService _maintenanceService;

        public MaintenanceController(IMaintenanceService maintenanceService)
        {
            _maintenanceService = maintenanceService;
        }

        // ── Schedules ──────────────────────────────────────────────────────────
        [HttpGet("schedules")]
        public async Task<IActionResult> GetAllSchedules([FromQuery] int? assetUnitId, [FromQuery] string? status)
        {
            var list = await _maintenanceService.GetAllSchedulesAsync(assetUnitId, status);
            return Ok(list);
        }

        [HttpGet("schedules/{id}")]
        public async Task<IActionResult> GetScheduleById(int id)
        {
            var item = await _maintenanceService.GetScheduleByIdAsync(id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpGet("schedules/overdue")]
        public async Task<IActionResult> GetOverdue()
        {
            var list = await _maintenanceService.GetOverdueSchedulesAsync();
            return Ok(list);
        }

        [HttpGet("schedules/upcoming")]
        public async Task<IActionResult> GetUpcoming([FromQuery] int daysAhead = 15)
        {
            var list = await _maintenanceService.GetUpcomingSchedulesAsync(daysAhead);
            return Ok(list);
        }

        [HttpPost("schedules")]
        public async Task<IActionResult> CreateSchedule([FromBody] CreatePMScheduleDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetUserId();
            var item = await _maintenanceService.CreateScheduleAsync(dto, userId);
            return CreatedAtAction(nameof(GetScheduleById), new { id = item.Id }, item);
        }

        [HttpPut("schedules/{id}")]
        public async Task<IActionResult> UpdateSchedule(int id, [FromBody] CreatePMScheduleDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var item = await _maintenanceService.UpdateScheduleAsync(id, dto);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpDelete("schedules/{id}")]
        public async Task<IActionResult> DeleteSchedule(int id)
        {
            var result = await _maintenanceService.DeleteScheduleAsync(id);
            if (!result) return NotFound();
            return NoContent();
        }

        [HttpPost("schedules/{id}/complete")]
        public async Task<IActionResult> CompleteMaintenance(int id, [FromBody] CompleteMaintenanceDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetUserId();
            var history = await _maintenanceService.CompleteMaintenanceAsync(id, dto, userId);
            return Ok(history);
        }

        // ── History ────────────────────────────────────────────────────────────
        [HttpGet("history")]
        public async Task<IActionResult> GetHistory([FromQuery] int? assetUnitId)
        {
            var list = await _maintenanceService.GetMaintenanceHistoryAsync(assetUnitId);
            return Ok(list);
        }

        [HttpGet("history/{id}")]
        public async Task<IActionResult> GetHistoryById(int id)
        {
            var item = await _maintenanceService.GetMaintenanceHistoryByIdAsync(id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        // ── Dashboard Alerts ───────────────────────────────────────────────────
        [HttpGet("dashboard-alerts")]
        public async Task<IActionResult> GetDashboardAlerts()
        {
            var alerts = await _maintenanceService.GetDashboardAlertsAsync();
            return Ok(alerts);
        }

        [HttpGet("alerts")]
        public async Task<IActionResult> GetAlerts()
        {
            var alerts = (await _maintenanceService.GetDashboardAlertsAsync()).ToList();
            return Ok(new
            {
                overdueCount = alerts.Count(a => a.AlertType == "Overdue"),
                dueTodayCount = alerts.Count(a => a.AlertType == "DueToday"),
                upcoming15DaysCount = alerts.Count(a => a.AlertType == "DueSoon"),
            });
        }

        // ── Billing Schedules ──────────────────────────────────────────────────
        [HttpGet("schedules/{id}/billing")]
        public async Task<IActionResult> GetBillingSchedules(int id)
        {
            var list = await _maintenanceService.GetBillingSchedulesAsync(id);
            return Ok(list);
        }

        [HttpPost("schedules/{id}/generate-billing")]
        public async Task<IActionResult> GenerateBilling(int id, [FromBody] GenerateMaintenanceBillingDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var list = await _maintenanceService.GenerateBillingScheduleAsync(id, dto);
                return Ok(list);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("billing/{billingId}/mark-paid")]
        public async Task<IActionResult> MarkBillingPaid(int billingId)
        {
            var result = await _maintenanceService.MarkBillingPaidAsync(billingId);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpGet("upcoming-billings")]
        public async Task<IActionResult> GetUpcomingBillings([FromQuery] int daysAhead = 30)
        {
            var list = await _maintenanceService.GetUpcomingBillingsAsync(daysAhead);
            return Ok(list);
        }

        [HttpGet("report")]
        public async Task<IActionResult> GetReport([FromQuery] int? month, [FromQuery] int? year)
        {
            var today = DateTime.UtcNow;
            var report = await _maintenanceService.GetMaintenanceReportAsync(
                month ?? today.Month,
                year ?? today.Year);
            return Ok(report);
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
