using System.IdentityModel.Tokens.Jwt;
using Erp.Application;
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace Erp.Api;

/// <summary>
/// ABP host module for the ERP Core Platform API. The existing minimal API
/// endpoints are retained as the /api/v1 compatibility facade while the host,
/// DI container, module lifecycle and tenant abstraction run on ABP Framework.
/// </summary>
[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAspNetCoreMultiTenancyModule),
    typeof(ErpInfrastructureModule),
    typeof(ErpCoreInfrastructureModule),
    typeof(ErpAuditInfrastructureModule),
    typeof(ErpIdentityInfrastructureModule),
    typeof(ErpCommunicationInfrastructureModule),
    typeof(ErpDocumentsInfrastructureModule),
    typeof(ErpOperationsInfrastructureModule),
    typeof(ErpLocalizationInfrastructureModule),
    typeof(ErpTenancyInfrastructureModule),
    typeof(ErpOrganizationInfrastructureModule),
    typeof(ErpConfigurationInfrastructureModule),
    typeof(ErpWorkflowInfrastructureModule),
    typeof(ErpLegalInfrastructureModule),
    typeof(ErpIntegrationsInfrastructureModule),
    typeof(ErpCrmInfrastructureModule))]
public sealed class ErpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Bridge ABP Identity/current-user claim resolution to the ERP JWT
        // claim names (MapInboundClaims is disabled on the JwtBearer handler).
        AbpClaimTypes.UserId = JwtRegisteredClaimNames.Sub;
        AbpClaimTypes.UserName = JwtRegisteredClaimNames.Email;
        AbpClaimTypes.Email = JwtRegisteredClaimNames.Email;
        AbpClaimTypes.Name = "display_name";
        AbpClaimTypes.TenantId = "tenant_id";
        AbpClaimTypes.Role = "role";
        AbpClaimTypes.SessionId = "session_id";

        Configure<AbpMultiTenancyOptions>(options =>
        {
            options.IsEnabled = true;
        });
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        // Ensure the ERP tenant bridge wins over ABP's default ambient tenant
        // implementation, since claim/header validation and RLS context remain
        // authoritative in the existing application.
        context.Services.Replace(ServiceDescriptor.Scoped<ICurrentTenant>(
            sp => new ErpCurrentTenant(sp.GetRequiredService<ITenantContext>())));
    }
}
