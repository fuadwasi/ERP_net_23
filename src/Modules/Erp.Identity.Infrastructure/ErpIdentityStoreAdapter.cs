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

    public async Task<IReadOnlyList<IdentityRole>> ListAllRolesAsync(CancellationToken ct = default)
    {
        var roles = await _roles.ListAllAsync(ct);
        return roles.Select(MapRole).ToList();
    }

    public async Task<IdentityRole?> FindRoleByIdAsync(Guid id, CancellationToken ct = default)
    {
        var role = await _roles.GetByIdAsync(id, ct);
        return role is null ? null : MapRole(role);
    }

    public async Task<IdentityRole?> FindRoleByNameAsync(string normalizedRoleName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(normalizedRoleName)) return null;
        var code = normalizedRoleName.Trim();
        var roles = await _roles.ListAllAsync(ct);
        var role = roles.FirstOrDefault(r => string.Equals(r.Code, code, StringComparison.OrdinalIgnoreCase)
            || string.Equals(r.Name, code, StringComparison.OrdinalIgnoreCase));
        return role is null ? null : MapRole(role);
    }

    public async Task<IReadOnlyList<IdentityRole>> GetRolesForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var memberships = await _memberships.ListByUserAsync(userId, ct);
        var result = new Dictionary<Guid, IdentityRole>();
        foreach (var membership in memberships.Where(m => m.Status == Statuses.MembershipActive))
        {
            var assignments = await _assignments.ListByMembershipAsync(membership.Id, ct);
            foreach (var assignment in assignments)
            {
                if (result.ContainsKey(assignment.RoleId)) continue;
                var role = await _roles.GetByIdAsync(assignment.RoleId, ct);
                if (role is not null) result[role.Id] = MapRole(role);
            }
        }
        return result.Values.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IReadOnlyList<IdentityUserIdWithRoleNames>> GetRoleNamesForUsersAsync(IEnumerable<Guid> userIds, CancellationToken ct = default)
    {
        var result = new List<IdentityUserIdWithRoleNames>();
        foreach (var userId in userIds.Distinct())
        {
            var names = await GetRoleNamesAsync(userId, null, ct);
            result.Add(new IdentityUserIdWithRoleNames { Id = userId, RoleNames = names.ToArray() });
        }
        return result;
    }

    public async Task<IReadOnlyList<Guid>> GetUserIdsByRoleIdAsync(Guid roleId, CancellationToken ct = default)
    {
        var assignments = await _assignments.ListByRoleAsync(roleId, ct);
        var userIds = new HashSet<Guid>();
        foreach (var assignment in assignments)
        {
            var membership = await _memberships.GetByIdAsync(assignment.MembershipId, ct);
            if (membership is { Status: Statuses.MembershipActive }) userIds.Add(membership.UserId);
        }
        return userIds.ToList();
    }

    public async Task<int> CountUsersInRoleAsync(Guid roleId, CancellationToken ct = default)
        => (await GetUserIdsByRoleIdAsync(roleId, ct)).Count;

    public async Task<IdentityUser> InsertAsync(IdentityUser identityUser, CancellationToken ct = default)
    {
        var email = (identityUser.Email ?? identityUser.UserName ?? string.Empty).Trim();
        var normalized = string.IsNullOrWhiteSpace(email) ? string.Empty : email.ToLowerInvariant();
        var user = new User
        {
            Id = identityUser.Id == Guid.Empty ? Guid.NewGuid() : identityUser.Id,
            Email = email,
            NormalizedEmail = normalized,
            DisplayName = string.IsNullOrWhiteSpace(identityUser.Name) ? email : identityUser.Name,
            PasswordHash = identityUser.PasswordHash ?? string.Empty,
            Status = ReadExtra(identityUser, "ErpStatus") ?? (identityUser.IsActive ? Statuses.UserActive : Statuses.UserDisabled),
            PreferredLanguage = ReadExtra(identityUser, "ErpPreferredLanguage") ?? DomainConstants.DefaultLanguage,
            EmployeeId = ReadExtra(identityUser, "ErpEmployeeId"),
            MfaEnabled = ReadExtraBool(identityUser, "ErpMfaEnabled") ?? identityUser.TwoFactorEnabled,
            IsPlatformAdmin = ReadExtraBool(identityUser, "ErpIsPlatformAdmin") ?? false,
            AccessFailedCount = ReadExtraInt(identityUser, "ErpAccessFailedCount") ?? identityUser.AccessFailedCount,
            LockoutEndUtc = ReadExtraDate(identityUser, "ErpLockoutEndUtc") ?? identityUser.LockoutEnd?.UtcDateTime,
            SecurityStamp = ReadExtra(identityUser, "ErpSecurityStamp") ?? identityUser.SecurityStamp ?? Guid.NewGuid().ToString("N"),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        await _users.AddAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        return Map(user, identityUser.TenantId);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(id, ct);
        if (user is null) return;
        await _users.DeleteAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<IdentityUser>> ListAsync(CancellationToken ct = default)
    {
        var users = await _users.ListAllAsync(ct);
        return users.Select(u => Map(u, null)).ToList();
    }

    public async Task<IReadOnlyList<IdentityUser>> ListByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var result = new List<IdentityUser>();
        foreach (var id in ids.Distinct())
        {
            var user = await _users.GetByIdAsync(id, ct);
            if (user is not null) result.Add(Map(user, null));
        }
        return result;
    }

    public async Task<IReadOnlyList<IdentityUser>> ListByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(normalizedEmail)) return Array.Empty<IdentityUser>();
        var user = await _users.GetByNormalizedEmailAsync(normalizedEmail.Trim().ToLowerInvariant(), ct);
        return user is null ? Array.Empty<IdentityUser>() : new[] { Map(user, null) };
    }

    public async Task<IdentityRole> InsertRoleAsync(IdentityRole identityRole, CancellationToken ct = default)
    {
        var role = new Role
        {
            Id = identityRole.Id == Guid.Empty ? Guid.NewGuid() : identityRole.Id,
            TenantId = identityRole.TenantId,
            Code = identityRole.Name,
            Name = ReadExtra(identityRole, "ErpRoleName") ?? identityRole.Name,
            IsSystem = identityRole.IsStatic || identityRole.IsDefault,
            Version = ReadExtraInt(identityRole, "ErpRoleVersion") ?? 1,
            CreatedAtUtc = DateTime.UtcNow
        };
        await _roles.AddAsync(role, ct);
        await _uow.SaveChangesAsync(ct);
        return MapRole(role);
    }

    public async Task<IdentityRole> UpdateRoleAsync(IdentityRole identityRole, CancellationToken ct = default)
    {
        var role = await _roles.GetByIdAsync(identityRole.Id, ct)
            ?? throw new ErpException(404, ErrorCodes.NotFound, "Role not found.");
        role.Name = ReadExtra(identityRole, "ErpRoleName") ?? identityRole.Name;
        role.IsSystem = identityRole.IsStatic || identityRole.IsDefault;
        role.Version = ReadExtraInt(identityRole, "ErpRoleVersion") ?? role.Version;
        await _roles.UpdateAsync(role, ct);
        await _uow.SaveChangesAsync(ct);
        return MapRole(role);
    }

    public async Task DeleteRoleAsync(Guid id, CancellationToken ct = default)
    {
        var role = await _roles.GetByIdAsync(id, ct);
        if (role is null) return;
        await _roles.DeleteAsync(role, ct);
        await _uow.SaveChangesAsync(ct);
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

    private static string? ReadExtra(IdentityRole identityRole, string key)
        => identityRole.ExtraProperties.TryGetValue(key, out var value) ? value as string : null;

    private static bool? ReadExtraBool(IdentityUser identityUser, string key)
        => identityUser.ExtraProperties.TryGetValue(key, out var value) && value is bool b ? b : null;

    private static int? ReadExtraInt(IdentityUser identityUser, string key)
        => identityUser.ExtraProperties.TryGetValue(key, out var value) && value is int i ? i : null;

    private static int? ReadExtraInt(IdentityRole identityRole, string key)
        => identityRole.ExtraProperties.TryGetValue(key, out var value) && value is int i ? i : null;

    private static DateTime? ReadExtraDate(IdentityUser identityUser, string key)
        => identityUser.ExtraProperties.TryGetValue(key, out var value) && value is DateTime d ? d : null;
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