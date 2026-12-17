using Erp.Application;
using Erp.Modules.Identity;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Identity.Application;

/// <summary>
/// ABP application module hosting the Identity capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpIdentityModule))]
public sealed class ErpIdentityApplicationModule : AbpModule
{
    public const string ModuleName = "Identity.Application";
}