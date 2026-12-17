using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Tenancy;

/// <summary>
/// ABP module boundary for the Tenancy capability: Host/tenant context, tenant registry, lifecycle, domains, provisioning and subscriptions.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationModule))]
public sealed class ErpTenancyModule : AbpModule
{
    public const string ModuleName = "Tenancy";
}