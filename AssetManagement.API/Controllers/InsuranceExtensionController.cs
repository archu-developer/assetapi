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
    [Route("api/insurance-extensions")]
    [Authorize]
    public class InsuranceExtensionController : ControllerBase
    {
        private readonly IInsuranceExtensionService _service;
        private readonly ITenantService _tenantService;

        public InsuranceExtensionController(IInsuranceExtensionService service, ITenantService tenantService)
        {
            _service = service;
            _tenantService = tenantService;
        }

        // Branch: create extension request
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateInsuranceExtensionRequestDto dto)
        {
            try
            {
                var userId = GetCurrentUserId();
                var branchId = _tenantService.GetScopeTargetId()
                    ?? throw new InvalidOperationException("Branch context required.");
                var result = await _service.CreateAsync(dto, userId, branchId);
                return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Branch: list my requests
        [HttpGet("my")]
        public async Task<IActionResult> GetMy()
        {
            var branchId = _tenantService.GetScopeTargetId()
                ?? throw new InvalidOperationException("Branch context required.");
            var results = await _service.GetMyRequestsAsync(branchId);
            return Ok(results);
        }

        // Admin: list all (optionally filter by status)
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? status = null)
        {
            EnsureGlobalScope();
            var results = await _service.GetAllAsync(status);
            return Ok(results);
        }

        // Both: get by id
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        // Admin: approve or reject
        [HttpPost("{id}/review")]
        public async Task<IActionResult> Review(int id, [FromBody] ReviewInsuranceExtensionDto dto)
        {
            EnsureGlobalScope();
            try
            {
                var userId = GetCurrentUserId();
                var result = await _service.ReviewAsync(id, dto, userId);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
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
