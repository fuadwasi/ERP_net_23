using Erp.Application;
using Erp.Modules.Legal;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Legal.Application;

/// <summary>
/// ABP application module hosting the Legal capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpLegalModule))]
public sealed class ErpLegalApplicationModule : AbpModule
{
    public const string ModuleName = "Legal.Application";
}