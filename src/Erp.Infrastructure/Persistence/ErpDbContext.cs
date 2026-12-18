using System.Linq.Expressions;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Erp.Infrastructure.Persistence;

public sealed class ErpDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;
    private readonly IReadOnlyList<IErpModelConfiguration> _moduleConfigurations;

    public ErpDbContext(
        DbContextOptions<ErpDbContext> options,
        ITenantContext tenantContext,
        IEnumerable<IErpModelConfiguration>? moduleConfigurations = null) : base(options)
    {
        _tenantContext = tenantContext;
        _moduleConfigurations = moduleConfigurations?.ToList() ?? new List<IErpModelConfiguration>();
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
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<StateProvince> StateProvinces => Set<StateProvince>();
    public DbSet<LanguagePack> LanguagePacks => Set<LanguagePack>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<EventLog> EventLogs => Set<EventLog>();
    public DbSet<PlatformMfaCode> PlatformMfaCodes => Set<PlatformMfaCode>();
    public DbSet<EmployeeCareerEvent> EmployeeCareerEvents => Set<EmployeeCareerEvent>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeaveAllocation> LeaveAllocations => Set<LeaveAllocation>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<CrmCustomer> CrmCustomers => Set<CrmCustomer>();
    public DbSet<CrmProduct> CrmProducts => Set<CrmProduct>();
    public DbSet<CrmPriceList> CrmPriceLists => Set<CrmPriceList>();
    public DbSet<CrmPriceListItem> CrmPriceListItems => Set<CrmPriceListItem>();
    public DbSet<CrmSalesperson> CrmSalespeople => Set<CrmSalesperson>();
    public DbSet<CrmDeal> CrmDeals => Set<CrmDeal>();
    public DbSet<CrmQuotation> CrmQuotations => Set<CrmQuotation>();
    public DbSet<CrmQuotationLine> CrmQuotationLines => Set<CrmQuotationLine>();
    public DbSet<CrmQuotationApproval> CrmQuotationApprovals => Set<CrmQuotationApproval>();
    public DbSet<CrmQuotationEvidence> CrmQuotationEvidence => Set<CrmQuotationEvidence>();
    public DbSet<CrmQuotationPdf> CrmQuotationPdfs => Set<CrmQuotationPdf>();
    public DbSet<CrmIdempotencyKey> CrmIdempotencyKeys => Set<CrmIdempotencyKey>();
    public DbSet<CrmNoticeLog> CrmNoticeLogs => Set<CrmNoticeLog>();
    public DbSet<CrmSetting> CrmSettings => Set<CrmSetting>();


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
        foreach (var configuration in _moduleConfigurations)
            configuration.Configure(modelBuilder, _tenantContext);
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clr = entityType.ClrType;
            if (clr is null) continue;
            var entityBuilder = modelBuilder.Entity(clr);
            foreach (var prop in entityType.GetProperties())
            {
                if (prop.ClrType == typeof(DateTime))
                    entityBuilder.Property(prop.Name).HasConversion(new ValueConverter<DateTime, DateTime>(v => EnsureUtc(v), v => ReadUtc(v)));
                else if (prop.ClrType == typeof(DateTime?))
                    entityBuilder.Property(prop.Name).HasConversion(new ValueConverter<DateTime?, DateTime?>(v => EnsureUtcNullable(v), v => ReadUtcNullable(v)));
            }
        }
        base.OnModelCreating(modelBuilder);
    }

    private static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static DateTime? EnsureUtcNullable(DateTime? value) => value.HasValue ? EnsureUtc(value.Value) : null;
    private static DateTime ReadUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
    private static DateTime? ReadUtcNullable(DateTime? value) => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null;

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
            var platformPrivate = new[] { nameof(AuditEvent), nameof(ScheduledJob), nameof(JobExecution), nameof(IdempotencyRecord), nameof(Address), nameof(EventLog) }.Contains(typeof(T).Name);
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
        return new ErpDbContext(options, new TenantContext { IsGlobalAccess = true }, ErpModelConfigurationDiscovery.Discover());
    }
}
