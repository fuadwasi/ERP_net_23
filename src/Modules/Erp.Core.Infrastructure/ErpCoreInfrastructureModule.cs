using Erp.Application;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace Erp.Modules.Core.Infrastructure;

/// <summary>
/// Core infrastructure adapters: clock, password hashing, secret protection,
/// MFA test-code policy and tenant-safe in-memory caching.
/// </summary>
[DependsOn(typeof(ErpApplicationContractsModule))]
public sealed class ErpCoreInfrastructureModule : AbpModule
{
    public const string ModuleName = "Core.Infrastructure";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMemoryCache();
        context.Services.AddSingleton<IClock, Erp.Infrastructure.Services.SystemClock>();
        context.Services.AddSingleton<IPasswordHasher, Erp.Infrastructure.Services.Pbkdf2PasswordHasher>();
        context.Services.AddSingleton<ISecretProtector, Erp.Infrastructure.Services.AesSecretProtector>();
        context.Services.AddSingleton<ISecretStore, Erp.Infrastructure.Services.InMemorySecretStore>();
        context.Services.AddSingleton<IMfaTestCodePolicy, Erp.Infrastructure.Services.MfaTestCodePolicy>();
        context.Services.AddSingleton<Erp.Infrastructure.Services.CacheVersionTracker>();
        context.Services.AddSingleton<ICacheService, Erp.Infrastructure.Services.MemoryCacheService>();
        context.Services.AddScoped<ICacheInvalidationService, Erp.Infrastructure.Services.CacheInvalidationService>();
        context.Services.AddSingleton<ILocaleFormatter, LocaleFormatter>();
    }
}