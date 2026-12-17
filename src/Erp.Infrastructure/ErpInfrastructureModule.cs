using Erp.Modules.Core;
using Erp.Modules.Configuration.Application;
using Erp.Modules.Authorization.Application;
using Erp.Modules.Localization.Application;
using Erp.Modules.Legal.Application;
using Erp.Modules.Platform.Application;
using Erp.Modules.Audit.Application;
using Erp.Modules.Workflow.Application;
using Erp.Modules.Tenancy;
using Erp.Modules.Tenancy.Application;
using Erp.Modules.Identity.Application;
using Erp.Modules.Organization.Application;
using Erp.Modules.Communication.Application;
using Erp.Modules.Operations.Application;
using Erp.Modules.Identity;
using Erp.Modules.Organization;
using Erp.Modules.Authorization;
using Erp.Modules.Configuration;
using Erp.Modules.Communication;
using Erp.Modules.Workflow;
using Erp.Modules.Audit;
using Erp.Modules.Documents;
using Erp.Modules.Localization;
using Erp.Modules.Legal;
using Erp.Modules.Operations;
using Erp.Modules.Integrations;
using Erp.Modules.Platform;
using Erp.Application;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.SqlServer;
using Volo.Abp.Modularity;

namespace Erp.Infrastructure;

/// <summary>
/// ABP infrastructure module. Registers the existing ERP repositories,
/// services and EF Core SQL Server persistence through the ABP service
/// configuration lifecycle. Each logical ERP capability is represented by
/// its own ABP module project under src/Modules.
/// </summary>
[DependsOn(
    typeof(AbpEntityFrameworkCoreSqlServerModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(ErpApplicationModule),
    typeof(ErpConfigurationApplicationModule),
    typeof(ErpAuthorizationApplicationModule),
    typeof(ErpLocalizationApplicationModule),
    typeof(ErpLegalApplicationModule),
    typeof(ErpPlatformApplicationModule),
    typeof(ErpAuditApplicationModule),
    typeof(ErpWorkflowApplicationModule),
    typeof(ErpTenancyApplicationModule),
    typeof(ErpIdentityApplicationModule),
    typeof(ErpOrganizationApplicationModule),
    typeof(ErpCommunicationApplicationModule),
    typeof(ErpOperationsApplicationModule),
    typeof(ErpCoreModule),
    typeof(ErpTenancyModule),
    typeof(ErpIdentityModule),
    typeof(ErpOrganizationModule),
    typeof(ErpAuthorizationModule),
    typeof(ErpConfigurationModule),
    typeof(ErpCommunicationModule),
    typeof(ErpWorkflowModule),
    typeof(ErpAuditModule),
    typeof(ErpDocumentsModule),
    typeof(ErpLocalizationModule),
    typeof(ErpLegalModule),
    typeof(ErpOperationsModule),
    typeof(ErpIntegrationsModule),
    typeof(ErpPlatformModule))]
public sealed class ErpInfrastructureModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        context.Services.AddErpInfrastructure(configuration);

        Configure<AbpDbContextOptions>(options =>
        {
            options.UseSqlServer();
        });
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<ErpEmailDispatchWorker>();
    }
}