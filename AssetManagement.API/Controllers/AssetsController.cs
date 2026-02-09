using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AssetsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public AssetsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var assets = await _unitOfWork.Repository<Asset>().GetAllAsync();
            // In real app, use AutoMapper projectTo
            return Ok(assets);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(id);
            if (asset == null) return NotFound();
            return Ok(asset);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateAssetDto dto)
        {
            var asset = new Asset
            {
                Name = dto.Name,
                Description = dto.Description,
                CategoryId = dto.CategoryId,
                VendorId = dto.VendorId,
                BranchId = dto.BranchId,
                SerialNumber = dto.SerialNumber,
                ModelNumber = dto.ModelNumber,
                PurchaseCost = dto.PurchaseCost,
                PurchaseDate = dto.PurchaseDate,
                AssetCode = $"AST-{System.Guid.NewGuid().ToString().ToUpper().Substring(0, 8)}", // Simple ID gen
                CreatedAt = System.DateTime.UtcNow,
                CompanyId = 1 // TODO: Get from TenantContext
            };

            await _unitOfWork.Repository<Asset>().AddAsync(asset);
            await _unitOfWork.CompleteAsync();

            return CreatedAtAction(nameof(GetById), new { id = asset.Id }, asset);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] CreateAssetDto dto)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(id);
            if (asset == null) return NotFound();

            asset.Name = dto.Name;
            asset.Description = dto.Description;
            asset.CategoryId = dto.CategoryId;
            asset.VendorId = dto.VendorId;
            asset.BranchId = dto.BranchId;
            asset.SerialNumber = dto.SerialNumber;
            asset.ModelNumber = dto.ModelNumber;
            asset.PurchaseCost = dto.PurchaseCost;
            asset.PurchaseDate = dto.PurchaseDate;
            asset.LastModifiedAt = System.DateTime.UtcNow;

            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            await _unitOfWork.CompleteAsync();

            return NoContent();
        }

        [HttpGet("{id}/history")]
        public async Task<IActionResult> GetHistory(int id)
        {
            var events = await _unitOfWork.Repository<AssetEvent>()
                .GetAsync(e => e.AssetId == id);
            
            return Ok(events.OrderByDescending(e => e.CreatedAt));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(id);
            if (asset == null) return NotFound();

            // Soft delete
            asset.IsDeleted = true;
            asset.LastModifiedAt = System.DateTime.UtcNow;
            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            await _unitOfWork.CompleteAsync();

            return NoContent();
        }
    }
}

