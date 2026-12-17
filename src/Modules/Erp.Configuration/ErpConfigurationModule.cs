using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Configuration;

/// <summary>
/// ABP module boundary for the Configuration capability: Configuration definitions, scoped values, versioning, minimums and secret references.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationModule))]
public sealed class ErpConfigurationModule : AbpModule
{
    public const string ModuleName = "Configuration";
}