using Erp.Application;
using Erp.Modules.Configuration;
using Volo.Abp.Application;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;

namespace Erp.Modules.Configuration.Application;

/// <summary>
/// ABP application module hosting the Configuration and Secrets capability
/// services and the ABP settings value provider adapter.
/// </summary>
[DependsOn(typeof(AbpDddApplicationModule), typeof(ErpApplicationContractsModule), typeof(ErpConfigurationModule))]
public sealed class ErpConfigurationApplicationModule : AbpModule
{
    public const string ModuleName = "Configuration.Application";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpSettingOptions>(options =>
        {
            options.ValueProviders.Add<ErpConfigurationSettingValueProvider>();
        });
    }
}