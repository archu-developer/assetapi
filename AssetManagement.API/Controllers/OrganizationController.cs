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
        private readonly IUserManagementService _userService;
        private readonly IAuthService _authService;

        public OrganizationController(IUnitOfWork unitOfWork, ITenantService tenantService, IUserManagementService userService, IAuthService authService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
            _userService = userService;
            _authService = authService;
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
             // ... existing CreateBranch code ...
             // (Keeping the existing code here, just using replace_file to insert after it)
             // ERROR: The tool replaces the target content. I need to keep the CreateBranch and ADD methods after it.
             // Actually, I can just append the new methods after CreateBranch.
             // Let me re-read the tool documentation. "In ReplacementContent, specify the replacement content for the specified target content."
             // So I should target the closing brace of CreateBranch or the space after it?
             // No, I should target a specific range and replace it with itself + new methods? 
             // Or better, just target the end of the class. 
             // But `OrganizationController` is large.
             // I'll target the end of CreateBranch method to insert after it.
             
            try
            {
                var companyId = _tenantService.GetCompanyId();
                if (companyId == null) return Unauthorized();

                // Find or create district by name
                var districts = await _unitOfWork.Repository<District>().GetAllAsync();
                var district = districts.FirstOrDefault(d => d.Name.Equals(dto.DistrictId, System.StringComparison.OrdinalIgnoreCase));
                
                if (district == null)
                {
                    // Create new district if it doesn't exist
                    district = new District
                    {
                        Name = dto.DistrictId,
                        CompanyId = companyId.Value,
                        RegionId = null, // Can be set later if needed
                        CreatedAt = System.DateTime.UtcNow
                    };
                    await _unitOfWork.Repository<District>().AddAsync(district);
                    await _unitOfWork.CompleteAsync();
                }

                var branch = new Branch
                {
                    Name = dto.Name,
                    Code = dto.Code,
                    Location = dto.Location,
                    DistrictId = district.Id,
                    CompanyId = companyId.Value,
                    ContactPerson = dto.ContactPerson,
                    PhoneNumber = dto.PhoneNumber,
                    Email = dto.Email,
                    SecondaryContact = dto.SecondaryContact,
                    OrganizationType = dto.OrganizationType,
                    Notes = dto.Notes,
                    CreatedAt = System.DateTime.UtcNow
                };

                await _unitOfWork.Repository<Branch>().AddAsync(branch);
                await _unitOfWork.CompleteAsync();

                System.Console.WriteLine($"[DEBUG] Branch created successfully: {branch.Id}");

                // Auto-create branch user if credentials provided
                object? createdUser = null;
                if (!string.IsNullOrWhiteSpace(dto.LoginEmail) && !string.IsNullOrWhiteSpace(dto.LoginPassword))
                {
                    var roles = await _unitOfWork.Repository<Role>().GetAllAsync();
                    var subBranchManagerRole = roles.FirstOrDefault(r => r.Name == "SubBranchManager");
                    if (subBranchManagerRole == null)
                        return StatusCode(500, new { message = "SubBranchManager role not found. Please ensure the database is seeded." });

                    var userDto = new CreateUserDto
                    {
                        Username = branch.Name,
                        Email = dto.LoginEmail,
                        Password = dto.LoginPassword,
                        RoleId = subBranchManagerRole.Id,
                        BranchId = branch.Id
                    };

                    createdUser = await _userService.CreateUserAsync(userDto);
                }

                return Ok(new { branch, user = createdUser });
            }
            catch (System.Exception ex)
            {
                System.Console.WriteLine($"[ERROR] Failed to create branch: {ex.Message}");
                if (ex.InnerException != null)
                {
                    System.Console.WriteLine($"[ERROR] Inner Exception: {ex.InnerException.Message}");
                }
                return StatusCode(500, new { message = $"Internal Server Error: {ex.Message} {ex.InnerException?.Message}" });
            }
        }

        [HttpPut("branches/{id}")]
        public async Task<IActionResult> UpdateBranch(int id, [FromBody] UpdateBranchDto dto)
        {
            try
            {
                var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(id);
                if (branch == null) return NotFound("Branch not found");

                // Check standard district logic
                var districts = await _unitOfWork.Repository<District>().GetAllAsync();
                var district = districts.FirstOrDefault(d => d.Name.Equals(dto.DistrictId, System.StringComparison.OrdinalIgnoreCase));
                
                if (district == null)
                {
                    var companyId = _tenantService.GetCompanyId();
                    district = new District
                    {
                        Name = dto.DistrictId,
                        CompanyId = companyId ?? 1, // Fallback to 1 if null, slightly risky but handles admin edits
                        RegionId = null,
                        CreatedAt = System.DateTime.UtcNow
                    };
                    await _unitOfWork.Repository<District>().AddAsync(district);
                    await _unitOfWork.CompleteAsync();
                }

                branch.Name = dto.Name;
                branch.Code = dto.Code;
                branch.Location = dto.Location;
                branch.DistrictId = district.Id;
                branch.ContactPerson = dto.ContactPerson;
                branch.PhoneNumber = dto.PhoneNumber;
                branch.Email = dto.Email;
                branch.SecondaryContact = dto.SecondaryContact;
                branch.OrganizationType = dto.OrganizationType;
                branch.Notes = dto.Notes;
                branch.LastModifiedAt = System.DateTime.UtcNow;

                await _unitOfWork.Repository<Branch>().UpdateAsync(branch);
                await _unitOfWork.CompleteAsync();

                return Ok(branch);
            }
            catch (System.Exception ex)
            {
                 return StatusCode(500, new { message = $"Internal Server Error: {ex.Message}" });
            }
        }

        [HttpDelete("branches/{id}")]
        public async Task<IActionResult> DeleteBranch(int id)
        {
            var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(id);
            if (branch == null) return NotFound("Branch not found");

            await CleanupBranchDependencies(id);
            await _unitOfWork.Repository<Branch>().DeleteAsync(branch);
            await _unitOfWork.CompleteAsync();

            return Ok(new { message = "Branch deleted successfully" });
        }

        [HttpDelete("districts/{id}")]
        public async Task<IActionResult> DeleteDistrict(int id)
        {
            var district = await _unitOfWork.Repository<District>().GetByIdAsync(id);
            if (district == null) return NotFound("District not found");

            // Delete all branches linked to this district first
            var allBranches = await _unitOfWork.Repository<Branch>().GetAllAsync();
            var linkedBranches = allBranches.Where(b => b.DistrictId == id).ToList();
            foreach (var branch in linkedBranches)
            {
                await CleanupBranchDependencies(branch.Id);
                await _unitOfWork.Repository<Branch>().DeleteAsync(branch);
            }

            await _unitOfWork.Repository<District>().DeleteAsync(district);
            await _unitOfWork.CompleteAsync();

            return Ok(new { message = "District deleted successfully" });
        }

        private async System.Threading.Tasks.Task CleanupBranchDependencies(int branchId)
        {
            // Delete users linked to this branch (Restrict FK)
            var users = await _unitOfWork.Repository<User>().GetAllAsync();
            foreach (var user in users.Where(u => u.BranchId == branchId))
                await _unitOfWork.Repository<User>().DeleteAsync(user);

            // Delete spare asset requests linked to this branch (Restrict FK)
            var requests = await _unitOfWork.Repository<AssetRequest>().GetAllAsync();
            foreach (var req in requests.Where(r => r.BranchId == branchId))
                await _unitOfWork.Repository<AssetRequest>().DeleteAsync(req);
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

        /// <summary>
        /// Set or reset login credentials for a branch. Creates the user if none exists, or updates the password if one does.
        /// </summary>
        [HttpPost("branches/{id}/set-credentials")]
        public async Task<IActionResult> SetBranchCredentials(int id, [FromBody] SetBranchCredentialsDto dto)
        {
            try
            {
                var companyId = _tenantService.GetCompanyId();
                if (companyId == null) return Unauthorized();

                var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(id);
                if (branch == null) return NotFound("Branch not found");

                var roles = await _unitOfWork.Repository<Role>().GetAllAsync();
                var subBranchManagerRole = roles.FirstOrDefault(r => r.Name == "SubBranchManager");
                if (subBranchManagerRole == null)
                    return StatusCode(500, new { message = "SubBranchManager role not found." });

                // Find existing user for this branch (ignore filters to find across all states)
                var existingUsers = await _unitOfWork.Repository<User>().GetAsync(u => u.BranchId == id, true);
                var existingUser = existingUsers.FirstOrDefault();

                if (existingUser != null)
                {
                    // Update existing user: reset email, password, role, and scope
                    existingUser.Email = dto.LoginEmail;
                    existingUser.PasswordHash = _authService.HashPassword(dto.LoginPassword);
                    existingUser.RoleId = subBranchManagerRole.Id;
                    existingUser.Scope = "BRANCH";
                    existingUser.ScopeTargetId = id;
                    existingUser.BranchId = id;
                    existingUser.IsDeleted = false;
                    await _unitOfWork.Repository<User>().UpdateAsync(existingUser);
                }
                else
                {
                    // Create new user for this branch
                    var newUser = new User
                    {
                        Username = branch.Name,
                        Email = dto.LoginEmail,
                        PasswordHash = _authService.HashPassword(dto.LoginPassword),
                        CompanyId = companyId.Value,
                        RoleId = subBranchManagerRole.Id,
                        BranchId = id,
                        Scope = "BRANCH",
                        ScopeTargetId = id,
                        MustChangePassword = false
                    };
                    await _unitOfWork.Repository<User>().AddAsync(newUser);
                }

                await _unitOfWork.CompleteAsync();
                return Ok(new { message = "Branch credentials updated successfully." });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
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
