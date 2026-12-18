using Erp.Application;
using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddErpInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:Default must be configured. Legacy connection-string keys are not supported.");
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddDbContext<ErpDbContext>((sp, options) =>
        {
            var tenantContext = sp.GetRequiredService<ITenantContext>();
            options.UseSqlServer(connectionString, sql => { sql.EnableRetryOnFailure(3); sql.CommandTimeout(60); });
            options.AddInterceptors(new TenantSessionContextInterceptor(tenantContext));
        });
        services.AddMemoryCache();
        services.AddSingleton<IDatabaseHealthService, DatabaseHealthService>();

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        // Repository implementations live in their capability infrastructure modules
        // (Erp.<Capability>.Infrastructure) and are registered by each ABP module.

        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<TenantService>();
        services.AddScoped<AuthService>();
        services.AddScoped<AccountService>();
        services.AddScoped<AuthorizationService>();
        services.AddScoped<IAuthorizationService>(sp => sp.GetRequiredService<AuthorizationService>());
        services.AddScoped<ConfigurationService>();
        services.AddScoped<SecretService>();
        services.AddScoped<OrganizationService>();
        services.AddScoped<CommunicationService>();
        services.AddScoped<ICommunicationService>(sp => sp.GetRequiredService<CommunicationService>());
        services.AddScoped<EmailQueueAdminService>();
        services.AddScoped<LocalizationService>();
        services.AddScoped<ILocalizationService>(sp => sp.GetRequiredService<LocalizationService>());
        services.AddScoped<WorkflowService>();
        services.AddScoped<DocumentService>();
        services.AddScoped<NumberSequenceService>();
        services.AddScoped<JobService>();
        services.AddScoped<IntegrationService>();
        services.AddScoped<LegalService>();
        services.AddScoped<ILegalRuleProvider>(sp => sp.GetRequiredService<LegalService>());
        services.AddScoped<IStatutoryCalendarProvider>(sp => sp.GetRequiredService<LegalService>());
        services.AddScoped<IStatutoryTemplateProvider>(sp => sp.GetRequiredService<LegalService>());
        services.AddScoped<ILegalMinimumPolicyValidator>(sp => sp.GetRequiredService<LegalService>());
        services.AddScoped<SupportAccessService>();
        services.AddScoped<DataGovernanceService>();
        services.AddScoped<ModuleRegistry>();
        services.AddScoped<IModuleRegistry>(sp => sp.GetRequiredService<ModuleRegistry>());
        services.AddScoped<BulkImportService>();
        services.AddScoped<IBulkImportFramework>(sp => sp.GetRequiredService<BulkImportService>());
        services.AddScoped<IIdempotencyService, IdempotencyService>();
        services.AddScoped<ICountryRepository, CountryRepository>();
        services.AddScoped<IStateProvinceRepository, StateProvinceRepository>();
        services.AddScoped<ILanguagePackRepository, LanguagePackRepository>();
        services.AddScoped<IAddressRepository, AddressRepository>();
        services.AddScoped<IEventLogRepository, EventLogRepository>();
        services.AddScoped<IPlatformMfaCodeRepository, PlatformMfaCodeRepository>();
        services.AddScoped<IEmployeeProfileRepository, EmployeeProfileRepository>();
        services.AddScoped<EmployeeProfileService>();
        services.AddScoped<PlatformAdministrationService>();
        services.AddScoped<LocalizationAdminService>();
        services.AddSingleton<ILocalizationXmlStore, LocalizationXmlStore>();
        services.AddScoped<IPlatformMfaCodeService, PlatformMfaCodeService>();
        services.AddScoped<IPlatformLoginPolicy, PlatformLoginPolicy>();
        return services;
    }

    public static async Task InitializeErpDatabaseAsync(this IServiceProvider services, bool recreate = false, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tc.IsGlobalAccess = true;
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        if (recreate)
        {
            await db.Database.EnsureDeletedAsync(ct);
        }
        await db.Database.MigrateAsync(ct);
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        await DbSeeder.SeedAsync(db, hasher, config, ct);
    }
}

public sealed class DatabaseHealthService : IDatabaseHealthService
{
    private readonly IServiceScopeFactory _scopeFactory;
    public DatabaseHealthService(IServiceScopeFactory scopeFactory) { _scopeFactory = scopeFactory; }
    public async Task<bool> CanConnectAsync(CancellationToken ct = default)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            return await db.Database.CanConnectAsync(ct);
        }
        catch { return false; }
    }
}
