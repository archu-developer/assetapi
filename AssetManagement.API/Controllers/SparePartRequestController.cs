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
    [Route("api/spare-part-requests")]
    [Authorize]
    public class SparePartRequestController : ControllerBase
    {
        private readonly ISparePartRequestService _requestService;
        private readonly ITenantService _tenantService;

        public SparePartRequestController(ISparePartRequestService requestService, ITenantService tenantService)
        {
            _requestService = requestService;
            _tenantService = tenantService;
        }

        // ── Branch User Endpoints ──

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateSparePartRequestDto dto)
        {
            var branchId = GetCurrentBranchId();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _requestService.CreateRequestAsync(branchId, userId, dto);
                return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateSparePartRequestDto dto)
        {
            var userId = GetCurrentUserId();
            try
            {
                var result = await _requestService.UpdateRequestAsync(id, userId, dto);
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
                var result = await _requestService.SubmitRequestAsync(id, userId);
                if (!result) return NotFound();
                return Ok(new { message = "Request submitted for review." });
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
                var result = await _requestService.CancelRequestAsync(id, userId);
                if (!result) return NotFound();
                return Ok(new { message = "Request cancelled." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyRequests()
        {
            var branchId = GetCurrentBranchId();
            var requests = await _requestService.GetMyBranchRequestsAsync(branchId);
            return Ok(requests);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var request = await _requestService.GetRequestByIdAsync(id);
            if (request == null) return NotFound();

            // Branch users can only see their own branch's requests
            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
            {
                var branchId = GetCurrentBranchId();
                if (request.BranchId != branchId)
                    return Forbid();
            }

            return Ok(request);
        }

        // ── Admin Endpoints ──

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] int? branchId)
        {
            EnsureGlobalScope();
            var requests = await _requestService.GetAllRequestsAsync(status, branchId);
            return Ok(requests);
        }

        [HttpPost("{id}/review")]
        public async Task<IActionResult> Review(int id, [FromBody] ReviewSparePartRequestDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _requestService.ReviewRequestAsync(id, userId, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/fulfill")]
        public async Task<IActionResult> Fulfill(int id, [FromBody] FulfillRequestDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var transfers = await _requestService.FulfillRequestAsync(id, userId, dto);
                return Ok(new { message = $"{transfers.Count} transfer(s) created and dispatched.", transfers });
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
