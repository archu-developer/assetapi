using System;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/vendor-contract-payments")]
    public class VendorContractPaymentsController : ControllerBase
    {
        private readonly IVendorContractService _contractService;

        public VendorContractPaymentsController(IVendorContractService contractService)
        {
            _contractService = contractService;
        }

        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcoming([FromQuery] int daysAhead = 30)
        {
            var payments = await _contractService.GetUpcomingContractPaymentsAsync(daysAhead);
            return Ok(payments);
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetHistory(
            [FromQuery] int? vendorId,
            [FromQuery] string? status,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var history = await _contractService.GetContractPaymentHistoryAsync(vendorId, status, fromDate, toDate);
            return Ok(history);
        }

        [HttpPut("{id}/mark-paid")]
        public async Task<IActionResult> MarkPaid(int id)
        {
            var result = await _contractService.MarkContractPaymentPaidAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }
    }
}
