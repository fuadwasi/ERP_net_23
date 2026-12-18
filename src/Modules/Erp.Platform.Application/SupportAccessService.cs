using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class SupportAccessService
{
    private readonly ISupportAccessGrantRepository _grants;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IUserRepository _users;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    public SupportAccessService(ISupportAccessGrantRepository grants, ITenantMembershipRepository memberships, IUserRepository users, IAuditService audit, IUnitOfWork uow, IClock clock)
    { _grants = grants; _memberships = memberships; _users = users; _audit = audit; _uow = uow; _clock = clock; }

    public async Task<SupportAccessGrant> RequestAsync(Guid tenantId, Guid supportEngineerUserId, Guid requestedByUserId, string purpose, IEnumerable<string> scopePermissions, DateTime? expiresAtUtc, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(purpose)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Support access purpose is required.");
        var engineer = await _users.GetByIdAsync(supportEngineerUserId, ct) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Support engineer user not found.");
        if (!engineer.IsPlatformAdmin) throw new ErpException(422, ErrorCodes.ValidationFailed, "Support engineer must be a platform support user.");
        var expiry = (expiresAtUtc ?? _clock.UtcNow.AddHours(2)).ToUniversalTime();
        if (expiry <= _clock.UtcNow) throw new ErpException(422, ErrorCodes.ValidationFailed, "Expiry must be in the future.");
        var grant = new SupportAccessGrant { TenantId = tenantId, SupportEngineerUserId = supportEngineerUserId, RequestedByUserId = requestedByUserId, Purpose = purpose.Trim(), ScopePermissionsCsv = string.Join(',', scopePermissions ?? []), StartsAtUtc = _clock.UtcNow, ExpiresAtUtc = expiry, Status = "Pending", CreatedAtUtc = _clock.UtcNow };
        await _grants.AddAsync(grant, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "support-access.request", "SupportAccessGrant", grant.Id.ToString(), details: new { supportEngineerUserId, purpose, expiry }, ct: ct);
        return grant;
    }

    public async Task<SupportAccessGrant> ApproveAsync(Guid tenantId, Guid grantId, Guid approvedByUserId, CancellationToken ct = default)
    {
        var grant = await _grants.GetByIdAsync(grantId, ct);
        if (grant is null || grant.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Support access grant not found.");
        if (grant.Status != "Pending") throw new ErpException(409, ErrorCodes.Conflict, "Grant is not pending.");
        grant.Status = "Active"; grant.ApprovedByUserId = approvedByUserId;
        await _grants.UpdateAsync(grant, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "support-access.approve", "SupportAccessGrant", grant.Id.ToString(), actorUserId: approvedByUserId, details: new { grant.ScopePermissionsCsv, grant.ExpiresAtUtc }, ct: ct);
        return grant;
    }

    public async Task<SupportAccessGrant> RevokeAsync(Guid tenantId, Guid grantId, Guid actorUserId, string reason, CancellationToken ct = default)
    {
        var grant = await _grants.GetByIdAsync(grantId, ct);
        if (grant is null || grant.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Support access grant not found.");
        grant.Status = "Revoked"; grant.RevokedAtUtc = _clock.UtcNow; grant.RevocationReason = reason;
        await _grants.UpdateAsync(grant, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "support-access.revoke", "SupportAccessGrant", grant.Id.ToString(), actorUserId: actorUserId, details: new { reason }, ct: ct);
        return grant;
    }

    public async Task<bool> ValidateActiveAsync(Guid tenantId, Guid grantId, Guid userId, string permissionCode, CancellationToken ct = default)
    {
        var grant = await _grants.GetByIdAsync(grantId, ct);
        if (grant is null || grant.TenantId != tenantId || grant.SupportEngineerUserId != userId) return false;
        if (grant.Status != "Active" || grant.RevokedAtUtc.HasValue || grant.ExpiresAtUtc <= _clock.UtcNow) return false;
        if (!string.IsNullOrWhiteSpace(grant.ScopePermissionsCsv) && !grant.ScopePermissionsCsv.Split(',').Contains(permissionCode, StringComparer.OrdinalIgnoreCase)) return false;
        return true;
    }

    public async Task<IReadOnlyList<SupportAccessGrant>> ListAsync(Guid tenantId, CancellationToken ct = default) => await _grants.ListByTenantAsync(tenantId, ct);
    public async Task<IReadOnlyList<SupportAccessGrant>> ListAllAsync(CancellationToken ct = default) => await _grants.ListAllAsync(ct);

    public async Task<SupportAccessGrant> GetAsync(Guid tenantId, Guid grantId, CancellationToken ct = default)
    {
        var grant = await _grants.GetByIdAsync(grantId, ct);
        if (grant is null || grant.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Support access grant not found.");
        return grant;
    }
}
