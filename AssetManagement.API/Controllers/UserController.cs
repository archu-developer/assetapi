using System;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize]
    public class UserController : ControllerBase
    {
        private readonly IUserManagementService _userService;
        private readonly ITenantService _tenantService;
        private readonly IUnitOfWork _unitOfWork;

        public UserController(IUserManagementService userService, ITenantService tenantService, IUnitOfWork unitOfWork)
        {
            _userService = userService;
            _tenantService = tenantService;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            EnsureGlobalScope();
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles()
        {
            var roles = await _unitOfWork.Repository<Role>().GetAllAsync();
            return Ok(roles.OrderByDescending(r => r.AccessLevel).Select(r => new
            {
                r.Id,
                r.Name,
                r.Description,
                r.AccessLevel
            }));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            EnsureGlobalScope();
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null) return NotFound();
            return Ok(user);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
        {
            EnsureGlobalScope();
            try
            {
                var user = await _userService.CreateUserAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = user.Id }, user);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateUserDto dto)
        {
            EnsureGlobalScope();
            var user = await _userService.UpdateUserAsync(id, dto);
            if (user == null) return NotFound();
            return Ok(user);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            EnsureGlobalScope();
            var result = await _userService.DeleteUserAsync(id);
            if (!result) return NotFound();
            return Ok(new { message = "User deleted." });
        }

        [HttpPost("{id}/reset-password")]
        public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPasswordRequest request)
        {
            EnsureGlobalScope();
            var result = await _userService.ResetPasswordAsync(id, request.NewPassword);
            if (!result) return NotFound();
            return Ok(new { message = "Password reset. User must change password on next login." });
        }

        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            var userId = GetCurrentUserId();
            try
            {
                await _userService.ChangePasswordAsync(userId, dto);
                return Ok(new { message = "Password changed successfully." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        private void EnsureGlobalScope()
        {
            if (_tenantService.GetUserScope() != "GLOBAL")
                throw new UnauthorizedAccessException("Admin access required.");
        }

        private int GetCurrentUserId()
        {
            var userId = _tenantService.GetUserId();
            return int.Parse(userId ?? throw new UnauthorizedAccessException("User not authenticated."));
        }
    }

    public class ResetPasswordRequest
    {
        public string NewPassword { get; set; } = string.Empty;
    }
}
