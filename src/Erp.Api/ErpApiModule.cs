using Erp.Application;
using Erp.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;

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
    typeof(ErpInfrastructureModule))]
public sealed class ErpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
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
