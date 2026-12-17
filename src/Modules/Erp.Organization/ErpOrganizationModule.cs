using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Organization;

/// <summary>
/// ABP module boundary for the Organization capability: Organization units, positions, effective-dated assignments and reporting lines.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationModule))]
public sealed class ErpOrganizationModule : AbpModule
{
    public const string ModuleName = "Organization";
}