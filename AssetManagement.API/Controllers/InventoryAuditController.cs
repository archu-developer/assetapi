using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/inventory-audit")]
    public class InventoryAuditController : ControllerBase
    {
        private readonly IInventoryAuditService _auditService;

        public InventoryAuditController(IInventoryAuditService auditService)
        {
            _auditService = auditService;
        }

        [HttpPost("verify")]
        public async Task<IActionResult> VerifyStock([FromBody] PartVerificationRequest request)
        {
            var result = await _auditService.RecordStockVerificationAsync(request.PartMasterId, request.BranchId, request.VerifiedQuantity, request.Notes);
            if (!result) return NotFound();
            return Ok(new { Message = "Physical stock verification recorded successfully" });
        }

        [HttpGet("low-stock")]
        public async Task<IActionResult> GetLowStock()
        {
            var parts = await _auditService.GetLowStockPartsAsync();
            return Ok(parts);
        }

        [HttpGet("reconcile/{partMasterId}/{branchId}")]
        public async Task<IActionResult> Reconcile(int partMasterId, int branchId)
        {
            var result = await _auditService.VerifyReconciliationAsync(partMasterId, branchId);
            return Ok(result);
        }

        [HttpGet("cycles")]
        public async Task<IActionResult> GetActiveCycles()
        {
            var cycles = await _auditService.GetActiveAuditCyclesAsync();
            return Ok(cycles);
        }

        [HttpPost("cycles")]
        public async Task<IActionResult> CreateCycle([FromBody] CreateAuditCycleRequest request)
        {
            var cycle = await _auditService.CreateAuditCycleAsync(request.Name, request.BranchId, request.StartDate, request.EndDate);
            return Ok(cycle);
        }

        [HttpPost("verifications")]
        public async Task<IActionResult> RecordAuditVerification([FromBody] AuditVerification verification)
        {
            verification.AuditorId = 1;
            var result = await _auditService.RecordAuditVerificationAsync(verification);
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

    public class PartVerificationRequest
    {
        public int PartMasterId { get; set; }
        public int BranchId { get; set; }
        public int VerifiedQuantity { get; set; }
        public string Notes { get; set; } = string.Empty;
    }
}
