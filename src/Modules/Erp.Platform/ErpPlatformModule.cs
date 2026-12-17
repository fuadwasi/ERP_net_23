using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Platform;

/// <summary>
/// ABP module boundary for the Platform capability: Platform-admin host APIs, support access, platform audit and monitoring.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule))]
public sealed class ErpPlatformModule : AbpModule
{
    public const string ModuleName = "Platform";
}