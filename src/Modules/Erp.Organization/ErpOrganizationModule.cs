using Erp.Domain;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Erp.Modules.Organization;

/// <summary>
/// ABP module boundary for the Organization capability: Organization units, positions, effective-dated assignments and reporting lines.
/// Domain entities for this capability now live in this module project; application and infrastructure implementations are migrated incrementally while the /api/v1 compatibility facade remains active.
/// </summary>
[DependsOn(typeof(AbpDddDomainModule), typeof(ErpDomainModule))]
public sealed class ErpOrganizationModule : AbpModule
{
    public const string ModuleName = "Organization";
}