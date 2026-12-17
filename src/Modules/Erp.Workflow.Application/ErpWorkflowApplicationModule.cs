using Erp.Application;
using Erp.Modules.Workflow;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Workflow.Application;

/// <summary>
/// ABP application module hosting the Workflow capability services.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpWorkflowModule))]
public sealed class ErpWorkflowApplicationModule : AbpModule
{
    public const string ModuleName = "Workflow.Application";
}