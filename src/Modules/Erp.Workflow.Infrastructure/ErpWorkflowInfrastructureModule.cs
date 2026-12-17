using Erp.Application;
using Erp.Infrastructure;
using Erp.Modules.Workflow;
using Erp.Modules.Workflow.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Workflow.Infrastructure;

/// <summary>
/// Workflow persistence adapter: definitions, instances and transitions.
/// </summary>
[DependsOn(
    typeof(ErpApplicationContractsModule),
    typeof(ErpWorkflowModule),
    typeof(ErpInfrastructureModule))]
public sealed class ErpWorkflowInfrastructureModule : AbpModule
{
    public const string ModuleName = "Workflow.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddScoped<IWorkflowRepository, WorkflowRepository>();
    }
}
