using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Interfaces;
using AssetManagement.Infrastructure.Data;
using AssetManagement.Infrastructure.Identity;
using AssetManagement.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManagement.Infrastructure
{
    public static class ServiceRegistration
    {
        public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<SparePartsContext>(options =>
                options.UseSqlite(configuration.GetConnectionString("DefaultConnection"))
                       .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.DetachedLazyLoadingWarning)));
            
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<Application.Interfaces.IAuthService, Infrastructure.Identity.AuthService>();
            services.AddScoped<ITenantService, TenantService>();
            services.AddScoped<IProcurementService, Application.Services.ProcurementService>();
            services.AddScoped<IPartMovementService, Application.Services.PartMovementService>();
            services.AddScoped<IAssetService, Application.Services.AssetService>();
            services.AddScoped<IInventoryAuditService, Application.Services.InventoryAuditService>();
            services.AddScoped<IFinancialService, Application.Services.FinancialService>();
            services.AddScoped<IIntelligenceService, Application.Services.InventoryIntelligenceService>();
            services.AddScoped<ISalesAndServiceService, Application.Services.SalesAndServiceService>();
            services.AddScoped<IServiceJobService, Application.Services.ServiceJobService>();
            services.AddHttpContextAccessor();
        }
    }
}
