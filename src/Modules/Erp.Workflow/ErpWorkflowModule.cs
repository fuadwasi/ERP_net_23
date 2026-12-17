using Erp.Application;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Erp.Modules.Workflow;

/// <summary>
/// ABP module boundary for the Workflow capability: Workflow definitions, simulation, instances, transitions and segregation of duties.
/// Implementations currently live in the shared ERP layers and are migrated
/// into this module incrementally while the /api/v1 compatibility facade
/// remains active.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule))]
public sealed class ErpWorkflowModule : AbpModule
{
    public const string ModuleName = "Workflow";
}