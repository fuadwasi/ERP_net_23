using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Legal;
using Erp.Modules.Legal.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Legal.Infrastructure;

/// <summary>
/// Bangladesh legal persistence adapter: rule sets, versions, calendars,
/// statutory templates and review sign-offs.
/// </summary>
[DependsOn(
    typeof(ErpApplicationContractsModule),
    typeof(ErpLegalModule),
    typeof(ErpInfrastructureModule))]
public sealed class ErpLegalInfrastructureModule : AbpModule
{
    public const string ModuleName = "Legal.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, LegalModelConfiguration>();
        context.Services.AddScoped<ILegalRepository, LegalRepository>();
    }
}
