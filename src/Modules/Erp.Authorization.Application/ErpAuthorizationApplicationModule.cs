using Erp.Application;
using Erp.Modules.Authorization;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Authorization.Application;

/// <summary>
/// ABP application module hosting the Authorization capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpAuthorizationModule))]
public sealed class ErpAuthorizationApplicationModule : AbpModule
{
    public const string ModuleName = "Authorization.Application";
}