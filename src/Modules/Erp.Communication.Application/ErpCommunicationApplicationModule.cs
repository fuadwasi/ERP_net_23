using Erp.Application;
using Erp.Modules.Communication;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Communication.Application;

/// <summary>
/// ABP application module hosting the Communication capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpCommunicationModule))]
public sealed class ErpCommunicationApplicationModule : AbpModule
{
    public const string ModuleName = "Communication.Application";
}