using System.Text.Json;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed record TenantProvisionResult(Tenant Tenant, Guid OwnerUserId, Invitation Invitation, string InvitationRawToken);

public sealed class TenantService
{
    private readonly ITenantRepository _tenants;
    private readonly ITenantDomainRepository _domains;
    private readonly ITenantSubscriptionRepository _subscriptions;
    private readonly ITenantLegalDocumentRequirementRepository _requirements;
    private readonly IPlanRepository _plans;
    private readonly IUserRepository _users;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IRoleRepository _roles;
    private readonly IRoleAssignmentRepository _assignments;
    private readonly IInvitationRepository _invitations;
    private readonly IUserSessionRepository _sessions;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly IClock _clock;
    private readonly ICommunicationService _communication;
    private readonly IAuditService _audit;
    private readonly ICacheInvalidationService _cacheInvalidation;
    private readonly IUnitOfWork _uow;
    private readonly IEmailQueueRepository _emailQueue;
    private readonly ICacheService _cache;

    public TenantService(ITenantRepository tenants, ITenantDomainRepository domains, ITenantSubscriptionRepository subscriptions,
        ITenantLegalDocumentRequirementRepository requirements, IPlanRepository plans, IUserRepository users,
        ITenantMembershipRepository memberships, IRoleRepository roles, IRoleAssignmentRepository assignments,
        IInvitationRepository invitations, IUserSessionRepository sessions, IPasswordHasher hasher, ITokenService tokens, IClock clock,
        ICommunicationService communication, IAuditService audit, ICacheInvalidationService cacheInvalidation,
        IUnitOfWork uow, IEmailQueueRepository emailQueue, ICacheService cache)
    {
        _tenants = tenants; _domains = domains; _subscriptions = subscriptions; _requirements = requirements;
        _plans = plans; _users = users; _memberships = memberships; _roles = roles; _assignments = assignments;
        _invitations = invitations; _sessions = sessions; _hasher = hasher; _tokens = tokens; _clock = clock;
        _communication = communication; _audit = audit; _cacheInvalidation = cacheInvalidation; _uow = uow; _emailQueue = emailQueue;
        _cache = cache;
    }

