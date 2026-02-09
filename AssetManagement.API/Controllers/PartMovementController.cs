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
    [Route("api/part-movements")]
    public class PartMovementController : ControllerBase
    {
        private readonly IPartMovementService _movementService;

        public PartMovementController(IPartMovementService movementService)
        {
            _movementService = movementService;
        }

        [HttpPost("request")]
        public async Task<IActionResult> RequestTransfer([FromBody] PartMovementRequest request)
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
        public async Task<IActionResult> DispatchParts(int id)
        {
            var updated = await _movementService.DispatchPartsAsync(id);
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

        [HttpGet("history/{partMasterId}")]
        public async Task<IActionResult> GetHistory(int partMasterId)
        {
            var history = await _movementService.GetMovementHistoryAsync(partMasterId);
            return Ok(history);
        }
    }
}
