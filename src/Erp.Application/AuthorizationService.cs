using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class AuthorizationService : IAuthorizationService
{
    private readonly IRoleRepository _roles;
    private readonly IPermissionRepository _permissions;
    private readonly IRoleAssignmentRepository _assignments;
    private readonly IApprovalLimitRepository _limits;
    private readonly IDelegationRepository _delegations;
    private readonly IDataAccessPolicyRepository _policies;
    private readonly ITenantRepository _tenants;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IUserRepository _users;
    private readonly IAuditService _audit;
    private readonly ICacheInvalidationService _cacheInvalidation;
    private readonly IUnitOfWork _uow;
    private readonly ITenantContext _context;
    private readonly ISupportAccessGrantRepository _supportGrants;
    private readonly ICacheService _cache;

    public AuthorizationService(IRoleRepository roles, IPermissionRepository permissions, IRoleAssignmentRepository assignments,
        IApprovalLimitRepository limits, IDelegationRepository delegations, IDataAccessPolicyRepository policies,
        ITenantRepository tenants, ITenantMembershipRepository memberships, IUserRepository users,
        IAuditService audit, ICacheInvalidationService cacheInvalidation, IUnitOfWork uow,
        ITenantContext context, ISupportAccessGrantRepository supportGrants, ICacheService cache)
    {
        _roles = roles; _permissions = permissions; _assignments = assignments; _limits = limits; _delegations = delegations;
        _policies = policies; _tenants = tenants; _memberships = memberships; _users = users; _audit = audit;
        _cacheInvalidation = cacheInvalidation; _uow = uow; _context = context; _supportGrants = supportGrants; _cache = cache;
    }

    public async Task<bool> HasPermissionAsync(Guid? tenantId, Guid? userId, Guid? membershipId, string permissionCode, CancellationToken ct = default)
    {
        if (!tenantId.HasValue || !userId.HasValue) return false;
        var decision = await AuthorizeAsync(tenantId.Value, userId.Value, membershipId, permissionCode, ct: ct);
        return decision.Allowed;
    }

    public async Task<AuthorizationDecision> AuthorizeAsync(Guid tenantId, Guid userId, Guid? membershipId, string permissionCode, string? resourceType = null, string? resourceId = null, decimal? amount = null, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct);
        if (user is null) return new AuthorizationDecision(false, ErrorCodes.Unauthenticated, "User not found.");
        var tenant = await _tenants.GetByIdAsync(tenantId, ct);
        if (tenant is null || tenant.Status != Statuses.TenantActive) return new AuthorizationDecision(false, ErrorCodes.Forbidden, "Tenant is not active.");
        if (_context.SupportGrantId.HasValue)
        {
            var grant = await _supportGrants.GetByIdAsync(_context.SupportGrantId.Value, ct);
            var now = DateTime.UtcNow;
            if (grant is null || grant.TenantId != tenantId || grant.SupportEngineerUserId != userId || grant.Status != "Active" || grant.RevokedAtUtc.HasValue || grant.ExpiresAtUtc <= now)
                return new AuthorizationDecision(false, ErrorCodes.SupportGrantExpired, "Support grant is expired or revoked.");
            if (!string.IsNullOrWhiteSpace(grant.ScopePermissionsCsv) && !grant.ScopePermissionsCsv.Split(',').Contains(permissionCode, StringComparer.OrdinalIgnoreCase))
                return new AuthorizationDecision(false, ErrorCodes.PermissionDenied, "Permission is outside support grant scope.");
            return new AuthorizationDecision(true, "OK", "Allowed by active support grant.");
        }
        if (!membershipId.HasValue) return new AuthorizationDecision(false, ErrorCodes.Forbidden, "Tenant membership context required.");
        var membership = await _memberships.GetByIdAsync(membershipId.Value, ct);
        if (membership is null || membership.TenantId != tenantId || membership.Status != Statuses.MembershipActive)
            return new AuthorizationDecision(false, ErrorCodes.Forbidden, "Active tenant membership required.");
        var assignments = await _assignments.ListByMembershipAsync(membership.Id, ct);
        if (assignments.Count == 0 && !user.IsPlatformAdmin) return new AuthorizationDecision(false, ErrorCodes.Forbidden, "No role assignment.");
        var roleCodes = new List<string>();
        var permissionCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in assignments)
        {
            var role = await _roles.GetByIdAsync(a.RoleId, ct);
            if (role is null) continue;
            roleCodes.Add(role.Code);
            foreach (var p in await _cache.GetOrCreateAsync("platform", "Permissions", $"role:{role.Id:D}", token => _roles.GetPermissionsAsync(role.Id, token), new CachePolicy(60), ct)) permissionCodes.Add(p.Code);
        }
        var isAdminAccount = user.IsPlatformAdmin || roleCodes.Any(c => c is "PlatformAdministrator" or "TenantOwner" or "TenantAdministrator");
        if (isAdminAccount && !user.MfaEnabled)
            return new AuthorizationDecision(false, ErrorCodes.MfaRequired, "MFA enrollment and verification required for administrator accounts.");
        if (!user.IsPlatformAdmin && !permissionCodes.Contains(permissionCode))
            return new AuthorizationDecision(false, ErrorCodes.PermissionDenied, $"Missing permission {permissionCode}.");
        if (!user.IsPlatformAdmin && permissionCode == Permissions.TenantsManage)
            return new AuthorizationDecision(false, ErrorCodes.PlatformAccessRequired, "Platform access required.");
        if (resourceType is not null)
        {
            var allowedScopes = assignments.Select(a => a.DataScope).ToList();
            if (!allowedScopes.Any(s => s is "AllTenant" or "BusinessUnit" or "Branch" or "Department" or "Team" or "DirectReports" or "Own" or "Assigned" or "Explicit" or "All"))
                return new AuthorizationDecision(false, ErrorCodes.Forbidden, "No matching data scope.");
        }
        return new AuthorizationDecision(true, "OK", "Allowed");
    }

    public async Task<Role> CreateRoleAsync(Guid? tenantId, string code, string name, IEnumerable<string> permissionCodes, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Role code and name are required.");
        if (await _roles.GetByCodeAsync(tenantId, code, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Role code already exists.");
        var permissionList = new List<Permission>();
        foreach (var pc in permissionCodes.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var perm = await _permissions.GetByCodeAsync(pc, ct) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, $"Unknown permission {pc}.");
            permissionList.Add(perm);
        }
        var role = new Role { TenantId = tenantId, Code = code.Trim(), Name = name.Trim(), IsSystem = false, Version = 1, CreatedAtUtc = DateTime.UtcNow };
        await _roles.AddAsync(role, ct);
        foreach (var p in permissionList) await _roles.AddPermissionAsync(new RolePermission { RoleId = role.Id, PermissionId = p.Id }, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "role.create", "Role", role.Id.ToString(), actorUserId: actorUserId, details: new { code }, ct: ct);
        if (tenantId.HasValue) await _cacheInvalidation.InvalidateTenantAsync(tenantId.Value, "Permissions", ct);
        return role;
    }

    public async Task<RoleAssignment> AssignRoleAsync(Guid tenantId, Guid membershipId, Guid roleId, string dataScope, Guid? orgUnitId, Guid? actorUserId, CancellationToken ct = default)
    {
        if (!DomainConstants.DataScopes.Contains(dataScope)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid data scope.");
        var membership = await _memberships.GetByIdAsync(membershipId, ct);
        if (membership is null || membership.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Membership not found.");
        var role = await _roles.GetByIdAsync(roleId, ct) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Role not found.");
        if (role.TenantId.HasValue && role.TenantId.Value != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Role belongs to another tenant.");
        var assignment = new RoleAssignment { TenantId = tenantId, MembershipId = membershipId, RoleId = roleId, DataScope = dataScope, OrgUnitId = orgUnitId, CreatedAtUtc = DateTime.UtcNow };
        await _assignments.AddAsync(assignment, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Permissions", ct);
        await _audit.AppendAsync(tenantId, "role.assign", "RoleAssignment", assignment.Id.ToString(), actorUserId: actorUserId, details: new { roleId, dataScope }, ct: ct);
        return assignment;
    }

    public async Task<ApprovalLimit> CreateApprovalLimitAsync(Guid tenantId, Guid? roleId, Guid? positionId, Guid? userId, string currency, decimal maxAmount, Guid? actorUserId, CancellationToken ct = default)
    {
        if (maxAmount < 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Approval limit must be non-negative.");
        var limit = new ApprovalLimit { TenantId = tenantId, RoleId = roleId, PositionId = positionId, UserId = userId, Currency = string.IsNullOrWhiteSpace(currency) ? DomainConstants.DefaultCurrency : currency, MaxAmount = maxAmount, IsActive = true };
        await _limits.AddAsync(limit, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "approval-limit.create", "ApprovalLimit", limit.Id.ToString(), actorUserId: actorUserId, details: new { maxAmount, currency }, ct: ct);
        return limit;
    }

    public async Task<Delegation> CreateDelegationAsync(Guid tenantId, Guid delegatorMembershipId, Guid delegateMembershipId, DateTime startsAtUtc, DateTime endsAtUtc, string? scopeJson, Guid? actorUserId, CancellationToken ct = default)
    {
        if (endsAtUtc <= startsAtUtc) throw new ErpException(422, ErrorCodes.InvalidEffectiveRange, "Delegation end must be after start.");
        var delegator = await _memberships.GetByIdAsync(delegatorMembershipId, ct);
        var del = await _memberships.GetByIdAsync(delegateMembershipId, ct);
        if (delegator is null || delegator.TenantId != tenantId || del is null || del.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Membership not found.");
        var delegation = new Delegation { TenantId = tenantId, DelegatorMembershipId = delegatorMembershipId, DelegateMembershipId = delegateMembershipId, StartsAtUtc = startsAtUtc, EndsAtUtc = endsAtUtc, ScopeJson = scopeJson ?? "{}", IsActive = true };
        await _delegations.AddAsync(delegation, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "delegation.create", "Delegation", delegation.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return delegation;
    }

    public async Task<DataAccessPolicy> CreateDataAccessPolicyAsync(Guid tenantId, Guid? roleId, Guid? membershipId, string resourceType, string dataScope, string? conditionsJson, Guid? actorUserId, CancellationToken ct = default)
    {
        if (!DomainConstants.DataScopes.Contains(dataScope)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid data scope.");
        var policy = new DataAccessPolicy { TenantId = tenantId, RoleId = roleId, MembershipId = membershipId, ResourceType = resourceType, DataScope = dataScope, ConditionsJson = conditionsJson ?? "{}", IsActive = true };
        await _policies.AddAsync(policy, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "data-policy.create", "DataAccessPolicy", policy.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return policy;
    }

    public async Task<IReadOnlyList<Role>> ListRolesAsync(Guid? tenantId, CancellationToken ct = default) => await _roles.ListAsync(tenantId, ct);
    public async Task<IReadOnlyList<Permission>> ListPermissionsAsync(CancellationToken ct = default) => await _cache.GetOrCreateAsync("platform", "Permissions", "catalog", token => _permissions.ListAsync(token), new CachePolicy(60), ct);
    public async Task<IReadOnlyList<RoleAssignment>> ListAssignmentsAsync(Guid tenantId, CancellationToken ct = default) => await _assignments.ListByTenantAsync(tenantId, ct);
    public async Task<IReadOnlyList<ApprovalLimit>> ListLimitsAsync(Guid tenantId, CancellationToken ct = default) => await _limits.ListByTenantAsync(tenantId, ct);
    public async Task<IReadOnlyList<Delegation>> ListDelegationsAsync(Guid tenantId, CancellationToken ct = default) => await _delegations.ListByTenantAsync(tenantId, ct);
}
