using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Audit;

/// <summary>
/// ABP module boundary for the Audit capability: Immutable hash-chained audit, verification, retention policies and data governance exports.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule))]
public sealed class ErpAuditModule : AbpModule
{
    public const string ModuleName = "Audit";
}