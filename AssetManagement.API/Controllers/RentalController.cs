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
    [Route("api/rentals")]
    [Authorize]
    public class RentalController : ControllerBase
    {
        private readonly IRentalService _rentalService;
        private readonly INotificationService _notificationService;
        private readonly ITenantService _tenantService;
        private readonly IWebHostEnvironment _env;

        public RentalController(IRentalService rentalService, INotificationService notificationService, ITenantService tenantService, IWebHostEnvironment env)
        {
            _rentalService = rentalService;
            _notificationService = notificationService;
            _tenantService = tenantService;
            _env = env;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateRentalAgreementDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _rentalService.CreateRentalAsync(dto, userId);
                return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/return")]
        public async Task<IActionResult> Return(int id, [FromBody] ReturnRentalDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _rentalService.ReturnRentalAsync(id, dto, userId);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/request-return")]
        public async Task<IActionResult> RequestReturn(int id, [FromBody] RequestReturnDto dto)
        {
            var userId = GetCurrentUserId();
            try
            {
                var result = await _rentalService.RequestReturnAsync(id, dto, userId);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id}/return-images")]
        public async Task<IActionResult> UploadReturnImages(int id, [FromForm] List<IFormFile> files)
        {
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
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                    return BadRequest(new { message = $"File type {ext} not allowed." });
                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadFolder, fileName);
                using var stream = System.IO.File.Create(filePath);
                await file.CopyToAsync(stream);
                savedUrls.Add($"/uploads/transfer-images/{fileName}");
            }

            var userId = GetCurrentUserId();
            var images = await _rentalService.SaveReturnImagesAsync(id, savedUrls, userId);
            return Ok(new { message = $"{images.Count} image(s) uploaded.", images });
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? status)
        {
            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
            {
                var branchId = _tenantService.GetScopeTargetId()
                    ?? throw new UnauthorizedAccessException("No branch assigned.");
                var branchRentals = await _rentalService.GetBranchRentalsAsync(branchId);
                return Ok(branchRentals);
            }

            var rentals = await _rentalService.GetAllRentalsAsync(status);
            return Ok(rentals);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var rental = await _rentalService.GetRentalByIdAsync(id);
            if (rental == null) return NotFound();
            return Ok(rental);
        }

        [HttpGet("expiring")]
        public async Task<IActionResult> GetExpiring([FromQuery] int days = 30)
        {
            var rentals = await _rentalService.GetExpiringRentalsAsync(days);
            return Ok(rentals);
        }

        [HttpGet("branch/{branchId}")]
        public async Task<IActionResult> GetBranchRentals(int branchId)
        {
            var rentals = await _rentalService.GetBranchRentalsAsync(branchId);
            return Ok(rentals);
        }

        // ── Rental Extension Endpoints ──

        [HttpPost("{id}/request-extension")]
        public async Task<IActionResult> RequestExtension(int id, [FromBody] CreateRentalExtensionRequestDto dto)
        {
            var userId = GetCurrentUserId();
            try
            {
                var result = await _rentalService.CreateExtensionRequestAsync(id, userId, dto);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("extensions/{id}/approve")]
        public async Task<IActionResult> ApproveExtension(int id, [FromBody] ApproveRentalExtensionRequestDto dto)
        {
            EnsureGlobalScope();
            var userId = GetCurrentUserId();
            try
            {
                var result = await _rentalService.ApproveExtensionRequestAsync(id, userId, dto);
                if (result == null) return NotFound();
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("extensions")]
        public async Task<IActionResult> GetExtensions([FromQuery] string? status)
        {
            var scope = _tenantService.GetUserScope();
            if (scope == "BRANCH")
            {
                var branchId = _tenantService.GetScopeTargetId()
                    ?? throw new UnauthorizedAccessException("No branch assigned.");
                var branchExtensions = await _rentalService.GetBranchExtensionRequestsAsync(branchId);
                return Ok(branchExtensions);
            }
            var extensions = await _rentalService.GetExtensionRequestsAsync(status);
            return Ok(extensions);
        }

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
