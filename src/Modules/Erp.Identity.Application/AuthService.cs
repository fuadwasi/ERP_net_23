using System.Text.Json;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed record AuthTokens(string AccessToken, string RefreshToken, DateTime AccessExpiresAtUtc, DateTime RefreshExpiresAtUtc, User User, Guid? TenantId, Guid? MembershipId, Guid SessionId);
public sealed record MfaEnrollment(string Secret, string OtpauthUri, IReadOnlyList<string> RecoveryCodes);
public sealed record InvitationCreated(Invitation Invitation, string RawToken);

public sealed class AuthService
{
    private readonly IUserRepository _users;
    private readonly IUserSessionRepository _sessions;
    private readonly IPasswordRecoveryTokenRepository _recoveryTokens;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IRoleAssignmentRepository _assignments;
    private readonly ITenantRepository _tenants;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly ISecretProtector _protector;
    private readonly IClock _clock;
    private readonly ICommunicationService _communication;
    private readonly IAuditService _audit;
    private readonly ICacheInvalidationService _cacheInvalidation;
    private readonly IUnitOfWork _uow;
    private readonly ILocalizationService _localization;
    private readonly IMfaTestCodePolicy _mfaTestCode;
    private readonly IIdentityCredentialVerifier _identityCredentials;
    private readonly IPlatformMfaCodeService _platformMfaCodes;
    private readonly IPlatformLoginPolicy _loginPolicy;

    public AuthService(IUserRepository users, IUserSessionRepository sessions, IPasswordRecoveryTokenRepository recoveryTokens,
        ITenantMembershipRepository memberships, IRoleAssignmentRepository assignments, ITenantRepository tenants,
        IPasswordHasher hasher, ITokenService tokens, ISecretProtector protector, IClock clock,
        ICommunicationService communication, IAuditService audit, ICacheInvalidationService cacheInvalidation, IUnitOfWork uow,
        ILocalizationService localization, IMfaTestCodePolicy mfaTestCode, IIdentityCredentialVerifier identityCredentials,
        IPlatformMfaCodeService platformMfaCodes, IPlatformLoginPolicy loginPolicy)
    {
        _users = users; _sessions = sessions; _recoveryTokens = recoveryTokens; _memberships = memberships;
        _assignments = assignments; _tenants = tenants; _hasher = hasher; _tokens = tokens; _protector = protector;
        _clock = clock; _communication = communication; _audit = audit; _cacheInvalidation = cacheInvalidation; _uow = uow;
        _localization = localization; _mfaTestCode = mfaTestCode; _identityCredentials = identityCredentials;
        _platformMfaCodes = platformMfaCodes; _loginPolicy = loginPolicy;
    }

