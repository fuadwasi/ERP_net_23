using System.Linq.Expressions;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Erp.Infrastructure.Persistence;

public sealed class ErpDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public ErpDbContext(DbContextOptions<ErpDbContext> options, ITenantContext tenantContext) : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<TenantDomain> TenantDomains => Set<TenantDomain>();
    public DbSet<TenantLegalDocumentRequirement> TenantLegalDocumentRequirements => Set<TenantLegalDocumentRequirement>();
    public DbSet<SupportAccessGrant> SupportAccessGrants => Set<SupportAccessGrant>();
    public DbSet<RetentionPolicy> RetentionPolicies => Set<RetentionPolicy>();
    public DbSet<CacheVersionStamp> CacheVersionStamps => Set<CacheVersionStamp>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<User> Users => Set<User>();
    public DbSet<PasswordRecoveryToken> PasswordRecoveryTokens => Set<PasswordRecoveryToken>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RoleAssignment> RoleAssignments => Set<RoleAssignment>();
    public DbSet<DataAccessPolicy> DataAccessPolicies => Set<DataAccessPolicy>();
    public DbSet<ApprovalLimit> ApprovalLimits => Set<ApprovalLimit>();
    public DbSet<Delegation> Delegations => Set<Delegation>();
    public DbSet<OrganizationUnit> OrganizationUnits => Set<OrganizationUnit>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<EmployeeOrganizationAssignment> EmployeeOrganizationAssignments => Set<EmployeeOrganizationAssignment>();
    public DbSet<ReportingRelationship> ReportingRelationships => Set<ReportingRelationship>();
    public DbSet<ConfigurationDefinition> ConfigurationDefinitions => Set<ConfigurationDefinition>();
    public DbSet<ConfigurationValue> ConfigurationValues => Set<ConfigurationValue>();
    public DbSet<ConfigurationVersion> ConfigurationVersions => Set<ConfigurationVersion>();
    public DbSet<SecretReference> SecretReferences => Set<SecretReference>();
    public DbSet<EmailProviderConfiguration> EmailProviderConfigurations => Set<EmailProviderConfiguration>();
    public DbSet<EmailQueueMessage> EmailQueueMessages => Set<EmailQueueMessage>();
    public DbSet<EmailDeliveryAttempt> EmailDeliveryAttempts => Set<EmailDeliveryAttempt>();
    public DbSet<EmailSuppression> EmailSuppressions => Set<EmailSuppression>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<NotificationMessage> NotificationMessages => Set<NotificationMessage>();
    public DbSet<LocalizationResource> LocalizationResources => Set<LocalizationResource>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowInstance> WorkflowInstances => Set<WorkflowInstance>();
    public DbSet<WorkflowTransition> WorkflowTransitions => Set<WorkflowTransition>();
    public DbSet<DocumentMetadata> DocumentMetadata => Set<DocumentMetadata>();
    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();
    public DbSet<SequenceAllocation> SequenceAllocations => Set<SequenceAllocation>();
    public DbSet<ScheduledJob> ScheduledJobs => Set<ScheduledJob>();
    public DbSet<JobExecution> JobExecutions => Set<JobExecution>();
    public DbSet<ApiClient> ApiClients => Set<ApiClient>();
    public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();
    public DbSet<FeatureEntitlement> FeatureEntitlements => Set<FeatureEntitlement>();
    public DbSet<ModuleRegistration> ModuleRegistrations => Set<ModuleRegistration>();
    public DbSet<TenantModuleEnablement> TenantModuleEnablements => Set<TenantModuleEnablement>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<ImportRow> ImportRows => Set<ImportRow>();
    public DbSet<ExportRequest> ExportRequests => Set<ExportRequest>();
    public DbSet<BangladeshLegalRuleSet> BangladeshLegalRuleSets => Set<BangladeshLegalRuleSet>();
    public DbSet<BangladeshLegalRuleVersion> BangladeshLegalRuleVersions => Set<BangladeshLegalRuleVersion>();
    public DbSet<StatutoryCalendar> StatutoryCalendars => Set<StatutoryCalendar>();
    public DbSet<StatutoryHoliday> StatutoryHolidays => Set<StatutoryHoliday>();
    public DbSet<StatutoryTemplate> StatutoryTemplates => Set<StatutoryTemplate>();
    public DbSet<LegalReviewSignoff> LegalReviewSignoffs => Set<LegalReviewSignoff>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var method = typeof(ErpDbContext).GetMethod(nameof(ConfigureEntity), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            var clr = entityType.ClrType;
            var dbSet = GetType().GetProperties().FirstOrDefault(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericArguments()[0] == clr);
            if (dbSet is not null)
            {
                var tableName = dbSet.Name;
                modelBuilder.Entity(clr).ToTable(tableName);
                if (clr.IsAssignableTo(typeof(TenantEntity)) || clr.IsAssignableTo(typeof(TenantCatalogEntity)))
                    method.MakeGenericMethod(clr).Invoke(this, [modelBuilder]);
            }
        }
        modelBuilder.Entity<RolePermission>().HasKey(x => new { x.RoleId, x.PermissionId });
        modelBuilder.Entity<EmailQueueMessage>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<NumberSequence>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<Tenant>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Plan>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<TenantDomain>().HasIndex(x => x.Domain).IsUnique();
        modelBuilder.Entity<User>().HasIndex(x => x.NormalizedEmail).IsUnique();
        modelBuilder.Entity<User>().HasIndex(x => x.EmployeeId);
        modelBuilder.Entity<PasswordRecoveryToken>().HasIndex(x => x.TokenHash).IsUnique();
        modelBuilder.Entity<UserSession>().HasIndex(x => x.RefreshTokenHash).IsUnique();
        modelBuilder.Entity<TenantMembership>().HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
        modelBuilder.Entity<TenantMembership>().HasIndex(x => new { x.TenantId, x.EmployeeReference });
        modelBuilder.Entity<Invitation>().HasIndex(x => x.TokenHash).IsUnique();
        modelBuilder.Entity<Role>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        modelBuilder.Entity<Permission>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<OrganizationUnit>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        modelBuilder.Entity<Position>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        modelBuilder.Entity<ConfigurationDefinition>().HasIndex(x => x.Key).IsUnique();
        modelBuilder.Entity<EmailQueueMessage>().HasIndex(x => new { x.Status, x.AvailableAtUtc, x.Priority, x.ScheduledForUtc });
        modelBuilder.Entity<EmailQueueMessage>().HasIndex(x => new { x.TenantId, x.IdempotencyKey });
        modelBuilder.Entity<NotificationTemplate>().HasIndex(x => new { x.TenantId, x.Module, x.TemplateKey, x.Locale, x.Version }).IsUnique();
        modelBuilder.Entity<LocalizationResource>().HasIndex(x => new { x.TenantId, x.Module, x.ResourceKey, x.Locale, x.Version }).IsUnique();
        modelBuilder.Entity<NumberSequence>().HasIndex(x => new { x.TenantId, x.Module, x.DocumentType, x.BranchReference, x.FinancialYear }).IsUnique();
        modelBuilder.Entity<ApiClient>().HasIndex(x => x.ClientId).IsUnique();
        modelBuilder.Entity<ModuleRegistration>().HasIndex(x => x.ModuleId).IsUnique();
        modelBuilder.Entity<ImportBatch>().HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique();
        modelBuilder.Entity<BangladeshLegalRuleSet>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        modelBuilder.Entity<BangladeshLegalRuleVersion>().HasIndex(x => new { x.TenantId, x.RuleSetId, x.Version }).IsUnique();
        modelBuilder.Entity<SupportAccessGrant>().HasIndex(x => new { x.TenantId, x.SupportEngineerUserId, x.Status });
        modelBuilder.Entity<AuditEvent>().HasIndex(x => new { x.TenantId, x.SequenceNumber });
        base.OnModelCreating(modelBuilder);
    }

    private void ConfigureEntity<T>(ModelBuilder builder) where T : class
    {
        if (typeof(TenantEntity).IsAssignableFrom(typeof(T)))
        {
            var param = Expression.Parameter(typeof(T), "e");
            var tenantProp = Expression.Property(param, nameof(TenantEntity.TenantId));
            var ctx = Expression.Constant(_tenantContext, typeof(ITenantContext));
            var global = Expression.Property(ctx, nameof(ITenantContext.IsGlobalAccess));
            var platform = Expression.Property(ctx, nameof(ITenantContext.IsPlatformAdmin));
            var current = Expression.Property(ctx, nameof(ITenantContext.TenantId));
            var own = Expression.Equal(Expression.Convert(tenantProp, typeof(Guid?)), current);
            var body = Expression.OrElse(Expression.OrElse(global, platform), own);
            builder.Entity<T>().HasQueryFilter(Expression.Lambda<Func<T, bool>>(body, param));
        }
        else if (typeof(TenantCatalogEntity).IsAssignableFrom(typeof(T)))
        {
            var param = Expression.Parameter(typeof(T), "e");
            var catalogProp = Expression.Property(param, nameof(TenantCatalogEntity.TenantId));
            var tenantAsNullable = Expression.Convert(catalogProp, typeof(Guid?));
            var ctx = Expression.Constant(_tenantContext, typeof(ITenantContext));
            var global = Expression.Property(ctx, nameof(ITenantContext.IsGlobalAccess));
            var platform = Expression.Property(ctx, nameof(ITenantContext.IsPlatformAdmin));
            var current = Expression.Property(ctx, nameof(ITenantContext.TenantId));
            var own = Expression.Equal(tenantAsNullable, current);
            var platformPrivate = new[] { nameof(AuditEvent), nameof(ScheduledJob), nameof(JobExecution), nameof(IdempotencyRecord) }.Contains(typeof(T).Name);
            Expression body;
            if (platformPrivate)
            {
                var isNull = Expression.Equal(catalogProp, Expression.Constant(null, typeof(Guid?)));
                body = Expression.OrElse(Expression.OrElse(global, platform), Expression.AndAlso(Expression.Not(isNull), own));
            }
            else
            {
                var isNull = Expression.Equal(catalogProp, Expression.Constant(null, typeof(Guid?)));
                body = Expression.OrElse(Expression.OrElse(Expression.OrElse(global, platform), isNull), own);
            }
            builder.Entity<T>().HasQueryFilter(Expression.Lambda<Func<T, bool>>(body, param));
        }
    }
}

public sealed class ErpDbContextFactory : IDesignTimeDbContextFactory<ErpDbContext>
{
    public ErpDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ErpDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=ErpNet;User Id=sa;Password=CHANGE_ME;TrustServerCertificate=True;Encrypt=False")
            .Options;
        return new ErpDbContext(options, new TenantContext { IsGlobalAccess = true });
    }
}
