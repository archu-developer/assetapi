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
    [Route("api/transfers")]
    [Authorize]
    public class TransferController : ControllerBase
    {
        private readonly IAssetMovementService _movementService;
        private readonly ITenantService _tenantService;

        public TransferController(IAssetMovementService movementService, ITenantService tenantService)
        {
            _movementService = movementService;
            _tenantService = tenantService;
        }

        // ── Admin Endpoints ──

        [HttpPost]
        public async Task<IActionResult> CreateTransfer([FromBody] CreateTransferDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var transfers = await _movementService.CreateAdminTransferAsync(userId, dto);
                return Ok(new { message = $"{transfers.Count} transfer(s) created and dispatched.", transfers });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            EnsureGlobalScope();
            var transfers = await _movementService.GetAllTransfersAsync();
            return Ok(transfers);
        }

        [HttpPost("{id}/dispatch")]
        public async Task<IActionResult> Dispatch(int id)
        {
            EnsureGlobalScope();
            var result = await _movementService.DispatchPartsAsync(id);
            if (result == null) return NotFound();
            return Ok(new { message = "Transfer dispatched." });
        }

        // ── Branch Endpoints ──

        [HttpGet("my-branch")]
        public async Task<IActionResult> GetMyBranchTransfers()
        {
            var branchId = GetCurrentBranchId();
            var transfers = await _movementService.GetBranchTransfersAsync(branchId);
            return Ok(transfers);
        }

        [HttpPost("{id}/acknowledge")]
        public async Task<IActionResult> Acknowledge(int id)
        {
            var userId = GetCurrentUserId();
            var result = await _movementService.AcknowledgeReceiptAsync(id, userId);
            if (result == null) return NotFound();
            return Ok(new { message = "Transfer acknowledged. Stock updated." });
        }

        // ── History ──

        [HttpGet("history/my-branch")]
        public async Task<IActionResult> GetMyBranchHistory()
        {
            var branchId = GetCurrentBranchId();
            var history = await _movementService.GetBranchTransferHistoryAsync(branchId);
            return Ok(history);
        }

        [HttpGet("history/global")]
        public async Task<IActionResult> GetGlobalHistory()
        {
            EnsureGlobalScope();
            var allMovements = await _movementService.GetAllTransfersAsync();
            return Ok(allMovements);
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
            // Allow admin to also query by providing a branchId
            throw new UnauthorizedAccessException("Branch-scoped operation only.");
        }

        private int GetCurrentUserId()
        {
            var userId = _tenantService.GetUserId();
            return int.Parse(userId ?? throw new UnauthorizedAccessException("User not authenticated."));
        }
    }
}
