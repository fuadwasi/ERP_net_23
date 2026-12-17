using Erp.Application;
using Erp.Modules.Localization;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Localization.Application;

/// <summary>
/// ABP application module hosting the Localization capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpLocalizationModule))]
public sealed class ErpLocalizationApplicationModule : AbpModule
{
    public const string ModuleName = "Localization.Application";
}