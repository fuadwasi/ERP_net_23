using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Identity.Infrastructure.Persistence;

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
    public async Task<PagedResult<TenantMembership>> ListPagedByTenantAsync(Guid tenantId, int page, int pageSize, string? search = null, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var query = Set.IgnoreQueryFilters().Where(m => m.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = from m in query
                    join u in Db.Users on m.UserId equals u.Id
                    where u.Email.Contains(term) || u.DisplayName.Contains(term) || (u.EmployeeId != null && u.EmployeeId.Contains(term))
                    select m;
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(m => m.InvitedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<TenantMembership>(items, page, pageSize, total);
    }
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
    public async Task ReplacePermissionsAsync(Role role, IEnumerable<Guid> permissionIds, CancellationToken ct = default)
    {
        var existing = await Db.RolePermissions.Where(rp => rp.RoleId == role.Id).ToListAsync(ct);
        if (existing.Count > 0) Db.RolePermissions.RemoveRange(existing);
        foreach (var pid in permissionIds.Distinct()) await Db.RolePermissions.AddAsync(new RolePermission { RoleId = role.Id, PermissionId = pid }, ct);
    }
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
    public Task DeleteAsync(DataAccessPolicy policy, CancellationToken ct = default) { Set.Remove(policy); return Task.CompletedTask; }
}
public sealed class ApprovalLimitRepository : RepositoryBase<ApprovalLimit>, IApprovalLimitRepository
{
    public ApprovalLimitRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ApprovalLimit>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(l => l.TenantId == tenantId).ToListAsync(ct);
    public Task DeleteAsync(ApprovalLimit limit, CancellationToken ct = default) { Set.Remove(limit); return Task.CompletedTask; }
}
public sealed class DelegationRepository : RepositoryBase<Delegation>, IDelegationRepository
{
    public DelegationRepository(ErpDbContext db) : base(db) { }
    public new Task UpdateAsync(Delegation delegation, CancellationToken ct = default) => base.UpdateAsync(delegation, ct);
    public async Task<IReadOnlyList<Delegation>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(d => d.TenantId == tenantId).ToListAsync(ct);
    public async Task<Delegation?> GetActiveForDelegateAsync(Guid tenantId, Guid delegateMembershipId, DateTime now, CancellationToken ct = default)
        => await Set.FirstOrDefaultAsync(d => d.TenantId == tenantId && d.DelegateMembershipId == delegateMembershipId && d.IsActive && d.StartsAtUtc <= now && d.EndsAtUtc >= now, ct);
}
