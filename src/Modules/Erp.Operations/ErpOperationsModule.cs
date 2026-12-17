using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Operations;

/// <summary>
/// ABP module boundary for the Operations capability: Number sequences, scheduled jobs, module registry and bulk import/export.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationModule))]
public sealed class ErpOperationsModule : AbpModule
{
    public const string ModuleName = "Operations";
}