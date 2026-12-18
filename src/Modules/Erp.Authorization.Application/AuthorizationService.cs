using System.Text.Json;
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
    private readonly IOrganizationUnitRepository _orgUnits;
    private readonly IAuditService _audit;
    private readonly ICacheInvalidationService _cacheInvalidation;
    private readonly IUnitOfWork _uow;
    private readonly ITenantContext _context;
    private readonly ISupportAccessGrantRepository _supportGrants;
    private readonly ICacheService _cache;

    public AuthorizationService(IRoleRepository roles, IPermissionRepository permissions, IRoleAssignmentRepository assignments,
        IApprovalLimitRepository limits, IDelegationRepository delegations, IDataAccessPolicyRepository policies,
        ITenantRepository tenants, ITenantMembershipRepository memberships, IUserRepository users, IOrganizationUnitRepository orgUnits,
        IAuditService audit, ICacheInvalidationService cacheInvalidation, IUnitOfWork uow,
        ITenantContext context, ISupportAccessGrantRepository supportGrants, ICacheService cache)
    {
        _roles = roles; _permissions = permissions; _assignments = assignments; _limits = limits; _delegations = delegations;
        _policies = policies; _tenants = tenants; _memberships = memberships; _users = users; _orgUnits = orgUnits; _audit = audit;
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
            foreach (var p in await _cache.GetOrCreateAsync(tenantId.ToString("D"), "Permissions", $"role:{role.Id:D}", token => _roles.GetPermissionsAsync(role.Id, token), new CachePolicy(60), ct)) permissionCodes.Add(p.Code);
        }
        var isAdminAccount = user.IsPlatformAdmin || roleCodes.Any(c => c is "PlatformAdministrator" or "TenantOwner" or "TenantAdministrator");
        if (isAdminAccount && !user.MfaEnabled)
            return new AuthorizationDecision(false, ErrorCodes.MfaRequired, "MFA enrollment and verification required for administrator accounts.");

        IReadOnlyList<RoleAssignment>? delegatorAssignments = null;
        if (!user.IsPlatformAdmin && !permissionCodes.Contains(permissionCode))
        {
            var delegation = await _delegations.GetActiveForDelegateAsync(tenantId, membership.Id, DateTime.UtcNow, ct);
            if (delegation is not null && DelegationAllowsPermission(delegation.ScopeJson, permissionCode))
            {
                var delegatorMembership = await _memberships.GetByIdAsync(delegation.DelegatorMembershipId, ct);
                if (delegatorMembership is not null && delegatorMembership.TenantId == tenantId && delegatorMembership.Status == Statuses.MembershipActive)
                {
                    var dAssignments = await _assignments.ListByMembershipAsync(delegatorMembership.Id, ct);
                    var dPermissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var da in dAssignments)
                    {
                        var dRole = await _roles.GetByIdAsync(da.RoleId, ct);
                        if (dRole is null) continue;
                        foreach (var p in await _cache.GetOrCreateAsync(tenantId.ToString("D"), "Permissions", $"role:{dRole.Id:D}", token => _roles.GetPermissionsAsync(dRole.Id, token), new CachePolicy(60), ct)) dPermissions.Add(p.Code);
                    }
                    if (dPermissions.Contains(permissionCode))
                    {
                        delegatorAssignments = dAssignments;
                        await _audit.AppendAsync(tenantId, "delegation.used", "Delegation", delegation.Id.ToString(), actorUserId: userId, details: new { permissionCode, delegateMembershipId = membership.Id, delegatorMembershipId = delegatorMembership.Id }, ct: ct);
                    }
                }
            }
            if (delegatorAssignments is null)
            {
                await AppendDenialAsync(tenantId, userId, permissionCode, $"Missing permission {permissionCode}.", resourceType, resourceId, ct);
                return new AuthorizationDecision(false, ErrorCodes.PermissionDenied, $"Missing permission {permissionCode}.");
            }
        }
        if (!user.IsPlatformAdmin && permissionCode == Permissions.TenantsManage)
        {
            await AppendDenialAsync(tenantId, userId, permissionCode, "Platform access required.", resourceType, resourceId, ct);
            return new AuthorizationDecision(false, ErrorCodes.PlatformAccessRequired, "Platform access required.");
        }
        if (resourceType is not null)
        {
            var allowedScopes = assignments.Select(a => a.DataScope)
                .Concat(delegatorAssignments?.Select(a => a.DataScope) ?? Enumerable.Empty<string>())
                .ToList();
            if (!allowedScopes.Any(s => s is "AllTenant" or "BusinessUnit" or "Branch" or "Department" or "Team" or "DirectReports" or "Own" or "Assigned" or "Explicit" or "All"))
            {
                await AppendDenialAsync(tenantId, userId, permissionCode, "No matching data scope.", resourceType, resourceId, ct);
                return new AuthorizationDecision(false, ErrorCodes.Forbidden, "No matching data scope.");
            }
            var policies = await _policies.ListByTenantAsync(tenantId, ct);
            var applicablePolicies = policies.Where(p => p.IsActive
                && string.Equals(p.ResourceType, resourceType, StringComparison.OrdinalIgnoreCase)
                && ((p.MembershipId.HasValue && p.MembershipId.Value == membership.Id)
                    || (p.RoleId.HasValue && assignments.Any(a => a.RoleId == p.RoleId.Value))
                    || (!p.MembershipId.HasValue && !p.RoleId.HasValue))).ToList();
            if (applicablePolicies.Any(p => !AbacConditionsSatisfied(p.ConditionsJson)))
            {
                await _audit.AppendAsync(tenantId, "abac.denied", "DataAccessPolicy", resourceId, outcome: "Denied", actorUserId: userId, details: new { permissionCode, resourceType, resourceId, conditions = applicablePolicies.Select(p => p.ConditionsJson) }, ct: ct);
                return new AuthorizationDecision(false, ErrorCodes.PermissionDenied, "Access policy conditions were not met.");
            }
        }
        if (amount.HasValue)
        {
            var limits = await _limits.ListByTenantAsync(tenantId, ct);
            var applicableLimits = limits.Where(l => l.IsActive
                && ((l.UserId.HasValue && l.UserId.Value == userId)
                    || (l.RoleId.HasValue && (assignments.Any(a => a.RoleId == l.RoleId.Value) || (delegatorAssignments?.Any(a => a.RoleId == l.RoleId.Value) ?? false))))).ToList();
            if (applicableLimits.Count > 0)
            {
                var max = applicableLimits.Max(l => l.MaxAmount);
                if (amount.Value > max)
                {
                    await AppendDenialAsync(tenantId, userId, permissionCode, $"Approval amount {amount.Value} exceeds limit {max}.", resourceType, resourceId, ct);
                    return new AuthorizationDecision(false, ErrorCodes.ApprovalLimitExceeded, $"Amount {amount.Value:0.##} exceeds approval limit {max:0.##} {applicableLimits[0].Currency}.");
                }
            }
        }
        return new AuthorizationDecision(true, "OK", "Allowed");
    }

    public async Task<HashSet<Guid>?> GetAllowedOrganizationUnitIdsAsync(Guid tenantId, Guid? membershipId, CancellationToken ct = default)
    {
        var user = _context.UserId.HasValue ? await _users.GetByIdAsync(_context.UserId.Value, ct) : null;
        if (_context.IsPlatformAdmin || user?.IsPlatformAdmin == true) return null;
        if (!membershipId.HasValue) return new HashSet<Guid>();
        var assignments = await _assignments.ListByMembershipAsync(membershipId.Value, ct);
        if (assignments.Any(a => a.DataScope is "AllTenant" or "All")) return null;
        var all = await _orgUnits.ListByTenantAsync(tenantId, ct);
        var allowed = new HashSet<Guid>();
        foreach (var assignment in assignments.Where(a => a.OrgUnitId.HasValue))
        {
            var rootId = assignment.OrgUnitId!.Value;
            if (all.All(u => u.Id != rootId)) continue;
            allowed.Add(rootId);
            var queue = new Queue<Guid>();
            queue.Enqueue(rootId);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var child in all.Where(u => u.ParentId == current))
                {
                    if (allowed.Add(child.Id)) queue.Enqueue(child.Id);
                }
            }
        }
        return allowed;
    }

    private async Task AppendDenialAsync(Guid tenantId, Guid userId, string permissionCode, string reason, string? resourceType, string? resourceId, CancellationToken ct)
    {
        await _audit.AppendAsync(tenantId, "authorization.denied", "Authorization", resourceId, outcome: "Denied", actorUserId: userId, details: new { permissionCode, resourceType, resourceId, reason }, ct: ct);
    }

    private static bool DelegationAllowsPermission(string? scopeJson, string permissionCode)
    {
        if (string.IsNullOrWhiteSpace(scopeJson) || scopeJson.Trim() == "{}") return true;
        try
        {
            using var doc = JsonDocument.Parse(scopeJson);
            if (doc.RootElement.TryGetProperty("permissions", out var permissions) && permissions.ValueKind == JsonValueKind.Array)
                return permissions.EnumerateArray().Any(p => string.Equals(p.GetString(), permissionCode, StringComparison.OrdinalIgnoreCase));
            return true;
        }
        catch { return false; }
    }

    private static bool AbacConditionsSatisfied(string? conditionsJson)
    {
        if (string.IsNullOrWhiteSpace(conditionsJson)) return true;
        try
        {
            using var doc = JsonDocument.Parse(conditionsJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object && !doc.RootElement.EnumerateObject().Any()) return true;
            return false;
        }
        catch { return false; }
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

    public async Task<Role> UpdateRoleAsync(Guid tenantId, Guid roleId, string name, IEnumerable<string> permissionCodes, Guid? actorUserId, CancellationToken ct = default)
    {
        var role = await _roles.GetByIdAsync(roleId, ct);
        if (role is null || (role.TenantId.HasValue && role.TenantId.Value != tenantId)) throw new ErpException(404, ErrorCodes.NotFound, "Role not found.");
        if (role.IsSystem || role.TenantId is null) throw new ErpException(409, ErrorCodes.Conflict, "System roles cannot be modified.");
        if (string.IsNullOrWhiteSpace(name)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Role name is required.");
        var permissionIds = new List<Guid>();
        foreach (var pc in permissionCodes.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var perm = await _permissions.GetByCodeAsync(pc, ct) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, $"Unknown permission {pc}.");
            permissionIds.Add(perm.Id);
        }
        role.Name = name.Trim(); role.Version += 1;
        await _roles.UpdateAsync(role, ct);
        await _roles.ReplacePermissionsAsync(role, permissionIds, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Permissions", ct);
        await _audit.AppendAsync(tenantId, "role.update", "Role", role.Id.ToString(), actorUserId: actorUserId, details: new { role.Code, role.Name }, ct: ct);
        return role;
    }

    public async Task DeleteRoleAsync(Guid tenantId, Guid roleId, Guid? actorUserId, CancellationToken ct = default)
    {
        var role = await _roles.GetByIdAsync(roleId, ct);
        if (role is null || (role.TenantId.HasValue && role.TenantId.Value != tenantId)) throw new ErpException(404, ErrorCodes.NotFound, "Role not found.");
        if (role.IsSystem || role.TenantId is null) throw new ErpException(409, ErrorCodes.Conflict, "System roles cannot be deleted.");
        if ((await _assignments.ListByRoleAsync(roleId, ct)).Any()) throw new ErpException(409, ErrorCodes.Conflict, "Role is assigned to users.");
        await _roles.ReplacePermissionsAsync(role, Array.Empty<Guid>(), ct);
        await _roles.DeleteAsync(role, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Permissions", ct);
        await _audit.AppendAsync(tenantId, "role.delete", "Role", role.Id.ToString(), actorUserId: actorUserId, details: new { role.Code }, ct: ct);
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

    public async Task RemoveAssignmentAsync(Guid tenantId, Guid assignmentId, Guid? actorUserId, CancellationToken ct = default)
    {
        var assignments = await _assignments.ListByTenantAsync(tenantId, ct);
        var assignment = assignments.FirstOrDefault(a => a.Id == assignmentId && a.TenantId == tenantId)
            ?? throw new ErpException(404, ErrorCodes.NotFound, "Role assignment not found.");
        await _assignments.RemoveAsync(assignment, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Permissions", ct);
        await _audit.AppendAsync(tenantId, "role.unassign", "RoleAssignment", assignment.Id.ToString(), actorUserId: actorUserId, details: new { assignment.MembershipId, assignment.RoleId, assignment.DataScope }, ct: ct);
    }

    public async Task<ApprovalLimit> CreateApprovalLimitAsync(Guid tenantId, Guid? roleId, Guid? positionId, Guid? userId, string currency, decimal maxAmount, Guid? actorUserId, CancellationToken ct = default)
    {
        if (maxAmount <= 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Approval limit must be greater than zero.");
        var limit = new ApprovalLimit { TenantId = tenantId, RoleId = roleId, PositionId = positionId, UserId = userId, Currency = string.IsNullOrWhiteSpace(currency) ? DomainConstants.DefaultCurrency : currency, MaxAmount = maxAmount, IsActive = true };
        await _limits.AddAsync(limit, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "approval-limit.create", "ApprovalLimit", limit.Id.ToString(), actorUserId: actorUserId, details: new { maxAmount, currency }, ct: ct);
        return limit;
    }

    public async Task<Delegation> CreateDelegationAsync(Guid tenantId, Guid delegatorMembershipId, Guid delegateMembershipId, DateTime startsAtUtc, DateTime endsAtUtc, string? scopeJson, Guid? actorUserId, CancellationToken ct = default)
    {
        if (endsAtUtc <= startsAtUtc) throw new ErpException(422, ErrorCodes.InvalidEffectiveRange, "Delegation end must be after start.");
        if (delegatorMembershipId == delegateMembershipId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Delegator and delegate must be different memberships.");
        if (!string.IsNullOrWhiteSpace(scopeJson) && scopeJson.Trim() != "{}")
        {
            try { using var _ = JsonDocument.Parse(scopeJson); } catch { throw new ErpException(422, ErrorCodes.ValidationFailed, "Delegation scope JSON is invalid."); }
        }
        var delegator = await _memberships.GetByIdAsync(delegatorMembershipId, ct);
        var del = await _memberships.GetByIdAsync(delegateMembershipId, ct);
        if (delegator is null || delegator.TenantId != tenantId || del is null || del.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Membership not found.");
        var delegation = new Delegation { TenantId = tenantId, DelegatorMembershipId = delegatorMembershipId, DelegateMembershipId = delegateMembershipId, StartsAtUtc = startsAtUtc, EndsAtUtc = endsAtUtc, ScopeJson = scopeJson ?? "{}", IsActive = true };
        await _delegations.AddAsync(delegation, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "delegation.create", "Delegation", delegation.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return delegation;
    }

    public async Task<Delegation> UpdateDelegationAsync(Guid tenantId, Guid delegationId, Guid delegatorMembershipId, Guid delegateMembershipId, DateTime startsAtUtc, DateTime endsAtUtc, string? scopeJson, Guid? actorUserId, CancellationToken ct = default)
    {
        if (endsAtUtc <= startsAtUtc) throw new ErpException(422, ErrorCodes.InvalidEffectiveRange, "Delegation end must be after start.");
        if (delegatorMembershipId == delegateMembershipId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Delegator and delegate must be different memberships.");
        if (!string.IsNullOrWhiteSpace(scopeJson) && scopeJson.Trim() != "{}")
        {
            try { using var _ = JsonDocument.Parse(scopeJson); } catch { throw new ErpException(422, ErrorCodes.ValidationFailed, "Delegation scope JSON is invalid."); }
        }
        var delegation = (await _delegations.ListByTenantAsync(tenantId, ct)).FirstOrDefault(d => d.Id == delegationId)
            ?? throw new ErpException(404, ErrorCodes.NotFound, "Delegation not found.");
        var delegator = await _memberships.GetByIdAsync(delegatorMembershipId, ct);
        var del = await _memberships.GetByIdAsync(delegateMembershipId, ct);
        if (delegator is null || delegator.TenantId != tenantId || del is null || del.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Membership not found.");
        delegation.DelegatorMembershipId = delegatorMembershipId; delegation.DelegateMembershipId = delegateMembershipId;
        delegation.StartsAtUtc = startsAtUtc; delegation.EndsAtUtc = endsAtUtc; delegation.ScopeJson = scopeJson ?? "{}";
        await _delegations.UpdateAsync(delegation, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "delegation.update", "Delegation", delegation.Id.ToString(), actorUserId: actorUserId, ct: ct);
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

    public async Task<ApprovalLimit> UpdateApprovalLimitAsync(Guid tenantId, Guid limitId, Guid? roleId, Guid? positionId, Guid? userId, string currency, decimal maxAmount, Guid? actorUserId, CancellationToken ct = default)
    {
        if (maxAmount <= 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Approval limit must be greater than zero.");
        var limit = await _limits.GetByIdAsync(limitId, ct);
        if (limit is null || limit.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Approval limit not found.");
        limit.RoleId = roleId; limit.PositionId = positionId; limit.UserId = userId; limit.Currency = string.IsNullOrWhiteSpace(currency) ? DomainConstants.DefaultCurrency : currency; limit.MaxAmount = maxAmount;
        await _limits.UpdateAsync(limit, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "approval-limit.update", "ApprovalLimit", limit.Id.ToString(), actorUserId: actorUserId, details: new { maxAmount, currency }, ct: ct);
        return limit;
    }

    public async Task RemoveApprovalLimitAsync(Guid tenantId, Guid limitId, Guid? actorUserId, CancellationToken ct = default)
    {
        var limit = await _limits.GetByIdAsync(limitId, ct);
        if (limit is null || limit.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Approval limit not found.");
        await _limits.DeleteAsync(limit, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "approval-limit.delete", "ApprovalLimit", limit.Id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public async Task RevokeDelegationAsync(Guid tenantId, Guid delegationId, Guid? actorUserId, CancellationToken ct = default)
    {
        var delegation = (await _delegations.ListByTenantAsync(tenantId, ct)).FirstOrDefault(d => d.Id == delegationId)
            ?? throw new ErpException(404, ErrorCodes.NotFound, "Delegation not found.");
        delegation.IsActive = false;
        await _delegations.UpdateAsync(delegation, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "delegation.revoke", "Delegation", delegation.Id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public async Task<DataAccessPolicy> UpdateDataAccessPolicyAsync(Guid tenantId, Guid policyId, Guid? roleId, Guid? membershipId, string resourceType, string dataScope, string? conditionsJson, Guid? actorUserId, CancellationToken ct = default)
    {
        if (!DomainConstants.DataScopes.Contains(dataScope)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid data scope.");
        if (string.IsNullOrWhiteSpace(resourceType)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Resource type is required.");
        var policy = (await _policies.ListByTenantAsync(tenantId, ct)).FirstOrDefault(p => p.Id == policyId)
            ?? throw new ErpException(404, ErrorCodes.NotFound, "Data access policy not found.");
        policy.RoleId = roleId; policy.MembershipId = membershipId; policy.ResourceType = resourceType.Trim(); policy.DataScope = dataScope; policy.ConditionsJson = conditionsJson ?? "{}";
        await _policies.UpdateAsync(policy, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "data-policy.update", "DataAccessPolicy", policy.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return policy;
    }

    public async Task DeleteDataAccessPolicyAsync(Guid tenantId, Guid policyId, Guid? actorUserId, CancellationToken ct = default)
    {
        var policy = (await _policies.ListByTenantAsync(tenantId, ct)).FirstOrDefault(p => p.Id == policyId)
            ?? throw new ErpException(404, ErrorCodes.NotFound, "Data access policy not found.");
        await _policies.DeleteAsync(policy, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "data-policy.delete", "DataAccessPolicy", policy.Id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public async Task<IReadOnlyList<DataAccessPolicy>> ListDataAccessPoliciesAsync(Guid tenantId, CancellationToken ct = default) => await _policies.ListByTenantAsync(tenantId, ct);

    public async Task<IReadOnlyList<string>> GetEffectivePermissionsAsync(Guid tenantId, Guid userId, Guid? membershipId, CancellationToken ct = default)
    {
        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var user = await _users.GetByIdAsync(userId, ct);
        if (user is null) return [];
        if (user.IsPlatformAdmin)
        {
            foreach (var p in await _permissions.ListAsync(ct)) permissions.Add(p.Code);
        }
        var membership = membershipId.HasValue ? await _memberships.GetByIdAsync(membershipId.Value, ct) : null;
        if (membership is null || membership.TenantId != tenantId)
            membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId, ct);
        if (membership is not null && membership.Status == Statuses.MembershipActive)
        {
            var assignments = await _assignments.ListByMembershipAsync(membership.Id, ct);
            foreach (var assignment in assignments)
            {
                var role = await _roles.GetByIdAsync(assignment.RoleId, ct);
                if (role is null) continue;
                foreach (var p in await _cache.GetOrCreateAsync(tenantId.ToString("D"), "Permissions", $"role:{role.Id:D}", token => _roles.GetPermissionsAsync(role.Id, token), new CachePolicy(60), ct))
                    permissions.Add(p.Code);
            }
        }
        return permissions.OrderBy(x => x).ToList();
    }

    public async Task<IReadOnlyList<Role>> ListRolesAsync(Guid? tenantId, CancellationToken ct = default) => await _roles.ListAsync(tenantId, ct);
    public async Task<IReadOnlyList<Permission>> GetRolePermissionsAsync(Guid tenantId, Guid roleId, CancellationToken ct = default)
    {
        var role = await _roles.GetByIdAsync(roleId, ct);
        if (role is null || (role.TenantId.HasValue && role.TenantId.Value != tenantId)) throw new ErpException(404, ErrorCodes.NotFound, "Role not found.");
        return await _roles.GetPermissionsAsync(roleId, ct);
    }

    public async Task<IReadOnlyList<Permission>> ListPermissionsAsync(CancellationToken ct = default) => await _cache.GetOrCreateAsync("platform", "Permissions", "catalog", token => _permissions.ListAsync(token), new CachePolicy(60), ct);
    public async Task<IReadOnlyList<RoleAssignment>> ListAssignmentsAsync(Guid tenantId, CancellationToken ct = default) => await _assignments.ListByTenantAsync(tenantId, ct);
    public async Task<IReadOnlyList<ApprovalLimit>> ListLimitsAsync(Guid tenantId, CancellationToken ct = default) => await _limits.ListByTenantAsync(tenantId, ct);
    public async Task<IReadOnlyList<Delegation>> ListDelegationsAsync(Guid tenantId, CancellationToken ct = default) => await _delegations.ListByTenantAsync(tenantId, ct);
}
