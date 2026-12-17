using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Persistence;

public abstract class RepositoryBase<T> where T : EntityBase
{
    protected readonly ErpDbContext Db;
    protected DbSet<T> Set => Db.Set<T>();
    protected RepositoryBase(ErpDbContext db) { Db = db; }
    public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.FindAsync([id], ct);
    public virtual async Task AddAsync(T entity, CancellationToken ct = default) => await Set.AddAsync(entity, ct);
    public virtual Task UpdateAsync(T entity, CancellationToken ct = default) { Set.Update(entity); return Task.CompletedTask; }
    public virtual Task RemoveAsync(T entity, CancellationToken ct = default) { Set.Remove(entity); return Task.CompletedTask; }
}

public sealed class TenantRepository : RepositoryBase<Tenant>, ITenantRepository
{
    public TenantRepository(ErpDbContext db) : base(db) { }
    public async Task<Tenant?> GetByCodeAsync(string code, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(t => t.Code == code, ct);
    public async Task<Tenant?> GetByDomainAsync(string domain, CancellationToken ct = default)
    {
        var d = await Db.TenantDomains.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Domain == domain, ct);
        return d is null ? null : await Set.FirstOrDefaultAsync(t => t.Id == d.TenantId, ct);
    }
    public async Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken ct = default) => await Set.OrderBy(t => t.Code).ToListAsync(ct);
}