    public async Task<Tenant> RegisterAsync(string code, string name, string legalName, string? registrationDetails, string? domain, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            var errors = new List<object>();
            if (string.IsNullOrWhiteSpace(code)) errors.Add(new { field = "code", code = "VALIDATION_REQUIRED", message = "Tenant code is required." });
            if (string.IsNullOrWhiteSpace(name)) errors.Add(new { field = "name", code = "VALIDATION_REQUIRED", message = "Tenant name is required." });
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Tenant code and name are required.", errors);
        }
        code = code.Trim().ToUpperInvariant();
        if (await _tenants.GetByCodeAsync(code, ct) is not null)
            throw new ErpException(409, ErrorCodes.TenantCodeConflict, "Tenant code already exists.");
        if (!string.IsNullOrWhiteSpace(domain) && await _domains.GetByDomainAsync(domain.Trim().ToLowerInvariant(), ct) is not null)
            throw new ErpException(409, ErrorCodes.DomainAlreadyAssigned, "Domain is already assigned.");
        var tenant = new Tenant
        {
            Code = code,
            Name = name.Trim(),
            LegalName = string.IsNullOrWhiteSpace(legalName) ? name.Trim() : legalName.Trim(),
            RegistrationDetails = registrationDetails,
            Status = Statuses.TenantPending,
            Country = DomainConstants.DefaultCountry,
            Currency = DomainConstants.DefaultCurrency,
            TimeZone = DomainConstants.DefaultTimeZone,
            DefaultLanguage = DomainConstants.DefaultLanguage,
            SupportedLanguages = DomainConstants.SupportedLanguages,
            CreatedAtUtc = _clock.UtcNow,
            UpdatedAtUtc = _clock.UtcNow,
            ProvisioningHistoryJson = JsonSerializer.Serialize(new[] { new { at = _clock.UtcNow, status = "PendingProvisioning", actor = actorUserId } })
        };
        await _tenants.AddAsync(tenant, ct);
        if (!string.IsNullOrWhiteSpace(domain))
            await _domains.AddAsync(new TenantDomain { TenantId = tenant.Id, Domain = domain.Trim().ToLowerInvariant(), CreatedAtUtc = _clock.UtcNow }, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "tenant.register", "Tenant", tenant.Id.ToString(), details: new { tenant.Code }, actorUserId: actorUserId, ct: ct);
        await _cacheInvalidation.InvalidatePlatformAsync("Tenants", ct);
        return tenant;
    }

    public async Task<TenantProvisionResult> ProvisionAsync(Guid tenantId, string planCode, string ownerEmail, string ownerName, string? legalCategory, IEnumerable<string>? requiredDocuments, string? requestedLocale, Guid? actorUserId, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        if (tenant.Status != Statuses.TenantPending)
            throw new ErpException(409, ErrorCodes.InvalidTenantTransition, "Only pending tenants can be provisioned.");
        var plan = await _plans.GetByCodeAsync(planCode, ct) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Plan code is invalid.");
        if (!plan.IsActive) throw new ErpException(409, ErrorCodes.Conflict, "Plan is inactive.", preserveMessage: true);
        if (string.IsNullOrWhiteSpace(ownerEmail))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Owner email is required.");
        var normalizedEmail = _tokens.NormalizeEmail(ownerEmail);
        if (await _users.GetByNormalizedEmailAsync(normalizedEmail, ct) is not null)
            throw new ErpException(409, ErrorCodes.Conflict, "Owner email already exists.");
        if (!string.IsNullOrWhiteSpace(legalCategory))
        {
            var documents = (requiredDocuments ?? []).Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d.Trim()).ToList();
            if (documents.Count == 0)
                await _requirements.AddAsync(new TenantLegalDocumentRequirement { TenantId = tenant.Id, Category = legalCategory!, DocumentName = "General", IsRequired = true }, ct);
            else
                foreach (var document in documents)
                    await _requirements.AddAsync(new TenantLegalDocumentRequirement { TenantId = tenant.Id, Category = legalCategory!, DocumentName = document, IsRequired = true }, ct);
        }
        tenant.Status = Statuses.TenantActive;
        tenant.PlanCode = plan.Code;
        tenant.MaxUsers = plan.MaxUsers;
        tenant.Country = DomainConstants.DefaultCountry;
        tenant.Currency = DomainConstants.DefaultCurrency;
        tenant.TimeZone = DomainConstants.DefaultTimeZone;
        tenant.DefaultLanguage = DomainConstants.DefaultLanguage;
        tenant.SupportedLanguages = DomainConstants.SupportedLanguages;
        tenant.UpdatedAtUtc = _clock.UtcNow;
        tenant.ProvisioningHistoryJson = AppendHistory(tenant.ProvisioningHistoryJson, "Active", actorUserId, "provisioned");
        await _tenants.UpdateAsync(tenant, ct);
        await _subscriptions.AddAsync(new TenantSubscription
        {
            TenantId = tenant.Id,
            PlanCode = plan.Code,
            MaxUsers = plan.MaxUsers,
            FeaturesJson = plan.FeaturesJson,
            Status = "Active",
            EffectiveFromUtc = _clock.UtcNow,
            CreatedAtUtc = _clock.UtcNow
        }, ct);
        var owner = new User
        {
            Email = ownerEmail.Trim(),
            NormalizedEmail = normalizedEmail,
            DisplayName = string.IsNullOrWhiteSpace(ownerName) ? ownerEmail.Trim() : ownerName.Trim(),
            PreferredLanguage = new LocaleFormatter().ResolveLocale(requestedLocale, null, tenant.DefaultLanguage),
            Status = Statuses.UserInvited,
            PasswordHash = _hasher.Hash(_tokens.GenerateOpaqueToken(24)),
            CreatedAtUtc = _clock.UtcNow,
            UpdatedAtUtc = _clock.UtcNow
        };
        await _users.AddAsync(owner, ct);
        var membership = new TenantMembership { TenantId = tenant.Id, UserId = owner.Id, Status = Statuses.MembershipInvited, InvitedByUserId = actorUserId, InvitedAtUtc = _clock.UtcNow, UpdatedAtUtc = _clock.UtcNow };
        await _memberships.AddAsync(membership, ct);
        var role = await _roles.GetByCodeAsync(null, "TenantOwner", ct);
        if (role is not null)
            await _assignments.AddAsync(new RoleAssignment { TenantId = tenant.Id, MembershipId = membership.Id, RoleId = role.Id, DataScope = "AllTenant", CreatedAtUtc = _clock.UtcNow }, ct);
        var rawToken = _tokens.GenerateOpaqueToken(32);
        var invitation = new Invitation
        {
            TenantId = tenant.Id,
            Email = owner.Email,
            RoleId = role?.Id ?? Guid.Empty,
            DataScope = "AllTenant",
            TokenHash = _tokens.Sha256(rawToken),
            ExpiresAtUtc = _clock.UtcNow.AddDays(7),
            Status = "Pending",
            InvitedByUserId = actorUserId ?? Guid.Empty,
            CreatedAtUtc = _clock.UtcNow
        };
        await _invitations.AddAsync(invitation, ct);
        await _communication.EnqueueLocalizedAsync(tenant.Id, owner.Email, owner.DisplayName, owner.PreferredLanguage, "Invite",
            new Dictionary<string, string> { ["name"] = owner.DisplayName, ["tenant"] = tenant.Name, ["token"] = rawToken, ["expires"] = "7 days" },
            idempotencyKey: "provision-invite-" + invitation.Id, createdByUserId: actorUserId, priority: 9, deferSave: true, ct: ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenant.Id, "tenant.provision", "Tenant", tenant.Id.ToString(), details: new { plan = plan.Code, owner = owner.Id }, actorUserId: actorUserId, ct: ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenant.Id, "Tenants", ct);
        await _cacheInvalidation.InvalidatePlatformAsync("Tenants", ct);
        return new TenantProvisionResult(tenant, owner.Id, invitation, rawToken);
    }

    public async Task<IReadOnlyList<Plan>> ListPlansAsync(CancellationToken ct = default) => await _plans.ListAsync(ct);

    public async Task<Plan> CreatePlanAsync(string code, string name, int maxUsers, string? featuresJson, bool isActive, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Plan code and name are required.");
        if (maxUsers <= 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Max users must be greater than zero.");
        var normalized = code.Trim();
        if (await _plans.GetByCodeAsync(normalized, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Plan code already exists.");
        var plan = new Plan { Code = normalized, Name = name.Trim(), MaxUsers = maxUsers, FeaturesJson = string.IsNullOrWhiteSpace(featuresJson) ? "[]" : featuresJson, IsActive = isActive, CreatedAtUtc = _clock.UtcNow };
        await _plans.AddAsync(plan, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "plan.create", "Plan", plan.Id.ToString(), actorUserId: actorUserId, details: new { plan.Code, plan.Name, plan.MaxUsers, plan.IsActive }, ct: ct);
        return plan;
    }

    public async Task<Plan> UpdatePlanAsync(Guid id, string name, int maxUsers, string? featuresJson, bool isActive, Guid? actorUserId, CancellationToken ct = default)
    {
        var plan = await _plans.GetByIdAsync(id, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Plan not found.");
        if (string.IsNullOrWhiteSpace(name)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Plan name is required.");
        if (maxUsers <= 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Max users must be greater than zero.");
        plan.Name = name.Trim();
        plan.MaxUsers = maxUsers;
        plan.FeaturesJson = string.IsNullOrWhiteSpace(featuresJson) ? "[]" : featuresJson;
        plan.IsActive = isActive;
        await _plans.UpdateAsync(plan, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "plan.update", "Plan", plan.Id.ToString(), actorUserId: actorUserId, details: new { plan.Code, plan.Name, plan.MaxUsers, plan.IsActive }, ct: ct);
        return plan;
    }

    public async Task<Plan> SetPlanActiveAsync(Guid id, bool isActive, Guid? actorUserId, CancellationToken ct = default)
    {
        var plan = await _plans.GetByIdAsync(id, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Plan not found.");
        plan.IsActive = isActive;
        await _plans.UpdateAsync(plan, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, isActive ? "plan.activate" : "plan.deactivate", "Plan", plan.Id.ToString(), actorUserId: actorUserId, details: new { plan.Code, plan.IsActive }, ct: ct);
        return plan;
    }

    public async Task<int> CountUsersAsync(Guid tenantId, CancellationToken ct = default) => (await _memberships.ListByTenantAsync(tenantId, ct)).Count;
    public async Task<IReadOnlyList<TenantDomain>> ListDomainsAsync(Guid tenantId, CancellationToken ct = default) => await _domains.ListByTenantAsync(tenantId, ct);

    public async Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken ct = default) => await _cache.GetOrCreateAsync("platform", "Tenants", "all", _ => _tenants.ListAsync(ct), new CachePolicy(300), ct);
    public async Task<PagedResult<Tenant>> ListPagedAsync(int page, int pageSize, string? search = null, string? status = null, CancellationToken ct = default) => await _tenants.ListPagedAsync(page, pageSize, search, status, ct);

    public async Task<Tenant> GetAsync(Guid id, CancellationToken ct = default) => await _cache.GetOrCreateAsync(id.ToString("D"), "Tenants", "by-id", async token => await _tenants.GetByIdAsync(id, token) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found."), new CachePolicy(300), ct);

    public async Task<Tenant> GetCurrentProfileAsync(Guid tenantId, CancellationToken ct = default) => await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");

    public async Task<Tenant> UpdateCurrentProfileAsync(Guid tenantId, string name, string legalName, string? registrationDetails, string defaultLanguage, string timeZone, Guid? actorUserId, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(legalName)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Tenant name and legal name are required.");
        var lang = new LocaleFormatter().ResolveLocale(defaultLanguage, null, tenant.DefaultLanguage);
        if (!string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase) && !string.Equals(lang, "bn-BD", StringComparison.OrdinalIgnoreCase))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Unsupported default language.");
        if (string.IsNullOrWhiteSpace(timeZone) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid timezone.");
        tenant.Name = name.Trim(); tenant.LegalName = legalName.Trim(); tenant.RegistrationDetails = registrationDetails?.Trim();
        tenant.DefaultLanguage = lang; tenant.TimeZone = timeZone.Trim(); tenant.UpdatedAtUtc = _clock.UtcNow;
        await _tenants.UpdateAsync(tenant, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Tenants", ct);
        await _audit.AppendAsync(tenantId, "tenant.profile.update", "Tenant", tenantId.ToString(), actorUserId: actorUserId, details: new { tenant.Name, tenant.LegalName, tenant.DefaultLanguage, tenant.TimeZone }, ct: ct);
        return tenant;
    }

    public async Task<IReadOnlyList<TenantLegalDocumentRequirement>> ListLegalDocumentRequirementsAsync(Guid tenantId, CancellationToken ct = default) => await _requirements.ListByTenantAsync(tenantId, ct);

    public async Task<TenantLegalDocumentRequirement> AddLegalDocumentRequirementAsync(Guid tenantId, string category, string documentName, bool isRequired, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(documentName)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Category and document name are required.");
        var requirement = new TenantLegalDocumentRequirement { TenantId = tenantId, Category = category.Trim(), DocumentName = documentName.Trim(), IsRequired = isRequired };
        await _requirements.AddAsync(requirement, ct);
        await _uow.SaveChangesAsync(ct);
        return requirement;
    }

    public async Task<TenantLegalDocumentRequirement> UpdateLegalDocumentRequirementAsync(Guid tenantId, Guid id, string category, string documentName, bool isRequired, CancellationToken ct = default)
    {
        var requirement = await _requirements.GetByIdAsync(tenantId, id, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Legal document requirement not found.");
        if (string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(documentName)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Category and document name are required.");
        requirement.Category = category.Trim(); requirement.DocumentName = documentName.Trim(); requirement.IsRequired = isRequired;
        await _requirements.UpdateAsync(requirement, ct);
        await _uow.SaveChangesAsync(ct);
        return requirement;
    }

    public async Task DeleteLegalDocumentRequirementAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        var requirement = await _requirements.GetByIdAsync(tenantId, id, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Legal document requirement not found.");
        await _requirements.DeleteAsync(requirement, ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<TenantDomain> AddDomainAsync(Guid tenantId, string domain, Guid? actorUserId, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        domain = domain.Trim().ToLowerInvariant();
        if (await _domains.GetByDomainAsync(domain, ct) is not null)
            throw new ErpException(409, ErrorCodes.DomainAlreadyAssigned, "Domain is already assigned.");
        var entity = new TenantDomain { TenantId = tenantId, Domain = domain, CreatedAtUtc = _clock.UtcNow };
        await _domains.AddAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "tenant.domain.add", "TenantDomain", entity.Id.ToString(), details: new { domain }, actorUserId: actorUserId, ct: ct);
        return entity;
    }

    public async Task<Tenant> SuspendAsync(Guid tenantId, Guid? actorUserId, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        if (tenant.Status != Statuses.TenantActive) throw new ErpException(409, ErrorCodes.InvalidTenantTransition, "Only active tenants can be suspended.");
        tenant.Status = Statuses.TenantSuspended; tenant.UpdatedAtUtc = _clock.UtcNow;
        tenant.ProvisioningHistoryJson = AppendHistory(tenant.ProvisioningHistoryJson, tenant.Status, actorUserId, "suspended");
        await _tenants.UpdateAsync(tenant, ct);
        var memberships = await _memberships.ListByTenantAsync(tenantId, ct);
        foreach (var m in memberships)
        {
            m.Status = Statuses.MembershipSuspended; m.UpdatedAtUtc = _clock.UtcNow; await _memberships.UpdateAsync(m, ct);
            await RevokeSessionsAsync(m.UserId, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Tenants", ct);
        await _cacheInvalidation.InvalidatePlatformAsync("Tenants", ct);
        await _audit.AppendAsync(tenantId, "tenant.suspend", "Tenant", tenantId.ToString(), actorUserId: actorUserId, ct: ct);
        return tenant;
    }

    public async Task<Tenant> ReactivateAsync(Guid tenantId, Guid? actorUserId, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        if (tenant.Status != Statuses.TenantSuspended) throw new ErpException(409, ErrorCodes.InvalidTenantTransition, "Only suspended tenants can be reactivated.");
        tenant.Status = Statuses.TenantActive; tenant.UpdatedAtUtc = _clock.UtcNow;
        tenant.ProvisioningHistoryJson = AppendHistory(tenant.ProvisioningHistoryJson, tenant.Status, actorUserId, "reactivated");
        await _tenants.UpdateAsync(tenant, ct);
        var memberships = await _memberships.ListByTenantAsync(tenantId, ct);
        foreach (var m in memberships.Where(x => x.Status == Statuses.MembershipSuspended))
        {
            m.Status = Statuses.MembershipActive; m.UpdatedAtUtc = _clock.UtcNow; await _memberships.UpdateAsync(m, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Tenants", ct);
        await _cacheInvalidation.InvalidatePlatformAsync("Tenants", ct);
        await _audit.AppendAsync(tenantId, "tenant.reactivate", "Tenant", tenantId.ToString(), actorUserId: actorUserId, ct: ct);
        return tenant;
    }

    public async Task<Tenant> RetireAsync(Guid tenantId, Guid? actorUserId, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        if (tenant.Status is not (Statuses.TenantActive or Statuses.TenantSuspended)) throw new ErpException(409, ErrorCodes.InvalidTenantTransition, "Tenant cannot be retired from this state.");
        tenant.Status = Statuses.TenantRetired; tenant.UpdatedAtUtc = _clock.UtcNow;
        tenant.ProvisioningHistoryJson = AppendHistory(tenant.ProvisioningHistoryJson, tenant.Status, actorUserId, "retired");
        await _tenants.UpdateAsync(tenant, ct);
        var memberships = await _memberships.ListByTenantAsync(tenantId, ct);
        foreach (var m in memberships)
        {
            m.Status = Statuses.MembershipTerminated; m.UpdatedAtUtc = _clock.UtcNow; await _memberships.UpdateAsync(m, ct);
            await RevokeSessionsAsync(m.UserId, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidation.InvalidateTenantAsync(tenantId, "Tenants", ct);
        await _cacheInvalidation.InvalidatePlatformAsync("Tenants", ct);
        await _audit.AppendAsync(tenantId, "tenant.retire", "Tenant", tenantId.ToString(), actorUserId: actorUserId, ct: ct);
        return tenant;
    }

    public async Task<object> GetUsageAsync(Guid tenantId, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        var memberships = await _memberships.ListByTenantAsync(tenantId, ct);
        var subscription = await _subscriptions.GetByTenantAsync(tenantId, ct);
        return new
        {
            tenantId = tenant.Id,
            tenantCode = tenant.Code,
            planCode = subscription?.PlanCode ?? tenant.PlanCode,
            plan = subscription?.PlanCode ?? tenant.PlanCode,
            maxUsers = tenant.MaxUsers,
            currentUsers = memberships.Count,
            limits = new { maxUsers = tenant.MaxUsers },
            features = subscription?.FeaturesJson ?? "[]",
            currency = tenant.Currency,
            timeZone = tenant.TimeZone,
            defaultLanguage = tenant.DefaultLanguage,
            supportedLanguages = tenant.SupportedLanguages
        };
    }

    public async Task<bool> HasEntitlementAsync(Guid tenantId, string featureKey, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct);
        if (tenant is null) return false;
        var sub = await _subscriptions.GetByTenantAsync(tenantId, ct);
        return (sub?.FeaturesJson ?? "[]").Contains(featureKey, StringComparison.OrdinalIgnoreCase);
    }

    private async Task RevokeSessionsAsync(Guid userId, CancellationToken ct)
    {
        var sessions = await _sessions.ListByUserAsync(userId, ct);
        foreach (var s in sessions) { s.RevokedAtUtc = _clock.UtcNow; await _sessions.UpdateAsync(s, ct); }
    }
    private static string AppendHistory(string json, string status, Guid? actor, string action)
    {
        List<Dictionary<string, object?>> list;
        try { list = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json) ?? []; } catch { list = []; }
        list.Add(new Dictionary<string, object?> { ["at"] = DateTime.UtcNow, ["status"] = status, ["actor"] = actor, ["action"] = action });
        return JsonSerializer.Serialize(list);
    }
}
