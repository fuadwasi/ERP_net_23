using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Tenancy;
using Erp.Modules.Tenancy.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Tenancy.Infrastructure;

/// <summary>
/// Tenancy and platform-governance persistence adapters: tenant registry,
/// domains, subscriptions, legal requirements, support access, retention,
/// cache versions and idempotency repositories.
/// </summary>
[DependsOn(
    typeof(ErpApplicationContractsModule),
    typeof(ErpTenancyModule),
    typeof(ErpInfrastructureModule))]
public sealed class ErpTenancyInfrastructureModule : AbpModule
{
    public const string ModuleName = "Tenancy.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, TenancyModelConfiguration>();
        context.Services.AddScoped<ITenantRepository, TenantRepository>();
        context.Services.AddScoped<IPlanRepository, PlanRepository>();
        context.Services.AddScoped<ITenantDomainRepository, TenantDomainRepository>();
        context.Services.AddScoped<ITenantSubscriptionRepository, TenantSubscriptionRepository>();
        context.Services.AddScoped<ITenantLegalDocumentRequirementRepository, TenantLegalDocumentRequirementRepository>();
        context.Services.AddScoped<ISupportAccessGrantRepository, SupportAccessGrantRepository>();
        context.Services.AddScoped<IRetentionPolicyRepository, RetentionPolicyRepository>();
        context.Services.AddScoped<ICacheVersionRepository, CacheVersionRepository>();
        context.Services.AddScoped<IIdempotencyRepository, IdempotencyRepository>();
    }
}
