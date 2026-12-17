using Erp.Application;
using Erp.Modules.Operations.Application;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Operations.Infrastructure;

/// <summary>
/// Operations infrastructure adapters: import/export codec and background
/// import processing queue.
/// </summary>
[DependsOn(typeof(ErpApplicationContractsModule), typeof(ErpOperationsApplicationModule))]
public sealed class ErpOperationsInfrastructureModule : AbpModule
{
    public const string ModuleName = "Operations.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IImportExportCodec, Erp.Infrastructure.Services.ImportExportCodec>();
        context.Services.AddSingleton<IBackgroundTaskQueue, Erp.Infrastructure.Services.InMemoryBackgroundTaskQueue>();
        context.Services.AddHostedService<Erp.Infrastructure.Services.ImportBackgroundService>();
    }
}