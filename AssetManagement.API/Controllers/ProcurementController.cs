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
        private readonly ITenantService _tenantService;

        public ProcurementController(IProcurementService procurementService, ITenantService tenantService)
        {
            _procurementService = procurementService;
            _tenantService = tenantService;
        }

        [HttpGet]
        public async Task<IActionResult> GetRequests()
        {
            var requests = await _procurementService.GetAllRequestsAsync();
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
            try
            {
                var userIdStr = _tenantService.GetUserId();
                if (!int.TryParse(userIdStr, out int userId))
                {
                    return BadRequest("Invalid User ID in token.");
                }

                var updatedRequest = await _procurementService.ApproveStageAsync(id, userId, request.Comments);
                if (updatedRequest == null) return NotFound();

                return Ok(updatedRequest);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    Message = "Internal Server Error during Approval", 
                    Details = ex.Message, 
                    Inner = ex.InnerException?.Message,
                    Source = ex.Source,
                    StackTrace = ex.StackTrace
                });
            }
        }

        [HttpPost("{id}/grn")]
        public async Task<IActionResult> RecordGRN(int id, [FromBody] GRNRequest? request)
        {
            try 
            {
                var grnNumber = request?.GRNNumber;
                if (string.IsNullOrEmpty(grnNumber))
                {
                    grnNumber = $"DEL-{DateTime.Now.Ticks.ToString().Substring(10)}"; // Automatic Delivery Note
                }
                
                var success = await _procurementService.RecordGRNAsync(id, grnNumber);
                if (!success) return BadRequest("Unable to record delivery. Ensure request is APPROVED.");
                return Ok(new { Message = "Inventory updated successfully.", DeliveryNumber = grnNumber });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Internal Server Error during GRN", Details = ex.Message, Inner = ex.InnerException?.Message });
            }
        }

        [HttpPost("{id}/decline")]
        public async Task<IActionResult> DeclineRequest(int id, [FromBody] DeclineRequest? request)
        {
            try
            {
                var success = await _procurementService.DeclineRequestAsync(id, request?.Reason ?? "Declined by user");
                if (!success) return NotFound();
                return Ok(new { Message = "Request declined successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Internal Server Error during Decline", Details = ex.Message, Inner = ex.InnerException?.Message });
            }
        }
    }

    public class DeclineRequest
    {
        public string? Reason { get; set; }
    }

    public class ApprovalRequest
    {
        public string Comments { get; set; } = string.Empty;
    }

    public class GRNRequest
    {
        public string? GRNNumber { get; set; }
    }
}
