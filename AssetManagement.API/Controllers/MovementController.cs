using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class MovementController : ControllerBase
    {
        private readonly IMovementService _movementService;

        public MovementController(IMovementService movementService)
        {
            _movementService = movementService;
        }

        [HttpPost("request")]
        public async Task<IActionResult> RequestTransfer([FromBody] MovementRequest request)
        {
            var created = await _movementService.RequestTransferAsync(request);
            return Ok(created);
        }

        [HttpPost("{id}/approve")]
        public async Task<IActionResult> ApproveTransfer(int id)
        {
            var updated = await _movementService.ApproveTransferAsync(id, 1);
            if (updated == null) return NotFound();
            return Ok(updated);
        }

        [HttpPost("{id}/dispatch")]
        public async Task<IActionResult> DispatchAsset(int id)
        {
            var updated = await _movementService.DispatchAssetAsync(id);
            if (updated == null) return NotFound();
            return Ok(updated);
        }

        [HttpPost("{id}/acknowledge")]
        public async Task<IActionResult> AcknowledgeReceipt(int id)
        {
            var updated = await _movementService.AcknowledgeReceiptAsync(id, 1);
            if (updated == null) return NotFound();
            return Ok(updated);
        }

        [HttpGet("pending")]
        public async Task<IActionResult> GetPending()
        {
            var pending = await _movementService.GetPendingMovementsAsync();
            return Ok(pending);
        }

        [HttpGet("history/{assetId}")]
        public async Task<IActionResult> GetHistory(int assetId)
        {
            var history = await _movementService.GetMovementHistoryAsync(assetId);
            return Ok(history);
        }
    }
}
