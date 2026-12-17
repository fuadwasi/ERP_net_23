using Erp.Domain;
using Erp.Modules.Tenancy;
using Erp.Modules.Identity;
using Erp.Modules.Organization;
using Erp.Modules.Communication;
using Erp.Modules.Configuration;
using Erp.Modules.Operations;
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
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpDomainModule), typeof(ErpTenancyModule), typeof(ErpIdentityModule), typeof(ErpOrganizationModule), typeof(ErpCommunicationModule), typeof(ErpConfigurationModule), typeof(ErpOperationsModule))]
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
