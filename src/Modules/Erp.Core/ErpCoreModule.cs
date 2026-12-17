using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Core;

/// <summary>
/// ABP module boundary for the Core capability: Shared domain primitives, localization conventions, multi-tenant base types and cross-cutting contracts.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule))]
public sealed class ErpCoreModule : AbpModule
{
    public const string ModuleName = "Core";
}