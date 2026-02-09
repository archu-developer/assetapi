using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace AssetManagement.API.Controllers
{
    [Route("api/inventory")]
    [ApiController]
    [Authorize]
    public class InventoryController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public InventoryController(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        [HttpGet("catalog")]
        public async Task<IActionResult> GetCatalog()
        {
            var parts = await _unitOfWork.Repository<PartMaster>().GetAllAsync();
            return Ok(parts);
        }

        [HttpGet("stock/{branchId}")]
        public async Task<IActionResult> GetBranchStock(int branchId)
        {
            var stocks = await _unitOfWork.Repository<BranchStock>()
                .GetAsync(s => s.BranchId == branchId);
            return Ok(stocks);
        }

        [HttpGet("stock/all")]
        public async Task<IActionResult> GetAllStock()
        {
            var stocks = await _unitOfWork.Repository<BranchStock>()
                .GetAsync(s => true); // Get all stocks
            return Ok(stocks);
        }

        [HttpPost("catalog")]
        public async Task<IActionResult> CreatePartMaster([FromBody] PartMaster part)
        {
            part.CompanyId = _tenantService.GetCompanyId() ?? 1;
            await _unitOfWork.Repository<PartMaster>().AddAsync(part);
            await _unitOfWork.CompleteAsync();
            return Ok(part);
        }

        [HttpGet("history/{partMasterId}")]
        public async Task<IActionResult> GetTransactionHistory(int partMasterId, [FromQuery] int? branchId)
        {
            var transactions = await _unitOfWork.Repository<StockTransaction>()
                .GetAsync(t => t.PartMasterId == partMasterId && (!branchId.HasValue || t.BranchId == branchId));
            
            return Ok(transactions.OrderByDescending(t => t.TransactionDate));
        }
    }
}
