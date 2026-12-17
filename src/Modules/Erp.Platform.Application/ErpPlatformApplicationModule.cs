using Erp.Application;
using Erp.Modules.Platform;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Platform.Application;

/// <summary>
/// ABP application module hosting the Platform capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpPlatformModule))]
public sealed class ErpPlatformApplicationModule : AbpModule
{
    public const string ModuleName = "Platform.Application";
}