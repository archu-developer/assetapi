using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using AssetManagement.Application.DTOs;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrganizationController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public OrganizationController(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        [HttpPost("regions")]
        public async Task<IActionResult> CreateRegion([FromBody] CreateRegionDto dto)
        {
            var companyId = _tenantService.GetCompanyId();
            if (companyId == null) return Unauthorized();

            var region = new Region
            {
                Name = dto.Name,
                CompanyId = companyId.Value,
                CreatedAt = System.DateTime.UtcNow
            };

            await _unitOfWork.Repository<Region>().AddAsync(region);
            await _unitOfWork.CompleteAsync();

            return Ok(region);
        }

        [HttpPost("districts")]
        public async Task<IActionResult> CreateDistrict([FromBody] CreateDistrictDto dto)
        {
            var companyId = _tenantService.GetCompanyId();
            if (companyId == null) return Unauthorized();

            var district = new District
            {
                Name = dto.Name,
                CompanyId = companyId.Value,
                RegionId = dto.RegionId,
                CreatedAt = System.DateTime.UtcNow
            };

            await _unitOfWork.Repository<District>().AddAsync(district);
            await _unitOfWork.CompleteAsync();

            return Ok(district);
        }

        [HttpPost("branches")]
        public async Task<IActionResult> CreateBranch([FromBody] CreateBranchDto dto)
        {
            var companyId = _tenantService.GetCompanyId();
            if (companyId == null) return Unauthorized();

            var branch = new Branch
            {
                Name = dto.Name,
                Code = dto.Code,
                Location = dto.Location,
                DistrictId = dto.DistrictId,
                CompanyId = companyId.Value,
                CreatedAt = System.DateTime.UtcNow
            };

            await _unitOfWork.Repository<Branch>().AddAsync(branch);
            await _unitOfWork.CompleteAsync();

            return Ok(branch);
        }

        [HttpGet("regions")]
        public async Task<IActionResult> GetRegions()
        {
            var regions = await _unitOfWork.Repository<Region>().GetAllAsync();
            return Ok(regions);
        }

        [HttpGet("districts")]
        public async Task<IActionResult> GetDistricts()
        {
            var districts = await _unitOfWork.Repository<District>().GetAllAsync();
            return Ok(districts);
        }

        [HttpGet("branches")]
        public async Task<IActionResult> GetBranches()
        {
            var branches = await _unitOfWork.Repository<Branch>().GetAllAsync();
            return Ok(branches);
        }

        [HttpGet("departments")]
        public async Task<IActionResult> GetDepartments()
        {
            var departments = await _unitOfWork.Repository<Department>().GetAllAsync();
            return Ok(departments);
        }

        [HttpGet("cost-centers")]
        public async Task<IActionResult> GetCostCenters()
        {
            var costCenters = await _unitOfWork.Repository<CostCenter>().GetAllAsync();
            return Ok(costCenters);
        }

        [HttpGet("employees")]
        public async Task<IActionResult> GetEmployees()
        {
            var employees = await _unitOfWork.Repository<Employee>().GetAllAsync();
            return Ok(employees);
        }

        [HttpGet("hierarchy")]
        public async Task<IActionResult> GetFullHierarchy()
        {
            // For a small company, this is okay. For massive ones, we'd go level by level.
            // Using direct EF access for deep include if needed, but UnitOfWork repository is basic.
            // Let's use the repository to fetch all and build a tree if necessary, or just return lists.
            
            var regions = await _unitOfWork.Repository<Region>().GetAllAsync();
            // In a real app, we'd use a DTO and project to it with Includes.
            // For now, let's just return the components.
            
            return Ok(new {
                Regions = regions,
                // Note: Other levels would be loaded via relationships if lazy loading is on or eager loading implemented
            });
        }
    }
}
