using System.Reflection;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class AccountService
{
    private readonly IUserRepository _users;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IInvitationRepository _invitations;
    private readonly IRoleRepository _roles;
    private readonly IRoleAssignmentRepository _assignments;
    private readonly IUserSessionRepository _sessions;
    private readonly ITenantRepository _tenants;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly IClock _clock;
    private readonly ICommunicationService _communication;
    private readonly IAuditService _audit;
    private readonly ICacheInvalidationService _cacheInvalidation;
    private readonly IUnitOfWork _uow;
    private readonly ILocalizationService _localization;
    private readonly IEmployeeAssignmentRepository _employeeAssignments;
    private readonly IPositionRepository _positions;
    private readonly IOrganizationUnitRepository _units;
    private readonly IReportingRelationshipRepository _reporting;

    public AccountService(IUserRepository users, ITenantMembershipRepository memberships, IInvitationRepository invitations,
        IRoleRepository roles, IRoleAssignmentRepository assignments, IUserSessionRepository sessions, ITenantRepository tenants,
        IPasswordHasher hasher, ITokenService tokens, IClock clock, ICommunicationService communication,
        IAuditService audit, ICacheInvalidationService cacheInvalidation, IUnitOfWork uow, ILocalizationService localization,
        IEmployeeAssignmentRepository employeeAssignments, IPositionRepository positions, IOrganizationUnitRepository units, IReportingRelationshipRepository reporting)
    {
        _users = users; _memberships = memberships; _invitations = invitations; _roles = roles; _assignments = assignments;
        _sessions = sessions; _tenants = tenants; _hasher = hasher; _tokens = tokens; _clock = clock;
        _communication = communication; _audit = audit; _cacheInvalidation = cacheInvalidation; _uow = uow; _localization = localization;
        _employeeAssignments = employeeAssignments; _positions = positions; _units = units; _reporting = reporting;
    }

    public async Task<InvitationCreated> CreateInvitationAsync(Guid tenantId, string? email, string? employeeId, Guid roleId, string dataScope, Guid? orgUnitId, string? locale, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(employeeId))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Email or employee ID is required.");
        if (!DomainConstants.DataScopes.Contains(dataScope))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid data scope.");
        var role = await _roles.GetByIdAsync(roleId, ct) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Role not found.");
        if (role.TenantId.HasValue && role.TenantId.Value != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Role belongs to another tenant.");
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        var recipient = string.IsNullOrWhiteSpace(email) ? $"{employeeId}@employees.local" : email.Trim();
        var normalized = _tokens.NormalizeEmail(recipient);
        var user = await _users.GetByNormalizedEmailAsync(normalized, ct);
        if (user is null && !string.IsNullOrWhiteSpace(employeeId)) user = await _users.GetByEmployeeIdAsync(employeeId!, ct);
        if (user is null)
        {
            user = new User
            {
                Email = recipient,
                NormalizedEmail = normalized,
                EmployeeId = employeeId,
                DisplayName = employeeId ?? recipient,
                PreferredLanguage = new LocaleFormatter().ResolveLocale(locale, null, DomainConstants.DefaultLanguage),
                Status = Statuses.UserInvited,
                PasswordHash = _hasher.Hash(_tokens.GenerateOpaqueToken(24)),
                CreatedAtUtc = _clock.UtcNow,
                UpdatedAtUtc = _clock.UtcNow
            };
            await _users.AddAsync(user, ct);
        }
        else if (!string.IsNullOrWhiteSpace(employeeId) && string.IsNullOrWhiteSpace(user.EmployeeId))
        {
            user.EmployeeId = employeeId; await _users.UpdateAsync(user, ct);
        }
        var membership = await _memberships.GetByTenantAndUserAsync(tenantId, user.Id, ct);
        if (membership is not null && membership.Status == Statuses.MembershipActive)
            throw new ErpException(409, ErrorCodes.Conflict, "User is already an active member of this tenant.");
        if (membership is null)
        {
            var currentMemberships = await _memberships.ListByTenantAsync(tenantId, ct);
            if (tenant.MaxUsers > 0 && currentMemberships.Count >= tenant.MaxUsers)
                throw new ErpException(409, ErrorCodes.PlanUserLimitExceeded, $"Tenant user limit of {tenant.MaxUsers} has been reached.");
            membership = new TenantMembership
            {
                TenantId = tenantId,
                UserId = user.Id,
                Status = Statuses.MembershipInvited,
                EmployeeReference = employeeId,
                InvitedByUserId = actorUserId,
                InvitedAtUtc = _clock.UtcNow,
                UpdatedAtUtc = _clock.UtcNow
            };
            await _memberships.AddAsync(membership, ct);
        }
        var rawToken = _tokens.GenerateOpaqueToken(32);
        var invitation = new Invitation
        {
            TenantId = tenantId,
            Email = recipient,
            EmployeeId = employeeId,
            RoleId = roleId,
            DataScope = dataScope,
            OrgUnitId = orgUnitId,
            TokenHash = _tokens.Sha256(rawToken),
            ExpiresAtUtc = _clock.UtcNow.AddDays(7),
            Status = "Pending",
            InvitedByUserId = actorUserId ?? Guid.Empty,
            CreatedAtUtc = _clock.UtcNow
        };
        await _invitations.AddAsync(invitation, ct);
        await _communication.EnqueueLocalizedAsync(tenantId, recipient, user.DisplayName, user.PreferredLanguage, "Invite",
            new Dictionary<string, string> { ["name"] = user.DisplayName, ["tenant"] = tenant?.Name ?? "ERP_net_23", ["token"] = rawToken, ["expires"] = "7 days" },
            idempotencyKey: "invite-" + invitation.Id, createdByUserId: actorUserId, priority: 8, deferSave: true, ct: ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "invitation.create", "Invitation", invitation.Id.ToString(), actorUserId: actorUserId, details: new { employeeId = employeeId is not null, emailOnly = email is not null }, ct: ct);
        return new InvitationCreated(invitation, rawToken);
    }

    public async Task<IReadOnlyList<object>> ListInvitationsAsync(Guid tenantId, CancellationToken ct = default)
    {
        var invitations = await _invitations.ListByTenantAsync(tenantId, ct);
        return invitations.OrderByDescending(i => i.CreatedAtUtc).Select(i => (object)new
        {
            i.Id,
            i.Email,
            i.EmployeeId,
            i.RoleId,
            i.DataScope,
            i.OrgUnitId,
            i.Status,
            i.ExpiresAtUtc,
            i.CreatedAtUtc,
            i.AcceptedAtUtc,
            isExpired = i.Status == "Pending" && i.ExpiresAtUtc <= _clock.UtcNow
        }).ToList();
    }

    public async Task<Invitation> CancelInvitationAsync(Guid tenantId, Guid invitationId, Guid? actorUserId, CancellationToken ct = default)
    {
        var invitation = await _invitations.GetByIdAsync(invitationId, ct);
        if (invitation is null || invitation.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Invitation not found.");
        if (invitation.Status == "Accepted") throw new ErpException(409, ErrorCodes.Conflict, "Invitation already accepted.");
        invitation.Status = "Cancelled";
        await _invitations.UpdateAsync(invitation, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "invitation.cancel", "Invitation", invitation.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return invitation;
    }

    public async Task<InvitationCreated> ResendInvitationAsync(Guid tenantId, Guid invitationId, Guid? actorUserId, CancellationToken ct = default)
    {
        var invitation = await _invitations.GetByIdAsync(invitationId, ct);
        if (invitation is null || invitation.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Invitation not found.");
        if (invitation.Status == "Accepted") throw new ErpException(409, ErrorCodes.Conflict, "Invitation already accepted.");
        var rawToken = _tokens.GenerateOpaqueToken(32);
        invitation.TokenHash = _tokens.Sha256(rawToken); invitation.ExpiresAtUtc = _clock.UtcNow.AddDays(7); invitation.Status = "Pending";
        await _invitations.UpdateAsync(invitation, ct);
        var tenant = await _tenants.GetByIdAsync(tenantId, ct);
        var locale = await ResolveInvitationLocaleAsync(invitation, ct);
        await _communication.EnqueueLocalizedAsync(tenantId, invitation.Email, invitation.Email, locale, "Invite",
            new Dictionary<string, string> { ["name"] = invitation.EmployeeId ?? invitation.Email, ["tenant"] = tenant?.Name ?? "ERP_net_23", ["token"] = rawToken, ["expires"] = "7 days" },
            idempotencyKey: "resend-invite-" + invitation.Id + "-" + _clock.UtcNow.Ticks, createdByUserId: actorUserId, priority: 8, deferSave: true, ct: ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "invitation.resend", "Invitation", invitation.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return new InvitationCreated(invitation, rawToken);
    }

    public async Task<(User User, TenantMembership Membership, Invitation Invitation)> AcceptInvitationAsync(string rawToken, string? displayName, string password, string? preferredLanguage, CancellationToken ct = default, string? phoneNumber = null)
    {
        var invitation = await _invitations.GetByTokenHashAsync(_tokens.Sha256(rawToken), ct);
        if (invitation is null) throw new ErpException(422, ErrorCodes.ValidationFailed, "Invitation token is invalid.");
        if (invitation.Status == "Accepted") throw new ErpException(409, ErrorCodes.InvitationAlreadyUsed, "Invitation already used.");
        if (invitation.ExpiresAtUtc <= _clock.UtcNow)
        {
            invitation.Status = "Expired"; await _invitations.UpdateAsync(invitation, ct); await _uow.SaveChangesAsync(ct);
            throw new ErpException(410, ErrorCodes.InvitationExpired, "Invitation expired.");
        }
        var tenant = await _tenants.GetByIdAsync(invitation.TenantId, ct);
        if (tenant is null || tenant.Status != Statuses.TenantActive)
            throw new ErpException(403, ErrorCodes.Forbidden, "Tenant is not active.");
        string? normalizedPhone = null;
        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            normalizedPhone = BangladeshPhone.Normalize(phoneNumber);
            if (normalizedPhone is null) throw new ErpException(422, ErrorCodes.ValidationFailed, "Valid Bangladesh phone number is required.");
        }
        var passwordErrors = PasswordPolicy.Validate(password);
        if (passwordErrors.Count > 0)
        {
            var localizedErrors = new List<ValidationErrorItem>();
            foreach (var error in passwordErrors)
                localizedErrors.Add(new ValidationErrorItem(error.Field, error.Code, await _localization.GetMessageAsync(invitation.TenantId, error.Code, null, null, null, ct)));
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Password does not meet policy.", localizedErrors);
        }
        var normalizedEmail = _tokens.NormalizeEmail(invitation.Email);
        var user = await _users.GetByNormalizedEmailAsync(normalizedEmail, ct);
        if (user is null && !string.IsNullOrWhiteSpace(invitation.EmployeeId)) user = await _users.GetByEmployeeIdAsync(invitation.EmployeeId!, ct);
        if (user is null)
        {
            user = new User
            {
                Email = invitation.Email,
                NormalizedEmail = normalizedEmail,
                EmployeeId = invitation.EmployeeId,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? invitation.EmployeeId ?? invitation.Email : displayName!.Trim(),
                PreferredLanguage = new LocaleFormatter().ResolveLocale(preferredLanguage, null, DomainConstants.DefaultLanguage),
                Status = Statuses.UserActive,
                PhoneNumber = normalizedPhone ?? "+8801700000000",
                PasswordHash = _hasher.Hash(password),
                CreatedAtUtc = _clock.UtcNow,
                UpdatedAtUtc = _clock.UtcNow
            };
            await _users.AddAsync(user, ct);
        }
        else
        {
            user.Status = Statuses.UserActive;
            user.PasswordHash = _hasher.Hash(password);
            if (!string.IsNullOrWhiteSpace(displayName)) user.DisplayName = displayName!.Trim();
            if (!string.IsNullOrWhiteSpace(preferredLanguage)) user.PreferredLanguage = new LocaleFormatter().ResolveLocale(preferredLanguage, user.PreferredLanguage, DomainConstants.DefaultLanguage);
            if (!string.IsNullOrWhiteSpace(invitation.EmployeeId)) user.EmployeeId = invitation.EmployeeId;
            if (normalizedPhone is not null) user.PhoneNumber = normalizedPhone;
            if (string.IsNullOrWhiteSpace(user.PhoneNumber)) user.PhoneNumber = "+8801700000000";
            user.UpdatedAtUtc = _clock.UtcNow;
            await _users.UpdateAsync(user, ct);
        }
        var membership = await _memberships.GetByTenantAndUserAsync(invitation.TenantId, user.Id, ct);
        if (membership is null)
        {
            membership = new TenantMembership { TenantId = invitation.TenantId, UserId = user.Id, Status = Statuses.MembershipActive, EmployeeReference = invitation.EmployeeId, InvitedByUserId = invitation.InvitedByUserId, InvitedAtUtc = invitation.CreatedAtUtc, JoinedAtUtc = _clock.UtcNow, UpdatedAtUtc = _clock.UtcNow };
            await _memberships.AddAsync(membership, ct);
        }
        else
        {
            membership.Status = Statuses.MembershipActive; membership.JoinedAtUtc = _clock.UtcNow; membership.UpdatedAtUtc = _clock.UtcNow;
            await _memberships.UpdateAsync(membership, ct);
        }
        if (invitation.RoleId != Guid.Empty)
        {
            var existingAssignments = await _assignments.ListByMembershipAsync(membership.Id, ct);
            if (!existingAssignments.Any(a => a.RoleId == invitation.RoleId))
                await _assignments.AddAsync(new RoleAssignment { TenantId = invitation.TenantId, MembershipId = membership.Id, RoleId = invitation.RoleId, DataScope = invitation.DataScope, OrgUnitId = invitation.OrgUnitId, CreatedAtUtc = _clock.UtcNow }, ct);
        }
        invitation.Status = "Accepted"; invitation.AcceptedAtUtc = _clock.UtcNow;
        await _invitations.UpdateAsync(invitation, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(invitation.TenantId, "Permissions", ct);
        await _audit.AppendAsync(invitation.TenantId, "invitation.accept", "User", user.Id.ToString(), actorUserId: user.Id, actorMembershipId: membership.Id, ct: ct);
        return (user, membership, invitation);
    }

    public async Task<IReadOnlyList<object>> ListUsersAsync(Guid tenantId, CancellationToken ct = default)
    {
        var memberships = await _memberships.ListByTenantAsync(tenantId, ct);
        return await EnrichUsersAsync(tenantId, memberships, ct);
    }

    public async Task<PagedResult<object>> ListUsersPagedAsync(Guid tenantId, int page, int pageSize, string? search = null, CancellationToken ct = default)
    {
        var paged = await _memberships.ListPagedByTenantAsync(tenantId, page, pageSize, search, ct);
        var result = await EnrichUsersAsync(tenantId, paged.Items, ct);
        return new PagedResult<object>(result, paged.Page, paged.PageSize, paged.TotalCount);
    }

    public async Task<PagedResult<object>> ListUsersPagedFilteredAsync(Guid tenantId, int page, int pageSize, string? search = null, string? status = null, string? roleCode = null, Guid? orgUnitId = null, string? sortBy = null, string? sortDir = null, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        var memberships = await _memberships.ListByTenantAsync(tenantId, ct);
        var tenantUsers = (await _users.ListByTenantAsync(tenantId, ct)).ToDictionary(u => u.Id);
        IEnumerable<TenantMembership> filtered = memberships;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(m => tenantUsers.TryGetValue(m.UserId, out var u) &&
                ((u.Email?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (u.DisplayName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (u.EmployeeId?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (u.PhoneNumber?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (m.EmployeeReference?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            filtered = filtered.Where(m => string.Equals(m.Status, status, StringComparison.OrdinalIgnoreCase) ||
                (tenantUsers.TryGetValue(m.UserId, out var u) && string.Equals(u.Status, status, StringComparison.OrdinalIgnoreCase)));
        }
        if (!string.IsNullOrWhiteSpace(roleCode))
        {
            var roles = await _roles.ListAsync(tenantId, ct);
            var matchingRoleIds = roles.Where(r => string.Equals(r.Code, roleCode, StringComparison.OrdinalIgnoreCase)).Select(r => r.Id).ToHashSet();
            var tenantAssignments = await _assignments.ListByTenantAsync(tenantId, ct);
            var membershipIds = tenantAssignments.Where(a => matchingRoleIds.Contains(a.RoleId)).Select(a => a.MembershipId).ToHashSet();
            filtered = filtered.Where(m => membershipIds.Contains(m.Id));
        }
        if (orgUnitId.HasValue)
        {
            var employeeAssignments = await _employeeAssignments.ListByTenantAsync(tenantId, ct);
            var refs = employeeAssignments.Where(a => a.OrganizationUnitId == orgUnitId.Value).Select(a => a.EmployeeReference).ToHashSet(StringComparer.OrdinalIgnoreCase);
            filtered = filtered.Where(m => refs.Contains(m.EmployeeReference ?? tenantUsers.GetValueOrDefault(m.UserId)?.EmployeeId ?? string.Empty));
        }
        var list = filtered.OrderByDescending(m => m.InvitedAtUtc).ToList();
        var total = list.Count;
        var enrichAllForSort = !string.IsNullOrWhiteSpace(sortBy);
        var candidateMemberships = enrichAllForSort ? list : list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var enriched = await EnrichUsersAsync(tenantId, candidateMemberships, ct);
        if (enrichAllForSort)
        {
            var property = enriched.FirstOrDefault()?.GetType().GetProperty(sortBy!.Trim(), BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property is not null)
            {
                static string SortText(object? value) => value switch
                {
                    null => string.Empty,
                    DateTime dt => dt.ToString("O"),
                    bool b => b ? "1" : "0",
                    System.Collections.IEnumerable e and not string => string.Join(",", e.Cast<object?>().Select(x => Convert.ToString(x) ?? string.Empty)),
                    _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty
                };
                var descending = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
                enriched = descending
                    ? enriched.OrderByDescending(x => SortText(property.GetValue(x)), StringComparer.OrdinalIgnoreCase).ToList()
                    : enriched.OrderBy(x => SortText(property.GetValue(x)), StringComparer.OrdinalIgnoreCase).ToList();
            }
            enriched = enriched.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        }
        return new PagedResult<object>(enriched, page, pageSize, total);
    }

    public async Task<User> UpdateOwnProfileAsync(Guid userId, string displayName, string phoneNumber, string preferredLanguage, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(phoneNumber))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Display name and phone number are required.");
        var normalizedPhone = BangladeshPhone.Normalize(phoneNumber);
        if (normalizedPhone is null) throw new ErpException(422, ErrorCodes.ValidationFailed, "Valid Bangladesh phone number is required.");
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        user.DisplayName = displayName.Trim();
        user.PhoneNumber = normalizedPhone;
        if (!string.IsNullOrWhiteSpace(preferredLanguage))
        {
            if (preferredLanguage != "en" && preferredLanguage != "bn-BD")
                throw new ErpException(422, ErrorCodes.ValidationFailed, "Unsupported language.");
            user.PreferredLanguage = preferredLanguage;
        }
        user.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "user.profile.update", "User", user.Id.ToString(), actorUserId: userId, details: new { user.DisplayName, user.PreferredLanguage }, ct: ct);
        return user;
    }

    public async Task ChangeOwnPasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        if (!_hasher.Verify(user.PasswordHash, currentPassword))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Current password is incorrect.");
        var errors = PasswordPolicy.Validate(newPassword);
        if (errors.Count > 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Password does not meet policy.");
        user.PasswordHash = _hasher.Hash(newPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _sessions.RevokeAllForUserAsync(user.Id, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "user.password.change", "User", user.Id.ToString(), actorUserId: userId, ct: ct);
    }

    private async Task<List<object>> EnrichUsersAsync(Guid tenantId, IReadOnlyList<TenantMembership> memberships, CancellationToken ct)
    {
        var result = new List<object>();
        var roles = await _roles.ListAsync(tenantId, ct);
        var positions = await _positions.ListByTenantAsync(tenantId, ct);
        var units = await _units.ListByTenantAsync(tenantId, ct);
        var assignments = await _employeeAssignments.ListByTenantAsync(tenantId, ct);
        var reporting = await _reporting.ListByTenantAsync(tenantId, ct);
        var allUsers = (await _users.ListByTenantAsync(tenantId, ct)).ToDictionary(u => u.Id);
        var assignmentsByMembership = (await _assignments.ListByTenantAsync(tenantId, ct)).GroupBy(a => a.MembershipId).ToDictionary(g => g.Key, g => g.ToList());
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var m in memberships)
        {
            if (!allUsers.TryGetValue(m.UserId, out var user)) continue;
            var roleAssignments = assignmentsByMembership.GetValueOrDefault(m.Id) ?? new List<RoleAssignment>();
            var roleCodes = roleAssignments.Select(a => roles.FirstOrDefault(r => r.Id == a.RoleId)?.Code).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!).Distinct().ToList();
            var employeeRef = m.EmployeeReference ?? user.EmployeeId;
            var empAssignments = string.IsNullOrWhiteSpace(employeeRef) ? new List<EmployeeOrganizationAssignment>() : assignments.Where(a => a.EmployeeReference == employeeRef).OrderByDescending(a => a.EffectiveFrom).ToList();
            var current = empAssignments.FirstOrDefault(a => a.EffectiveFrom <= today && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value >= today)) ?? empAssignments.FirstOrDefault();
            var unit = current is null ? null : units.FirstOrDefault(u => u.Id == current.OrganizationUnitId);
            var position = current?.PositionId is Guid pid ? positions.FirstOrDefault(p => p.Id == pid) : null;
            var managerRel = string.IsNullOrWhiteSpace(employeeRef) ? null : reporting.Where(r => r.EmployeeReference == employeeRef && r.EffectiveFrom <= today && (!r.EffectiveTo.HasValue || r.EffectiveTo.Value >= today)).OrderBy(r => r.RelationshipType == "Primary" ? 0 : 1).FirstOrDefault();
            result.Add(new
            {
                user.Id,
                user.Email,
                user.EmployeeId,
                user.PhoneNumber,
                user.DisplayName,
                UserStatus = user.Status,
                MembershipId = m.Id,
                MembershipStatus = m.Status,
                EmployeeReference = employeeRef,
                user.PreferredLanguage,
                user.MfaEnabled,
                roleCodes,
                roles = roleCodes,
                organizationUnitId = unit?.Id,
                organizationUnitCode = unit?.Code,
                organizationUnitName = unit?.Name,
                department = unit?.Name,
                positionId = position?.Id,
                positionTitle = position?.Title,
                designation = position?.Title,
                managerEmployeeReference = managerRel?.ManagerEmployeeReference,
                managerName = managerRel is null ? null : assignments.Where(a => a.EmployeeReference == managerRel.ManagerEmployeeReference).OrderByDescending(a => a.EffectiveFrom).Select(a => a.EmployeeName).FirstOrDefault() ?? managerRel.ManagerEmployeeReference,
                joiningDateUtc = m.JoinedAtUtc
            });
        }
        return result;
    }

    public async Task<User> SuspendAsync(Guid tenantId, Guid userId, Guid? actorUserId, string? reason, CancellationToken ct = default) => await TransitionAsync(tenantId, userId, Statuses.UserSuspended, Statuses.MembershipSuspended, actorUserId, "user.suspend", reason, ct);
    public async Task<User> DisableAsync(Guid tenantId, Guid userId, Guid? actorUserId, string? reason, CancellationToken ct = default) => await TransitionAsync(tenantId, userId, Statuses.UserDisabled, Statuses.MembershipDisabled, actorUserId, "user.disable", reason, ct);
    public async Task<User> TerminateAsync(Guid tenantId, Guid userId, Guid? actorUserId, string? reason, CancellationToken ct = default) => await TransitionAsync(tenantId, userId, Statuses.UserTerminated, Statuses.MembershipTerminated, actorUserId, "user.terminate", reason, ct);

    public async Task<User> ReactivateAsync(Guid tenantId, Guid userId, Guid? actorUserId, string? reason, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        var membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Membership not found.");
        if (user.Status is not (Statuses.UserSuspended or Statuses.UserDisabled)) throw new ErpException(409, ErrorCodes.Conflict, "Invalid user transition.");
        user.Status = Statuses.UserActive; user.UpdatedAtUtc = _clock.UtcNow;
        membership.Status = Statuses.MembershipActive; membership.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct); await _memberships.UpdateAsync(membership, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Permissions", ct);
        await _audit.AppendAsync(tenantId, "user.reactivate", "User", user.Id.ToString(), actorUserId: actorUserId, details: new { reason }, ct: ct);
        return user;
    }

    private async Task<User> TransitionAsync(Guid tenantId, Guid userId, string userStatus, string membershipStatus, Guid? actorUserId, string action, string? reason, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        var membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Membership not found.");
        if (userStatus == Statuses.UserSuspended && user.Status != Statuses.UserActive) throw new ErpException(409, ErrorCodes.Conflict, "Invalid user transition.");
        if (userStatus == Statuses.UserDisabled && user.Status is not (Statuses.UserActive or Statuses.UserSuspended)) throw new ErpException(409, ErrorCodes.Conflict, "Invalid user transition.");
        if (userStatus == Statuses.UserTerminated && user.Status == Statuses.UserTerminated) throw new ErpException(409, ErrorCodes.Conflict, "Invalid user transition.");
        user.Status = userStatus; user.UpdatedAtUtc = _clock.UtcNow;
        membership.Status = membershipStatus; membership.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct); await _memberships.UpdateAsync(membership, ct);
        await _sessions.RevokeAllForUserAsync(user.Id, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Permissions", ct);
        await _audit.AppendAsync(tenantId, action, "User", user.Id.ToString(), actorUserId: actorUserId, details: new { reason }, ct: ct);
        return user;
    }

    public async Task<User> UpdatePreferencesAsync(Guid userId, string language, CancellationToken ct = default)
    {
        var normalized = new LocaleFormatter().ResolveLocale(language, null, DomainConstants.DefaultLanguage);
        if (normalized != language && language != "bn-BD" && language != "en")
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Unsupported language.");
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        user.PreferredLanguage = normalized; user.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "user.preferences.update", "User", user.Id.ToString(), actorUserId: userId, details: new { language = normalized }, ct: ct);
        return user;
    }

    private async Task<string> ResolveInvitationLocaleAsync(Invitation invitation, CancellationToken ct)
    {
        var user = await _users.GetByNormalizedEmailAsync(_tokens.NormalizeEmail(invitation.Email), ct);
        if (user is null) return DomainConstants.DefaultLanguage;
        var tenant = await _tenants.GetByIdAsync(invitation.TenantId, ct);
        return new LocaleFormatter().ResolveLocale(null, user.PreferredLanguage, tenant?.DefaultLanguage);
    }
}
