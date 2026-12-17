using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Organization;
using Erp.Modules.Organization.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Organization.Infrastructure;

/// <summary>
/// Organization persistence adapters: org units, positions, effective-dated
/// assignments and reporting relationships.
/// </summary>
[DependsOn(
    typeof(ErpApplicationContractsModule),
    typeof(ErpOrganizationModule),
    typeof(ErpInfrastructureModule))]
public sealed class ErpOrganizationInfrastructureModule : AbpModule
{
    public const string ModuleName = "Organization.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, OrganizationModelConfiguration>();
        context.Services.AddScoped<IOrganizationUnitRepository, OrganizationUnitRepository>();
        context.Services.AddScoped<IPositionRepository, PositionRepository>();
        context.Services.AddScoped<IEmployeeAssignmentRepository, EmployeeAssignmentRepository>();
        context.Services.AddScoped<IReportingRelationshipRepository, ReportingRelationshipRepository>();
    }
}
