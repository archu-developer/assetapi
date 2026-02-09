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

        public async Task InvokeAsync(HttpContext context, SparePartsContext dbContext, ITenantService tenantService)
        {
            // Capture request details
            var method = context.Request.Method;
            var path = context.Request.Path.Value;
            
            // Proceed with the request
            await _next(context);

            // After execution, if it was a data-changing operation and successful
            if ((method == "POST" || method == "PUT" || method == "DELETE") && context.Response.StatusCode < 400)
            {
                // Simple logic to extract SparePartId from path if available (e.g. /api/spareparts/5)
                var segments = path?.Split('/');
                if (segments != null && segments.Length > 3 && segments[2].ToLower() == "spareparts" && int.TryParse(segments[3], out var sparePartId))
                {
                    var @event = new SparePartEvent
                    {
                        PartMasterId = sparePartId,
                        ActionType = method == "POST" ? "CREATED" : method == "PUT" ? "UPDATED" : "DELETED",
                        Description = $"System auto-log for {method} request to {path}",
                        PerformedBy = tenantService.GetUserId() ?? "SYSTEM",
                        DeviceInfo = context.Request.Headers["User-Agent"].ToString(),
                        IPAddress = context.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
                        CompanyId = tenantService.GetCompanyId() ?? 0
                    };

                    dbContext.SparePartEvents.Add(@event);
                    await dbContext.SaveChangesAsync();
                }
            }
        }
    }
}
