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
    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public NotificationService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task CreateNotificationAsync(string title, string message, string type,
            string targetScope, int? targetBranchId = null, int? userId = null,
            int? referenceId = null, string? referenceType = null)
        {
            var companyId = _tenantService.GetCompanyId() ?? 1;
            var notification = new Notification
            {
                CompanyId = companyId,
                Title = title,
                Message = message,
                Type = type,
                TargetScope = targetScope,
                TargetBranchId = targetBranchId,
                UserId = userId,
                ReferenceId = referenceId,
                ReferenceType = referenceType,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.Repository<Notification>().AddAsync(notification);
            await _unitOfWork.CompleteAsync();
        }

        public async Task<IEnumerable<NotificationDto>> GetNotificationsAsync(int userId, string scope, int? branchId = null)
        {
            IReadOnlyList<Notification> notifications;

            if (scope == "GLOBAL")
            {
                notifications = await _unitOfWork.Repository<Notification>()
                    .GetAsync(n => n.TargetScope == "GLOBAL" || n.UserId == userId);
            }
            else
            {
                notifications = await _unitOfWork.Repository<Notification>()
                    .GetAsync(n => (n.TargetScope == "BRANCH" && n.TargetBranchId == branchId) ||
                                   n.UserId == userId);
            }

            return notifications.OrderByDescending(n => n.CreatedAt).Take(50).Select(n => new NotificationDto
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                Type = n.Type,
                ReferenceId = n.ReferenceId,
                ReferenceType = n.ReferenceType,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            }).ToList();
        }

        public async Task<int> GetUnreadCountAsync(int userId, string scope, int? branchId = null)
        {
            IReadOnlyList<Notification> notifications;

            if (scope == "GLOBAL")
            {
                notifications = await _unitOfWork.Repository<Notification>()
                    .GetAsync(n => !n.IsRead && (n.TargetScope == "GLOBAL" || n.UserId == userId));
            }
            else
            {
                notifications = await _unitOfWork.Repository<Notification>()
                    .GetAsync(n => !n.IsRead &&
                                   ((n.TargetScope == "BRANCH" && n.TargetBranchId == branchId) ||
                                    n.UserId == userId));
            }

            return notifications.Count;
        }

        public async Task MarkAsReadAsync(int notificationId, int userId)
        {
            var notification = await _unitOfWork.Repository<Notification>().GetByIdAsync(notificationId);
            if (notification == null) return;

            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Notification>().UpdateAsync(notification);
            await _unitOfWork.CompleteAsync();
        }

        public async Task MarkAllAsReadAsync(int userId, string scope, int? branchId = null)
        {
            IReadOnlyList<Notification> notifications;

            if (scope == "GLOBAL")
            {
                notifications = await _unitOfWork.Repository<Notification>()
                    .GetAsync(n => !n.IsRead && (n.TargetScope == "GLOBAL" || n.UserId == userId));
            }
            else
            {
                notifications = await _unitOfWork.Repository<Notification>()
                    .GetAsync(n => !n.IsRead &&
                                   ((n.TargetScope == "BRANCH" && n.TargetBranchId == branchId) ||
                                    n.UserId == userId));
            }

            foreach (var n in notifications)
            {
                n.IsRead = true;
                n.ReadAt = DateTime.UtcNow;
                await _unitOfWork.Repository<Notification>().UpdateAsync(n);
            }
            await _unitOfWork.CompleteAsync();
        }
    }
}
