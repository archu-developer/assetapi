using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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

        [HttpPost("transfer")]
        public async Task<IActionResult> TransferAsset([FromBody] TransferRequest request)
        {
            var asset = await _movementService.TransferAssetAsync(
                request.AssetId, 
                request.TargetBranchId, 
                request.TargetDeptId, 
                request.TargetEmployeeId, 
                request.Reason);

            if (asset == null) return NotFound();

            return Ok(asset);
        }

        [HttpGet("history/{assetId}")]
        public async Task<IActionResult> GetHistory(int assetId)
        {
            var history = await _movementService.GetMovementHistoryAsync(assetId);
            return Ok(history);
        }
    }

    public class TransferRequest
    {
        public int AssetId { get; set; }
        public int? TargetBranchId { get; set; }
        public int? TargetDeptId { get; set; }
        public int? TargetEmployeeId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
