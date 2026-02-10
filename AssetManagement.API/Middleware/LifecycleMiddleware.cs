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
                // TODO: Implement refined audit logging for Bajaj ERP if needed.
                // Legacy SparePartEvent was removed in favor of StockTransaction for inventory.
                /*
                var segments = path?.Split('/');
                if (segments != null && segments.Length > 3 && segments[2].ToLower() == "spareparts" && int.TryParse(segments[3], out var sparePartId))
                {
                    // Log...
                }
                */
            }
        }
    }
}
