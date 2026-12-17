using Erp.Domain;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Erp.Modules.Tenancy;

/// <summary>
/// ABP module boundary for the Tenancy capability: Host/tenant context, tenant registry, lifecycle, domains, provisioning and subscriptions.
/// Domain entities for this capability now live in this module project; application and infrastructure implementations are migrated incrementally while the /api/v1 compatibility facade remains active.
/// </summary>
[DependsOn(typeof(AbpDddDomainModule), typeof(ErpDomainModule))]
public sealed class ErpTenancyModule : AbpModule
{
    public const string ModuleName = "Tenancy";
}