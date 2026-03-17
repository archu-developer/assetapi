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
    [Route("api/asset-procurement")]
    public class AssetProcurementController : ControllerBase
    {
        private readonly IAssetProcurementService _procurementService;

        public AssetProcurementController(IAssetProcurementService procurementService)
        {
            _procurementService = procurementService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? vendorId, [FromQuery] string? paymentStatus)
        {
            var list = await _procurementService.GetAllProcurementsAsync(vendorId, paymentStatus);
            return Ok(list);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _procurementService.GetProcurementByIdAsync(id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateAssetProcurementDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetUserId();
            var item = await _procurementService.CreateProcurementAsync(dto, userId);
            return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
        }

        [HttpPost("{id}/receive")]
        public async Task<IActionResult> Receive(int id)
        {
            try
            {
                var item = await _procurementService.ReceiveProcurementAsync(id);
                if (item == null) return NotFound();
                return Ok(item);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPatch("{id}/payment")]
        [HttpPut("{id}/payment")]
        public async Task<IActionResult> UpdatePayment(int id, [FromBody] UpdatePaymentDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var item = await _procurementService.UpdatePaymentAsync(id, dto);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpGet("{id}/invoice")]
        public async Task<IActionResult> GetInvoice(int id)
        {
            var invoice = await _procurementService.GetInvoiceAsync(id);
            if (invoice == null) return NotFound();
            return Ok(invoice);
        }

        [HttpGet("{id}/payment-history")]
        public async Task<IActionResult> GetPaymentHistory(int id)
        {
            var history = await _procurementService.GetPaymentHistoryAsync(id);
            return Ok(history);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _procurementService.DeleteProcurementAsync(id);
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
