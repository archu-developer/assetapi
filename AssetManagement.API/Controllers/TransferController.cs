using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    [Route("api/transfers")]
    [Authorize]
    public class TransferController : ControllerBase
    {
        private readonly IAssetMovementService _movementService;
        private readonly ITenantService _tenantService;
        private readonly IWebHostEnvironment _env;

        public TransferController(IAssetMovementService movementService, ITenantService tenantService, IWebHostEnvironment env)
        {
            _movementService = movementService;
            _tenantService = tenantService;
            _env = env;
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

        // ── Transfer Condition Images ──

        [HttpPost("{id}/images")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadImages(int id, [FromForm] IFormFileCollection files, [FromQuery] int? assetUnitId = null)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();

            if (files == null || files.Count == 0)
                return BadRequest(new { message = "No files provided." });

            if (files.Count > 5)
                return BadRequest(new { message = "Maximum 5 images allowed per transfer." });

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
                var imageDtos = await _movementService.SaveTransferImagesAsync(id, savedUrls, userId, assetUnitId);
                return Ok(new { message = $"{imageDtos.Count} image(s) uploaded.", images = imageDtos });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("{id}/images")]
        public async Task<IActionResult> GetImages(int id)
        {
            var images = await _movementService.GetTransferImagesAsync(id);
            return Ok(images);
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
            throw new UnauthorizedAccessException("Branch-scoped operation only.");
        }

        private int GetCurrentUserId()
        {
            var userId = _tenantService.GetUserId();
            return int.Parse(userId ?? throw new UnauthorizedAccessException("User not authenticated."));
        }
    }
}
