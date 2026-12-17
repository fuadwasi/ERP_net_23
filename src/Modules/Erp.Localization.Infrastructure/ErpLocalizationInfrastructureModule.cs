using Erp.Application;
using Erp.Modules.Localization;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Localization.Infrastructure;

/// <summary>
/// Localization infrastructure adapter: QuestPDF renderer with Bangla font support.
/// </summary>
[DependsOn(typeof(ErpApplicationContractsModule), typeof(ErpLocalizationModule))]
public sealed class ErpLocalizationInfrastructureModule : AbpModule
{
    public const string ModuleName = "Localization.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IPdfRenderer, Erp.Infrastructure.Services.QuestPdfRenderer>();
    }
}