    public async Task<AuthTokens> LoginAsync(string identifier, string password, string? mfaCode, Guid? requestedTenantId, bool rememberMe = false, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Identifier and password are required.");
        var normalized = identifier.Contains('@') ? _tokens.NormalizeEmail(identifier) : identifier.Trim();
        var user = identifier.Contains('@')
            ? await _users.GetByNormalizedEmailAsync(normalized, ct)
            : await _users.GetByEmployeeIdAsync(identifier.Trim(), ct);
        if (user is null)
        {
            await _audit.AppendAsync(null, "auth.login.failed", "User", null, outcome: "Failure", details: new { identifier = identifier.Contains('@') ? normalized : "employee-id" }, ct: ct);
            throw new ErpException(401, ErrorCodes.Unauthenticated, "Invalid credentials.");
        }
        if (user.Status is Statuses.UserSuspended or Statuses.UserDisabled or Statuses.UserTerminated)
            throw new ErpException(403, ErrorCodes.Forbidden, "Account is not active.");
        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > _clock.UtcNow)
        {
            await _audit.AppendAsync(null, "auth.login.locked", "User", user.Id.ToString(), outcome: "Failure", actorUserId: user.Id, ct: ct);
            throw new ErpException(423, ErrorCodes.AccountLocked, "Account is locked.");
        }
        if (!await _identityCredentials.VerifyPasswordAsync(user, password, ct))
        {
            user.AccessFailedCount++;
            if (user.AccessFailedCount >= 5)
            {
                user.LockoutEndUtc = _clock.UtcNow.AddMinutes(15);
            }
            user.UpdatedAtUtc = _clock.UtcNow;
            await _users.UpdateAsync(user, ct);
            await _uow.SaveChangesAsync(ct);
            await _audit.AppendAsync(null, "auth.login.failed", "User", user.Id.ToString(), outcome: "Failure", actorUserId: user.Id, details: new { attempts = user.AccessFailedCount }, ct: ct);
            throw new ErpException(401, ErrorCodes.Unauthenticated, "Invalid credentials.");
        }
        if (user.MfaEnabled)
        {
            if (string.IsNullOrWhiteSpace(mfaCode))
                throw new ErpException(403, ErrorCodes.MfaRequired, "MFA verification is required.");
            var code = mfaCode.Trim();
            var usePlatformCodes = user.IsPlatformAdmin && await _platformMfaCodes.HasActiveCodesAsync(ct);
            var testCodeUsed = usePlatformCodes ? await _platformMfaCodes.VerifyAsync(code, ct) : _mfaTestCode.IsValidForUser(user.Email, code);
            if (!testCodeUsed && !VerifyMfaOrRecovery(user, code, ct))
            {
                await _audit.AppendAsync(null, "auth.mfa.failed", "User", user.Id.ToString(), outcome: "Failure", actorUserId: user.Id, ct: ct);
                throw new ErpException(401, ErrorCodes.Unauthenticated, "Invalid MFA code.");
            }
            if (testCodeUsed)
                await _audit.AppendAsync(null, "auth.mfa.test_code_used", "User", user.Id.ToString(), actorUserId: user.Id, details: new { context = "login" }, ct: ct);
            await _users.UpdateAsync(user, ct);
        }
        user.AccessFailedCount = 0; user.LockoutEndUtc = null; user.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        Guid? tenantId = null; Guid? membershipId = null;
        if (requestedTenantId.HasValue)
        {
            var membership = await _memberships.GetByTenantAndUserAsync(requestedTenantId.Value, user.Id, ct);
            if (membership is { Status: Statuses.MembershipActive })
            {
                tenantId = membership.TenantId; membershipId = membership.Id;
            }
        }
        var tokens = await IssueTokensAsync(user, tenantId, membershipId, rememberMe, ct);
        await _audit.AppendAsync(tenantId, "auth.login", "User", user.Id.ToString(), actorUserId: user.Id, actorMembershipId: membershipId, details: new { rememberMe }, ct: ct);
        return tokens;
    }

    public async Task<AuthTokens> RefreshAsync(string rawRefreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken)) throw new ErpException(401, ErrorCodes.Unauthenticated, "Invalid refresh token.");
        var hash = _tokens.Sha256(rawRefreshToken);
        var session = await _sessions.GetByRefreshHashAsync(hash, ct);
        if (session is null) throw new ErpException(401, ErrorCodes.Unauthenticated, "Invalid refresh token.");
        if (session.RevokedAtUtc.HasValue)
        {
            await _sessions.RevokeAllForUserAsync(session.UserId, ct);
            await _uow.SaveChangesAsync(ct);
            await _audit.AppendAsync(session.TenantId, "auth.refresh.reuse", "UserSession", session.Id.ToString(), outcome: "Failure", actorUserId: session.UserId, ct: ct);
            throw new ErpException(401, ErrorCodes.Unauthenticated, "Refresh token has been revoked.");
        }
        if (session.ExpiresAtUtc <= _clock.UtcNow)
            throw new ErpException(401, ErrorCodes.Unauthenticated, "Refresh token expired.");
        var user = await _users.GetByIdAsync(session.UserId, ct) ?? throw new ErpException(401, ErrorCodes.Unauthenticated, "User not found.");
        if (user.Status is Statuses.UserSuspended or Statuses.UserDisabled or Statuses.UserTerminated)
            throw new ErpException(403, ErrorCodes.Forbidden, "Account is not active.");
        session.RevokedAtUtc = _clock.UtcNow;
        await _sessions.UpdateAsync(session, ct);
        Guid? tenantId = session.TenantId; Guid? membershipId = null;
        if (tenantId.HasValue)
        {
            var m = await _memberships.GetByTenantAndUserAsync(tenantId.Value, user.Id, ct);
            if (m is { Status: Statuses.MembershipActive }) membershipId = m.Id; else tenantId = null;
        }
        var wasRemembered = session.ExpiresAtUtc - session.CreatedAtUtc > TimeSpan.FromDays(7);
        var tokens = await IssueTokensAsync(user, tenantId, membershipId, wasRemembered, ct);
        session.ReplacedBySessionId = tokens.SessionId;
        await _sessions.UpdateAsync(session, ct);
        await _uow.SaveChangesAsync(ct);
        return tokens;
    }

    public async Task LogoutAsync(Guid userId, Guid? sessionId, CancellationToken ct = default)
    {
        var sessions = await _sessions.ListByUserAsync(userId, ct);
        foreach (var s in sessions.Where(x => !sessionId.HasValue || x.Id == sessionId.Value))
        {
            s.RevokedAtUtc = _clock.UtcNow;
            await _sessions.UpdateAsync(s, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "auth.logout", "User", userId.ToString(), actorUserId: userId, ct: ct);
    }

    public async Task<bool> RevokeByRefreshTokenAsync(string rawRefreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken)) return false;
        var session = await _sessions.GetByRefreshHashAsync(_tokens.Sha256(rawRefreshToken), ct);
        if (session is null) return false;
        if (!session.RevokedAtUtc.HasValue)
        {
            session.RevokedAtUtc = _clock.UtcNow;
            await _sessions.UpdateAsync(session, ct);
            await _uow.SaveChangesAsync(ct);
            await _audit.AppendAsync(session.TenantId, "auth.token.revoke", "UserSession", session.Id.ToString(), actorUserId: session.UserId, ct: ct);
        }
        return true;
    }

    public async Task<IReadOnlyList<object>> ListMembershipsAsync(Guid userId, CancellationToken ct = default)
    {
        var memberships = await _memberships.ListByUserAsync(userId, ct);
        var result = new List<object>();
        foreach (var m in memberships)
        {
            var tenant = await _tenants.GetByIdAsync(m.TenantId, ct);
            if (tenant is null || tenant.Status != Statuses.TenantActive || m.Status != Statuses.MembershipActive) continue;
            var roles = await _assignments.ListByMembershipAsync(m.Id, ct);
            result.Add(new { tenantId = m.TenantId, tenantCode = tenant.Code, tenantName = tenant.Name, membershipId = m.Id, status = m.Status, roleIds = roles.Select(r => r.RoleId), dataScopes = roles.Select(r => r.DataScope) });
        }
        return result;
    }

    public async Task<AuthTokens> SelectTenantAsync(Guid userId, Guid? sessionId, Guid tenantId, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(401, ErrorCodes.Unauthenticated, "User not found.");
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        if (tenant.Status != Statuses.TenantActive) throw new ErpException(403, ErrorCodes.Forbidden, "Tenant is not active.");
        var membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId, ct);
        if (membership is null || membership.Status != Statuses.MembershipActive)
            throw new ErpException(403, ErrorCodes.Forbidden, "Active tenant membership required.");
        if (!sessionId.HasValue) throw new ErpException(401, ErrorCodes.Unauthenticated, "Session required.");
        var session = await _sessions.GetByIdAsync(sessionId.Value, ct);
        if (session is null || session.RevokedAtUtc.HasValue || session.ExpiresAtUtc <= _clock.UtcNow) throw new ErpException(401, ErrorCodes.Unauthenticated, "Session expired.");
        session.TenantId = tenantId;
        await _sessions.UpdateAsync(session, ct);
        await _uow.SaveChangesAsync(ct);
        var accessExpiry = _clock.UtcNow.AddMinutes(15);
        var jwt = _tokens.GenerateAccessToken(user, tenantId, membership.Id, session.Id, user.IsPlatformAdmin, null, accessExpiry);
        await _audit.AppendAsync(tenantId, "auth.select-tenant", "Tenant", tenantId.ToString(), actorUserId: userId, actorMembershipId: membership.Id, ct: ct);
        return new AuthTokens(jwt, string.Empty, accessExpiry, session.ExpiresAtUtc, user, tenantId, membership.Id, session.Id);
    }

    public async Task<MfaEnrollment> EnrollMfaAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        if (user.MfaEnabled) throw new ErpException(409, ErrorCodes.Conflict, "MFA is already enabled.");
        var secret = TotpHelper.GenerateSecret();
        var rawCodes = Enumerable.Range(0, 8).Select(_ => _tokens.GenerateOpaqueToken(6)).ToList();
        user.MfaSecretProtected = _protector.Protect(secret);
        user.MfaRecoveryCodesJson = JsonSerializer.Serialize(rawCodes.Select(c => _tokens.Sha256(c)));
        user.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "auth.mfa.enroll", "User", user.Id.ToString(), actorUserId: user.Id, ct: ct);
        return new MfaEnrollment(secret, $"otpauth://totp/ERP_net_23:{Uri.EscapeDataString(user.Email)}?secret={secret}&issuer=ERP_net_23", rawCodes);
    }

    public async Task<bool> VerifyMfaAsync(Guid userId, string code, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        if (string.IsNullOrWhiteSpace(user.MfaSecretProtected)) throw new ErpException(422, ErrorCodes.ValidationFailed, "MFA is not enrolled.");
        var secret = _protector.Unprotect(user.MfaSecretProtected);
        var candidate = code.Trim();
        var usePlatformCodes = user.IsPlatformAdmin && await _platformMfaCodes.HasActiveCodesAsync(ct);
        var testCodeUsed = usePlatformCodes ? await _platformMfaCodes.VerifyAsync(candidate, ct) : _mfaTestCode.IsValidForUser(user.Email, candidate);
        if (!testCodeUsed && !TotpHelper.VerifyCode(secret, candidate, _clock.UtcNow))
            throw new ErpException(401, ErrorCodes.Unauthenticated, "Invalid MFA code.");
        user.MfaEnabled = true;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        if (testCodeUsed)
            await _audit.AppendAsync(null, "auth.mfa.test_code_used", "User", user.Id.ToString(), actorUserId: user.Id, details: new { context = "verify" }, ct: ct);
        await _audit.AppendAsync(null, "auth.mfa.verify", "User", user.Id.ToString(), actorUserId: user.Id, ct: ct);
        return true;
    }

    public async Task RecoveryRequestAsync(string email, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email)) return;
        var user = await _users.GetByNormalizedEmailAsync(_tokens.NormalizeEmail(email), ct);
        if (user is null) return;
        var raw = _tokens.GenerateOpaqueToken(32);
        await _recoveryTokens.AddAsync(new PasswordRecoveryToken { UserId = user.Id, TokenHash = _tokens.Sha256(raw), ExpiresAtUtc = _clock.UtcNow.AddMinutes(30), Purpose = "PasswordRecovery", CreatedAtUtc = _clock.UtcNow }, ct);
        var memberships = await _memberships.ListByUserAsync(user.Id, ct);
        var tenantId = memberships.FirstOrDefault(m => m.Status == Statuses.MembershipActive)?.TenantId;
        var tenant = tenantId.HasValue ? await _tenants.GetByIdAsync(tenantId.Value, ct) : null;
        if (tenantId.HasValue)
        {
            await _communication.EnqueueLocalizedAsync(tenantId.Value, user.Email, user.DisplayName, user.PreferredLanguage, "PasswordRecovery",
                new Dictionary<string, string> { ["name"] = user.DisplayName, ["tenant"] = tenant?.Name ?? "ERP_net_23", ["token"] = raw, ["expires"] = "30 minutes" },
                idempotencyKey: "recovery-" + raw[..8], createdByUserId: user.Id, priority: 10, deferSave: true, ct: ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "auth.recovery.request", "User", user.Id.ToString(), actorUserId: user.Id, ct: ct);
    }

    public async Task<bool> RecoveryConfirmAsync(string token, string newPassword, CancellationToken ct = default)
    {
        var errors = PasswordPolicy.Validate(newPassword);
        if (errors.Count > 0)
        {
            var localizedErrors = new List<ValidationErrorItem>();
            foreach (var error in errors)
                localizedErrors.Add(new ValidationErrorItem(error.Field, error.Code, await _localization.GetMessageAsync(null, error.Code, null, null, null, ct)));
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Password does not meet policy.", localizedErrors);
        }
        var record = await _recoveryTokens.GetByHashAsync(_tokens.Sha256(token), ct);
        if (record is null || record.ConsumedAtUtc.HasValue || record.ExpiresAtUtc <= _clock.UtcNow)
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Recovery token is invalid or expired.");
        var user = await _users.GetByIdAsync(record.UserId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        user.PasswordHash = _hasher.Hash(newPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N"); user.UpdatedAtUtc = _clock.UtcNow;
        record.ConsumedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _recoveryTokens.UpdateAsync(record, ct);
        await _sessions.RevokeAllForUserAsync(user.Id, ct);
        await _uow.SaveChangesAsync(ct);
        var memberships = await _memberships.ListByUserAsync(user.Id, ct);
        foreach (var t in memberships.Select(m => m.TenantId).Distinct())
            await _cacheInvalidation.InvalidateTenantAsync(t, "Permissions", ct);
        await _audit.AppendAsync(null, "auth.recovery.confirm", "User", user.Id.ToString(), actorUserId: user.Id, ct: ct);
        return true;
    }

    public async Task<IReadOnlyList<UserSession>> ListSessionsAsync(Guid userId, CancellationToken ct = default)
        => (await _sessions.ListByUserAsync(userId, ct)).Where(s => !s.RevokedAtUtc.HasValue && s.ExpiresAtUtc > _clock.UtcNow).ToList();

    public async Task RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken ct = default)
    {
        var session = await _sessions.GetByIdAsync(sessionId, ct);
        if (session is null || session.UserId != userId) throw new ErpException(404, ErrorCodes.NotFound, "Session not found.");
        session.RevokedAtUtc = _clock.UtcNow;
        await _sessions.UpdateAsync(session, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(session.TenantId, "auth.session.revoke", "UserSession", session.Id.ToString(), actorUserId: userId, ct: ct);
    }

    public async Task<bool> IsSessionValidAsync(Guid sessionId, CancellationToken ct = default)
    {
        var s = await _sessions.GetByIdAsync(sessionId, ct);
        return s is not null && !s.RevokedAtUtc.HasValue && s.ExpiresAtUtc > _clock.UtcNow;
    }

    private async Task<AuthTokens> IssueTokensAsync(User user, Guid? tenantId, Guid? membershipId, bool rememberMe, CancellationToken ct)
    {
        var rawRefresh = _tokens.GenerateOpaqueToken(48);
        var expiryDays = rememberMe ? await _loginPolicy.GetRememberMeDaysAsync(ct) : 7;
        var session = new UserSession
        {
            UserId = user.Id,
            TenantId = tenantId,
            RefreshTokenHash = _tokens.Sha256(rawRefresh),
            ExpiresAtUtc = _clock.UtcNow.AddDays(expiryDays),
            CreatedAtUtc = _clock.UtcNow
        };
        await _sessions.AddAsync(session, ct);
        await _uow.SaveChangesAsync(ct);
        var accessExpiry = _clock.UtcNow.AddMinutes(15);
        var access = _tokens.GenerateAccessToken(user, tenantId, membershipId, session.Id, user.IsPlatformAdmin, null, accessExpiry);
        return new AuthTokens(access, rawRefresh, accessExpiry, session.ExpiresAtUtc, user, tenantId, membershipId, session.Id);
    }

    private bool VerifyMfaOrRecovery(User user, string code, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(user.MfaSecretProtected))
        {
            try
            {
                var secret = _protector.Unprotect(user.MfaSecretProtected);
                if (TotpHelper.VerifyCode(secret, code, _clock.UtcNow)) return true;
            }
            catch { }
        }
        List<string>? hashes;
        try { hashes = JsonSerializer.Deserialize<List<string>>(user.MfaRecoveryCodesJson); } catch { hashes = null; }
        if (hashes is not null)
        {
            var codeHash = _tokens.Sha256(code);
            if (hashes.Remove(codeHash))
            {
                user.MfaRecoveryCodesJson = JsonSerializer.Serialize(hashes);
                return true;
            }
        }
        return false;
    }
}
