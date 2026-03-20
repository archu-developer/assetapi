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
            var assets = await _unitOfWork.Repository<AssetMaster>()
                .GetAsync(p => true, includeProperties: "Category,BranchStocks.Branch");
            return Ok(assets.OrderByDescending(a => a.CreatedAt));
        }

        [HttpGet("stock/{branchId}")]
        public async Task<IActionResult> GetBranchStock(int branchId)
        {
            // Derive stock from AssetUnit records
            var units = await _unitOfWork.Repository<AssetUnit>()
                .GetAsync(u => u.BranchId == branchId, false, "AssetMaster");

            var grouped = units
                .GroupBy(u => u.AssetMasterId)
                .Select(g =>
                {
                    var available = g.Count(u => u.Status == "Available");
                    var unitCost = g.First().AssetMaster?.WeightedAverageCost ?? 0;
                    return new
                    {
                        assetMasterId = g.Key,
                        assetName = g.First().AssetMaster?.AssetName ?? "",
                        assetNumber = g.First().AssetMaster?.AssetNumber ?? "",
                        totalQuantity = g.Count(),
                        availableQuantity = available,
                        reservedQuantity = g.Count(u => u.Status == "Assigned"),
                        transferredQuantity = g.Count(u => u.Status == "Transferred"),
                        unitCost,
                        totalValue = available * unitCost,
                    };
                })
                .ToList();

            return Ok(grouped);
        }

        [HttpGet("stock/{branchId}/total-value")]
        public async Task<IActionResult> GetBranchTotalValue(int branchId)
        {
            var units = await _unitOfWork.Repository<AssetUnit>()
                .GetAsync(u => u.BranchId == branchId && u.Status == "Available", false, "AssetMaster");

            var totalValue = units.Sum(u => u.AssetMaster?.WeightedAverageCost ?? 0);
            var totalQuantity = units.Count();

            return Ok(new { branchId, totalQuantity, totalValue });
        }

        [HttpGet("stock/all")]
        public async Task<IActionResult> GetAllStock()
        {
            var stocks = await _unitOfWork.Repository<BranchStock>()
                .GetAsync(s => true, includeProperties: "AssetMaster,Branch");
            return Ok(stocks);
        }

        [HttpGet("catalog/{id}")]
        public async Task<IActionResult> GetPartById(int id)
        {
            var asset = (await _unitOfWork.Repository<AssetMaster>()
                .GetAsync(p => p.Id == id, includeProperties: "Category,BranchStocks")).FirstOrDefault();
            
            if (asset == null) return NotFound();
            return Ok(asset);
        }

        [HttpPost("catalog")]
        public async Task<IActionResult> CreateAssetMaster([FromBody] AssetMasterCreateDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? 1;

            // Check for duplicate AssetNumber
            var existingPart = (await _unitOfWork.Repository<AssetMaster>()
                .GetAsync(p => p.CompanyId == companyId && p.AssetNumber.ToLower() == dto.AssetNumber.ToLower()))
                .FirstOrDefault();
            
            if (existingPart != null)
            {
                return BadRequest(new { Message = $"Asset number '{dto.AssetNumber}' already exists." });
            }

            // Find or Create Category
            var category = (await _unitOfWork.Repository<AssetCategory>()
                .GetAsync(c => c.Name.ToLower() == dto.CategoryName.ToLower()))
                .FirstOrDefault();

            if (category == null)
            {
                category = new AssetCategory 
                { 
                    Name = dto.CategoryName, 
                    CompanyId = companyId,
                    PrefixCode = dto.CategoryName.Length >= 3 ? dto.CategoryName.Substring(0, 3).ToUpper() : "GEN"
                };
                await _unitOfWork.Repository<AssetCategory>().AddAsync(category);
            }

            var asset = new AssetMaster
            {
                AssetNumber = dto.AssetNumber,
                AssetName = dto.AssetName,
                Description = dto.Description,
                CompatibleModels = dto.CompatibleModels,
                SellingPrice = dto.SellingPrice,
                WeightedAverageCost = dto.WeightedAverageCost,
                MinimumStockLevel = dto.MinimumStockLevel,
                Category = category, // Use navigation property
                CompanyId = companyId
            };

            await _unitOfWork.Repository<AssetMaster>().AddAsync(asset);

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
                        AssetMaster = asset, // Use navigation property
                        BranchId = branch.Id,
                        AvailableQuantity = dto.InitialQuantity,
                        MinimumStockLevel = asset.MinimumStockLevel,
                        CreatedAt = System.DateTime.UtcNow,
                        RowVersion = new byte[8]
                    };
                    await _unitOfWork.Repository<BranchStock>().AddAsync(stock);

                    // 2. Create StockTransaction
                    var transaction = new StockTransaction
                    {
                        CompanyId = companyId,
                        BranchId = branch.Id,
                        AssetMaster = asset, // Use navigation property
                        DeltaQuantity = dto.InitialQuantity,
                        Quantity = dto.InitialQuantity,
                        Type = TransactionType.OpeningBalance,
                        TransactionDate = System.DateTime.UtcNow,
                        Remarks = "Initial stock upload during asset creation",
                        UnitCost = asset.WeightedAverageCost,
                        UnitPrice = asset.SellingPrice,
                        CreatedById = 1 // Default System/Admin
                    };
                    await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);
                }
            }

            await _unitOfWork.CompleteAsync(); // Single atomic save
            return Ok(asset);
        }

        [HttpPut("catalog/{id}")]
        public async Task<IActionResult> UpdateAssetMaster(int id, [FromBody] AssetMasterUpdateDto dto)
        {
            if (id != dto.Id) return BadRequest("ID mismatch");

            var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(id);
            if (asset == null) return NotFound();

            var companyId = _tenantService.GetCompanyId() ?? 1;

            // Find or Create Category
            var category = (await _unitOfWork.Repository<AssetCategory>()
                .GetAsync(c => c.Name.ToLower() == dto.CategoryName.ToLower()))
                .FirstOrDefault();

            if (category == null)
            {
                category = new AssetCategory 
                { 
                    Name = dto.CategoryName, 
                    CompanyId = companyId,
                    PrefixCode = dto.CategoryName.Length >= 3 ? dto.CategoryName.Substring(0, 3).ToUpper() : "GEN"
                };
                await _unitOfWork.Repository<AssetCategory>().AddAsync(category);
            }

            asset.AssetNumber = dto.AssetNumber;
            asset.AssetName = dto.AssetName;
            asset.Description = dto.Description;
            asset.CompatibleModels = dto.CompatibleModels;
            asset.SellingPrice = dto.SellingPrice;
            asset.WeightedAverageCost = dto.WeightedAverageCost;
            asset.MinimumStockLevel = dto.MinimumStockLevel;
            asset.Category = category;

            await _unitOfWork.Repository<AssetMaster>().UpdateAsync(asset);

            // Handle Stock Adjustment if InitialQuantity is provided in update
            var branch = (await _unitOfWork.Repository<Branch>().GetAsync(b => b.CompanyId == companyId)).FirstOrDefault();
            if (branch != null)
            {
                var stock = (await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(s => s.AssetMasterId == asset.Id && s.BranchId == branch.Id)).FirstOrDefault();

                int currentTotal = stock?.AvailableQuantity ?? 0;
                
                if (dto.InitialQuantity != currentTotal)
                {
                    int delta = dto.InitialQuantity - currentTotal;

                    if (stock == null)
                    {
                        stock = new BranchStock
                        {
                            CompanyId = companyId,
                            AssetMaster = asset,
                            BranchId = branch.Id,
                            AvailableQuantity = dto.InitialQuantity,
                            MinimumStockLevel = asset.MinimumStockLevel,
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
                        AssetMaster = asset,
                        DeltaQuantity = delta,
                        Quantity = dto.InitialQuantity,
                        Type = TransactionType.Adjustment,
                        TransactionDate = System.DateTime.UtcNow,
                        Remarks = "Manual adjustment during asset master update",
                        UnitCost = asset.WeightedAverageCost,
                        UnitPrice = asset.SellingPrice,
                        CreatedById = 1
                    };
                    await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);
                }
            }

            await _unitOfWork.CompleteAsync(); // Single atomic save
            return Ok(asset);
        }

        [HttpDelete("catalog/{id}")]
        public async Task<IActionResult> DeleteAssetMaster(int id)
        {
            var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(id);
            if (asset == null) return NotFound();

            await _unitOfWork.Repository<AssetMaster>().DeleteAsync(asset);
            await _unitOfWork.CompleteAsync();
            return Ok(new { Message = "Asset master deleted successfully" });
        }

        [HttpGet("history/{assetMasterId}")]
        public async Task<IActionResult> GetTransactionHistory(int assetMasterId, [FromQuery] int? branchId)
        {
            var transactions = await _unitOfWork.Repository<StockTransaction>()
                .GetAsync(t => t.AssetMasterId == assetMasterId && (!branchId.HasValue || t.BranchId == branchId));
            
            return Ok(transactions.OrderByDescending(t => t.TransactionDate));
        }
    }
}
