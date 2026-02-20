using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    // [Authorize]
    [ApiController]
    [Route("api/sales-service")]
    public class SalesAndServiceController : ControllerBase
    {
        private readonly ISalesAndServiceService _salesAndService;

        public SalesAndServiceController(ISalesAndServiceService salesAndService)
        {
            _salesAndService = salesAndService;
        }

        [HttpPost("customers")]
        public async Task<IActionResult> CreateCustomer(Customer customer)
        {
            var result = await _salesAndService.CreateCustomerAsync(customer);
            return Ok(result);
        }

        [HttpGet("customers")]
        public async Task<IActionResult> GetCustomers()
        {
            var result = await _salesAndService.GetAllCustomersAsync();
            return Ok(result);
        }

        [HttpGet("customers/{id}")]
        public async Task<IActionResult> GetCustomer(int id)
        {
            var result = await _salesAndService.GetCustomerByIdAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpPut("customers/{id}")]
        public async Task<IActionResult> UpdateCustomer(int id, Customer customer)
        {
            if (id != customer.Id) return BadRequest();
            var result = await _salesAndService.UpdateCustomerAsync(customer);
            return Ok(result);
        }

        [HttpDelete("customers/{id}")]
        public async Task<IActionResult> DeleteCustomer(int id)
        {
            try 
            {
                var result = await _salesAndService.DeleteCustomerAsync(id);
                if (!result) return NotFound();
                return Ok(new { Message = "Customer deleted successfully" });
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while deleting the customer.", Details = ex.Message });
            }
        }

        [HttpPost("invoices")]
        public async Task<IActionResult> CreateInvoice(SalesInvoice invoice)
        {
            var result = await _salesAndService.CreateSalesInvoiceAsync(invoice);
            return Ok(result);
        }

        [HttpGet("invoices")]
        public async Task<IActionResult> GetAllInvoices()
        {
            var result = await _salesAndService.GetAllInvoicesAsync();
            return Ok(result);
        }

        [HttpGet("invoices/{id}")]
        public async Task<IActionResult> GetInvoice(int id)
        {
            var result = await _salesAndService.GetInvoiceByIdAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpPost("invoices/{invoiceId}/reserve")]
        public async Task<IActionResult> ReserveParts(int invoiceId, [FromBody] Dictionary<int, int> partQuantities)
        {
            var result = await _salesAndService.ReservePartsForInvoiceAsync(invoiceId, partQuantities);
            if (!result) return BadRequest("Could not reserve parts. Check stock levels or Invoice ID.");
            return Ok(new { Message = "Parts reserved for fulfillment." });
        }

        [HttpPost("invoices/{invoiceId}/finalize")]
        public async Task<IActionResult> FinalizeInvoice(int invoiceId)
        {
            var result = await _salesAndService.FinalizeInvoiceAndDecreaseStockAsync(invoiceId);
            if (!result) return BadRequest("Finalization failed. Check reservation status.");
            return Ok(new { Message = "Invoice finalized and stock decreased." });
        }

        [HttpPost("cleanup-reservations")]
        public async Task<IActionResult> CleanupReservations()
        {
            var result = await _salesAndService.ProcessExpiredReservationsAsync();
            return Ok(new { Success = result });
        }

        // Service & Job Cards
        [HttpGet("job-cards")]
        public async Task<IActionResult> GetJobCards()
        {
            try
            {
                var jobs = await _salesAndService.GetAllJobCardsAsync();
                var jobDtos = jobs.Select(j => new AssetManagement.Application.DTOs.Sales.JobCardDto
                {
                    Id = j.Id,
                    BranchId = j.BranchId,
                    BranchName = j.Branch?.Name ?? "Unknown",
                    CustomerId = j.CustomerId,
                    CustomerName = j.Customer?.Name ?? "Unknown",
                    VehicleId = j.VehicleId ?? 0,
                    VehicleNumber = j.Vehicle?.VehicleNumber ?? j.VehicleNumberInput ?? "N/A",
                    VehicleModel = j.Vehicle?.Model ?? j.VehicleModelInput ?? "N/A",
                    Complaint = j.Complaint,
                    Diagnosis = j.Diagnosis,
                    WorkDone = j.WorkDone,
                    ReportedDate = j.ReportedDate,
                    Status = j.Status.ToString(),
                    LaborCharges = j.LaborCharges,
                    PartsTotal = j.PartsTotal,
                    PromisedDate = j.PromisedDate,
                    CompletedDate = j.CompletedDate
                }).ToList();
                return Ok(jobDtos);
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { Message = ex.Message, StackTrace = ex.StackTrace, Details = "Failed to retrieve job cards." });
            }
        }

        [HttpPost("job-cards")]
        public async Task<IActionResult> CreateJobCard([FromBody] AssetManagement.Application.DTOs.Sales.CreateJobCardDto jobDto)
        {
            var job = new ServiceJob
            {
                BranchId = jobDto.BranchId,
                CustomerId = jobDto.CustomerId,
                VehicleId = jobDto.VehicleId,
                VehicleNumberInput = jobDto.VehicleNumberInput,
                VehicleModelInput = jobDto.VehicleModelInput,
                Complaint = jobDto.Complaint,
                Diagnosis = jobDto.Diagnosis,
                ReportedDate = jobDto.ReportedDate,
                Status = (ServiceJobStatus)jobDto.Status
            };

            var result = await _salesAndService.CreateJobCardAsync(job);
            return Ok(result);
        }

        [HttpPost("job-cards/{jobId}/consume")]
        public async Task<IActionResult> ConsumeParts(int jobId, [FromBody] Dictionary<int, int> partQuantities)
        {
            var result = await _salesAndService.ConsumePartsForJobCardAsync(jobId, partQuantities);
            if (!result) return BadRequest("Part consumption failed. Check stock levels.");
            return Ok(new { Message = "Parts consumed for job card." });
        }

        [HttpPost("resolve-job")]
        public async Task<IActionResult> ResolveJob([FromBody] ResolveJobRequest request)
        {
            var result = await _salesAndService.ResolveJobCardAsync(request.JobId, request.ResolutionDetails);
            if (!result) return BadRequest("Job card resolution failed.");
            return Ok(new { Message = "Job card resolved and closed." });
        }

        [HttpPost("warranty-return")]
        public async Task<IActionResult> LogWarrantyReturn([FromBody] WarrantyReturnRequest request)
        {
            var result = await _salesAndService.LogWarrantyReturnAsync(request.OriginalInvoiceId, request.PartMasterId, request.Quantity, request.Reason);
            if (!result) return BadRequest("Warranty return logging failed.");
            return Ok(new { Message = "Warranty return logged and defective stock updated." });
        }

        [HttpPost("warranty-replace")]
        public async Task<IActionResult> PerformReplacement([FromBody] PartReplacementRequest request)
        {
            var result = await _salesAndService.PerformWarrantyReplacementAsync(request.ClaimId, request.ReplacementPartMasterId, request.Quantity);
            if (!result) return BadRequest("Warranty replacement failed.");
            return Ok(new { Message = "Warranty replacement completed." });
        }

        // Financials
        [HttpPost("invoices/{invoiceId}/settle")]
        public async Task<IActionResult> ProcessSettlement(int invoiceId, [FromBody] SettlementRequest request)
        {
            var result = await _salesAndService.ProcessSettlementAsync(invoiceId, request.Amount, request.PaymentMethod);
            return Ok(result);
        }

        [HttpGet("customers/{customerId}/settlements")]
        public async Task<IActionResult> GetSettlements(int customerId)
        {
            var result = await _salesAndService.GetCustomerSettlementsAsync(customerId);
            return Ok(result);
        }
    }

    public class WarrantyReturnRequest
    {
        public int OriginalInvoiceId { get; set; }
        public int PartMasterId { get; set; }
        public int Quantity { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class PartReplacementRequest
    {
        public int ClaimId { get; set; }
        public int ReplacementPartMasterId { get; set; }
        public int Quantity { get; set; }
    }

    public class ResolveJobRequest
    {
        public int JobId { get; set; }
        public string ResolutionDetails { get; set; } = string.Empty;
    }

    public class SettlementRequest
    {
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
    }
}
