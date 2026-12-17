using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Auditing;
using Volo.Abp.Modularity;

namespace Erp.Modules.Audit.Infrastructure;

/// <summary>
/// Registers the non-authoritative ABP audit diagnostic store adapter.
/// The ERP hash-chain audit service remains the compliance source of truth.
/// </summary>
[DependsOn(typeof(AbpAuditingModule))]
public sealed class ErpAuditInfrastructureModule : AbpModule
{
    public const string ModuleName = "Audit.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<ErpAbpAuditStore>();
        context.Services.Replace(ServiceDescriptor.Singleton<IAuditingStore>(
            sp => sp.GetRequiredService<ErpAbpAuditStore>()));
    }
}