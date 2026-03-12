using System;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/notifications")]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;
        private readonly ITenantService _tenantService;

        public NotificationController(INotificationService notificationService, ITenantService tenantService)
        {
            _notificationService = notificationService;
            _tenantService = tenantService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var userId = GetCurrentUserId();
            var scope = _tenantService.GetUserScope() ?? "GLOBAL";
            var branchId = _tenantService.GetScopeTargetId();
            var notifications = await _notificationService.GetNotificationsAsync(userId, scope, branchId);
            return Ok(notifications);
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userId = GetCurrentUserId();
            var scope = _tenantService.GetUserScope() ?? "GLOBAL";
            var branchId = _tenantService.GetScopeTargetId();
            var count = await _notificationService.GetUnreadCountAsync(userId, scope, branchId);
            return Ok(new { count });
        }

        [HttpPost("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userId = GetCurrentUserId();
            await _notificationService.MarkAsReadAsync(id, userId);
            return Ok(new { message = "Marked as read." });
        }

        [HttpPost("read-all")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userId = GetCurrentUserId();
            var scope = _tenantService.GetUserScope() ?? "GLOBAL";
            var branchId = _tenantService.GetScopeTargetId();
            await _notificationService.MarkAllAsReadAsync(userId, scope, branchId);
            return Ok(new { message = "All notifications marked as read." });
        }

        private int GetCurrentUserId()
        {
            var userId = _tenantService.GetUserId();
            return int.Parse(userId ?? throw new UnauthorizedAccessException("User not authenticated."));
        }
    }
}
