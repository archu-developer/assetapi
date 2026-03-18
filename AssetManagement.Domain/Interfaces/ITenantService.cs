namespace AssetManagement.Domain.Interfaces
{
    public interface ITenantService
    {
        int? GetCompanyId();
        string? GetUserId();
        string GetUserScope();
        int? GetScopeTargetId();
        int? GetBranchId();
    }
}
