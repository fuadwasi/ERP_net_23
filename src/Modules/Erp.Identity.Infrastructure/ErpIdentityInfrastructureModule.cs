using Erp.Application;
using Erp.Modules.Identity;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Identity.Infrastructure;

/// <summary>
/// Registers the read-only ABP Identity projection adapter over existing
/// ERP identity tables. Existing custom MFA/session/recovery services remain
/// authoritative until the full ABP Identity store migration is completed.
/// </summary>
[DependsOn(typeof(ErpApplicationContractsModule), typeof(ErpIdentityModule))]
public sealed class ErpIdentityInfrastructureModule : AbpModule
{
    public const string ModuleName = "Identity.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddScoped<ErpIdentityStoreAdapter>();
    }
}