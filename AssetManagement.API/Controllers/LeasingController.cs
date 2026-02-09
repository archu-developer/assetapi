using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class LeasingController : ControllerBase
    {
        private readonly ILeasingService _leasingService;

        public LeasingController(ILeasingService leasingService)
        {
            _leasingService = leasingService;
        }

        [HttpPost("clients")]
        public async Task<IActionResult> CreateClient(Client client)
        {
            var result = await _leasingService.CreateClientAsync(client);
            return Ok(result);
        }

        [HttpGet("clients")]
        public async Task<IActionResult> GetClients()
        {
            var result = await _leasingService.GetAllClientsAsync();
            return Ok(result);
        }

        [HttpPost("agreements")]
        public async Task<IActionResult> CreateAgreement(ServiceAgreement agreement)
        {
            var result = await _leasingService.CreateAgreementAsync(agreement);
            return Ok(result);
        }

        [HttpGet("agreements/{id}")]
        public async Task<IActionResult> GetAgreement(int id)
        {
            var result = await _leasingService.GetAgreementByIdAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpPost("contracts/{agreementId}/reserve")]
        public async Task<IActionResult> ReserveAssets(int agreementId, [FromBody] Dictionary<int, int> categoryQuantities)
        {
            var result = await _leasingService.ReserveAssetsForContractAsync(agreementId, categoryQuantities);
            if (!result) return BadRequest("Could not reserve assets. Check availability or Agreement ID.");
            return Ok(new { Message = "Assets reserved successfully for the contract." });
        }

        [HttpGet("dispatch/pending")]
        public async Task<IActionResult> GetPendingDispatches()
        {
            var result = await _leasingService.GetPendingDispatchesAsync();
            return Ok(result);
        }

        [HttpPost("dispatch")]
        public async Task<IActionResult> DispatchAsset([FromBody] DispatchRequest request)
        {
            var result = await _leasingService.DispatchAssetAsync(request.AssetId, request.AgreementId, request.SiteId);
            if (!result) return BadRequest("Dispatch failed. Asset might be unavailable or IDs invalid.");
            return Ok(new { Message = "Asset dispatched to client site successfully." });
        }

        [HttpPost("dispatch/acknowledge")]
        public async Task<IActionResult> AcknowledgeDispatch([FromBody] AcknowledgeDispatchRequest request)
        {
            var result = await _leasingService.AcknowledgeDispatchAsync(request.DispatchId, request.AcknowledgedDate);
            if (!result) return BadRequest("Dispatch acknowledgment failed. Check Dispatch ID or status.");
            return Ok(new { Message = "Dispatch acknowledged. Billing and lease liability started." });
        }

        [HttpPost("return")]
        public async Task<IActionResult> AcknowledgeReturn([FromBody] ReturnRequest request)
        {
            var result = await _leasingService.AcknowledgeReturnAsync(request.AssetId, request.Condition, request.Comments);
            if (!result) return BadRequest("Return acknowledgment failed.");
            return Ok(new { Message = "Asset return acknowledged and condition updated." });
        }

        // Service & Maintenance
        [HttpPost("tickets")]
        public async Task<IActionResult> CreateServiceTicket(ServiceTicket ticket)
        {
            var result = await _leasingService.CreateServiceTicketAsync(ticket);
            return Ok(result);
        }

        [HttpPost("swap")]
        public async Task<IActionResult> PerformAssetSwap([FromBody] SwapRequest request)
        {
            var result = await _leasingService.PerformAssetSwapAsync(request.TicketId, request.ReplacementAssetId, request.Reason);
            if (!result) return BadRequest("Asset swap failed. Check ticket or asset status.");
            return Ok(new { Message = "Asset swap completed successfully. Client deployment updated." });
        }

        [HttpPost("resolve-ticket")]
        public async Task<IActionResult> ResolveTicket([FromBody] ResolveTicketRequest request)
        {
            var result = await _leasingService.ResolveServiceTicketAsync(request.TicketId, request.ResolutionDetails);
            if (!result) return BadRequest("Ticket resolution failed.");
            return Ok(new { Message = "Service ticket resolved and closed." });
        }

        // Refurbishment
        [HttpPost("refurbish")]
        public async Task<IActionResult> RecordRefurbishment(RefurbishmentRecord record)
        {
            var result = await _leasingService.RecordRefurbishmentAsync(record);
            if (!result) return BadRequest("Refurbishment record failed.");
            return Ok(new { Message = "Refurbishment record saved and asset status updated." });
        }

        // Billing
        [HttpPost("agreements/{agreementId}/generate-invoice")]
        public async Task<IActionResult> GenerateInvoice(int agreementId, [FromBody] System.DateTime month)
        {
            var result = await _leasingService.GenerateMonthlyInvoiceAsync(agreementId, month);
            return Ok(result);
        }

        [HttpGet("clients/{clientId}/invoices")]
        public async Task<IActionResult> GetInvoices(int clientId)
        {
            var result = await _leasingService.GetClientInvoicesAsync(clientId);
            return Ok(result);
        }
    }

    public class DispatchRequest
    {
        public int AssetId { get; set; }
        public int AgreementId { get; set; }
        public int? SiteId { get; set; }
    }

    public class AcknowledgeDispatchRequest
    {
        public int DispatchId { get; set; }
        public System.DateTime AcknowledgedDate { get; set; }
    }

    public class ReturnRequest
    {
        public int AssetId { get; set; }
        public AssetCondition Condition { get; set; }
        public string Comments { get; set; } = string.Empty;
    }

    public class SwapRequest
    {
        public int TicketId { get; set; }
        public int ReplacementAssetId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class ResolveTicketRequest
    {
        public int TicketId { get; set; }
        public string ResolutionDetails { get; set; } = string.Empty;
    }
}
