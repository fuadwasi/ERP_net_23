using Erp.Domain;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Erp.Modules.Identity;

/// <summary>
/// ABP module boundary for the Identity capability: Users, memberships, invitations, sessions, MFA, recovery and employee-ID identity.
/// Domain entities for this capability now live in this module project; application and infrastructure implementations are migrated incrementally while the /api/v1 compatibility facade remains active.
/// </summary>
[DependsOn(typeof(AbpDddDomainModule), typeof(ErpDomainModule))]
public sealed class ErpIdentityModule : AbpModule
{
    public const string ModuleName = "Identity";
}