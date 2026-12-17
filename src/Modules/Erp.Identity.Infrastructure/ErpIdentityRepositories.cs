using System.Security.Claims;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using ErpPasswordHasher = Erp.Application.IPasswordHasher;
using AbpOrganizationUnit = Volo.Abp.Identity.OrganizationUnit;

namespace Erp.Modules.Identity.Infrastructure;

/// <summary>
/// ABP Identity user repository implementation backed by the existing ERP
/// Users/memberships/roles tables. No duplicate IdentityUser table is created.
/// Advanced ABP Identity features that the ERP schema does not model (external
/// logins, passkeys, claims, organization-unit membership) return empty/null
/// instead of mutating a second identity store.
/// </summary>
public sealed class ErpIdentityUserRepository : IIdentityUserRepository
{
    private readonly ErpIdentityStoreAdapter _adapter;

    public ErpIdentityUserRepository(ErpIdentityStoreAdapter adapter)
    {
        _adapter = adapter;
    }

    public bool? IsChangeTrackingEnabled => false;
    public string? EntityName { get; set; }
    public string? ProviderName => "Erp";

    public Task<IdentityUser?> FindAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => _adapter.FindByIdAsync(id, null, cancellationToken);

    public async Task<IdentityUser> GetAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => await FindAsync(id, includeDetails, cancellationToken)
           ?? throw new EntityNotFoundException(typeof(IdentityUser), id);

    public async Task<List<IdentityUser>> GetListAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
        => (await _adapter.ListAsync(cancellationToken)).ToList();

    public async Task<long> GetCountAsync(CancellationToken cancellationToken = default)
        => (await _adapter.ListAsync(cancellationToken)).Count;

    public async Task<List<IdentityUser>> GetPagedListAsync(int skipCount, int maxResultCount, string? sorting, bool includeDetails = false, CancellationToken cancellationToken = default)
        => (await _adapter.ListAsync(cancellationToken))
            .OrderBy(u => u.Email, StringComparer.OrdinalIgnoreCase)
            .Skip(Math.Max(0, skipCount))
            .Take(Math.Max(0, maxResultCount))
            .ToList();

    public async Task<IdentityUser> InsertAsync(IdentityUser entity, bool autoSave = false, CancellationToken cancellationToken = default)
        => await _adapter.InsertAsync(entity, cancellationToken);

