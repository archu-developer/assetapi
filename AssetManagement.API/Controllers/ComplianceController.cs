using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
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

        [HttpGet("cycles")]
        public async Task<IActionResult> GetActiveCycles()
        {
            var cycles = await _complianceService.GetActiveAuditCyclesAsync();
            return Ok(cycles);
        }

        [HttpPost("cycles")]
        public async Task<IActionResult> CreateCycle([FromBody] CreateAuditCycleRequest request)
        {
            var cycle = await _complianceService.CreateAuditCycleAsync(request.Name, request.BranchId, request.StartDate, request.EndDate);
            return Ok(cycle);
        }

        [HttpPost("verifications")]
        public async Task<IActionResult> RecordAuditVerification([FromBody] AuditVerification verification)
        {
            // Set auditor id to 1 (current user mock)
            verification.AuditorId = 1;
            var result = await _complianceService.RecordAuditVerificationAsync(verification);
            if (!result) return BadRequest("Invalid Verification Parameters");
            return Ok(new { Message = "Audit Verification Indexed" });
        }
    }

    public class CreateAuditCycleRequest
    {
        public string Name { get; set; } = string.Empty;
        public int? BranchId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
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
