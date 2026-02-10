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
            var parts = await _unitOfWork.Repository<PartMaster>()
                .GetAsync(p => true, includeProperties: "Category");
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

        [HttpGet("catalog/{id}")]
        public async Task<IActionResult> GetPartById(int id)
        {
            var part = (await _unitOfWork.Repository<PartMaster>()
                .GetAsync(p => p.Id == id, includeProperties: "Category")).FirstOrDefault();
            
            if (part == null) return NotFound();
            return Ok(part);
        }

        [HttpPost("catalog")]
        public async Task<IActionResult> CreatePartMaster([FromBody] PartMasterCreateDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? 1;

            // Find or Create Category
            var category = (await _unitOfWork.Repository<PartCategory>()
                .GetAsync(c => c.Name.ToLower() == dto.CategoryName.ToLower()))
                .FirstOrDefault();

            if (category == null)
            {
                category = new PartCategory 
                { 
                    Name = dto.CategoryName, 
                    CompanyId = companyId,
                    PrefixCode = dto.CategoryName.Length >= 3 ? dto.CategoryName.Substring(0, 3).ToUpper() : "GEN"
                };
                await _unitOfWork.Repository<PartCategory>().AddAsync(category);
                await _unitOfWork.CompleteAsync();
            }

            var part = new PartMaster
            {
                PartNumber = dto.PartNumber,
                PartName = dto.PartName,
                Description = dto.Description,
                CompatibleModels = dto.CompatibleModels,
                SellingPrice = dto.SellingPrice,
                WeightedAverageCost = dto.WeightedAverageCost,
                MinimumStockLevel = dto.MinimumStockLevel,
                CategoryId = category.Id,
                CompanyId = companyId
            };

            await _unitOfWork.Repository<PartMaster>().AddAsync(part);
            await _unitOfWork.CompleteAsync();
            return Ok(part);
        }

        [HttpPut("catalog/{id}")]
        public async Task<IActionResult> UpdatePartMaster(int id, [FromBody] PartMasterUpdateDto dto)
        {
            if (id != dto.Id) return BadRequest("ID mismatch");

            var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(id);
            if (part == null) return NotFound();

            var companyId = _tenantService.GetCompanyId() ?? 1;

            // Find or Create Category
            var category = (await _unitOfWork.Repository<PartCategory>()
                .GetAsync(c => c.Name.ToLower() == dto.CategoryName.ToLower()))
                .FirstOrDefault();

            if (category == null)
            {
                category = new PartCategory 
                { 
                    Name = dto.CategoryName, 
                    CompanyId = companyId,
                    PrefixCode = dto.CategoryName.Length >= 3 ? dto.CategoryName.Substring(0, 3).ToUpper() : "GEN"
                };
                await _unitOfWork.Repository<PartCategory>().AddAsync(category);
                await _unitOfWork.CompleteAsync();
            }

            part.PartNumber = dto.PartNumber;
            part.PartName = dto.PartName;
            part.Description = dto.Description;
            part.CompatibleModels = dto.CompatibleModels;
            part.SellingPrice = dto.SellingPrice;
            part.WeightedAverageCost = dto.WeightedAverageCost;
            part.MinimumStockLevel = dto.MinimumStockLevel;
            part.CategoryId = category.Id;

            await _unitOfWork.Repository<PartMaster>().UpdateAsync(part);
            await _unitOfWork.CompleteAsync();
            return Ok(part);
        }

        [HttpDelete("catalog/{id}")]
        public async Task<IActionResult> DeletePartMaster(int id)
        {
            var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(id);
            if (part == null) return NotFound();

            await _unitOfWork.Repository<PartMaster>().DeleteAsync(part);
            await _unitOfWork.CompleteAsync();
            return Ok(new { Message = "Part master deleted successfully" });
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
