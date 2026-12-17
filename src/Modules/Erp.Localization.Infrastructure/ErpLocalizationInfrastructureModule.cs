using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Localization;
using Erp.Modules.Localization.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Localization.Infrastructure;

/// <summary>
/// Localization infrastructure adapter: localization persistence and QuestPDF
/// renderer with Bangla font support.
/// </summary>
[DependsOn(typeof(ErpApplicationContractsModule), typeof(ErpLocalizationModule), typeof(ErpInfrastructureModule))]
public sealed class ErpLocalizationInfrastructureModule : AbpModule
{
    public const string ModuleName = "Localization.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, LocalizationModelConfiguration>();
        context.Services.AddScoped<ILocalizationResourceRepository, LocalizationResourceRepository>();
        context.Services.AddSingleton<IPdfRenderer, Erp.Infrastructure.Services.QuestPdfRenderer>();
    }
}