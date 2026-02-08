using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace AssetManagement.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrganizationController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public OrganizationController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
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
