using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/asset-lifecycle")]
    [Authorize]
    public class AssetLifecycleController : ControllerBase
    {
        private readonly IAssetLifecycleService _lifecycleService;
        private readonly IAssetMovementService _movementService;
        private readonly ITenantService _tenantService;
        private readonly IWebHostEnvironment _env;

        public AssetLifecycleController(IAssetLifecycleService lifecycleService, IAssetMovementService movementService, ITenantService tenantService, IWebHostEnvironment env)
        {
            _lifecycleService = lifecycleService;
            _movementService = movementService;
            _tenantService = tenantService;
            _env = env;
        }

        // ── Asset Units ──

        [HttpGet("units")]
        public async Task<IActionResult> GetAllUnits([FromQuery] int? branchId, [FromQuery] string? status, [FromQuery] int? assetMasterId)
        {
            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
                branchId = _tenantService.GetScopeTargetId();

            var units = await _lifecycleService.GetAllAssetUnitsAsync(branchId, status, assetMasterId);
            return Ok(units);
        }

        [HttpGet("units/{id}")]
        public async Task<IActionResult> GetUnitDetail(int id)
        {
            var detail = await _lifecycleService.GetAssetUnitDetailAsync(id);
            if (detail == null) return NotFound();

            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
            {
                var branchId = _tenantService.GetScopeTargetId();
                if (detail.BranchId != branchId)
                    return Forbid();
            }

            return Ok(detail);
        }

        [HttpGet("units/branch/{branchId}")]
        public async Task<IActionResult> GetBranchUnits(int branchId)
        {
            var units = await _lifecycleService.GetBranchAssetUnitsAsync(branchId);
            return Ok(units);
        }

        // ── Asset Unit Images (for Rental/EMI condition photos) ──

        [HttpPost("units/{assetUnitId}/images")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadUnitImages(int assetUnitId, [FromForm] IFormFileCollection files)
        {
            var userId = GetCurrentUserId();

            if (files == null || files.Count == 0)
                return BadRequest(new { message = "No files provided." });
            if (files.Count > 5)
                return BadRequest(new { message = "Maximum 5 images allowed." });

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
            var uploadFolder = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads", "transfer-images");
            Directory.CreateDirectory(uploadFolder);

            var savedUrls = new List<string>();
            foreach (var file in files)
            {
                if (file.Length == 0) continue;
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                    return BadRequest(new { message = $"File type '{ext}' not allowed." });

                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadFolder, fileName);
                using var stream = System.IO.File.Create(filePath);
                await file.CopyToAsync(stream);
                savedUrls.Add($"/uploads/transfer-images/{fileName}");
            }

            try
            {
                var images = await _movementService.SaveAssetUnitImagesAsync(assetUnitId, savedUrls, userId);
                return Ok(new { message = $"{images.Count} image(s) uploaded.", images });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ── Lifecycle Events ──

        [HttpGet("units/{id}/events")]
        public async Task<IActionResult> GetEvents(int id)
        {
            var events = await _lifecycleService.GetLifecycleEventsAsync(id);
            return Ok(events);
        }

        // ── Insurance Extension ──

        [HttpPost("units/{id}/extend-insurance")]
        public async Task<IActionResult> ExtendInsurance(int id, [FromBody] ExtendInsuranceDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _lifecycleService.ExtendInsuranceAsync(id, dto, userId);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ── Direct Insurance / Warranty Edit ──

        [HttpPatch("units/{id}/insurance")]
        public async Task<IActionResult> UpdateInsurance(int id, [FromBody] UpdateAssetUnitInsuranceDto dto)
        {
            EnsureGlobalScope();
            var result = await _lifecycleService.UpdateAssetUnitInsuranceAsync(id, dto);
            if (result == null) return NotFound();
            return Ok(result);
        }

        // ── Status Update (Retire / Mark Faulty) ──

        [HttpPatch("units/{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateAssetUnitStatusDto dto)
        {
            EnsureGlobalScope();
            var validStatuses = new[] { "Available", "Assigned", "InService", "Returned", "Retired", "Transferred" };
            if (!Array.Exists(validStatuses, s => s == dto.Status))
                return BadRequest(new { message = $"Invalid status '{dto.Status}'. Allowed: {string.Join(", ", validStatuses)}" });

            var userId = GetCurrentUserId();
            var success = await _lifecycleService.UpdateAssetUnitStatusAsync(id, dto.Status, dto.Reason, userId);
            if (!success) return NotFound();
            return Ok(new { message = $"Unit status updated to {dto.Status}" });
        }

        // ── Dashboard ──

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            EnsureGlobalScope();
            var dashboard = await _lifecycleService.GetAdminDashboardAsync();
            return Ok(dashboard);
        }

        // ── Helpers ──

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
