using Erp.Application;
using Erp.Modules.Operations;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Operations.Application;

/// <summary>
/// ABP application module hosting the Operations capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpOperationsModule))]
public sealed class ErpOperationsApplicationModule : AbpModule
{
    public const string ModuleName = "Operations.Application";
}