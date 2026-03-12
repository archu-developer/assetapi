using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    // [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AssetsController : ControllerBase
    {
        private readonly IAssetService _assetService;

        public AssetsController(IAssetService assetService)
        {
            _assetService = assetService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAssets([FromQuery] int? locationType, [FromQuery] int? locationId, [FromQuery] int? assetMasterId)
        {
            var assets = await _assetService.GetAssetsAsync(locationType, locationId, assetMasterId);
            return Ok(assets);
        }

        [HttpGet("expiring/{days}")]
        public async Task<IActionResult> GetExpiringAssets(int days)
        {
            var assets = await _assetService.GetExpiringAssetsAsync(days);
            return Ok(assets);
        }

        [HttpGet("{code}")]
        public async Task<ActionResult<Asset>> GetAssetByCode(string code)
        {
            var asset = await _assetService.GetAssetByCodeAsync(code);
            if (asset == null)
                return NotFound();
            return Ok(asset);
        }

        [HttpGet("id/{id}")]
        public async Task<ActionResult<Asset>> GetAssetById(int id)
        {
            var asset = await _assetService.GetAssetByIdAsync(id);
            if (asset == null)
                return NotFound();
            return Ok(asset);
        }

        [HttpGet("units/{assetMasterId}")]
        public async Task<IActionResult> GetUnitsByAssetMaster(int assetMasterId)
        {
            var units = await _assetService.GetUnitsByAssetMasterAsync(assetMasterId);
            return Ok(units);
        }

        [HttpGet("units/{assetMasterId}/images")]
        public async Task<IActionResult> GetAssetUnitsWithImages(int assetMasterId, [FromQuery] int branchId)
        {
            var units = await _assetService.GetAssetUnitsWithImagesAsync(assetMasterId, branchId);
            return Ok(units);
        }

        // POST api/assets/procure/{requestId}
        [HttpPost("procure/{requestId}")]
        public async Task<ActionResult<List<Asset>>> CreateFromProcurement(int requestId, [FromBody] List<AssetCreationDto> assets)
        {
            try
            {
                // TODO: Get real user ID from claims
                int userId = 1; 
                var result = await _assetService.CreateAssetsFromProcurementAsync(requestId, assets, userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Error] CreateFromProcurement failed: {ex}");
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("transfer")]
        public async Task<IActionResult> TransferAssets([FromBody] AssetTransferDto transferDto)
        {
            try
            {
                // TODO: Get real user ID from claims
                int userId = 1; 
                await _assetService.TransferAssetsAsync(transferDto, userId);
                return Ok(new { message = "Transfer successful" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAsset(int id, [FromBody] UpdateAssetDto dto)
        {
            try
            {
                var asset = await _assetService.UpdateAssetAsync(id, dto);
                return Ok(asset);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
