using Erp.Infrastructure;
using Erp.Modules.Core.Infrastructure;
using Erp.Modules.Audit.Infrastructure;
using Erp.Modules.Identity.Infrastructure;
using Erp.Modules.Communication.Infrastructure;
using Erp.Modules.Documents.Infrastructure;
using Erp.Modules.Operations.Infrastructure;
using Erp.Modules.Localization.Infrastructure;
using Erp.Modules.Tenancy.Infrastructure;
using Erp.Modules.Organization.Infrastructure;
using Erp.Modules.Configuration.Infrastructure;
using Erp.Modules.Workflow.Infrastructure;
using Erp.Modules.Legal.Infrastructure;
using Erp.Modules.Integrations.Infrastructure;
using Erp.Modules.Crm.Infrastructure;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace Erp.DbMigrator;

[DependsOn(typeof(AbpAutofacModule), typeof(ErpInfrastructureModule), typeof(ErpCoreInfrastructureModule), typeof(ErpAuditInfrastructureModule), typeof(ErpIdentityInfrastructureModule), typeof(ErpCommunicationInfrastructureModule), typeof(ErpDocumentsInfrastructureModule), typeof(ErpOperationsInfrastructureModule), typeof(ErpLocalizationInfrastructureModule), typeof(ErpTenancyInfrastructureModule), typeof(ErpOrganizationInfrastructureModule), typeof(ErpConfigurationInfrastructureModule), typeof(ErpWorkflowInfrastructureModule), typeof(ErpLegalInfrastructureModule), typeof(ErpIntegrationsInfrastructureModule), typeof(ErpCrmInfrastructureModule))]
public sealed class ErpDbMigratorModule : AbpModule
{
}
