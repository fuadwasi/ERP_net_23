using Erp.Domain;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Erp.Modules.Operations;

/// <summary>
/// ABP module boundary for the Operations capability: Number sequences, scheduled jobs, module registry and bulk import/export.
/// Domain entities for this capability now live in this module project; application and infrastructure implementations are migrated incrementally while the /api/v1 compatibility facade remains active.
/// </summary>
[DependsOn(typeof(AbpDddDomainModule), typeof(ErpDomainModule))]
public sealed class ErpOperationsModule : AbpModule
{
    public const string ModuleName = "Operations";
}