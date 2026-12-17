using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Localization;

/// <summary>
/// ABP module boundary for the Localization capability: Localization resources, templates, locale chain and Bangla PDF/export helpers.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule))]
public sealed class ErpLocalizationModule : AbpModule
{
    public const string ModuleName = "Localization";
}