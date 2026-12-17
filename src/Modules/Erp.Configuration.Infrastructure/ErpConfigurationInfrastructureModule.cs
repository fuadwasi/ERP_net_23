using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Configuration;
using Erp.Modules.Configuration.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Configuration.Infrastructure;

/// <summary>
/// Configuration persistence adapters: effective-dated configuration values
/// and secret-reference metadata.
/// </summary>
[DependsOn(
    typeof(ErpApplicationContractsModule),
    typeof(ErpConfigurationModule),
    typeof(ErpInfrastructureModule))]
public sealed class ErpConfigurationInfrastructureModule : AbpModule
{
    public const string ModuleName = "Configuration.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, ConfigurationModelConfiguration>();
        context.Services.AddScoped<IConfigurationRepository, ConfigurationRepository>();
        context.Services.AddScoped<ISecretReferenceRepository, SecretReferenceRepository>();
    }
}
