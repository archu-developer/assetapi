using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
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
        public async Task<IActionResult> CreateRequest([FromBody] ProcurementRequest request)
        {
            var createdRequest = await _procurementService.CreateRequestAsync(request);
            return CreatedAtAction(nameof(GetRequests), new { id = createdRequest.Id }, createdRequest);
        }

        [HttpPost("{id}/approve")]
        public async Task<IActionResult> ApproveRequest(int id, [FromBody] string comments)
        {
            // For now, using a placeholder userId of 1
            var updatedRequest = await _procurementService.ApproveStageAsync(id, 1, comments);
            if (updatedRequest == null) return NotFound();

            return Ok(updatedRequest);
        }
    }
}
