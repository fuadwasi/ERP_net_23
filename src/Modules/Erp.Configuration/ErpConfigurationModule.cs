using Erp.Domain;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Erp.Modules.Configuration;

/// <summary>
/// ABP module boundary for the Configuration capability: Configuration definitions, scoped values, versioning, minimums and secret references.
/// Domain entities for this capability now live in this module project; application and infrastructure implementations are migrated incrementally while the /api/v1 compatibility facade remains active.
/// </summary>
[DependsOn(typeof(AbpDddDomainModule), typeof(ErpDomainModule))]
public sealed class ErpConfigurationModule : AbpModule
{
    public const string ModuleName = "Configuration";
}