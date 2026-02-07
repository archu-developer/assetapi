using System.Security.Claims;
using AssetManagement.Domain.Interfaces;
using Microsoft.AspNetCore.Http;

namespace AssetManagement.Infrastructure.Identity
{
    public class TenantService : ITenantService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public TenantService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public int? GetCompanyId()
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirst("CompanyId")?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }

        public string? GetUserId()
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        public string GetUserScope()
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirst("Scope")?.Value ?? "BRANCH";
        }

        public int? GetScopeTargetId()
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirst("ScopeTargetId")?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }
    }
}
