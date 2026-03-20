using AssetManagement.Domain.Interfaces;
using AssetManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AssetManagement.Infrastructure
{
    public class AssetsContextFactory : IDesignTimeDbContextFactory<AssetsContext>
    {
        public AssetsContext CreateDbContext(string[] args)
        {
            System.Console.WriteLine("DEBUG: Using AssetsContextFactory");
            var optionsBuilder = new DbContextOptionsBuilder<AssetsContext>();
            optionsBuilder.UseSqlite("Data Source=spareparts_v1.db");
            
            optionsBuilder.ConfigureWarnings(w => w.Ignore(CoreEventId.DetachedLazyLoadingWarning));
            optionsBuilder.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.DetachedLazyLoadingWarning));

            return new AssetsContext(optionsBuilder.Options, new DesignTimeTenantService());
        }
    }

    public class DesignTimeTenantService : ITenantService
    {
        public int? GetCompanyId() => 1;
        public string? GetUserId() => null;
        public string GetUserScope() => "Design";
        public int? GetScopeTargetId() => null;
        public int? GetBranchId() => null;
    }
}
