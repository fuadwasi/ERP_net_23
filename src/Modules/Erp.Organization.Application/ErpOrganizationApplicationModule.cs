using Erp.Application;
using Erp.Modules.Organization;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Organization.Application;

/// <summary>
/// ABP application module hosting the Organization capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpOrganizationModule))]
public sealed class ErpOrganizationApplicationModule : AbpModule
{
    public const string ModuleName = "Organization.Application";
}