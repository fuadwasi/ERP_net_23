using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Operations.Application;
using Erp.Modules.Operations.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Operations.Infrastructure;

/// <summary>
/// Operations infrastructure adapters: persistence repositories, import/export
/// codec and background import processing queue.
/// </summary>
[DependsOn(typeof(ErpApplicationContractsModule), typeof(ErpOperationsApplicationModule), typeof(ErpInfrastructureModule))]
public sealed class ErpOperationsInfrastructureModule : AbpModule
{
    public const string ModuleName = "Operations.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, OperationsModelConfiguration>();
        context.Services.AddScoped<INumberSequenceRepository, NumberSequenceRepository>();
        context.Services.AddScoped<IJobRepository, JobRepository>();
        context.Services.AddScoped<IModuleRepository, ModuleRepository>();
        context.Services.AddScoped<IImportRepository, ImportRepository>();
        context.Services.AddScoped<IExportRepository, ExportRepository>();

        context.Services.AddSingleton<IImportExportCodec, Erp.Infrastructure.Services.ImportExportCodec>();
        context.Services.AddSingleton<IBackgroundTaskQueue, Erp.Infrastructure.Services.InMemoryBackgroundTaskQueue>();
        context.Services.AddHostedService<Erp.Infrastructure.Services.ImportBackgroundService>();
    }
}