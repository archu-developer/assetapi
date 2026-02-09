using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/inventory-intelligence")]
    public class InventoryIntelligenceController : ControllerBase
    {
        private readonly IIntelligenceService _intelligenceService;

        public InventoryIntelligenceController(IIntelligenceService intelligenceService)
        {
            _intelligenceService = intelligenceService;
        }

        [HttpPost("run-scanners")]
        public async Task<IActionResult> RunScanners()
        {
            await _intelligenceService.RunWarrantyWatchAsync(); // This handles Low Stock now
            await _intelligenceService.RunHoardingDetectionAsync(); // This handles Dead Stock
            await _intelligenceService.RunStaleMovementDetectionAsync();
            return Ok(new { Message = "Inventory intelligence scanners executed." });
        }

        [HttpGet("alerts")]
        public async Task<IActionResult> GetAlerts()
        {
            var alerts = await _intelligenceService.GetActiveAlertsAsync();
            return Ok(alerts);
        }

        [HttpPost("alerts/{id}/resolve")]
        public async Task<IActionResult> ResolveAlert(int id)
        {
            await _intelligenceService.ResolveAlertAsync(id);
            return Ok();
        }

        [HttpGet("recommendation/{sparePartId}")]
        public async Task<IActionResult> GetRecommendation(int sparePartId)
        {
            var recommendation = await _intelligenceService.GetReplacementRecommendationAsync(sparePartId);
            return Ok(new { Recommendation = recommendation });
        }
    }
}
