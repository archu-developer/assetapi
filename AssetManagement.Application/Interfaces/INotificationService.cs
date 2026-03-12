using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface INotificationService
    {
        Task CreateNotificationAsync(string title, string message, string type, string targetScope, int? targetBranchId = null, int? userId = null, int? referenceId = null, string? referenceType = null);
        Task<IEnumerable<NotificationDto>> GetNotificationsAsync(int userId, string scope, int? branchId = null);
        Task<int> GetUnreadCountAsync(int userId, string scope, int? branchId = null);
        Task MarkAsReadAsync(int notificationId, int userId);
        Task MarkAllAsReadAsync(int userId, string scope, int? branchId = null);
    }
}
