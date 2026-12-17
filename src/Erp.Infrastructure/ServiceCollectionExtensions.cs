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
        var connectionString = configuration.GetConnectionString("Default")
            ?? configuration["ERPNET_DB_CONNECTION"]
            ?? configuration["Database:ConnectionString"]
            ?? "Server=localhost,1433;Database=ErpNet;User Id=sa;Password=CHANGE_ME;TrustServerCertificate=True;Encrypt=False";
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddDbContext<ErpDbContext>((sp, options) =>
        {
            var tenantContext = sp.GetRequiredService<ITenantContext>();
            options.UseSqlServer(connectionString, sql => { sql.EnableRetryOnFailure(3); sql.CommandTimeout(60); });
            options.AddInterceptors(new TenantSessionContextInterceptor(tenantContext));
        });
        services.AddMemoryCache();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IDatabaseHealthService, DatabaseHealthService>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ISecretProtector, AesSecretProtector>();
        services.AddSingleton<ISecretStore, InMemorySecretStore>();
        services.AddSingleton<IMfaTestCodePolicy, MfaTestCodePolicy>();
        services.AddSingleton<CacheVersionTracker>();
        services.AddSingleton<ICacheService, MemoryCacheService>();
        services.AddSingleton<CaptureEmailStore>();
        services.AddSingleton<IEmailQueueOptions, EmailQueueOptions>();
        services.AddSingleton<IEmailQueueMetrics, EmailQueueMetrics>();
        services.AddSingleton<IEmailProviderAdapter, CaptureEmailProviderAdapter>();
        services.AddSingleton<EmailDispatcher>();
        services.AddSingleton<IEmailDispatcher>(sp => sp.GetRequiredService<EmailDispatcher>());
        services.AddHostedService(sp => sp.GetRequiredService<EmailDispatcher>());
        services.AddSingleton<ILocaleFormatter, LocaleFormatter>();
        services.AddSingleton<IDocumentStorage, LocalDocumentStorage>();
        services.AddSingleton<IImportExportCodec, ImportExportCodec>();
        services.AddSingleton<IBackgroundTaskQueue, InMemoryBackgroundTaskQueue>();
        services.AddSingleton<IPdfRenderer, QuestPdfRenderer>();
        services.AddHostedService<ImportBackgroundService>();

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<ICacheInvalidationService, CacheInvalidationService>();
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IPlanRepository, PlanRepository>();
        services.AddScoped<ITenantDomainRepository, TenantDomainRepository>();
        services.AddScoped<ITenantSubscriptionRepository, TenantSubscriptionRepository>();
        services.AddScoped<ITenantLegalDocumentRequirementRepository, TenantLegalDocumentRequirementRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPasswordRecoveryTokenRepository, PasswordRecoveryTokenRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<ITenantMembershipRepository, TenantMembershipRepository>();
        services.AddScoped<IInvitationRepository, InvitationRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IRoleAssignmentRepository, RoleAssignmentRepository>();
        services.AddScoped<IDataAccessPolicyRepository, DataAccessPolicyRepository>();
        services.AddScoped<IApprovalLimitRepository, ApprovalLimitRepository>();
        services.AddScoped<IDelegationRepository, DelegationRepository>();
        services.AddScoped<IOrganizationUnitRepository, OrganizationUnitRepository>();
        services.AddScoped<IPositionRepository, PositionRepository>();
        services.AddScoped<IEmployeeAssignmentRepository, EmployeeAssignmentRepository>();
        services.AddScoped<IReportingRelationshipRepository, ReportingRelationshipRepository>();
        services.AddScoped<IConfigurationRepository, ConfigurationRepository>();
        services.AddScoped<ISecretReferenceRepository, SecretReferenceRepository>();
        services.AddScoped<IEmailProviderConfigurationRepository, EmailProviderConfigurationRepository>();
        services.AddScoped<IEmailQueueRepository, EmailQueueRepository>();
        services.AddScoped<IEmailDeliveryAttemptRepository, EmailDeliveryAttemptRepository>();
        services.AddScoped<IEmailSuppressionRepository, EmailSuppressionRepository>();
        services.AddScoped<INotificationTemplateRepository, NotificationTemplateRepository>();
        services.AddScoped<INotificationMessageRepository, NotificationMessageRepository>();
        services.AddScoped<ILocalizationResourceRepository, LocalizationResourceRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IWorkflowRepository, WorkflowRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<INumberSequenceRepository, NumberSequenceRepository>();
        services.AddScoped<IJobRepository, JobRepository>();
        services.AddScoped<IApiClientRepository, ApiClientRepository>();
        services.AddScoped<IWebhookRepository, WebhookRepository>();
        services.AddScoped<IEntitlementRepository, EntitlementRepository>();
        services.AddScoped<IModuleRepository, ModuleRepository>();
        services.AddScoped<IImportRepository, ImportRepository>();
        services.AddScoped<IExportRepository, ExportRepository>();
        services.AddScoped<ILegalRepository, LegalRepository>();
        services.AddScoped<ISupportAccessGrantRepository, SupportAccessGrantRepository>();
        services.AddScoped<IRetentionPolicyRepository, RetentionPolicyRepository>();
        services.AddScoped<ICacheVersionRepository, CacheVersionRepository>();
        services.AddScoped<IIdempotencyRepository, IdempotencyRepository>();
        services.AddScoped<ISearchRepository, SearchRepository>();

        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<ICacheInvalidationService, CacheInvalidationService>();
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
