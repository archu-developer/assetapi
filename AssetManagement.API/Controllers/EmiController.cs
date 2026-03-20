using System;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/emi")]
    [Authorize]
    public class EmiController : ControllerBase
    {
        private readonly IEmiService _emiService;
        private readonly ITenantService _tenantService;

        public EmiController(IEmiService emiService, ITenantService tenantService)
        {
            _emiService = emiService;
            _tenantService = tenantService;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateEmiScheduleDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _emiService.CreateEmiScheduleAsync(dto, userId);
                return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/pay")]
        public async Task<IActionResult> RecordPayment(int id, [FromBody] RecordEmiPaymentDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _emiService.RecordPaymentAsync(id, dto, userId);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("payments/{paymentId}/penalty")]
        public async Task<IActionResult> ApplyPenalty(int paymentId, [FromBody] decimal penaltyAmount)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            var success = await _emiService.ApplyPenaltyAsync(paymentId, penaltyAmount, userId);
            if (!success) return NotFound();
            return Ok(new { message = "Penalty applied." });
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? status)
        {
            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
            {
                var branchId = _tenantService.GetScopeTargetId()
                    ?? throw new UnauthorizedAccessException("No branch assigned.");
                var branchSchedules = await _emiService.GetBranchSchedulesAsync(branchId);
                return Ok(branchSchedules);
            }

            var schedules = await _emiService.GetAllSchedulesAsync(status);
            return Ok(schedules);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var schedule = await _emiService.GetScheduleByIdAsync(id);
            if (schedule == null) return NotFound();
            return Ok(schedule);
        }

        [HttpGet("overdue")]
        public async Task<IActionResult> GetOverdue()
        {
            var payments = await _emiService.GetOverduePaymentsAsync();
            return Ok(payments);
        }

        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcoming([FromQuery] int daysAhead = 60)
        {
            var payments = await _emiService.GetUpcomingEmiPaymentsAsync(daysAhead);
            return Ok(payments);
        }

        [HttpGet("branch/{branchId}")]
        public async Task<IActionResult> GetBranchSchedules(int branchId)
        {
            var schedules = await _emiService.GetBranchSchedulesAsync(branchId);
            return Ok(schedules);
        }

        private void EnsureGlobalScope()
        {
            if (_tenantService.GetUserScope() != "GLOBAL")
                throw new UnauthorizedAccessException("Admin access required.");
        }

        private int GetCurrentUserId()
        {
            var userId = _tenantService.GetUserId();
            return int.Parse(userId ?? throw new UnauthorizedAccessException("User not authenticated."));
        }
    }
}
