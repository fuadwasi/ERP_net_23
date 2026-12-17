using Erp.Application;
using Erp.Domain.Entities;
using Volo.Abp.Identity;

namespace Erp.Modules.Identity.Infrastructure;

/// <summary>
/// Read/write ABP Identity projection over the existing ERP identity tables.
/// It maps ERP User/Role records to ABP IdentityUser/IdentityRole contracts
/// without creating duplicate identity tables or replacing the custom
/// MFA/session/recovery services.
/// </summary>
public sealed class ErpIdentityStoreAdapter
{
    private readonly IUserRepository _users;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IRoleAssignmentRepository _assignments;
    private readonly IRoleRepository _roles;
    private readonly IUnitOfWork _uow;

    public ErpIdentityStoreAdapter(
        IUserRepository users,
        ITenantMembershipRepository memberships,
        IRoleAssignmentRepository assignments,
        IRoleRepository roles,
        IUnitOfWork uow)
    {
        _users = users;
        _memberships = memberships;
        _assignments = assignments;
        _roles = roles;
        _uow = uow;
    }

    public async Task<IdentityUser?> FindByIdAsync(Guid id, Guid? tenantId = null, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(id, ct);
        return user is null ? null : Map(user, tenantId);
    }

    public async Task<IdentityUser?> FindByEmailAsync(string email, Guid? tenantId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _users.GetByNormalizedEmailAsync(normalized, ct);
        return user is null ? null : Map(user, tenantId);
    }

    public async Task<IReadOnlyList<IdentityRole>> ListRolesAsync(Guid? tenantId, CancellationToken ct = default)
    {
        var roles = await _roles.ListAsync(tenantId, ct);
        return roles.Select(MapRole).ToList();
    }

    public async Task<IReadOnlyList<string>> GetRoleNamesAsync(Guid userId, Guid? tenantId, CancellationToken ct = default)
    {
        var memberships = await _memberships.ListByUserAsync(userId, ct);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var membership in memberships.Where(m => m.Status == Statuses.MembershipActive && (!tenantId.HasValue || m.TenantId == tenantId.Value)))
        {
            var assignments = await _assignments.ListByMembershipAsync(membership.Id, ct);
            foreach (var assignment in assignments)
            {
                var role = await _roles.GetByIdAsync(assignment.RoleId, ct);
                if (role is not null) names.Add(role.Code);
            }
        }
        return names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IdentityUser> UpdateFromIdentityAsync(IdentityUser identityUser, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(identityUser.Id, ct)
            ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        user.DisplayName = string.IsNullOrWhiteSpace(identityUser.Name) ? user.DisplayName : identityUser.Name;
        var email = string.IsNullOrWhiteSpace(identityUser.Email) ? user.Email : identityUser.Email.Trim();
        user.Email = email;
        user.NormalizedEmail = email.ToLowerInvariant();
        user.Status = ReadExtra(identityUser, "ErpStatus") ?? user.Status;
        user.PreferredLanguage = ReadExtra(identityUser, "ErpPreferredLanguage") ?? user.PreferredLanguage;
        user.EmployeeId = ReadExtra(identityUser, "ErpEmployeeId") ?? user.EmployeeId;
        if (identityUser.ExtraProperties.TryGetValue("ErpIsPlatformAdmin", out var admin) && admin is bool isAdmin) user.IsPlatformAdmin = isAdmin;
        if (identityUser.ExtraProperties.TryGetValue("ErpMfaEnabled", out var mfa) && mfa is bool mfaEnabled) user.MfaEnabled = mfaEnabled;
        if (identityUser.ExtraProperties.TryGetValue("ErpAccessFailedCount", out var failed) && failed is int accessFailed) user.AccessFailedCount = accessFailed;
        if (identityUser.ExtraProperties.TryGetValue("ErpLockoutEndUtc", out var lockout))
            user.LockoutEndUtc = lockout as DateTime?;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        return Map(user, identityUser.TenantId);
    }

    private static string? ReadExtra(IdentityUser identityUser, string key)
        => identityUser.ExtraProperties.TryGetValue(key, out var value) ? value as string : null;
    private static IdentityUser Map(User user, Guid? tenantId)
    {
        var identityUser = new IdentityUser(user.Id, user.Email, user.Email, tenantId);
        identityUser.Name = user.DisplayName;
        identityUser.SetUserNameWithoutValidation(user.Email, user.NormalizedEmail);
        identityUser.SetEmailWithoutValidation(user.Email, user.NormalizedEmail);
        identityUser.SetEmailConfirmed(true);
        identityUser.SetPasswordHashWithoutValidation(user.PasswordHash);
        identityUser.SetIsActive(user.Status == Statuses.UserActive);
        identityUser.SetShouldChangePasswordOnNextLogin(false);
        identityUser.ExtraProperties["ErpEmployeeId"] = user.EmployeeId;
        identityUser.ExtraProperties["ErpPreferredLanguage"] = user.PreferredLanguage;
        identityUser.ExtraProperties["ErpStatus"] = user.Status;
        identityUser.ExtraProperties["ErpIsPlatformAdmin"] = user.IsPlatformAdmin;
        identityUser.ExtraProperties["ErpMfaEnabled"] = user.MfaEnabled;
        identityUser.ExtraProperties["ErpSecurityStamp"] = user.SecurityStamp;
        identityUser.ExtraProperties["ErpLockoutEndUtc"] = user.LockoutEndUtc;
        identityUser.ExtraProperties["ErpAccessFailedCount"] = user.AccessFailedCount;
        return identityUser;
    }

    private static IdentityRole MapRole(Role role)
    {
        var identityRole = new IdentityRole(role.Id, role.Code, role.TenantId)
        {
            IsDefault = role.IsSystem,
            IsStatic = role.IsSystem,
            IsPublic = true
        };
        identityRole.ExtraProperties["ErpRoleCode"] = role.Code;
        identityRole.ExtraProperties["ErpRoleName"] = role.Name;
        identityRole.ExtraProperties["ErpRoleVersion"] = role.Version;
        return identityRole;
    }
}