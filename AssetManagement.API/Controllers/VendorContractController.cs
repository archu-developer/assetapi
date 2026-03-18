using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/vendor-contracts")]
    public class VendorContractController : ControllerBase
    {
        private readonly IVendorContractService _contractService;

        public VendorContractController(IVendorContractService contractService)
        {
            _contractService = contractService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? vendorId, [FromQuery] string? status)
        {
            var contracts = await _contractService.GetAllContractsAsync(vendorId, status);
            return Ok(contracts);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var contract = await _contractService.GetContractByIdAsync(id);
            if (contract == null) return NotFound();
            return Ok(contract);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateVendorContractDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetUserId();
            var contract = await _contractService.CreateContractAsync(dto, userId);
            return CreatedAtAction(nameof(GetById), new { id = contract.Id }, contract);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] CreateVendorContractDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var contract = await _contractService.UpdateContractAsync(id, dto);
            if (contract == null) return NotFound();
            return Ok(contract);
        }

        [HttpPost("{id}/review")]
        public async Task<IActionResult> Review(int id, [FromBody] ReviewVendorContractDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetUserId();
            var contract = await _contractService.ReviewContractAsync(id, dto, userId);
            if (contract == null) return NotFound();
            return Ok(contract);
        }

        [HttpPost("{id}/approve")]
        public async Task<IActionResult> Approve(int id)
        {
            var userId = GetUserId();
            var dto = new ReviewVendorContractDto { Action = "Approved" };
            var contract = await _contractService.ReviewContractAsync(id, dto, userId);
            if (contract == null) return NotFound();
            return Ok(contract);
        }

        [HttpPost("{id}/reject")]
        public async Task<IActionResult> Reject(int id, [FromBody] RejectContractReasonDto? body = null)
        {
            var userId = GetUserId();
            var dto = new ReviewVendorContractDto { Action = "Rejected", ReviewRemarks = body?.Reason };
            var contract = await _contractService.ReviewContractAsync(id, dto, userId);
            if (contract == null) return NotFound();
            return Ok(contract);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _contractService.DeleteContractAsync(id);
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
