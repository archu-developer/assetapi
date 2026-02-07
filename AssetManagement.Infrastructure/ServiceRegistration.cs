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
            services.AddDbContext<AssetContext>(options =>
                options.UseSqlite(configuration.GetConnectionString("DefaultConnection")));
            
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<Application.Interfaces.IAuthService, Infrastructure.Identity.AuthService>();
            services.AddScoped<ITenantService, TenantService>();
            services.AddScoped<IProcurementService, Application.Services.ProcurementService>();
            services.AddScoped<IMovementService, Application.Services.MovementService>();
            services.AddScoped<IComplianceService, Application.Services.ComplianceService>();
            services.AddScoped<IFinancialService, Infrastructure.Services.FinancialService>();
            services.AddHttpContextAccessor();
        }
    }
}
