using System;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MaintenanceController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public MaintenanceController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet("tickets")]
        public async Task<IActionResult> GetTickets()
        {
            var tickets = await _unitOfWork.Repository<MaintenanceTicket>().GetAllAsync();
            return Ok(tickets);
        }

        [HttpPost("tickets")]
        public async Task<IActionResult> CreateTicket([FromBody] MaintenanceTicket ticket)
        {
            ticket.TicketNumber = $"TKT-{Guid.NewGuid().ToString().ToUpper().Substring(0, 8)}";
            ticket.ReportedDate = DateTime.UtcNow;
            ticket.CreatedAt = DateTime.UtcNow;
            
            await _unitOfWork.Repository<MaintenanceTicket>().AddAsync(ticket);
            await _unitOfWork.CompleteAsync();
            
            return Ok(ticket);
        }

        [HttpPut("tickets/{id}/status")]
        public async Task<IActionResult> UpdateTicketStatus(int id, [FromBody] string status)
        {
            var ticket = await _unitOfWork.Repository<MaintenanceTicket>().GetByIdAsync(id);
            if (ticket == null) return NotFound();
            
            ticket.Status = status;
            if (status == "Resolved" || status == "Closed")
            {
                ticket.ResolvedDate = DateTime.UtcNow;
            }
            
            await _unitOfWork.Repository<MaintenanceTicket>().UpdateAsync(ticket);
            await _unitOfWork.CompleteAsync();
            
            return Ok(ticket);
        }

        [HttpGet("records")]
        public async Task<IActionResult> GetRecords()
        {
            var records = await _unitOfWork.Repository<MaintenanceRecord>().GetAllAsync();
            return Ok(records);
        }

        [HttpPost("records")]
        public async Task<IActionResult> CreateRecord([FromBody] MaintenanceRecord record)
        {
            record.CreatedAt = DateTime.UtcNow;
            
            await _unitOfWork.Repository<MaintenanceRecord>().AddAsync(record);
            
            // If linked to a ticket, update asset status?
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(record.AssetId);
            if (asset != null)
            {
                if (record.Type == "Corrective" || record.Type == "Repair")
                {
                    asset.Status = AssetStatus.UnderRepair;
                }
                else if (record.Status == "Completed")
                {
                    asset.Status = AssetStatus.Available;
                }
                await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            }

            await _unitOfWork.CompleteAsync();
            return Ok(record);
        }
    }
}
