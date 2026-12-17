using Erp.Domain.Localization;
using Volo.Abp.Domain;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

namespace Erp.Domain;

/// <summary>
/// ABP domain module for the ERP Core Platform. Business entities remain in
/// <see cref="Erp.Domain.Entities"/> while the module participates in the ABP
/// module lifecycle and dependency graph.
/// </summary>
[DependsOn(typeof(AbpDddDomainModule))]
public sealed class ErpDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<ErpDomainModule>("Erp.Domain");
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<ErpResource>("en")
                .AddVirtualJson("/Localization/Erp");
            options.DefaultResourceType = typeof(ErpResource);
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
            options.Languages.Add(new LanguageInfo("bn-BD", "bn", "বাংলা"));
        });
    }
}
