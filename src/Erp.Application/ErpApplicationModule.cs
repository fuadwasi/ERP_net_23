using Erp.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Application;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;

namespace Erp.Application;

/// <summary>
/// ABP application module exposing the existing ERP use-case services to the
/// ABP module graph. Existing application services stay framework-agnostic
/// and continue to be validated by the architecture tests.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpDomainModule))]
public sealed class ErpApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(
            ServiceDescriptor.Scoped<IPermissionChecker, ErpPermissionChecker>());

        Configure<AbpSettingOptions>(options =>
        {
            options.ValueProviders.Add<ErpConfigurationSettingValueProvider>();
        });

        Configure<AbpFeatureOptions>(options =>
        {
            options.ValueProviders.Add<ErpFeatureValueProvider>();
        });

        Configure<AbpAuditingOptions>(options =>
        {
            options.ApplicationName = "ERP_net_23";
            options.Contributors.Add(new ErpAbpAuditLogContributor());
        });
    }
}
