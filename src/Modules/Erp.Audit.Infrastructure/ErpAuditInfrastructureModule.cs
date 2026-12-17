using Erp.Application;
using Erp.Infrastructure;
using Erp.Infrastructure.Persistence;
using Erp.Modules.Audit;
using Erp.Modules.Audit.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Auditing;
using Volo.Abp.Modularity;

namespace Erp.Modules.Audit.Infrastructure;

/// <summary>
/// Registers the non-authoritative ABP audit diagnostic store adapter and the
/// hash-chain audit persistence repository. The ERP hash-chain audit service
/// remains the compliance source of truth.
/// </summary>
[DependsOn(typeof(AbpAuditingModule), typeof(ErpApplicationContractsModule), typeof(ErpAuditModule), typeof(ErpInfrastructureModule))]
public sealed class ErpAuditInfrastructureModule : AbpModule
{
    public const string ModuleName = "Audit.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IErpModelConfiguration, AuditModelConfiguration>();
        context.Services.AddScoped<IAuditRepository, AuditRepository>();
        context.Services.AddSingleton<ErpAbpAuditStore>();
        context.Services.Replace(ServiceDescriptor.Singleton<IAuditingStore>(
            sp => sp.GetRequiredService<ErpAbpAuditStore>()));
    }
}