    public async Task InsertManyAsync(IEnumerable<IdentityUser> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities) await _adapter.InsertAsync(entity, cancellationToken);
    }

    public async Task<IdentityUser> UpdateAsync(IdentityUser entity, bool autoSave = false, CancellationToken cancellationToken = default)
        => await _adapter.UpdateFromIdentityAsync(entity, cancellationToken);

    public async Task UpdateManyAsync(IEnumerable<IdentityUser> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities) await _adapter.UpdateFromIdentityAsync(entity, cancellationToken);
    }

    public Task DeleteAsync(IdentityUser entity, bool autoSave = false, CancellationToken cancellationToken = default)
        => _adapter.DeleteAsync(entity.Id, cancellationToken);

    public Task DeleteAsync(Guid id, bool autoSave = false, CancellationToken cancellationToken = default)
        => _adapter.DeleteAsync(id, cancellationToken);

    public async Task DeleteManyAsync(IEnumerable<IdentityUser> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities) await _adapter.DeleteAsync(entity.Id, cancellationToken);
    }

    public async Task DeleteManyAsync(IEnumerable<Guid> ids, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var id in ids) await _adapter.DeleteAsync(id, cancellationToken);
    }

    public async Task<IdentityUser?> FindByNormalizedUserNameAsync(string normalizedUserName, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var list = await _adapter.ListByNormalizedEmailAsync(normalizedUserName, cancellationToken);
        return list.FirstOrDefault();
    }

    public async Task<IdentityUser?> FindByNormalizedUserNameAsync(Guid? tenantId, string normalizedUserName, bool includeDetails = true, CancellationToken cancellationToken = default)
        => await FindByNormalizedUserNameAsync(normalizedUserName, includeDetails, cancellationToken);

    public async Task<IdentityUser?> FindByNormalizedEmailAsync(string normalizedEmail, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var list = await _adapter.ListByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        return list.FirstOrDefault();
    }

    public async Task<IdentityUser?> FindByNormalizedEmailAsync(Guid? tenantId, string normalizedEmail, bool includeDetails = true, CancellationToken cancellationToken = default)
        => await FindByNormalizedEmailAsync(normalizedEmail, includeDetails, cancellationToken);

    public Task<IdentityUser?> FindByTenantIdAndUserNameAsync(string userName, Guid? tenantId, bool includeDetails = true, CancellationToken cancellationToken = default)
        => FindByNormalizedUserNameAsync(userName, includeDetails, cancellationToken);

    public async Task<List<string>> GetRoleNamesAsync(Guid id, CancellationToken cancellationToken = default)
        => (await _adapter.GetRoleNamesAsync(id, null, cancellationToken)).ToList();

    public async Task<List<IdentityUserIdWithRoleNames>> GetRoleNamesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default)
        => (await _adapter.GetRoleNamesForUsersAsync(userIds, cancellationToken)).ToList();

    public async Task<List<IdentityRole>> GetRolesAsync(Guid id, bool includeDetails = false, CancellationToken cancellationToken = default)
        => (await _adapter.GetRolesForUserAsync(id, cancellationToken)).ToList();

    public async Task<List<IdentityUser>> GetListByIdsAsync(IEnumerable<Guid> ids, bool includeDetails = false, CancellationToken cancellationToken = default)
        => (await _adapter.ListByIdsAsync(ids, cancellationToken)).ToList();

    public async Task<List<IdentityUser>> GetUsersByNormalizedEmailAsync(string normalizedEmail, bool includeDetails = false, CancellationToken cancellationToken = default)
        => (await _adapter.ListByNormalizedEmailAsync(normalizedEmail, cancellationToken)).ToList();

    public async Task<List<IdentityUser>> GetUsersByNormalizedEmailsAsync(string[] normalizedEmails, bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        var result = new List<IdentityUser>();
        foreach (var email in normalizedEmails.Distinct(StringComparer.OrdinalIgnoreCase))
            result.AddRange(await _adapter.ListByNormalizedEmailAsync(email, cancellationToken));
        return result;
    }

    public Task<List<IdentityUser>> GetUsersByNormalizedUserNameAsync(string normalizedUserName, bool includeDetails = false, CancellationToken cancellationToken = default)
        => GetUsersByNormalizedEmailAsync(normalizedUserName, includeDetails, cancellationToken);

    public Task<List<IdentityUser>> GetUsersByNormalizedUserNamesAsync(string[] normalizedUserNames, bool includeDetails = false, CancellationToken cancellationToken = default)
        => GetUsersByNormalizedEmailsAsync(normalizedUserNames, includeDetails, cancellationToken);

    public async Task<List<Guid>> GetUserIdListByRoleIdAsync(Guid roleId, CancellationToken cancellationToken = default)
        => (await _adapter.GetUserIdsByRoleIdAsync(roleId, cancellationToken)).ToList();

    public async Task<List<IdentityUser>> GetListByNormalizedRoleNameAsync(string normalizedRoleName, bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        var role = await _adapter.FindRoleByNameAsync(normalizedRoleName, cancellationToken);
        if (role is null) return new List<IdentityUser>();
        var ids = await _adapter.GetUserIdsByRoleIdAsync(role.Id, cancellationToken);
        return (await _adapter.ListByIdsAsync(ids, cancellationToken)).ToList();
    }

    public async Task<List<IdentityUser>> GetListAsync(
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        bool includeDetails = false,
        Guid? roleId = null,
        Guid? organizationUnitId = null,
        Guid? id = null,
        string? userName = null,
        string? phoneNumber = null,
        string? emailAddress = null,
        string? name = null,
        string? surname = null,
        bool? isLockedOut = null,
        bool? notActive = null,
        bool? emailConfirmed = null,
        bool? isExternal = null,
        DateTime? maxCreationTime = null,
        DateTime? minCreationTime = null,
        DateTime? maxModifitionTime = null,
        DateTime? minModifitionTime = null,
        CancellationToken cancellationToken = default)
    {
        var query = (await FilterAsync(filter, roleId, id, userName, emailAddress, name, isLockedOut, notActive, emailConfirmed, cancellationToken)).AsEnumerable();
        query = string.IsNullOrWhiteSpace(sorting)
            ? query.OrderBy(u => u.Email, StringComparer.OrdinalIgnoreCase)
            : sorting.Contains("name", StringComparison.OrdinalIgnoreCase)
                ? query.OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
                : query.OrderBy(u => u.Email, StringComparer.OrdinalIgnoreCase);
        return query.Skip(Math.Max(0, skipCount)).Take(Math.Max(0, maxResultCount)).ToList();
    }

    public async Task<long> GetCountAsync(
        string? filter = null,
        Guid? roleId = null,
        Guid? organizationUnitId = null,
        Guid? id = null,
        string? userName = null,
        string? phoneNumber = null,
        string? emailAddress = null,
        string? name = null,
        string? surname = null,
        bool? isLockedOut = null,
        bool? notActive = null,
        bool? emailConfirmed = null,
        bool? isExternal = null,
        DateTime? maxCreationTime = null,
        DateTime? minCreationTime = null,
        DateTime? maxModifitionTime = null,
        DateTime? minModifitionTime = null,
        CancellationToken cancellationToken = default)
        => (await FilterAsync(filter, roleId, id, userName, emailAddress, name, isLockedOut, notActive, emailConfirmed, cancellationToken)).Count;

    private async Task<List<IdentityUser>> FilterAsync(
        string? filter, Guid? roleId, Guid? id, string? userName, string? emailAddress, string? name,
        bool? isLockedOut, bool? notActive, bool? emailConfirmed, CancellationToken ct)
    {
        var users = (await _adapter.ListAsync(ct)).AsEnumerable();
        if (id.HasValue) users = users.Where(u => u.Id == id.Value);
        if (!string.IsNullOrWhiteSpace(filter))
            users = users.Where(u => u.Email.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || u.UserName.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || (u.Name ?? string.Empty).Contains(filter, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(userName))
            users = users.Where(u => string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(emailAddress))
            users = users.Where(u => string.Equals(u.Email, emailAddress, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(name))
            users = users.Where(u => (u.Name ?? string.Empty).Contains(name, StringComparison.OrdinalIgnoreCase));
        if (isLockedOut.HasValue)
            users = users.Where(u => (u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow) == isLockedOut.Value);
        if (notActive.HasValue)
            users = users.Where(u => !u.IsActive == notActive.Value);
        if (emailConfirmed.HasValue)
            users = users.Where(u => u.EmailConfirmed == emailConfirmed.Value);
        if (roleId.HasValue)
        {
            var ids = (await _adapter.GetUserIdsByRoleIdAsync(roleId.Value, ct)).ToHashSet();
            users = users.Where(u => ids.Contains(u.Id));
        }
        return users.ToList();
    }

    // ABP Identity features not represented in the ERP identity schema.
    public Task<List<string>> GetRoleNamesInOrganizationUnitAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<string>());
    public Task<IdentityUser?> FindByLoginAsync(string loginProvider, string providerKey, bool includeDetails = true, CancellationToken cancellationToken = default)
        => Task.FromResult<IdentityUser?>(null);
    public Task<List<IdentityUser>> GetListByClaimAsync(Claim claim, bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<IdentityUser>());
    public Task RemoveClaimFromAllUsersAsync(string claimType, bool autoSave = false, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
    public Task<List<AbpOrganizationUnit>> GetOrganizationUnitsAsync(Guid id, bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<AbpOrganizationUnit>());
    public Task<List<IdentityUser>> GetUsersInOrganizationUnitAsync(Guid organizationUnitId, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<IdentityUser>());
    public Task<List<IdentityUser>> GetUsersInOrganizationsListAsync(List<Guid> organizationUnitIds, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<IdentityUser>());
    public Task<List<IdentityUser>> GetUsersInOrganizationUnitWithChildrenAsync(string code, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<IdentityUser>());
    public Task UpdateRoleAsync(Guid sourceRoleId, Guid? targetRoleId, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
    public Task UpdateOrganizationAsync(Guid sourceOrganizationId, Guid? targetOrganizationId, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
    public Task<IdentityUser?> FindByPasskeyIdAsync(byte[] credentialId, bool includeDetails = true, CancellationToken cancellationToken = default)
        => Task.FromResult<IdentityUser?>(null);
    public Task<List<IdentityUser>> GetUsersByLoginAsync(string loginProvider, string providerKey, bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<IdentityUser>());
    public Task<List<IdentityUser>> GetUsersByPasskeyIdAsync(byte[] credentialId, bool includeDetails = false, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<IdentityUser>());
}

/// <summary>
/// ABP Identity role repository backed by the existing ERP Roles table.
/// </summary>
public sealed class ErpIdentityRoleRepository : IIdentityRoleRepository
{
    private readonly ErpIdentityStoreAdapter _adapter;

    public ErpIdentityRoleRepository(ErpIdentityStoreAdapter adapter)
    {
        _adapter = adapter;
    }

    public bool? IsChangeTrackingEnabled => false;
    public string? EntityName { get; set; }
    public string? ProviderName => "Erp";

    public async Task<IdentityRole?> FindAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => await _adapter.FindRoleByIdAsync(id, cancellationToken);

    public async Task<IdentityRole> GetAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
        => await FindAsync(id, includeDetails, cancellationToken)
           ?? throw new EntityNotFoundException(typeof(IdentityRole), id);

    public async Task<List<IdentityRole>> GetListAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
        => (await _adapter.ListAllRolesAsync(cancellationToken)).ToList();

    public async Task<long> GetCountAsync(CancellationToken cancellationToken = default)
        => (await _adapter.ListAllRolesAsync(cancellationToken)).Count;

    public async Task<List<IdentityRole>> GetPagedListAsync(int skipCount, int maxResultCount, string? sorting, bool includeDetails = false, CancellationToken cancellationToken = default)
        => (await _adapter.ListAllRolesAsync(cancellationToken))
            .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .Skip(Math.Max(0, skipCount))
            .Take(Math.Max(0, maxResultCount))
            .ToList();

    public async Task<IdentityRole> InsertAsync(IdentityRole entity, bool autoSave = false, CancellationToken cancellationToken = default)
        => await _adapter.InsertRoleAsync(entity, cancellationToken);

    public async Task InsertManyAsync(IEnumerable<IdentityRole> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities) await _adapter.InsertRoleAsync(entity, cancellationToken);
    }

    public async Task<IdentityRole> UpdateAsync(IdentityRole entity, bool autoSave = false, CancellationToken cancellationToken = default)
        => await _adapter.UpdateRoleAsync(entity, cancellationToken);

    public async Task UpdateManyAsync(IEnumerable<IdentityRole> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities) await _adapter.UpdateRoleAsync(entity, cancellationToken);
    }

    public Task DeleteAsync(IdentityRole entity, bool autoSave = false, CancellationToken cancellationToken = default)
        => _adapter.DeleteRoleAsync(entity.Id, cancellationToken);

    public Task DeleteAsync(Guid id, bool autoSave = false, CancellationToken cancellationToken = default)
        => _adapter.DeleteRoleAsync(id, cancellationToken);

    public async Task DeleteManyAsync(IEnumerable<IdentityRole> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities) await _adapter.DeleteRoleAsync(entity.Id, cancellationToken);
    }

    public async Task DeleteManyAsync(IEnumerable<Guid> ids, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        foreach (var id in ids) await _adapter.DeleteRoleAsync(id, cancellationToken);
    }

    public async Task<IdentityRole?> FindByNormalizedNameAsync(string normalizedRoleName, bool includeDetails = true, CancellationToken cancellationToken = default)
        => await _adapter.FindRoleByNameAsync(normalizedRoleName, cancellationToken);

    public async Task<List<IdentityRole>> GetListAsync(
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var query = (await _adapter.ListAllRolesAsync(cancellationToken)).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(filter))
            query = query.Where(r => r.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || string.Equals(r.ExtraProperties.TryGetValue("ErpRoleCode", out var code) ? code as string : null, filter, StringComparison.OrdinalIgnoreCase));
        query = string.IsNullOrWhiteSpace(sorting)
            ? query.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            : sorting.Contains("name", StringComparison.OrdinalIgnoreCase)
                ? query.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                : query.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase);
        return query.Skip(Math.Max(0, skipCount)).Take(Math.Max(0, maxResultCount)).ToList();
    }

    public async Task<List<IdentityRole>> GetListAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idSet = ids.ToHashSet();
        return (await _adapter.ListAllRolesAsync(cancellationToken)).Where(r => idSet.Contains(r.Id)).ToList();
    }

    public async Task<List<IdentityRole>> GetListAsync(IEnumerable<string> names, CancellationToken cancellationToken = default)
    {
        var nameSet = names.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return (await _adapter.ListAllRolesAsync(cancellationToken))
            .Where(r => nameSet.Contains(r.Name) || nameSet.Contains(r.NormalizedName))
            .ToList();
    }

    public async Task<List<IdentityRole>> GetDefaultOnesAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
        => (await _adapter.ListAllRolesAsync(cancellationToken)).Where(r => r.IsDefault).ToList();

    public async Task<long> GetCountAsync(string? filter = null, CancellationToken cancellationToken = default)
        => (await GetListAsync(filter: filter, cancellationToken: cancellationToken)).Count;

    public async Task<List<IdentityRoleWithUserCount>> GetListWithUserCountAsync(
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var roles = await GetListAsync(sorting, maxResultCount, skipCount, filter, includeDetails, cancellationToken);
        var result = new List<IdentityRoleWithUserCount>();
        foreach (var role in roles)
            result.Add(new IdentityRoleWithUserCount(role, await _adapter.CountUsersInRoleAsync(role.Id, cancellationToken)));
        return result;
    }

    public Task RemoveClaimFromAllRolesAsync(string claimType, bool autoSave = false, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

/// <summary>
/// Adapts Microsoft/ABP Identity password hashing to the existing ERP PBKDF2
/// password hash format so ABP IdentityUserManager/UserManager can verify
/// existing credentials without rewriting hashes.
/// </summary>
public sealed class ErpIdentityPasswordHasher : IPasswordHasher<IdentityUser>
{
    private readonly ErpPasswordHasher _erpHasher;

    public ErpIdentityPasswordHasher(ErpPasswordHasher erpHasher)
    {
        _erpHasher = erpHasher;
    }

    public string HashPassword(IdentityUser user, string password) => _erpHasher.Hash(password);

    public PasswordVerificationResult VerifyHashedPassword(IdentityUser user, string hashedPassword, string providedPassword)
        => _erpHasher.Verify(hashedPassword, providedPassword)
            ? PasswordVerificationResult.Success
            : PasswordVerificationResult.Failed;
}

/// <summary>
/// Verifies credentials through the ABP Identity UserManager backed by the
/// existing ERP Users table. AuthService remains responsible for lockout,
/// MFA, refresh/session rotation, revocation and recovery.
/// </summary>
public sealed class AbpIdentityCredentialVerifier : IIdentityCredentialVerifier
{
    private readonly UserManager<IdentityUser> _userManager;

    public AbpIdentityCredentialVerifier(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<bool> VerifyPasswordAsync(User user, string password, CancellationToken ct = default)
    {
        var identityUser = await _userManager.FindByIdAsync(user.Id.ToString());
        if (identityUser is null) return false;
        return await _userManager.CheckPasswordAsync(identityUser, password);
    }
}
