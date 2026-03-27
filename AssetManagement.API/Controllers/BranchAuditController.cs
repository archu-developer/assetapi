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
    [Route("api/branch-audits")]
    [Authorize]
    public class BranchAuditController : ControllerBase
    {
        private readonly IBranchAuditService _auditService;
        private readonly ITenantService _tenantService;

        public BranchAuditController(IBranchAuditService auditService, ITenantService tenantService)
        {
            _auditService = auditService;
            _tenantService = tenantService;
        }

        // ── Branch User Endpoints ──

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateBranchAuditDto dto)
        {
            var branchId = GetCurrentBranchId();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _auditService.CreateAuditAsync(branchId, userId, dto);
                return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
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
                var result = await _auditService.SubmitAuditAsync(id, userId);
                if (!result) return NotFound();
                return Ok(new { message = "Branch audit submitted for review." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyAudits()
        {
            var branchId = GetCurrentBranchId();
            var audits = await _auditService.GetMyAuditsAsync(branchId);
            return Ok(audits);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var audit = await _auditService.GetAuditByIdAsync(id);
            if (audit == null) return NotFound();

            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
            {
                var branchId = GetCurrentBranchId();
                if (audit.BranchId != branchId)
                    return Forbid();
            }
            return Ok(audit);
        }

        // ── Admin Endpoints ──

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] int? branchId)
        {
            EnsureGlobalScope();
            var audits = await _auditService.GetAllAuditsAsync(status, branchId);
            return Ok(audits);
        }

        [HttpPost("{id}/review")]
        public async Task<IActionResult> Review(int id, [FromBody] ReviewBranchAuditDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _auditService.ReviewAuditAsync(id, userId, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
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
