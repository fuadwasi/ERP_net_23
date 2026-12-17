using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Authorization;

/// <summary>
/// ABP module boundary for the Authorization capability: Roles, permissions, data scopes, ABAC, approval limits and delegations.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule))]
public sealed class ErpAuthorizationModule : AbpModule
{
    public const string ModuleName = "Authorization";
}