using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IUserManagementService
    {
        Task<UserDto> CreateUserAsync(CreateUserDto dto);
        Task<IEnumerable<UserDto>> GetAllUsersAsync();
        Task<UserDto?> GetUserByIdAsync(int id);
        Task<UserDto?> UpdateUserAsync(int id, UpdateUserDto dto);
        Task<bool> DeleteUserAsync(int id);
        Task<bool> ResetPasswordAsync(int id, string newPassword);
        Task<bool> ChangePasswordAsync(int userId, ChangePasswordDto dto);
    }
}
