using AssetManagement.Domain.Interfaces;
using AssetManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AssetManagement.Infrastructure
{
    public class AssetContextFactory : IDesignTimeDbContextFactory<AssetContext>
    {
        public AssetContext CreateDbContext(string[] args)
        {
            System.Console.WriteLine("DEBUG: Using AssetContextFactory");
            var optionsBuilder = new DbContextOptionsBuilder<AssetContext>();
            optionsBuilder.UseSqlite("Data Source=asset_v2.db");
            
            // CRITICAL: Suppress the warning that blocks migration
            optionsBuilder.ConfigureWarnings(w => w.Ignore(CoreEventId.DetachedLazyLoadingWarning));
            optionsBuilder.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.DetachedLazyLoadingWarning));
            // Try explicit string just in case
            // optionsBuilder.ConfigureWarnings(w => w.Ignore("Microsoft.EntityFrameworkCore.Infrastructure.DetachedLazyLoadingWarning"));

            return new AssetContext(optionsBuilder.Options, new DesignTimeTenantService());
        }
    }

    public class DesignTimeTenantService : ITenantService
    {
        public int? GetCompanyId() => 1; 
        public string? GetUserId() => null;
        public string GetUserScope() => "Design";
        public int? GetScopeTargetId() => null;
    }
}
