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
    [Route("api/rentals")]
    [Authorize]
    public class RentalController : ControllerBase
    {
        private readonly IRentalService _rentalService;
        private readonly INotificationService _notificationService;
        private readonly ITenantService _tenantService;

        public RentalController(IRentalService rentalService, INotificationService notificationService, ITenantService tenantService)
        {
            _rentalService = rentalService;
            _notificationService = notificationService;
            _tenantService = tenantService;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateRentalAgreementDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _rentalService.CreateRentalAsync(dto, userId);
                return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/return")]
        public async Task<IActionResult> Return(int id, [FromBody] ReturnRentalDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _rentalService.ReturnRentalAsync(id, dto, userId);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? status)
        {
            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
            {
                var branchId = _tenantService.GetScopeTargetId()
                    ?? throw new UnauthorizedAccessException("No branch assigned.");
                var branchRentals = await _rentalService.GetBranchRentalsAsync(branchId);
                return Ok(branchRentals);
            }

            var rentals = await _rentalService.GetAllRentalsAsync(status);
            return Ok(rentals);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var rental = await _rentalService.GetRentalByIdAsync(id);
            if (rental == null) return NotFound();
            return Ok(rental);
        }

        [HttpGet("expiring")]
        public async Task<IActionResult> GetExpiring([FromQuery] int days = 30)
        {
            var rentals = await _rentalService.GetExpiringRentalsAsync(days);
            return Ok(rentals);
        }

        [HttpGet("branch/{branchId}")]
        public async Task<IActionResult> GetBranchRentals(int branchId)
        {
            var rentals = await _rentalService.GetBranchRentalsAsync(branchId);
            return Ok(rentals);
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
