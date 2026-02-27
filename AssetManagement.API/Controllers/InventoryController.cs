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
    // [Authorize]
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
                .GetAsync(p => true, includeProperties: "Category,BranchStocks.Branch");
            return Ok(parts);
        }

        [HttpGet("stock/{branchId}")]
        public async Task<IActionResult> GetBranchStock(int branchId)
        {
            var stocks = await _unitOfWork.Repository<BranchStock>()
                .GetAsync(s => s.BranchId == branchId, includeProperties: "PartMaster");
            return Ok(stocks);
        }

        [HttpGet("stock/all")]
        public async Task<IActionResult> GetAllStock()
        {
            var stocks = await _unitOfWork.Repository<BranchStock>()
                .GetAsync(s => true, includeProperties: "PartMaster,Branch");
            return Ok(stocks);
        }

        [HttpGet("catalog/{id}")]
        public async Task<IActionResult> GetPartById(int id)
        {
            var part = (await _unitOfWork.Repository<PartMaster>()
                .GetAsync(p => p.Id == id, includeProperties: "Category,BranchStocks")).FirstOrDefault();
            
            if (part == null) return NotFound();
            return Ok(part);
        }

        [HttpPost("catalog")]
        public async Task<IActionResult> CreatePartMaster([FromBody] PartMasterCreateDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? 1;

            // Check for duplicate PartNumber
            var existingPart = (await _unitOfWork.Repository<PartMaster>()
                .GetAsync(p => p.CompanyId == companyId && p.PartNumber.ToLower() == dto.PartNumber.ToLower()))
                .FirstOrDefault();
            
            if (existingPart != null)
            {
                return BadRequest(new { Message = $"Part number '{dto.PartNumber}' already exists." });
            }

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
                Category = category, // Use navigation property
                CompanyId = companyId
            };

            await _unitOfWork.Repository<PartMaster>().AddAsync(part);

            // Handle Initial Quantity if specified
            if (dto.InitialQuantity > 0)
            {
                // Use InitialBranchId or find first available branch
                Branch? branch = null;
                if (dto.InitialBranchId.HasValue)
                {
                    branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(dto.InitialBranchId.Value);
                }
                
                if (branch == null)
                {
                    branch = (await _unitOfWork.Repository<Branch>().GetAsync(b => b.CompanyId == companyId)).FirstOrDefault();
                }
                
                if (branch != null)
                {
                    // 1. Create BranchStock
                    var stock = new BranchStock
                    {
                        CompanyId = companyId,
                        PartMaster = part, // Use navigation property
                        BranchId = branch.Id,
                        AvailableQuantity = dto.InitialQuantity,
                        MinimumStockLevel = part.MinimumStockLevel,
                        CreatedAt = System.DateTime.UtcNow,
                        RowVersion = new byte[8]
                    };
                    await _unitOfWork.Repository<BranchStock>().AddAsync(stock);

                    // 2. Create StockTransaction
                    var transaction = new StockTransaction
                    {
                        CompanyId = companyId,
                        BranchId = branch.Id,
                        PartMaster = part, // Use navigation property
                        DeltaQuantity = dto.InitialQuantity,
                        Quantity = dto.InitialQuantity,
                        Type = TransactionType.OpeningBalance,
                        TransactionDate = System.DateTime.UtcNow,
                        Remarks = "Initial stock upload during part creation",
                        UnitCost = part.WeightedAverageCost,
                        UnitPrice = part.SellingPrice,
                        CreatedById = 1 // Default System/Admin
                    };
                    await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);
                }
            }

            await _unitOfWork.CompleteAsync(); // Single atomic save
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
            }

            part.PartNumber = dto.PartNumber;
            part.PartName = dto.PartName;
            part.Description = dto.Description;
            part.CompatibleModels = dto.CompatibleModels;
            part.SellingPrice = dto.SellingPrice;
            part.WeightedAverageCost = dto.WeightedAverageCost;
            part.MinimumStockLevel = dto.MinimumStockLevel;
            part.Category = category;

            await _unitOfWork.Repository<PartMaster>().UpdateAsync(part);

            // Handle Stock Adjustment if InitialQuantity is provided in update
            var branch = (await _unitOfWork.Repository<Branch>().GetAsync(b => b.CompanyId == companyId)).FirstOrDefault();
            if (branch != null)
            {
                var stock = (await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(s => s.PartMasterId == part.Id && s.BranchId == branch.Id)).FirstOrDefault();

                int currentTotal = stock?.AvailableQuantity ?? 0;
                
                if (dto.InitialQuantity != currentTotal)
                {
                    int delta = dto.InitialQuantity - currentTotal;

                    if (stock == null)
                    {
                        stock = new BranchStock
                        {
                            CompanyId = companyId,
                            PartMaster = part,
                            BranchId = branch.Id,
                            AvailableQuantity = dto.InitialQuantity,
                            MinimumStockLevel = part.MinimumStockLevel,
                            CreatedAt = System.DateTime.UtcNow,
                            RowVersion = new byte[8]
                        };
                        await _unitOfWork.Repository<BranchStock>().AddAsync(stock);
                    }
                    else
                    {
                        stock.AvailableQuantity = dto.InitialQuantity;
                        await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);
                    }

                    // Create Adjustment Transaction
                    var transaction = new StockTransaction
                    {
                        CompanyId = companyId,
                        BranchId = branch.Id,
                        PartMaster = part,
                        DeltaQuantity = delta,
                        Quantity = dto.InitialQuantity,
                        Type = TransactionType.Adjustment,
                        TransactionDate = System.DateTime.UtcNow,
                        Remarks = "Manual adjustment during part master update",
                        UnitCost = part.WeightedAverageCost,
                        UnitPrice = part.SellingPrice,
                        CreatedById = 1
                    };
                    await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);
                }
            }

            await _unitOfWork.CompleteAsync(); // Single atomic save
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
