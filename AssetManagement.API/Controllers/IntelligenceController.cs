using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class IntelligenceController : ControllerBase
    {
        private readonly IIntelligenceService _intelligenceService;

        public IntelligenceController(IIntelligenceService intelligenceService)
        {
            _intelligenceService = intelligenceService;
        }

        [HttpPost("run-scanners")]
        public async Task<IActionResult> RunScanners()
        {
            await _intelligenceService.RunWarrantyWatchAsync();
            await _intelligenceService.RunHoardingDetectionAsync();
            await _intelligenceService.RunStaleMovementDetectionAsync();
            return Ok(new { Message = "Intelligence scanners executed successfully." });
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

        [HttpGet("recommendation/{assetId}")]
        public async Task<IActionResult> GetRecommendation(int assetId)
        {
            var recommendation = await _intelligenceService.GetReplacementRecommendationAsync(assetId);
            return Ok(new { Recommendation = recommendation });
        }
    }
}
