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
    [Route("api/[controller]")]
    public class DepreciationController : ControllerBase
    {
        private readonly IDepreciationService _depreciationService;

        public DepreciationController(IDepreciationService depreciationService)
        {
            _depreciationService = depreciationService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? assetUnitId)
        {
            var list = await _depreciationService.GetAllDepreciationsAsync(assetUnitId);
            return Ok(list);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _depreciationService.GetDepreciationByIdAsync(id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateDepreciationDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetUserId();
            var item = await _depreciationService.CreateDepreciationAsync(dto, userId);
            return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] CreateDepreciationDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _depreciationService.UpdateDepreciationAsync(id, dto);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpPost("{id}/recalculate")]
        public async Task<IActionResult> Recalculate(int id)
        {
            try
            {
                var item = await _depreciationService.RecalculateDepreciationAsync(id);
                if (item == null) return NotFound(new { message = "Depreciation record not found." });
                return Ok(item);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _depreciationService.DeleteDepreciationAsync(id);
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
