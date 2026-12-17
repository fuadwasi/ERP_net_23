using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Integrations;
using Erp.Modules.Integrations.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Integrations.Infrastructure;

/// <summary>
/// Integrations persistence adapters: API clients, webhooks, entitlements
/// and cross-module search.
/// </summary>
[DependsOn(
    typeof(ErpApplicationContractsModule),
    typeof(ErpIntegrationsModule),
    typeof(ErpInfrastructureModule))]
public sealed class ErpIntegrationsInfrastructureModule : AbpModule
{
    public const string ModuleName = "Integrations.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, IntegrationsModelConfiguration>();
        context.Services.AddScoped<IApiClientRepository, ApiClientRepository>();
        context.Services.AddScoped<IWebhookRepository, WebhookRepository>();
        context.Services.AddScoped<IEntitlementRepository, EntitlementRepository>();
        context.Services.AddScoped<ISearchRepository, SearchRepository>();
    }
}
