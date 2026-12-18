using System.Text.RegularExpressions;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class PlatformAdministrationService
{
    private readonly ITenantContext _tc;
    private readonly IUserRepository _users;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IAddressRepository _addresses;
    private readonly ICountryRepository _countries;
    private readonly IStateProvinceRepository _states;
    private readonly ILanguagePackRepository _languages;
    private readonly IEventLogRepository _events;
    private readonly IPlatformMfaCodeRepository _mfaCodes;
    private readonly ITenantDomainRepository _domains;
    private readonly ITenantRepository _tenants;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;
    private readonly IClock _clock;

    public PlatformAdministrationService(ITenantContext tc, IUserRepository users, ITenantMembershipRepository memberships,
        IAddressRepository addresses, ICountryRepository countries, IStateProvinceRepository states, ILanguagePackRepository languages,
        IEventLogRepository events, IPlatformMfaCodeRepository mfaCodes, ITenantDomainRepository domains, ITenantRepository tenants,
        IPasswordHasher hasher, ITokenService tokens, IUnitOfWork uow, IAuditService audit, IClock clock)
    {
        _tc = tc; _users = users; _memberships = memberships; _addresses = addresses; _countries = countries; _states = states;
        _languages = languages; _events = events; _mfaCodes = mfaCodes; _domains = domains; _tenants = tenants;
        _hasher = hasher; _tokens = tokens; _uow = uow; _audit = audit; _clock = clock;
    }

    public async Task<IReadOnlyList<Country>> ListCountriesAsync(CancellationToken ct = default) => await _countries.ListAsync(ct);
    public async Task<IReadOnlyList<StateProvince>> ListStatesAsync(Guid countryId, CancellationToken ct = default) => await _states.ListByCountryAsync(countryId, ct);
    public async Task<IReadOnlyList<LanguagePack>> ListLanguagesAsync(CancellationToken ct = default) => await _languages.ListAsync(ct);

    public async Task<LanguagePack> AddLanguageAsync(string code, string name, string? nativeName, bool isRtl, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Language code and name are required.");
        code = code.Trim();
        if (!Regex.IsMatch(code, "^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})?$")) throw new ErpException(422, ErrorCodes.ValidationFailed, "Language code is invalid.");
        if (await _languages.GetByCodeAsync(code, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Language pack already exists.");
        var pack = new LanguagePack { Code = code, Name = name.Trim(), NativeName = string.IsNullOrWhiteSpace(nativeName) ? name.Trim() : nativeName!.Trim(), IsActive = true, IsRtl = isRtl, CreatedAtUtc = _clock.UtcNow };
        await _languages.AddAsync(pack, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "localization.language.add", "LanguagePack", pack.Id.ToString(), actorUserId: actorUserId, details: new { pack.Code, pack.Name }, ct: ct);
        return pack;
    }

    public async Task<Address> SaveAddressAsync(Guid? tenantId, Guid? ownerId, string ownerType, Guid? id, string label, string recipientName, string phoneNumber,
        string line1, string? line2, string city, Guid? countryId, Guid? stateProvinceId, string? postalCode, bool isDefault, Guid? actorUserId, CancellationToken ct = default)
    {
        ownerType = string.IsNullOrWhiteSpace(ownerType) ? "User" : ownerType.Trim();
        if (string.IsNullOrWhiteSpace(recipientName) || string.IsNullOrWhiteSpace(phoneNumber) || string.IsNullOrWhiteSpace(line1) || string.IsNullOrWhiteSpace(city))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Recipient name, phone, address line and city are required.");
        ownerId ??= actorUserId ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Owner is required.");
        Address? entity;
        var isNew = !id.HasValue;
        if (id.HasValue)
        {
            entity = await _addresses.GetByIdAsync(id.Value, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Address not found.");
            if (entity.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Address belongs to another scope.");
            entity.UpdatedAtUtc = _clock.UtcNow;
        }
        else
        {
            entity = new Address { TenantId = tenantId, OwnerType = ownerType, OwnerId = ownerId.Value, CreatedAtUtc = _clock.UtcNow };
        }
        entity.OwnerType = ownerType; entity.OwnerId = ownerId.Value; entity.Label = string.IsNullOrWhiteSpace(label) ? "Primary" : label.Trim();
        entity.RecipientName = recipientName.Trim(); entity.PhoneNumber = phoneNumber.Trim(); entity.Line1 = line1.Trim(); entity.Line2 = line2?.Trim();
        entity.City = city.Trim(); entity.CountryId = countryId; entity.StateProvinceId = stateProvinceId; entity.PostalCode = postalCode?.Trim();
        entity.IsDefault = isDefault;
        if (isNew) await _addresses.AddAsync(entity, ct); else await _addresses.UpdateAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "address.save", "Address", entity.Id.ToString(), actorUserId: actorUserId, details: new { ownerType, ownerId, entity.City, entity.IsDefault }, ct: ct);
        return entity;
    }

    public async Task<Address?> GetAddressAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        var entity = await _addresses.GetByIdAsync(id, ct);
        return entity is not null && entity.TenantId == tenantId ? entity : null;
    }

    public async Task DeleteAddressAsync(Guid? tenantId, Guid id, Guid? actorUserId, CancellationToken ct = default)
    {
        var entity = await _addresses.GetByIdAsync(id, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Address not found.");
        if (entity.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Address belongs to another scope.");
        await _addresses.DeleteAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "address.delete", "Address", id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public Task<IReadOnlyList<Address>> ListAddressesAsync(Guid? tenantId, string ownerType, Guid ownerId, CancellationToken ct = default) => _addresses.ListAsync(tenantId, ownerType, ownerId, ct);
    public Task<IReadOnlyList<Address>> ListTenantAddressesAsync(Guid tenantId, CancellationToken ct = default) => _addresses.ListByTenantAsync(tenantId, ct);
    public async Task DeleteAddressAnyAsync(Guid id, Guid? actorUserId, CancellationToken ct = default)
    {
        var entity = await _addresses.GetByIdAsync(id, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Address not found.");
        await DeleteAddressAsync(entity.TenantId, id, actorUserId, ct);
    }

    public async Task<EventLog> WriteEventLogAsync(Guid? tenantId, string severity, string source, string eventType, string message, object? details = null, string? correlationId = null, Guid? userId = null, CancellationToken ct = default)
    {
        var log = new EventLog
        {
            TenantId = tenantId,
            Severity = string.IsNullOrWhiteSpace(severity) ? "Info" : severity,
            Source = string.IsNullOrWhiteSpace(source) ? "api" : source,
            EventType = eventType.Length > 128 ? eventType[..128] : eventType,
            Message = message.Length > 1024 ? message[..1024] : message,
            DetailsJson = System.Text.Json.JsonSerializer.Serialize(details ?? new { }),
            CorrelationId = correlationId,
            UserId = userId,
            IpAddress = _tc.IpAddress,
            OccurredAtUtc = _clock.UtcNow
        };
        await _events.AddAsync(log, ct);
        await _uow.SaveChangesAsync(ct);
        return log;
    }

    public async Task<IReadOnlyList<EventLog>> ListEventLogsAsync(bool platformView, int limit = 500, CancellationToken ct = default)
        => await _events.ListAsync(_tc.TenantId, platformView, limit, ct);
    public async Task<PagedResult<EventLog>> ListEventLogsPagedAsync(bool platformView, int page, int pageSize, string? severity = null, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default)
        => await _events.ListPagedAsync(_tc.TenantId, platformView, page, pageSize, severity, fromUtc, toUtc, ct);
    public async Task<EventLog?> GetEventLogAsync(Guid id, bool platformView, CancellationToken ct = default)
    {
        var log = await _events.GetByIdAsync(id, ct);
        if (log is null) return null;
        if (!platformView && log.TenantId != _tc.TenantId) return null;
        return log;
    }

    public async Task<IReadOnlyList<object>> ListMfaCodesAsync(CancellationToken ct = default)
    {
        var codes = await _mfaCodes.ListAsync(ct);
        return codes.Select(c => (object)new { c.Id, c.Label, c.CreatedAtUtc }).ToList();
    }

    public async Task<object> AddMfaCodeAsync(string code, string label, Guid? actorUserId, CancellationToken ct = default)
    {
        code = (code ?? string.Empty).Trim();
        if (!Regex.IsMatch(code, "^[0-9]{6}$")) throw new ErpException(422, ErrorCodes.ValidationFailed, "MFA code must be exactly 6 digits.");
        if (await _mfaCodes.CountActiveAsync(ct) >= 50) throw new ErpException(422, ErrorCodes.ValidationFailed, "Too many active MFA codes.");
        var hash = _tokens.Sha256(code);
        var existing = await _mfaCodes.ListAsync(ct);
        if (existing.Any(c => c.CodeHash == hash)) throw new ErpException(409, ErrorCodes.Conflict, "MFA code already exists.");
        var entity = new PlatformMfaCode { CodeHash = hash, Label = string.IsNullOrWhiteSpace(label) ? "Platform admin code" : label.Trim(), IsActive = true, CreatedByUserId = actorUserId, CreatedAtUtc = _clock.UtcNow };
        await _mfaCodes.AddAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "platform.mfa_code.add", "PlatformMfaCode", entity.Id.ToString(), actorUserId: actorUserId, details: new { entity.Label }, ct: ct);
        return new { entity.Id, entity.Label, entity.CreatedAtUtc };
    }

    public async Task RemoveMfaCodeAsync(Guid id, Guid? actorUserId, CancellationToken ct = default)
    {
        var entity = await _mfaCodes.GetByIdAsync(id, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "MFA code not found.");
        if (await _mfaCodes.CountActiveAsync(ct) <= 1) throw new ErpException(409, ErrorCodes.Conflict, "At least one MFA login code must remain active.", preserveMessage: true);
        await _mfaCodes.DeleteAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "platform.mfa_code.remove", "PlatformMfaCode", id.ToString(), actorUserId: actorUserId, details: new { entity.Label }, ct: ct);
    }

    public async Task<User> AdminUpdateUserAsync(Guid? tenantId, Guid userId, string displayName, string email, string? phoneNumber, string? employeeId, string? preferredLanguage, string? status, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(email))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Display name and email are required.");
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Phone number is required.");
        var normalizedPhone = BangladeshPhone.Normalize(phoneNumber);
        if (normalizedPhone is null) throw new ErpException(422, ErrorCodes.ValidationFailed, "Valid Bangladesh phone number is required.");
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        if (tenantId.HasValue && await _memberships.GetByTenantAndUserAsync(tenantId.Value, userId, ct) is null)
            throw new ErpException(404, ErrorCodes.NotFound, "User is not a member of this tenant.");
        var normalized = _tokens.NormalizeEmail(email);
        var existingEmail = await _users.GetByNormalizedEmailAsync(normalized, ct);
        if (existingEmail is not null && existingEmail.Id != userId) throw new ErpException(409, ErrorCodes.Conflict, "Email is already in use.");
        if (!string.IsNullOrWhiteSpace(employeeId))
        {
            var existingEmployee = await _users.GetByEmployeeIdAsync(employeeId.Trim(), ct);
            if (existingEmployee is not null && existingEmployee.Id != userId) throw new ErpException(409, ErrorCodes.Conflict, "Employee ID is already in use.");
        }
        user.DisplayName = displayName.Trim();
        user.Email = email.Trim(); user.NormalizedEmail = normalized;
        user.PhoneNumber = normalizedPhone;
        user.EmployeeId = string.IsNullOrWhiteSpace(employeeId) ? user.EmployeeId : employeeId.Trim();
        if (!string.IsNullOrWhiteSpace(preferredLanguage)) user.PreferredLanguage = preferredLanguage.Trim();
        if (!string.IsNullOrWhiteSpace(status) && tenantId == null && _tc.IsPlatformAdmin) user.Status = status.Trim();
        user.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "user.admin.update", "User", user.Id.ToString(), actorUserId: actorUserId, details: new { user.Email, user.DisplayName }, ct: ct);
        return user;
    }

    public async Task<User> AdminResetPasswordAsync(Guid? tenantId, Guid userId, string newPassword, Guid? actorUserId, CancellationToken ct = default)
    {
        var errors = PasswordPolicy.Validate(newPassword);
        if (errors.Count > 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Password does not meet policy.");
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        if (tenantId.HasValue && await _memberships.GetByTenantAndUserAsync(tenantId.Value, userId, ct) is null)
            throw new ErpException(404, ErrorCodes.NotFound, "User is not a member of this tenant.");
        user.PasswordHash = _hasher.Hash(newPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "user.admin.reset_password", "User", user.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return user;
    }

    public async Task<User> AdminSetMfaAsync(Guid? tenantId, Guid userId, bool enabled, Guid? actorUserId, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        if (tenantId.HasValue && await _memberships.GetByTenantAndUserAsync(tenantId.Value, userId, ct) is null)
            throw new ErpException(404, ErrorCodes.NotFound, "User is not a member of this tenant.");
        user.MfaEnabled = enabled;
        if (!enabled) { user.MfaSecretProtected = null; user.MfaRecoveryCodesJson = "[]"; }
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAtUtc = _clock.UtcNow;
        await _users.UpdateAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, enabled ? "user.admin.mfa_enable" : "user.admin.mfa_disable", "User", user.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return user;
    }

    public async Task<Tenant?> GetTenantDetailAsync(Guid tenantId, CancellationToken ct = default) => await _tenants.GetByIdAsync(tenantId, ct);

    public async Task DeleteDomainAsync(Guid tenantId, Guid domainId, Guid? actorUserId, CancellationToken ct = default)
    {
        var domain = await _domains.GetByIdAsync(domainId, ct);
        if (domain is null || domain.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Domain not found.");
        await _domains.DeleteAsync(domain, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "tenant.domain.remove", "TenantDomain", domainId.ToString(), actorUserId: actorUserId, details: new { domain.Domain }, ct: ct);
    }
}

public sealed class LocalizationAdminService
{
    private readonly ILocalizationResourceRepository _resources;
    private readonly ILanguagePackRepository _languages;
    private readonly ILocalizationXmlStore _xml;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IAuditService _audit;
    private readonly ICacheInvalidationService _invalidation;
    private readonly ITenantContext _tc;

    public LocalizationAdminService(ILocalizationResourceRepository resources, ILanguagePackRepository languages, ILocalizationXmlStore xml,
        IUnitOfWork uow, IClock clock, IAuditService audit, ICacheInvalidationService invalidation, ITenantContext tc)
    {
        _resources = resources; _languages = languages; _xml = xml; _uow = uow; _clock = clock; _audit = audit; _invalidation = invalidation; _tc = tc;
    }

    public async Task<object> GetMatrixAsync(Guid? tenantId, CancellationToken ct = default)
    {
        var packs = await _languages.ListAsync(ct);
        var resources = await _resources.ListAsync(null, null, tenantId, ct);
        var latest = resources.GroupBy(r => new { r.Module, r.ResourceKey })
            .Select(g => g.OrderByDescending(r => r.Version).ThenByDescending(r => r.UpdatedAtUtc).First())
            .OrderBy(r => r.Module).ThenBy(r => r.ResourceKey)
            .ToList();
        var keys = latest.Select(r => new { module = r.Module, key = r.ResourceKey }).Distinct().OrderBy(x => x.module).ThenBy(x => x.key).ToList();
        var rows = new List<object>();
        foreach (var k in keys)
        {
            var values = new Dictionary<string, object>();
            foreach (var pack in packs)
            {
                var res = latest.FirstOrDefault(r => r.Module == k.module && r.ResourceKey == k.key && r.Locale == pack.Code);
                values[pack.Code] = new { id = res?.Id, text = res?.Text ?? string.Empty, status = res?.Status ?? "Missing", version = res?.Version ?? 0 };
            }
            rows.Add(new { module = k.module, key = k.key, locales = values });
        }
        return new { languages = packs.Select(p => new { p.Id, p.Code, p.Name, p.NativeName, p.IsActive, p.IsRtl }), rows };
    }

    public async Task<LocalizationResource> SaveCellAsync(Guid? tenantId, string module, string key, string locale, string text, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(locale)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Key and locale are required.");
        module = string.IsNullOrWhiteSpace(module) ? "Core" : module.Trim();
        locale = locale.Trim();
        var pack = await _languages.GetByCodeAsync(locale, ct) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Language pack does not exist.");
        var list = await _resources.ListAsync(module, locale, tenantId, ct);
        var existing = list.Where(r => r.ResourceKey == key).OrderByDescending(r => r.Version).FirstOrDefault();
        LocalizationResource resource;
        if (existing is not null)
        {
            existing.Text = text ?? string.Empty;
            existing.Status = "Published";
            existing.PublishedAtUtc = _clock.UtcNow;
            existing.UpdatedByUserId = actorUserId;
            existing.UpdatedAtUtc = _clock.UtcNow;
            await _resources.UpdateAsync(existing, ct);
            resource = existing;
        }
        else
        {
            var next = (list.Where(r => r.ResourceKey == key).Max(r => (int?)r.Version) ?? 0) + 1;
            resource = new LocalizationResource
            {
                TenantId = tenantId,
                Module = module,
                ResourceKey = key.Trim(),
                Locale = pack.Code,
                Version = next,
                Text = text ?? string.Empty,
                Status = "Published",
                PublishedAtUtc = _clock.UtcNow,
                UpdatedByUserId = actorUserId,
                CreatedAtUtc = _clock.UtcNow,
                UpdatedAtUtc = _clock.UtcNow
            };
            await _resources.AddAsync(resource, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _xml.UpsertAsync(pack.Code, module, resource.ResourceKey, resource.Text, tenantId, ct);
        if (tenantId.HasValue) await _invalidation.InvalidateTenantAsync(tenantId.Value, "Localization", ct); else await _invalidation.InvalidatePlatformAsync("Localization", ct);
        await _audit.AppendAsync(tenantId, "localization.resource.update", "LocalizationResource", resource.Id.ToString(), actorUserId: actorUserId, details: new { module, key = resource.ResourceKey, locale = pack.Code }, ct: ct);
        return resource;
    }
}
