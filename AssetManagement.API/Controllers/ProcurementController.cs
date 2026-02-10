using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/procurement")]
    public class ProcurementController : ControllerBase
    {
        private readonly IProcurementService _procurementService;

        public ProcurementController(IProcurementService procurementService)
        {
            _procurementService = procurementService;
        }

        [HttpGet]
        public async Task<IActionResult> GetRequests()
        {
            var requests = await _procurementService.GetPendingRequestsAsync();
            return Ok(requests);
        }

        [HttpPost]
        public async Task<IActionResult> CreateRequest([FromBody] CreateProcurementRequestDto dto)
        {
            try
            {
                var createdRequest = await _procurementService.CreateRequestAsync(dto);
                return CreatedAtAction(nameof(GetRequests), new { id = createdRequest.Id }, createdRequest);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message, details = ex.InnerException?.Message });
            }
        }

        [HttpPost("{id}/approve")]
        public async Task<IActionResult> ApproveRequest(int id, [FromBody] ApprovalRequest request)
        {
            var updatedRequest = await _procurementService.ApproveStageAsync(id, 1, request.Comments);
            if (updatedRequest == null) return NotFound();

            return Ok(updatedRequest);
        }

        [HttpPost("{id}/grn")]
        public async Task<IActionResult> RecordGRN(int id, [FromBody] GRNRequest request)
        {
            var success = await _procurementService.RecordGRNAsync(id, request.GRNNumber);
            if (!success) return BadRequest("Unable to record GRN. Ensure request is APPROVED.");
            return Ok(new { Message = "Inventory updated successfully from GRN." });
        }
    }

    public class ApprovalRequest
    {
        public string Comments { get; set; } = string.Empty;
    }

    public class GRNRequest
    {
        public string GRNNumber { get; set; } = string.Empty;
    }
}
