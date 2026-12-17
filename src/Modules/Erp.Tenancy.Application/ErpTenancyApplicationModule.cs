using Erp.Application;
using Erp.Modules.Tenancy;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Tenancy.Application;

/// <summary>
/// ABP application module hosting the Tenancy capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpTenancyModule))]
public sealed class ErpTenancyApplicationModule : AbpModule
{
    public const string ModuleName = "Tenancy.Application";
}