public sealed class PlanRepository : RepositoryBase<Plan>, IPlanRepository
{
    public PlanRepository(ErpDbContext db) : base(db) { }
    public async Task<Plan?> GetByCodeAsync(string code, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(p => p.Code == code, ct);
    public async Task<IReadOnlyList<Plan>> ListAsync(CancellationToken ct = default) => await Set.OrderBy(p => p.Code).ToListAsync(ct);
}

public sealed class TenantDomainRepository : RepositoryBase<TenantDomain>, ITenantDomainRepository
{
    public TenantDomainRepository(ErpDbContext db) : base(db) { }
    public async Task<TenantDomain?> GetByDomainAsync(string domain, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Domain == domain, ct);
    public async Task<IReadOnlyList<TenantDomain>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(d => d.TenantId == tenantId).ToListAsync(ct);
}

public sealed class TenantSubscriptionRepository : RepositoryBase<TenantSubscription>, ITenantSubscriptionRepository
{
    public TenantSubscriptionRepository(ErpDbContext db) : base(db) { }
    public async Task<TenantSubscription?> GetByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(s => s.TenantId == tenantId, ct);
}
public sealed class TenantLegalDocumentRequirementRepository : RepositoryBase<TenantLegalDocumentRequirement>, ITenantLegalDocumentRequirementRepository
{
    public TenantLegalDocumentRequirementRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<TenantLegalDocumentRequirement>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(x => x.TenantId == tenantId).ToListAsync(ct);
    public async Task<TenantLegalDocumentRequirement?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);
    public override Task UpdateAsync(TenantLegalDocumentRequirement requirement, CancellationToken ct = default) { Set.Update(requirement); return Task.CompletedTask; }
    public Task DeleteAsync(TenantLegalDocumentRequirement requirement, CancellationToken ct = default) { Set.Remove(requirement); return Task.CompletedTask; }
}
public sealed class UserRepository : RepositoryBase<User>, IUserRepository
{
    public UserRepository(ErpDbContext db) : base(db) { }
    public async Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);
    public async Task<User?> GetByEmployeeIdAsync(string employeeId, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(u => u.EmployeeId == employeeId, ct);
    public async Task<IReadOnlyList<User>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default)
    {
        var ids = await Db.TenantMemberships.IgnoreQueryFilters().Where(m => m.TenantId == tenantId).Select(m => m.UserId).ToListAsync(ct);
        return await Set.Where(u => ids.Contains(u.Id)).ToListAsync(ct);
    }
    public async Task<IReadOnlyList<User>> ListAllAsync(CancellationToken ct = default)
        => await Set.OrderBy(u => u.Email).ToListAsync(ct);
    public async Task DeleteAsync(User user, CancellationToken ct = default) => Set.Remove(user);
}
public sealed class PasswordRecoveryTokenRepository : RepositoryBase<PasswordRecoveryToken>, IPasswordRecoveryTokenRepository
{
    public PasswordRecoveryTokenRepository(ErpDbContext db) : base(db) { }
    public async Task<PasswordRecoveryToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);
}
public sealed class UserSessionRepository : RepositoryBase<UserSession>, IUserSessionRepository
{
    public UserSessionRepository(ErpDbContext db) : base(db) { }
    public async Task<UserSession?> GetByRefreshHashAsync(string hash, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(s => s.RefreshTokenHash == hash, ct);
    public async Task<IReadOnlyList<UserSession>> ListByUserAsync(Guid userId, CancellationToken ct = default) => await Set.Where(s => s.UserId == userId).OrderByDescending(s => s.CreatedAtUtc).ToListAsync(ct);
    public async Task<IReadOnlyList<UserSession>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ToListAsync(ct);
    public async Task<IReadOnlyList<UserSession>> ListAllAsync(CancellationToken ct = default) => await Set.IgnoreQueryFilters().OrderByDescending(s => s.CreatedAtUtc).ToListAsync(ct);
    public async Task DeleteAsync(UserSession session, CancellationToken ct = default) => Set.Remove(session);
    public async Task RevokeAllForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var sessions = await Set.IgnoreQueryFilters().Where(s => s.UserId == userId && s.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var s in sessions) s.RevokedAtUtc = DateTime.UtcNow;
    }
}
public sealed class TenantMembershipRepository : RepositoryBase<TenantMembership>, ITenantMembershipRepository
{
    public TenantMembershipRepository(ErpDbContext db) : base(db) { }
    public override async Task<TenantMembership?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == id, ct);
    public async Task<TenantMembership?> GetByTenantAndUserAsync(Guid tenantId, Guid userId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.TenantId == tenantId && m.UserId == userId, ct);
    public async Task<TenantMembership?> GetByEmployeeReferenceAsync(Guid tenantId, string employeeReference, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.TenantId == tenantId && m.EmployeeReference == employeeReference, ct);
    public async Task<IReadOnlyList<TenantMembership>> ListByUserAsync(Guid userId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(m => m.UserId == userId).ToListAsync(ct);
    public async Task<IReadOnlyList<TenantMembership>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(m => m.TenantId == tenantId).ToListAsync(ct);
}
public sealed class InvitationRepository : RepositoryBase<Invitation>, IInvitationRepository
{
    public InvitationRepository(ErpDbContext db) : base(db) { }
    public async Task<Invitation?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.TokenHash == tokenHash, ct);
    public async Task<IReadOnlyList<Invitation>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(i => i.TenantId == tenantId).ToListAsync(ct);
}
public sealed class RoleRepository : RepositoryBase<Role>, IRoleRepository
{
    public RoleRepository(ErpDbContext db) : base(db) { }
    public override async Task<Role?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == id, ct);
    public async Task<Role?> GetByCodeAsync(Guid? tenantId, string code, CancellationToken ct = default)
    {
        if (tenantId.HasValue)
            return await Set.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Code == code && (r.TenantId == tenantId || r.TenantId == null), ct);
        return await Set.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Code == code && r.TenantId == null, ct);
    }
    public async Task<IReadOnlyList<Role>> ListAsync(Guid? tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(r => r.TenantId == null || r.TenantId == tenantId).OrderBy(r => r.Code).ToListAsync(ct);
    public async Task<IReadOnlyList<Role>> ListAllAsync(CancellationToken ct = default) => await Set.IgnoreQueryFilters().OrderBy(r => r.Code).ToListAsync(ct);
    public async Task<IReadOnlyList<Permission>> GetPermissionsAsync(Guid roleId, CancellationToken ct = default)
    {
        var perms = await Db.RolePermissions.Where(rp => rp.RoleId == roleId).Select(rp => rp.PermissionId).ToListAsync(ct);
        return await Db.Permissions.Where(p => perms.Contains(p.Id)).ToListAsync(ct);
    }
    public async Task DeleteAsync(Role role, CancellationToken ct = default) => Set.Remove(role);
    public async Task AddPermissionAsync(RolePermission rolePermission, CancellationToken ct = default) => await Db.RolePermissions.AddAsync(rolePermission, ct);
}
public sealed class PermissionRepository : RepositoryBase<Permission>, IPermissionRepository
{
    public PermissionRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<Permission>> ListAsync(CancellationToken ct = default) => await Set.OrderBy(p => p.Code).ToListAsync(ct);
    public async Task<Permission?> GetByCodeAsync(string code, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(p => p.Code == code, ct);
}
public sealed class RoleAssignmentRepository : RepositoryBase<RoleAssignment>, IRoleAssignmentRepository
{
    public RoleAssignmentRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<RoleAssignment>> ListByMembershipAsync(Guid membershipId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(a => a.MembershipId == membershipId).ToListAsync(ct);
    public async Task<IReadOnlyList<RoleAssignment>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(a => a.TenantId == tenantId).ToListAsync(ct);
    public async Task<IReadOnlyList<RoleAssignment>> ListByRoleAsync(Guid roleId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(a => a.RoleId == roleId).ToListAsync(ct);
}
public sealed class DataAccessPolicyRepository : RepositoryBase<DataAccessPolicy>, IDataAccessPolicyRepository
{
    public DataAccessPolicyRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<DataAccessPolicy>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(p => p.TenantId == tenantId).ToListAsync(ct);
}
public sealed class ApprovalLimitRepository : RepositoryBase<ApprovalLimit>, IApprovalLimitRepository
{
    public ApprovalLimitRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ApprovalLimit>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(l => l.TenantId == tenantId).ToListAsync(ct);
}
public sealed class DelegationRepository : RepositoryBase<Delegation>, IDelegationRepository
{
    public DelegationRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<Delegation>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(d => d.TenantId == tenantId).ToListAsync(ct);
    public async Task<Delegation?> GetActiveForDelegateAsync(Guid tenantId, Guid delegateMembershipId, DateTime now, CancellationToken ct = default)
        => await Set.FirstOrDefaultAsync(d => d.TenantId == tenantId && d.DelegateMembershipId == delegateMembershipId && d.IsActive && d.StartsAtUtc <= now && d.EndsAtUtc >= now, ct);
}
public sealed class OrganizationUnitRepository : RepositoryBase<OrganizationUnit>, IOrganizationUnitRepository
{
    public OrganizationUnitRepository(ErpDbContext db) : base(db) { }
    public async Task<OrganizationUnit?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Code == code, ct);
    public async Task<IReadOnlyList<OrganizationUnit>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(u => u.TenantId == tenantId).OrderBy(u => u.Code).ToListAsync(ct);
}
public sealed class PositionRepository : RepositoryBase<Position>, IPositionRepository
{
    public PositionRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<Position>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(p => p.TenantId == tenantId).ToListAsync(ct);
}
public sealed class EmployeeAssignmentRepository : RepositoryBase<EmployeeOrganizationAssignment>, IEmployeeAssignmentRepository
{
    public EmployeeAssignmentRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EmployeeOrganizationAssignment>> ListByEmployeeAsync(Guid tenantId, string employeeReference, CancellationToken ct = default)
        => await Set.Where(a => a.TenantId == tenantId && a.EmployeeReference == employeeReference).OrderBy(a => a.EffectiveFrom).ToListAsync(ct);
    public async Task<IReadOnlyList<EmployeeOrganizationAssignment>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(a => a.TenantId == tenantId).ToListAsync(ct);
    public async Task<EmployeeOrganizationAssignment?> GetOpenAsync(Guid tenantId, string employeeReference, CancellationToken ct = default)
        => await Set.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.EmployeeReference == employeeReference && a.EffectiveTo == null, ct);
}
public sealed class ReportingRelationshipRepository : RepositoryBase<ReportingRelationship>, IReportingRelationshipRepository
{
    public ReportingRelationshipRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ReportingRelationship>> ListByEmployeeAsync(Guid tenantId, string employeeReference, CancellationToken ct = default)
        => await Set.Where(r => r.TenantId == tenantId && r.EmployeeReference == employeeReference).ToListAsync(ct);
    public async Task<IReadOnlyList<ReportingRelationship>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(r => r.TenantId == tenantId).ToListAsync(ct);
}
public sealed class ConfigurationRepository : RepositoryBase<ConfigurationValue>, IConfigurationRepository
{
    public ConfigurationRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ConfigurationDefinition>> ListDefinitionsAsync(CancellationToken ct = default) => await Db.ConfigurationDefinitions.OrderBy(x => x.Key).ToListAsync(ct);
    public async Task<ConfigurationDefinition?> GetDefinitionAsync(string key, CancellationToken ct = default) => await Db.ConfigurationDefinitions.FirstOrDefaultAsync(x => x.Key == key, ct);
    public async Task AddDefinitionAsync(ConfigurationDefinition definition, CancellationToken ct = default) => await Db.ConfigurationDefinitions.AddAsync(definition, ct);
    public async Task<IReadOnlyList<ConfigurationValue>> ListValuesAsync(Guid? tenantId, string key, DateTime asOfUtc, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(v => v.Key == key && (v.TenantId == null || v.TenantId == tenantId) && v.EffectiveFromUtc <= asOfUtc && (v.EffectiveToUtc == null || v.EffectiveToUtc > asOfUtc)).ToListAsync(ct);
    public async Task<IReadOnlyList<ConfigurationValue>> ListAllTenantValuesAsync(Guid? tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(v => v.TenantId == tenantId).ToListAsync(ct);
    public async Task AddVersionAsync(ConfigurationVersion version, CancellationToken ct = default) => await Db.ConfigurationVersions.AddAsync(version, ct);
    public async Task<IReadOnlyList<ConfigurationVersion>> ListVersionsAsync(Guid? tenantId, string key, CancellationToken ct = default)
        => await Db.ConfigurationVersions.IgnoreQueryFilters().Where(v => v.Key == key && (v.TenantId == tenantId || v.TenantId == null)).OrderBy(v => v.Version).ToListAsync(ct);
    public async Task AddValueAsync(ConfigurationValue value, CancellationToken ct = default) => await Set.AddAsync(value, ct);
    public Task UpdateValueAsync(ConfigurationValue value, CancellationToken ct = default) { Set.Update(value); return Task.CompletedTask; }
}
public sealed class SecretReferenceRepository : RepositoryBase<SecretReference>, ISecretReferenceRepository
{
    public SecretReferenceRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<SecretReference>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ToListAsync(ct);
    public override async Task<SecretReference?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == id, ct);
}
public sealed class EmailProviderConfigurationRepository : RepositoryBase<EmailProviderConfiguration>, IEmailProviderConfigurationRepository
{
    public EmailProviderConfigurationRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EmailProviderConfiguration>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(p => p.TenantId == tenantId).ToListAsync(ct);
    public async Task<EmailProviderConfiguration?> GetActiveDefaultAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.TenantId == tenantId && p.IsActive && p.IsDefault, ct);
    public override async Task<EmailProviderConfiguration?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == id, ct);
}
public sealed class EmailQueueRepository : RepositoryBase<EmailQueueMessage>, IEmailQueueRepository
{
    public EmailQueueRepository(ErpDbContext db) : base(db) { }
    public async Task<EmailQueueMessage?> GetByIdWithTenantAsync(Guid tenantId, Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId, ct);
    public async Task<IReadOnlyList<EmailQueueMessage>> ListAsync(Guid tenantId, string? status = null, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(m => m.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(m => m.Status == status);
        return await q.OrderByDescending(m => m.CreatedAtUtc).Skip((Math.Max(1, page) - 1) * Math.Clamp(pageSize, 1, 200)).Take(Math.Clamp(pageSize, 1, 200)).ToListAsync(ct);
    }
    public async Task<int> CountAsync(Guid tenantId, string? status = null, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(m => m.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(m => m.Status == status);
        return await q.CountAsync(ct);
    }
    public async Task<EmailQueueMessage?> FindByIdempotencyAsync(Guid tenantId, string idempotencyKey, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.TenantId == tenantId && m.IdempotencyKey == idempotencyKey, ct);
    public override async Task<EmailQueueMessage?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == id, ct);
}
public sealed class EmailDeliveryAttemptRepository : RepositoryBase<EmailDeliveryAttempt>, IEmailDeliveryAttemptRepository
{
    public EmailDeliveryAttemptRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EmailDeliveryAttempt>> ListByMessageAsync(Guid messageId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(a => a.EmailQueueMessageId == messageId).OrderBy(a => a.AttemptNumber).ToListAsync(ct);
    public async Task RemoveOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default)
    {
        var old = await Set.IgnoreQueryFilters().Where(a => a.StartedAtUtc < cutoffUtc).ToListAsync(ct);
        Set.RemoveRange(old);
    }
}
public sealed class EmailSuppressionRepository : RepositoryBase<EmailSuppression>, IEmailSuppressionRepository
{
    public EmailSuppressionRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EmailSuppression>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ToListAsync(ct);
    public async Task<EmailSuppression?> GetByEmailAsync(Guid tenantId, string email, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.EmailAddress == email, ct);
}
public sealed class NotificationTemplateRepository : RepositoryBase<NotificationTemplate>, INotificationTemplateRepository
{
    public NotificationTemplateRepository(ErpDbContext db) : base(db) { }
    public async Task<NotificationTemplate?> GetPublishedAsync(Guid? tenantId, string templateKey, string locale, DateTime now, CancellationToken ct = default)
    {
        var candidates = await Set.IgnoreQueryFilters().Where(t => t.TemplateKey == templateKey && t.Locale == locale && t.Status == "Published" && (t.TenantId == null || t.TenantId == tenantId)).ToListAsync(ct);
        return candidates.OrderByDescending(t => t.TenantId.HasValue && tenantId.HasValue && t.TenantId == tenantId).ThenByDescending(t => t.Version).FirstOrDefault();
    }
    public async Task<IReadOnlyList<NotificationTemplate>> ListAsync(Guid? tenantId, string? templateKey = null, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(t => t.TenantId == null || t.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(templateKey)) q = q.Where(t => t.TemplateKey == templateKey);
        return await q.OrderBy(t => t.TemplateKey).ThenBy(t => t.Locale).ThenBy(t => t.Version).ToListAsync(ct);
    }
}
public sealed class NotificationMessageRepository : RepositoryBase<NotificationMessage>, INotificationMessageRepository
{
    public NotificationMessageRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<NotificationMessage>> ListByRecipientAsync(Guid tenantId, Guid recipientUserId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(n => n.TenantId == tenantId && n.RecipientUserId == recipientUserId).OrderByDescending(n => n.CreatedAtUtc).ToListAsync(ct);
}
public sealed class LocalizationResourceRepository : RepositoryBase<LocalizationResource>, ILocalizationResourceRepository
{
    public LocalizationResourceRepository(ErpDbContext db) : base(db) { }
    public async Task<LocalizationResource?> GetPublishedAsync(Guid? tenantId, string module, string key, string locale, CancellationToken ct = default)
    {
        var list = await Set.IgnoreQueryFilters().Where(r => r.Module == module && r.ResourceKey == key && r.Locale == locale && r.Status == "Published" && (r.TenantId == null || r.TenantId == tenantId)).ToListAsync(ct);
        return list.OrderByDescending(r => r.TenantId.HasValue && tenantId.HasValue && r.TenantId == tenantId).ThenByDescending(r => r.Version).FirstOrDefault();
    }
    public async Task<IReadOnlyList<LocalizationResource>> ListAsync(string? module = null, string? locale = null, Guid? tenantId = null, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(r => r.TenantId == null || r.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(module)) q = q.Where(r => r.Module == module);
        if (!string.IsNullOrWhiteSpace(locale)) q = q.Where(r => r.Locale == locale);
        return await q.OrderBy(r => r.Module).ThenBy(r => r.ResourceKey).ThenBy(r => r.Locale).ThenByDescending(r => r.Version).ToListAsync(ct);
    }
}
public sealed class AuditRepository : RepositoryBase<AuditEvent>, IAuditRepository
{
    public AuditRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<AuditEvent>> ListAsync(Guid? tenantId, int limit = 200, long? afterSequence = null, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId);
        if (afterSequence.HasValue) q = q.Where(e => e.SequenceNumber > afterSequence.Value);
        return await q.OrderBy(e => e.SequenceNumber).Take(Math.Clamp(limit, 1, 1000)).ToListAsync(ct);
    }
    public async Task<AuditEvent?> GetLastAsync(Guid? tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).OrderByDescending(e => e.SequenceNumber).FirstOrDefaultAsync(ct);
    public async Task<IReadOnlyList<AuditEvent>> ListAllForVerifyAsync(Guid? tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).OrderBy(e => e.SequenceNumber).ToListAsync(ct);
}
public sealed class WorkflowRepository : RepositoryBase<WorkflowDefinition>, IWorkflowRepository
{
    public WorkflowRepository(ErpDbContext db) : base(db) { }
    public async Task<WorkflowDefinition?> GetDefinitionAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == id, ct);
    public async Task AddDefinitionAsync(WorkflowDefinition definition, CancellationToken ct = default) => await Db.WorkflowDefinitions.AddAsync(definition, ct);
    public async Task<WorkflowDefinition?> GetDefinitionByCodeAsync(Guid? tenantId, string code, int? version = null, CancellationToken ct = default)
    {
        var q = Db.WorkflowDefinitions.IgnoreQueryFilters().Where(d => d.Code == code && (d.TenantId == null || d.TenantId == tenantId));
        if (version.HasValue) q = q.Where(d => d.Version == version.Value);
        return await q.OrderByDescending(d => d.TenantId == null ? 0 : 1).ThenByDescending(d => d.Version).FirstOrDefaultAsync(ct);
    }
    public async Task<IReadOnlyList<WorkflowDefinition>> ListDefinitionsAsync(Guid? tenantId, CancellationToken ct = default) => await Db.WorkflowDefinitions.IgnoreQueryFilters().Where(d => d.TenantId == null || d.TenantId == tenantId).OrderBy(d => d.Code).ThenByDescending(d => d.Version).ToListAsync(ct);
    public async Task<WorkflowInstance?> GetInstanceAsync(Guid id, CancellationToken ct = default) => await Db.WorkflowInstances.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == id, ct);
    public async Task<IReadOnlyList<WorkflowInstance>> ListInstancesAsync(Guid tenantId, CancellationToken ct = default) => await Db.WorkflowInstances.IgnoreQueryFilters().Where(i => i.TenantId == tenantId).OrderByDescending(i => i.CreatedAtUtc).ToListAsync(ct);
    public async Task AddInstanceAsync(WorkflowInstance instance, CancellationToken ct = default) => await Db.WorkflowInstances.AddAsync(instance, ct);
    public async Task UpdateInstanceAsync(WorkflowInstance instance, CancellationToken ct = default) => Db.WorkflowInstances.Update(instance);
    public async Task AddTransitionAsync(WorkflowTransition transition, CancellationToken ct = default) => await Db.WorkflowTransitions.AddAsync(transition, ct);
    public async Task<IReadOnlyList<WorkflowTransition>> ListTransitionsAsync(Guid instanceId, CancellationToken ct = default) => await Db.WorkflowTransitions.IgnoreQueryFilters().Where(t => t.WorkflowInstanceId == instanceId).OrderBy(t => t.OccurredAtUtc).ToListAsync(ct);
}
public sealed class DocumentRepository : RepositoryBase<DocumentMetadata>, IDocumentRepository
{
    public DocumentRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<DocumentMetadata>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(d => d.TenantId == tenantId).OrderByDescending(d => d.CreatedAtUtc).ToListAsync(ct);
    public async Task<IReadOnlyList<DocumentMetadata>> ListVersionsAsync(Guid tenantId, Guid rootId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(d => d.TenantId == tenantId && (d.Id == rootId || d.PreviousVersionId == rootId)).OrderBy(d => d.Version).ToListAsync(ct);
    public override async Task<DocumentMetadata?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == id, ct);
}
public sealed class NumberSequenceRepository : RepositoryBase<NumberSequence>, INumberSequenceRepository
{
    public NumberSequenceRepository(ErpDbContext db) : base(db) { }
    public async Task<NumberSequence?> GetByIdForUpdateAsync(Guid id, CancellationToken ct = default)
    {
        return await Db.NumberSequences.FromSqlInterpolated($"SELECT * FROM NumberSequences WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}").IgnoreQueryFilters().FirstOrDefaultAsync(ct);
    }
    public async Task<NumberSequence?> GetByScopeAsync(Guid tenantId, string module, string documentType, string branchReference, string financialYear, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Module == module && s.DocumentType == documentType && s.BranchReference == branchReference && s.FinancialYear == financialYear, ct);
    public async Task<IReadOnlyList<NumberSequence>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ToListAsync(ct);
    public async Task AddAllocationAsync(SequenceAllocation allocation, CancellationToken ct = default) => await Db.SequenceAllocations.AddAsync(allocation, ct);
    public Task UpdateAllocationAsync(SequenceAllocation allocation, CancellationToken ct = default) { Db.SequenceAllocations.Update(allocation); return Task.CompletedTask; }
    public async Task<IReadOnlyList<SequenceAllocation>> ListAllocationsAsync(Guid sequenceId, CancellationToken ct = default) => await Db.SequenceAllocations.IgnoreQueryFilters().Where(a => a.NumberSequenceId == sequenceId).OrderByDescending(a => a.AllocatedAtUtc).ToListAsync(ct);
}
public sealed class JobRepository : RepositoryBase<ScheduledJob>, IJobRepository
{
    public JobRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ScheduledJob>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(j => j.TenantId == tenantId).OrderByDescending(j => j.CreatedAtUtc).ToListAsync(ct);
    public async Task AddExecutionAsync(JobExecution execution, CancellationToken ct = default) => await Db.JobExecutions.AddAsync(execution, ct);
    public async Task<IReadOnlyList<JobExecution>> ListExecutionsAsync(Guid jobId, CancellationToken ct = default) => await Db.JobExecutions.IgnoreQueryFilters().Where(e => e.ScheduledJobId == jobId).OrderBy(e => e.StartedAtUtc).ToListAsync(ct);
    public override async Task<ScheduledJob?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(j => j.Id == id, ct);
    public override Task UpdateAsync(ScheduledJob job, CancellationToken ct = default) { Db.ScheduledJobs.Update(job); return Task.CompletedTask; }
}
public sealed class ApiClientRepository : RepositoryBase<ApiClient>, IApiClientRepository
{
    public ApiClientRepository(ErpDbContext db) : base(db) { }
    public async Task<ApiClient?> GetByClientIdAsync(string clientId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ClientId == clientId, ct);
    public async Task<IReadOnlyList<ApiClient>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(c => c.TenantId == tenantId).ToListAsync(ct);
    public override async Task<ApiClient?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id, ct);
}
public sealed class WebhookRepository : RepositoryBase<WebhookSubscription>, IWebhookRepository
{
    public WebhookRepository(ErpDbContext db) : base(db) { }
    public async Task<WebhookSubscription?> GetSubscriptionAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == id, ct);
    public async Task<IReadOnlyList<WebhookSubscription>> ListSubscriptionsAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ToListAsync(ct);
    public async Task AddSubscriptionAsync(WebhookSubscription subscription, CancellationToken ct = default) => await Db.WebhookSubscriptions.AddAsync(subscription, ct);
    public async Task AddDeliveryAsync(WebhookDelivery delivery, CancellationToken ct = default) => await Db.WebhookDeliveries.AddAsync(delivery, ct);
    public async Task<IReadOnlyList<WebhookDelivery>> ListDeliveriesAsync(Guid subscriptionId, CancellationToken ct = default) => await Db.WebhookDeliveries.IgnoreQueryFilters().Where(d => d.WebhookSubscriptionId == subscriptionId).OrderByDescending(d => d.CreatedAtUtc).ToListAsync(ct);
}
public sealed class EntitlementRepository : RepositoryBase<FeatureEntitlement>, IEntitlementRepository
{
    public EntitlementRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<FeatureEntitlement>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).ToListAsync(ct);
    public async Task<FeatureEntitlement?> GetAsync(Guid tenantId, string featureKey, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.TenantId == tenantId && e.FeatureKey == featureKey, ct);
}
public sealed class ModuleRepository : RepositoryBase<ModuleRegistration>, IModuleRepository
{
    public ModuleRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ModuleRegistration>> ListAsync(CancellationToken ct = default) => await Set.OrderBy(m => m.ModuleId).ToListAsync(ct);
    public async Task<ModuleRegistration?> GetByModuleIdAsync(string moduleId, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(m => m.ModuleId == moduleId, ct);
    public async Task<TenantModuleEnablement?> GetTenantModuleAsync(Guid tenantId, string moduleId, CancellationToken ct = default) => await Db.TenantModuleEnablements.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.TenantId == tenantId && m.ModuleId == moduleId, ct);
    public async Task AddTenantModuleAsync(TenantModuleEnablement enablement, CancellationToken ct = default) => await Db.TenantModuleEnablements.AddAsync(enablement, ct);
    public async Task UpdateTenantModuleAsync(TenantModuleEnablement enablement, CancellationToken ct = default) => Db.TenantModuleEnablements.Update(enablement);
}
public sealed class ImportRepository : RepositoryBase<ImportBatch>, IImportRepository
{
    public ImportRepository(ErpDbContext db) : base(db) { }
    public async Task<ImportBatch?> GetBatchByIdempotencyAsync(Guid tenantId, string key, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.TenantId == tenantId && b.IdempotencyKey == key, ct);
    public async Task<IReadOnlyList<ImportBatch>> ListBatchesAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(b => b.TenantId == tenantId).OrderByDescending(b => b.CreatedAtUtc).ToListAsync(ct);
    public async Task<ImportBatch?> GetBatchAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == id, ct);
    public async Task AddBatchAsync(ImportBatch batch, CancellationToken ct = default) => await Set.AddAsync(batch, ct);
    public Task UpdateBatchAsync(ImportBatch batch, CancellationToken ct = default) { Set.Update(batch); return Task.CompletedTask; }
    public async Task AddRowAsync(ImportRow row, CancellationToken ct = default) => await Db.ImportRows.AddAsync(row, ct);
    public async Task<IReadOnlyList<ImportRow>> ListRowsAsync(Guid batchId, CancellationToken ct = default) => await Db.ImportRows.IgnoreQueryFilters().Where(r => r.ImportBatchId == batchId).OrderBy(r => r.RowNumber).ToListAsync(ct);
}
public sealed class ExportRepository : RepositoryBase<ExportRequest>, IExportRepository
{
    public ExportRepository(ErpDbContext db) : base(db) { }
    public async Task<ExportRequest?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.DownloadTokenHash == tokenHash, ct);
    public async Task<IReadOnlyList<ExportRequest>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).ToListAsync(ct);
    public override async Task<ExportRequest?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct);
}
public sealed class LegalRepository : RepositoryBase<BangladeshLegalRuleSet>, ILegalRepository
{
    public LegalRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<BangladeshLegalRuleSet>> ListRuleSetsAsync(Guid? tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(r => r.TenantId == null || r.TenantId == tenantId).OrderBy(r => r.Code).ToListAsync(ct);
    public async Task<BangladeshLegalRuleSet?> GetRuleSetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == id, ct);
    public async Task AddRuleSetAsync(BangladeshLegalRuleSet set, CancellationToken ct = default) => await Set.AddAsync(set, ct);
    public async Task<BangladeshLegalRuleSet?> GetRuleSetByCodeAsync(Guid? tenantId, string code, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Code == code && (r.TenantId == null || r.TenantId == tenantId), ct);
    public async Task<IReadOnlyList<BangladeshLegalRuleVersion>> ListVersionsAsync(Guid ruleSetId, Guid? tenantId, CancellationToken ct = default) => await Db.BangladeshLegalRuleVersions.IgnoreQueryFilters().Where(v => v.RuleSetId == ruleSetId && (v.TenantId == null || v.TenantId == tenantId)).OrderBy(v => v.Version).ToListAsync(ct);
    public async Task<BangladeshLegalRuleVersion?> GetVersionByIdAsync(Guid id, CancellationToken ct = default) => await Db.BangladeshLegalRuleVersions.IgnoreQueryFilters().FirstOrDefaultAsync(v => v.Id == id, ct);
    public async Task AddVersionAsync(BangladeshLegalRuleVersion version, CancellationToken ct = default) => await Db.BangladeshLegalRuleVersions.AddAsync(version, ct);
    public async Task UpdateVersionAsync(BangladeshLegalRuleVersion version, CancellationToken ct = default) => Db.BangladeshLegalRuleVersions.Update(version);
    public async Task<IReadOnlyList<StatutoryCalendar>> ListCalendarsAsync(Guid? tenantId, CancellationToken ct = default) => await Db.StatutoryCalendars.IgnoreQueryFilters().Where(c => c.TenantId == null || c.TenantId == tenantId).OrderBy(c => c.Version).ToListAsync(ct);
    public async Task<StatutoryCalendar?> GetCalendarByIdAsync(Guid id, CancellationToken ct = default) => await Db.StatutoryCalendars.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id, ct);
    public async Task AddCalendarAsync(StatutoryCalendar calendar, CancellationToken ct = default) => await Db.StatutoryCalendars.AddAsync(calendar, ct);
    public async Task UpdateCalendarAsync(StatutoryCalendar calendar, CancellationToken ct = default) => Db.StatutoryCalendars.Update(calendar);
    public async Task<IReadOnlyList<StatutoryHoliday>> ListHolidaysAsync(Guid calendarId, CancellationToken ct = default) => await Db.StatutoryHolidays.Where(h => h.StatutoryCalendarId == calendarId).OrderBy(h => h.Date).ToListAsync(ct);
    public async Task AddHolidayAsync(StatutoryHoliday holiday, CancellationToken ct = default) => await Db.StatutoryHolidays.AddAsync(holiday, ct);
    public async Task<IReadOnlyList<StatutoryTemplate>> ListStatutoryTemplatesAsync(Guid? tenantId, string? templateKey = null, string? locale = null, CancellationToken ct = default)
    {
        var q = Db.StatutoryTemplates.IgnoreQueryFilters().Where(t => t.TenantId == null || t.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(templateKey)) q = q.Where(t => t.TemplateKey == templateKey);
        if (!string.IsNullOrWhiteSpace(locale)) q = q.Where(t => t.Locale == locale);
        return await q.OrderBy(t => t.TemplateKey).ThenBy(t => t.Locale).ThenBy(t => t.Version).ToListAsync(ct);
    }
    public async Task<StatutoryTemplate?> GetStatutoryTemplateByIdAsync(Guid id, CancellationToken ct = default) => await Db.StatutoryTemplates.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id, ct);
    public async Task AddStatutoryTemplateAsync(StatutoryTemplate template, CancellationToken ct = default) => await Db.StatutoryTemplates.AddAsync(template, ct);
    public async Task UpdateStatutoryTemplateAsync(StatutoryTemplate template, CancellationToken ct = default) => Db.StatutoryTemplates.Update(template);
    public async Task AddSignoffAsync(LegalReviewSignoff signoff, CancellationToken ct = default) => await Db.LegalReviewSignoffs.AddAsync(signoff, ct);
    public async Task<IReadOnlyList<LegalReviewSignoff>> ListSignoffsAsync(Guid? tenantId, CancellationToken ct = default) => await Db.LegalReviewSignoffs.IgnoreQueryFilters().Where(s => s.TenantId == null || s.TenantId == tenantId).OrderByDescending(s => s.SignedAtUtc).ToListAsync(ct);
}
public sealed class SupportAccessGrantRepository : RepositoryBase<SupportAccessGrant>, ISupportAccessGrantRepository
{
    public SupportAccessGrantRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<SupportAccessGrant>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(g => g.TenantId == tenantId).OrderByDescending(g => g.CreatedAtUtc).ToListAsync(ct);
    public override async Task<SupportAccessGrant?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(g => g.Id == id, ct);
}
public sealed class RetentionPolicyRepository : RepositoryBase<RetentionPolicy>, IRetentionPolicyRepository
{
    public RetentionPolicyRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<RetentionPolicy>> ListAsync(Guid? tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(p => p.TenantId == null || p.TenantId == tenantId).ToListAsync(ct);
    public async Task<RetentionPolicy?> GetAsync(Guid? tenantId, string dataCategory, CancellationToken ct = default) =>
        await Set.IgnoreQueryFilters()
            .Where(p => p.DataCategory == dataCategory && (p.TenantId == tenantId || p.TenantId == null))
            .OrderByDescending(p => p.TenantId != null)
            .FirstOrDefaultAsync(ct);
}
public sealed class CacheVersionRepository : RepositoryBase<CacheVersionStamp>, ICacheVersionRepository
{
    public CacheVersionRepository(ErpDbContext db) : base(db) { }
    public async Task<CacheVersionStamp?> GetAsync(Guid? tenantId, string ns, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(v => v.TenantId == tenantId && v.Namespace == ns, ct);
}
public sealed class IdempotencyRepository : RepositoryBase<IdempotencyRecord>, IIdempotencyRepository
{
    public IdempotencyRepository(ErpDbContext db) : base(db) { }
    public async Task<IdempotencyRecord?> GetAsync(Guid? tenantId, string key, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Key == key, ct);
}
public sealed class SearchRepository : ISearchRepository
{
    private readonly ErpDbContext _db;
    public SearchRepository(ErpDbContext db) { _db = db; }
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(Guid tenantId, string query, int limit, CancellationToken ct = default)
    {
        var q = new LocaleFormatter().NormalizeSearch(query);
        var hits = new List<SearchHit>();
        var users = await _db.TenantMemberships.IgnoreQueryFilters().Where(m => m.TenantId == tenantId).Join(_db.Users, m => m.UserId, u => u.Id, (m, u) => u).Where(u => u.DisplayName.ToLower().Contains(q) || u.Email.ToLower().Contains(q)).Take(limit).ToListAsync(ct);
        hits.AddRange(users.Select(u => new SearchHit("User", u.Id.ToString(), u.DisplayName, u.Email)));
        var units = await _db.OrganizationUnits.IgnoreQueryFilters().Where(o => o.TenantId == tenantId && (o.Name.ToLower().Contains(q) || o.Code.ToLower().Contains(q))).Take(limit).ToListAsync(ct);
        hits.AddRange(units.Select(o => new SearchHit("OrganizationUnit", o.Id.ToString(), o.Name, o.Code)));
        var docs = await _db.DocumentMetadata.IgnoreQueryFilters().Where(d => d.TenantId == tenantId && !d.IsDeleted && d.FileName.ToLower().Contains(q)).Take(limit).ToListAsync(ct);
        hits.AddRange(docs.Select(d => new SearchHit("Document", d.Id.ToString(), d.FileName, d.Category)));
        var sets = await _db.BangladeshLegalRuleSets.IgnoreQueryFilters().Where(r => (r.TenantId == null || r.TenantId == tenantId) && (r.Code.ToLower().Contains(q) || r.Name.ToLower().Contains(q))).Take(limit).ToListAsync(ct);
        hits.AddRange(sets.Select(r => new SearchHit("LegalRule", r.Id.ToString(), r.Name, r.Code)));
        return hits.Take(limit).ToList();
    }
}
