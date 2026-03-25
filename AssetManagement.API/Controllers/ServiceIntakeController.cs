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
    [Route("api/service-intakes")]
    [Authorize]
    public class ServiceIntakeController : ControllerBase
    {
        private readonly IServiceIntakeService _intakeService;
        private readonly ITenantService _tenantService;

        public ServiceIntakeController(IServiceIntakeService intakeService, ITenantService tenantService)
        {
            _intakeService = intakeService;
            _tenantService = tenantService;
        }

        // ── Branch User Endpoints ──

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateServiceIntakeDto dto)
        {
            var branchId = GetCurrentBranchId();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _intakeService.CreateIntakeAsync(branchId, userId, dto);
                return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateServiceIntakeDto dto)
        {
            var userId = GetCurrentUserId();
            try
            {
                var result = await _intakeService.UpdateIntakeAsync(id, userId, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/submit")]
        public async Task<IActionResult> Submit(int id)
        {
            var userId = GetCurrentUserId();
            try
            {
                var result = await _intakeService.SubmitIntakeAsync(id, userId);
                if (!result) return NotFound();
                return Ok(new { message = "Service intake submitted for review." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = GetCurrentUserId();
            try
            {
                var result = await _intakeService.CancelIntakeAsync(id, userId);
                if (!result) return NotFound();
                return Ok(new { message = "Service intake cancelled." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyIntakes()
        {
            var branchId = GetCurrentBranchId();
            var intakes = await _intakeService.GetMyBranchIntakesAsync(branchId);
            return Ok(intakes);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var intake = await _intakeService.GetIntakeByIdAsync(id);
            if (intake == null) return NotFound();

            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
            {
                var branchId = GetCurrentBranchId();
                if (intake.BranchId != branchId)
                    return Forbid();
            }
            return Ok(intake);
        }

        // ── Admin Endpoints ──

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] int? branchId)
        {
            EnsureGlobalScope();
            var intakes = await _intakeService.GetAllIntakesAsync(status, branchId);
            return Ok(intakes);
        }

        [HttpPost("{id}/review")]
        public async Task<IActionResult> Review(int id, [FromBody] ReviewServiceIntakeDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _intakeService.ReviewIntakeAsync(id, userId, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("replaced-assets")]
        public async Task<IActionResult> GetReplacedAssets()
        {
            EnsureGlobalScope();
            var result = await _intakeService.GetReplacedAssetsAsync();
            return Ok(result);
        }

        [HttpPost("{id}/replace")]
        public async Task<IActionResult> Replace(int id, [FromBody] ReplaceServiceIntakeDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _intakeService.ReplaceIntakeItemsAsync(id, userId, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ── Repair & On-Site Repair Endpoints ──

        [HttpPost("{id}/repair-status")]
        public async Task<IActionResult> UpdateRepairStatus(int id, [FromBody] UpdateRepairStatusDto dto)
        {
            EnsureGlobalScope();
            try
            {
                var result = await _intakeService.UpdateRepairStatusAsync(id, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/assign-technician")]
        public async Task<IActionResult> AssignTechnician(int id, [FromBody] AssignTechnicianDto dto)
        {
            EnsureGlobalScope();
            try
            {
                var result = await _intakeService.AssignTechnicianAsync(id, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/onsite-repair")]
        public async Task<IActionResult> UpdateOnSiteRepair(int id, [FromBody] UpdateOnSiteRepairDto dto)
        {
            EnsureGlobalScope();
            try
            {
                var result = await _intakeService.UpdateOnSiteRepairAsync(id, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ── Technician Endpoints ──

        [HttpGet("technicians")]
        public async Task<IActionResult> GetTechnicians()
        {
            var result = await _intakeService.GetTechniciansAsync();
            return Ok(result);
        }

        [HttpPost("technicians")]
        public async Task<IActionResult> CreateTechnician([FromBody] CreateTechnicianDto dto)
        {
            EnsureGlobalScope();
            try
            {
                var result = await _intakeService.CreateTechnicianAsync(dto);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("technicians/{id}")]
        public async Task<IActionResult> UpdateTechnician(int id, [FromBody] CreateTechnicianDto dto)
        {
            EnsureGlobalScope();
            try
            {
                var result = await _intakeService.UpdateTechnicianAsync(id, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("technicians/{id}")]
        public async Task<IActionResult> DeleteTechnician(int id)
        {
            EnsureGlobalScope();
            var result = await _intakeService.DeleteTechnicianAsync(id);
            if (!result) return NotFound();
            return Ok(new { message = "Technician deactivated." });
        }

        // ── Helpers ──

        private void EnsureGlobalScope()
        {
            if (_tenantService.GetUserScope() != "GLOBAL")
                throw new UnauthorizedAccessException("Admin access required.");
        }

        private int GetCurrentBranchId()
        {
            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
                return _tenantService.GetScopeTargetId()
                    ?? throw new UnauthorizedAccessException("No branch assigned.");
            throw new UnauthorizedAccessException("Branch-scoped operation only.");
        }

        private int GetCurrentUserId()
        {
            var userId = _tenantService.GetUserId();
            return int.Parse(userId ?? throw new UnauthorizedAccessException("User not authenticated."));
        }
    }
}
