using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ComplianceController : ControllerBase
    {
        private readonly IComplianceService _complianceService;

        public ComplianceController(IComplianceService complianceService)
        {
            _complianceService = complianceService;
        }

        [HttpPost("schedule")]
        public async Task<IActionResult> ScheduleAudit([FromBody] AuditScheduleRequest request)
        {
            var result = await _complianceService.ScheduleAuditAsync(request.AssetId, request.NextAuditDate);
            if (!result) return NotFound();
            return Ok(new { Message = "Audit scheduled successfully" });
        }

        [HttpPost("verify")]
        public async Task<IActionResult> VerifyAsset([FromBody] VerificationRequest request)
        {
            // Placeholder userId of 1
            var result = await _complianceService.RecordVerificationAsync(request.AssetId, 1, request.IsVerified, request.Notes);
            if (!result) return NotFound();
            return Ok(new { Message = "Verification recorded successfully" });
        }

        [HttpGet("non-compliant")]
        public async Task<IActionResult> GetNonCompliant()
        {
            var assets = await _complianceService.GetNonCompliantAssetsAsync();
            return Ok(assets);
        }
    }

    public class AuditScheduleRequest
    {
        public int AssetId { get; set; }
        public DateTime NextAuditDate { get; set; }
    }

    public class VerificationRequest
    {
        public int AssetId { get; set; }
        public bool IsVerified { get; set; }
        public string Notes { get; set; } = string.Empty;
    }
}
