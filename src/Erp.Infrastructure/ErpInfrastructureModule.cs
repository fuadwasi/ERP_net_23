using Erp.Application;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.SqlServer;
using Volo.Abp.Modularity;

namespace Erp.Infrastructure;

/// <summary>
/// ABP infrastructure module. Registers the existing ERP repositories,
/// services and EF Core SQL Server persistence through the ABP service
/// configuration lifecycle.
/// </summary>
[DependsOn(
    typeof(AbpEntityFrameworkCoreSqlServerModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(ErpApplicationModule))]
public sealed class ErpInfrastructureModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        context.Services.AddErpInfrastructure(configuration);

        Configure<AbpDbContextOptions>(options =>
        {
            options.UseSqlServer();
        });
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<ErpEmailDispatchWorker>();
    }
}
