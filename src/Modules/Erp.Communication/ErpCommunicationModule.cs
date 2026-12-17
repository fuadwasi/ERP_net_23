using Erp.Domain;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Erp.Modules.Communication;

/// <summary>
/// ABP module boundary for the Communication capability: Queue-only email, provider configuration, templates, dispatcher, suppressions and notifications.
/// Domain entities for this capability now live in this module project; application and infrastructure implementations are migrated incrementally while the /api/v1 compatibility facade remains active.
/// </summary>
[DependsOn(typeof(AbpDddDomainModule), typeof(ErpDomainModule))]
public sealed class ErpCommunicationModule : AbpModule
{
    public const string ModuleName = "Communication";
}