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
            services.AddDbContext<AssetsContext>(options =>
                options.UseSqlite(configuration.GetConnectionString("DefaultConnection"))
                       .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.DetachedLazyLoadingWarning)));
            
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<Application.Interfaces.IAuthService, Infrastructure.Identity.AuthService>();
            services.AddScoped<ITenantService, TenantService>();
            services.AddScoped<IProcurementService, Application.Services.ProcurementService>();
            services.AddScoped<IAssetMovementService, Application.Services.AssetMovementService>();
            services.AddScoped<IAssetService, Application.Services.AssetService>();
            services.AddScoped<IFinancialService, Application.Services.FinancialService>();
            services.AddScoped<IUserManagementService, Application.Services.UserManagementService>();
            services.AddScoped<IAssetRequestService, Application.Services.AssetRequestService>();
            services.AddScoped<IServiceIntakeService, Application.Services.ServiceIntakeService>();
            services.AddScoped<IAssetLifecycleService, Application.Services.AssetLifecycleService>();
            services.AddScoped<IRentalService, Application.Services.RentalService>();
            services.AddScoped<IEmiService, Application.Services.EmiService>();
            services.AddScoped<INotificationService, Application.Services.NotificationService>();
            services.AddScoped<IInsuranceExtensionService, Application.Services.InsuranceExtensionService>();

            // ERP Module Services
            services.AddScoped<IVendorService, Application.Services.VendorService>();
            services.AddScoped<IVendorContractService, Application.Services.VendorContractService>();
            services.AddScoped<IAssetProcurementService, Application.Services.AssetProcurementService>();
            services.AddScoped<IAMCService, Application.Services.AMCService>();
            services.AddScoped<IMaintenanceService, Application.Services.MaintenanceService>();
            services.AddScoped<IDepreciationService, Application.Services.DepreciationService>();
            services.AddScoped<IAuditService, Application.Services.AuditRecordService>();

            services.AddScoped<IDocumentService, Application.Services.DocumentService>();
            services.AddScoped<IBranchAuditService, Application.Services.BranchAuditService>();

            services.AddHttpContextAccessor();
        }
    }
}
