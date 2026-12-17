using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Identity;

/// <summary>
/// ABP module boundary for the Identity capability: Users, memberships, invitations, sessions, MFA, recovery and employee-ID identity.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationModule))]
public sealed class ErpIdentityModule : AbpModule
{
    public const string ModuleName = "Identity";
}