using Erp.Application;
using Erp.Modules.Audit;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Audit.Application;

/// <summary>
/// ABP application module hosting the Audit capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpAuditModule))]
public sealed class ErpAuditApplicationModule : AbpModule
{
    public const string ModuleName = "Audit.Application";
}