using System;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/vendors")]
    public class VendorController : ControllerBase
    {
        private readonly IVendorService _vendorService;

        public VendorController(IVendorService vendorService)
        {
            _vendorService = vendorService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? status = null)
        {
            var vendors = await _vendorService.GetAllVendorsAsync(status);
            return Ok(vendors);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var vendor = await _vendorService.GetVendorByIdAsync(id);
            if (vendor == null) return NotFound();
            return Ok(vendor);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateVendorDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetUserId();
            var vendor = await _vendorService.CreateVendorAsync(dto, userId);
            return CreatedAtAction(nameof(GetById), new { id = vendor.Id }, vendor);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateVendorDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var vendor = await _vendorService.UpdateVendorAsync(id, dto);
            if (vendor == null) return NotFound();
            return Ok(vendor);
        }

        [HttpPatch("{id}/toggle-status")]
        [HttpPut("{id}/status")]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var result = await _vendorService.ToggleVendorStatusAsync(id);
            if (!result) return NotFound();
            return Ok(new { message = "Vendor status toggled successfully" });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _vendorService.DeleteVendorAsync(id);
            if (!result) return NotFound();
            return NoContent();
        }

        // ── Vendor Assets ──────────────────────────────────────────────────────

        [HttpGet("{vendorId}/assets")]
        public async Task<IActionResult> GetAssets(int vendorId)
        {
            var assets = await _vendorService.GetVendorAssetsAsync(vendorId);
            return Ok(assets);
        }

        [HttpPost("{vendorId}/assets")]
        public async Task<IActionResult> AddAsset(int vendorId, [FromBody] AddVendorAssetDto dto)
        {
            try
            {
                var asset = await _vendorService.AddVendorAssetAsync(vendorId, dto);
                return Ok(asset);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{vendorId}/assets/{assetMasterId}")]
        public async Task<IActionResult> RemoveAsset(int vendorId, int assetMasterId)
        {
            var result = await _vendorService.RemoveVendorAssetAsync(vendorId, assetMasterId);
            if (!result) return NotFound();
            return NoContent();
        }

        private int GetUserId()
        {
            var claim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)
                        ?? User.FindFirst("sub")
                        ?? User.FindFirst("id");
            return int.TryParse(claim?.Value, out var id) ? id : 0;
        }
    }
}
