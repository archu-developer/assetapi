using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class UserManagementService : IUserManagementService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuthService _authService;
        private readonly ITenantService _tenantService;

        public UserManagementService(IUnitOfWork unitOfWork, IAuthService authService, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _authService = authService;
            _tenantService = tenantService;
        }

        public async Task<UserDto> CreateUserAsync(CreateUserDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company not found");

            // Validate email uniqueness
            var existing = (await _unitOfWork.Repository<User>().GetAsync(u => u.Email == dto.Email, true)).FirstOrDefault();
            if (existing != null)
                throw new InvalidOperationException("A user with this email already exists.");

            // Determine scope based on branch assignment
            var scope = dto.BranchId.HasValue ? "BRANCH" : "GLOBAL";
            var scopeTargetId = dto.BranchId;

            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = _authService.HashPassword(dto.Password),
                CompanyId = companyId,
                RoleId = dto.RoleId,
                BranchId = dto.BranchId,
                Scope = scope,
                ScopeTargetId = scopeTargetId,
                MustChangePassword = true
            };

            await _unitOfWork.Repository<User>().AddAsync(user);
            await _unitOfWork.CompleteAsync();

            return await BuildUserDto(user);
        }

        public async Task<IEnumerable<UserDto>> GetAllUsersAsync()
        {
            var users = await _unitOfWork.Repository<User>().GetAllAsync();
            var result = new List<UserDto>();
            foreach (var u in users)
            {
                result.Add(await BuildUserDto(u));
            }
            return result;
        }

        public async Task<UserDto?> GetUserByIdAsync(int id)
        {
            var user = await _unitOfWork.Repository<User>().GetByIdAsync(id);
            if (user == null) return null;
            return await BuildUserDto(user);
        }

        public async Task<UserDto?> UpdateUserAsync(int id, UpdateUserDto dto)
        {
            var user = await _unitOfWork.Repository<User>().GetByIdAsync(id);
            if (user == null) return null;

            if (!string.IsNullOrEmpty(dto.Username)) user.Username = dto.Username;
            if (!string.IsNullOrEmpty(dto.Email)) user.Email = dto.Email;
            if (dto.RoleId.HasValue) user.RoleId = dto.RoleId.Value;

            if (dto.BranchId.HasValue)
            {
                user.BranchId = dto.BranchId.Value;
                user.Scope = "BRANCH";
                user.ScopeTargetId = dto.BranchId.Value;
            }

            await _unitOfWork.Repository<User>().UpdateAsync(user);
            await _unitOfWork.CompleteAsync();

            return await BuildUserDto(user);
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            var user = await _unitOfWork.Repository<User>().GetByIdAsync(id);
            if (user == null) return false;

            await _unitOfWork.Repository<User>().DeleteAsync(user);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> ResetPasswordAsync(int id, string newPassword)
        {
            var user = await _unitOfWork.Repository<User>().GetByIdAsync(id);
            if (user == null) return false;

            user.PasswordHash = _authService.HashPassword(newPassword);
            user.MustChangePassword = true;
            await _unitOfWork.Repository<User>().UpdateAsync(user);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> ChangePasswordAsync(int userId, ChangePasswordDto dto)
        {
            var user = (await _unitOfWork.Repository<User>().GetAsync(u => u.Id == userId, true)).FirstOrDefault();
            if (user == null) return false;

            if (!_authService.VerifyPassword(dto.CurrentPassword, user.PasswordHash))
                throw new InvalidOperationException("Current password is incorrect.");

            user.PasswordHash = _authService.HashPassword(dto.NewPassword);
            user.MustChangePassword = false;
            await _unitOfWork.Repository<User>().UpdateAsync(user);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        private async Task<UserDto> BuildUserDto(User user)
        {
            var role = await _unitOfWork.Repository<Role>().GetByIdAsync(user.RoleId);
            string? branchName = null;
            if (user.BranchId.HasValue)
            {
                var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(user.BranchId.Value);
                branchName = branch?.Name;
            }

            return new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = role?.Name ?? "Unknown",
                Scope = user.Scope,
                BranchId = user.BranchId,
                BranchName = branchName,
                MustChangePassword = user.MustChangePassword,
                CreatedAt = user.CreatedAt
            };
        }
    }
}
