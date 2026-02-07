using System.Text.Json;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;
using AssetManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Http;

namespace AssetManagement.API.Middleware
{
    public class LifecycleMiddleware
    {
        private readonly RequestDelegate _next;

        public LifecycleMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, AssetContext dbContext, ITenantService tenantService)
        {
            // Capture request details
            var method = context.Request.Method;
            var path = context.Request.Path.Value;
            
            // Proceed with the request
            await _next(context);

            // After execution, if it was a data-changing operation and successful
            if ((method == "POST" || method == "PUT" || method == "DELETE") && context.Response.StatusCode < 400)
            {
                // Simple logic to extract AssetId from path if available (e.g. /api/assets/5)
                var segments = path?.Split('/');
                if (segments != null && segments.Length > 3 && segments[2].ToLower() == "assets" && int.TryParse(segments[3], out var assetId))
                {
                    var @event = new AssetEvent
                    {
                        AssetId = assetId,
                        ActionType = method == "POST" ? "CREATED" : method == "PUT" ? "UPDATED" : "DELETED",
                        Description = $"System auto-log for {method} request to {path}",
                        PerformedBy = tenantService.GetUserId() ?? "SYSTEM",
                        DeviceInfo = context.Request.Headers["User-Agent"].ToString(),
                        IPAddress = context.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
                        CreatedAt = DateTime.UtcNow,
                        CompanyId = tenantService.GetCompanyId() ?? 0
                    };

                    dbContext.AssetEvents.Add(@event);
                    await dbContext.SaveChangesAsync();
                }
            }
        }
    }
}
