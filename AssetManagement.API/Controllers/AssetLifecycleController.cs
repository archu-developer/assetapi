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
    [Route("api/asset-lifecycle")]
    [Authorize]
    public class AssetLifecycleController : ControllerBase
    {
        private readonly IAssetLifecycleService _lifecycleService;
        private readonly ITenantService _tenantService;

        public AssetLifecycleController(IAssetLifecycleService lifecycleService, ITenantService tenantService)
        {
            _lifecycleService = lifecycleService;
            _tenantService = tenantService;
        }

        // ── Asset Units ──

        [HttpGet("units")]
        public async Task<IActionResult> GetAllUnits([FromQuery] int? branchId, [FromQuery] string? status)
        {
            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
                branchId = _tenantService.GetScopeTargetId();

            var units = await _lifecycleService.GetAllAssetUnitsAsync(branchId, status);
            return Ok(units);
        }

        [HttpGet("units/{id}")]
        public async Task<IActionResult> GetUnitDetail(int id)
        {
            var detail = await _lifecycleService.GetAssetUnitDetailAsync(id);
            if (detail == null) return NotFound();

            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
            {
                var branchId = _tenantService.GetScopeTargetId();
                if (detail.BranchId != branchId)
                    return Forbid();
            }

            return Ok(detail);
        }

        [HttpGet("units/branch/{branchId}")]
        public async Task<IActionResult> GetBranchUnits(int branchId)
        {
            var units = await _lifecycleService.GetBranchAssetUnitsAsync(branchId);
            return Ok(units);
        }

        // ── Lifecycle Events ──

        [HttpGet("units/{id}/events")]
        public async Task<IActionResult> GetEvents(int id)
        {
            var events = await _lifecycleService.GetLifecycleEventsAsync(id);
            return Ok(events);
        }

        // ── Insurance Extension ──

        [HttpPost("units/{id}/extend-insurance")]
        public async Task<IActionResult> ExtendInsurance(int id, [FromBody] ExtendInsuranceDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _lifecycleService.ExtendInsuranceAsync(id, dto, userId);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ── Dashboard ──

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            EnsureGlobalScope();
            var dashboard = await _lifecycleService.GetAdminDashboardAsync();
            return Ok(dashboard);
        }

        // ── Helpers ──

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
