using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed record StatutoryCalendarResolution(Guid CalendarId, int Version, DateOnly AsOfDate, string Jurisdiction, string Locale, IReadOnlyList<StatutoryHoliday> Holidays);
public sealed record TenantDataExportResult(ExportRequest Export, string RawDownloadToken);
public sealed record TenantExportDownload(byte[] Content, string Format, string FileName);

public sealed class LegalService : ILegalRuleProvider, IStatutoryCalendarProvider, IStatutoryTemplateProvider, ILegalMinimumPolicyValidator
{
    private readonly ILegalRepository _legal;
    private readonly IAuditService _audit;
    private readonly ICacheService _cache;
    private readonly ICacheInvalidationService _invalidation;
    private readonly ILocaleFormatter _formatter;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public LegalService(ILegalRepository legal, IAuditService audit, ICacheService cache, ICacheInvalidationService invalidation, ILocaleFormatter formatter, IUnitOfWork uow, IClock clock)
    { _legal = legal; _audit = audit; _cache = cache; _invalidation = invalidation; _formatter = formatter; _uow = uow; _clock = clock; }

    public async Task<IReadOnlyList<BangladeshLegalRuleSet>> ListRuleSetsAsync(Guid? tenantId, CancellationToken ct = default) => await _legal.ListRuleSetsAsync(tenantId, ct);

    public async Task<BangladeshLegalRuleSet> CreateRuleSetAsync(Guid? tenantId, string code, string jurisdiction, string legalSourceTitle, string name, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(legalSourceTitle)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Rule code and legal source title are required.");
        if (await _legal.GetRuleSetByCodeAsync(tenantId, code, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Rule set code already exists.");
        var set = new BangladeshLegalRuleSet { TenantId = tenantId, Code = code.Trim(), Jurisdiction = string.IsNullOrWhiteSpace(jurisdiction) ? DomainConstants.DefaultCountry : jurisdiction, LegalSourceTitle = legalSourceTitle.Trim(), Name = string.IsNullOrWhiteSpace(name) ? code : name.Trim(), Status = "Active", CreatedAtUtc = _clock.UtcNow };
        await _legal.AddRuleSetAsync(set, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "legal.ruleset.create", "BangladeshLegalRuleSet", set.Id.ToString(), actorUserId: actorUserId, details: new { code, jurisdiction }, ct: ct);
        return set;
    }

    public async Task<BangladeshLegalRuleVersion> CreateVersionAsync(Guid? tenantId, Guid ruleSetId, int version, DateOnly effectiveFrom, DateOnly? effectiveTo, string parametersJson, string labelsJson, string? status, Guid? createdByUserId, CancellationToken ct = default)
    {
        var set = await _legal.GetRuleSetByIdAsync(ruleSetId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Rule set not found.");
        if (set.TenantId.HasValue && set.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Rule set belongs to another tenant.");
        if (effectiveTo.HasValue && effectiveTo.Value < effectiveFrom) throw new ErpException(422, ErrorCodes.InvalidEffectiveRange, "Effective end cannot be before start.");
        try { JsonDocument.Parse(parametersJson); JsonDocument.Parse(labelsJson); } catch { throw new ErpException(422, ErrorCodes.ValidationFailed, "Parameters and labels must be valid JSON."); }
        var versions = await _legal.ListVersionsAsync(ruleSetId, tenantId, ct);
        if (versions.Any(v => v.Version == version)) throw new ErpException(409, ErrorCodes.Conflict, "Rule version already exists.");
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? Statuses.LegalDraft : status!;
        if (normalizedStatus is not (Statuses.LegalDraft or Statuses.LegalPendingReview)) throw new ErpException(422, ErrorCodes.ValidationFailed, "New versions start as Draft or PendingLegalReview.");
        var entity = new BangladeshLegalRuleVersion
        {
            TenantId = tenantId,
            RuleSetId = ruleSetId,
            Version = version,
            EffectiveFrom = effectiveFrom,
            EffectiveTo = effectiveTo,
            Status = normalizedStatus,
            ParametersJson = parametersJson,
            LabelsJson = labelsJson,
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = _clock.UtcNow
        };
        await _legal.AddVersionAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "legal.version.create", "BangladeshLegalRuleVersion", entity.Id.ToString(), actorUserId: createdByUserId, details: new { set.Code, version, effectiveFrom, status = normalizedStatus }, ct: ct);
        return entity;
    }

    public async Task<BangladeshLegalRuleVersion> ApproveVersionAsync(Guid? tenantId, Guid versionId, string legalReviewReference, Guid? approvedByUserId, CancellationToken ct = default)
    {
        var version = await _legal.GetVersionByIdAsync(versionId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Rule version not found.");
        if (version.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Rule version belongs to another tenant.");
        if (version.Status == Statuses.LegalApproved) throw new ErpException(409, ErrorCodes.Conflict, "Version is already approved.");
        if (string.IsNullOrWhiteSpace(legalReviewReference)) throw new ErpException(422, ErrorCodes.LegalReviewRequired, "Legal review reference is required before approval.");
        var reference = legalReviewReference.Trim();
        var signoffs = await _legal.ListSignoffsAsync(tenantId, ct);
        if (!signoffs.Any(s => s.RuleVersionId == version.Id && string.Equals(s.SignoffReference, reference, StringComparison.OrdinalIgnoreCase) && s.Status == "Signed"))
            throw new ErpException(422, ErrorCodes.LegalReviewRequired, "A recorded legal review signoff matching the reference is required before approval.");
        version.Status = Statuses.LegalApproved; version.LegalReviewReference = reference; version.ApprovedByUserId = approvedByUserId; version.ApprovedAtUtc = _clock.UtcNow;
        var siblings = await _legal.ListVersionsAsync(version.RuleSetId, tenantId, ct);
        foreach (var prior in siblings.Where(v => v.Id != version.Id && v.Status == Statuses.LegalApproved && (v.EffectiveTo == null || v.EffectiveTo > version.EffectiveFrom) && v.EffectiveFrom < version.EffectiveFrom))
        {
            prior.EffectiveTo = version.EffectiveFrom.AddDays(-1);
            prior.Status = Statuses.LegalRetired; prior.RetiredAtUtc = DateTime.SpecifyKind(version.EffectiveFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            prior.SupersededByVersion = version.Version;
            await _legal.UpdateVersionAsync(prior, ct);
        }
        await _legal.UpdateVersionAsync(version, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidateAsync(version.TenantId, ct);
        await _audit.AppendAsync(version.TenantId, "legal.version.approve", "BangladeshLegalRuleVersion", version.Id.ToString(), actorUserId: approvedByUserId, details: new { version.Version, legalReviewReference, version.EffectiveFrom }, ct: ct);
        return version;
    }

    public async Task<BangladeshLegalRuleVersion> RetireVersionAsync(Guid? tenantId, Guid versionId, Guid? actorUserId, CancellationToken ct = default)
    {
        var version = await _legal.GetVersionByIdAsync(versionId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Rule version not found.");
        if (version.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Rule version belongs to another tenant.");
        if (version.Status == Statuses.LegalRetired) throw new ErpException(409, ErrorCodes.Conflict, "Version is already retired.");
        version.Status = Statuses.LegalRetired; version.RetiredAtUtc = _clock.UtcNow;
        version.EffectiveTo ??= DateOnly.FromDateTime(_clock.UtcNow);
        await _legal.UpdateVersionAsync(version, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidateAsync(version.TenantId, ct);
        await _audit.AppendAsync(version.TenantId, "legal.version.retire", "BangladeshLegalRuleVersion", version.Id.ToString(), actorUserId: actorUserId, details: new { version.Version }, ct: ct);
        return version;
    }

    public async Task<ResolvedLegalRule> ResolveRuleAsync(string ruleKey, DateOnly asOfDate, Guid? tenantId, CancellationToken ct = default)
    {
        var cacheTenant = tenantId?.ToString("D") ?? "platform";
        return await _cache.GetOrCreateAsync(cacheTenant, "Configuration", $"legal:{ruleKey}:{asOfDate:yyyy-MM-dd}", async token =>
        {
            var sets = await _legal.ListRuleSetsAsync(tenantId, token);
            BangladeshLegalRuleVersion? selected = null; BangladeshLegalRuleSet? selectedSet = null;
            foreach (var set in sets.Where(s => string.Equals(s.Code, ruleKey, StringComparison.OrdinalIgnoreCase)))
            {
                var versions = await _legal.ListVersionsAsync(set.Id, tenantId, token);
                var candidate = LegalPolicyEvaluator.ResolveVersion(versions, asOfDate);
                if (candidate is not null) { selected = candidate; selectedSet = set; break; }
            }
            if (selected is null) throw new ErpException(404, ErrorCodes.LegalRuleNotFound, $"No approved legal rule version for {ruleKey} on {asOfDate:yyyy-MM-dd}.");
            var parameters = new Dictionary<string, decimal>();
            try
            {
                using var doc = JsonDocument.Parse(selected.ParametersJson);
                foreach (var p in doc.RootElement.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.Number) parameters[p.Name] = p.Value.GetDecimal();
            }
            catch { }
            var labels = new Dictionary<string, string>();
            try
            {
                using var doc = JsonDocument.Parse(selected.LabelsJson);
                foreach (var p in doc.RootElement.EnumerateObject()) labels[p.Name] = p.Value.ToString();
            }
            catch { }
            var selectedSignoffs = (await _legal.ListSignoffsAsync(tenantId, token)).Where(s => s.RuleVersionId == selected.Id).ToList();
            return new ResolvedLegalRule(ruleKey, selected.Id, selected.Version, selected.EffectiveFrom, selected.EffectiveTo, parameters, labels, DomainConstants.NotLegalAdviceDisclaimer, selectedSet?.LegalSourceTitle, selected.LegalReviewReference, selectedSignoffs);
        }, new CachePolicy(300), ct);
    }

    public async Task<LegalRuleValidationResult> ValidateTenantPolicyAsync(Guid tenantId, string ruleKey, decimal value, DateOnly asOfDate, CancellationToken ct = default)
    {
        try
        {
            var rule = await ResolveRuleAsync(ruleKey, asOfDate, tenantId, ct);
            var mandatoryKey = rule.Parameters.Keys.FirstOrDefault(k => k.EndsWith("Min", StringComparison.OrdinalIgnoreCase) && k.StartsWith(ruleKey, StringComparison.OrdinalIgnoreCase))
                ?? rule.Parameters.Keys.FirstOrDefault(k => k.EndsWith("Min", StringComparison.OrdinalIgnoreCase));
            decimal? minimum = mandatoryKey is null ? null : rule.Parameters[mandatoryKey];
            var result = LegalPolicyEvaluator.EvaluateMinimum(ruleKey, rule.Version, minimum, value);
            if (!result.Allowed)
                await _audit.AppendAsync(tenantId, "legal.tenant-policy.rejected", "LegalRule", ruleKey, outcome: "Denied", details: new { ruleKey, version = rule.Version, requiredMinimum = minimum, attempted = value }, ct: ct);
            return result;
        }
        catch (ErpException ex) when (ex.Code is ErrorCodes.LegalRuleUnavailable or ErrorCodes.LegalRuleNotFound)
        {
            return new LegalRuleValidationResult(false, ErrorCodes.LegalRuleNotFound, ex.Message, ruleKey, null, null);
        }
    }

    public async Task<IReadOnlyList<BangladeshLegalRuleVersion>> ListVersionsAsync(Guid ruleSetId, Guid? tenantId, CancellationToken ct = default) => await _legal.ListVersionsAsync(ruleSetId, tenantId, ct);
    public async Task<IReadOnlyList<StatutoryCalendar>> ListCalendarsAsync(Guid? tenantId, CancellationToken ct = default) => await _legal.ListCalendarsAsync(tenantId, ct);
    public async Task<IReadOnlyList<LegalReviewSignoff>> ListSignoffsAsync(Guid? tenantId, CancellationToken ct = default) => await _legal.ListSignoffsAsync(tenantId, ct);

    public async Task<StatutoryCalendar> CreateCalendarAsync(Guid? tenantId, int version, DateOnly effectiveFrom, DateOnly? effectiveTo, IEnumerable<(DateOnly Date, string NameBn, string NameEn, string Type, bool IsRestDay)> holidays, string? legalReviewReference, Guid? actorUserId, CancellationToken ct = default)
    {
        if (effectiveTo.HasValue && effectiveTo.Value < effectiveFrom) throw new ErpException(422, ErrorCodes.InvalidEffectiveRange, "Effective end cannot be before start.");
        var calendar = new StatutoryCalendar { TenantId = tenantId, Jurisdiction = DomainConstants.DefaultCountry, Version = version, EffectiveFrom = effectiveFrom, EffectiveTo = effectiveTo, Status = Statuses.LegalDraft, LegalReviewReference = legalReviewReference, CreatedAtUtc = _clock.UtcNow };
        await _legal.AddCalendarAsync(calendar, ct);
        foreach (var h in holidays)
            await _legal.AddHolidayAsync(new StatutoryHoliday { StatutoryCalendarId = calendar.Id, Date = h.Date, NameBn = h.NameBn, NameEn = h.NameEn, Type = h.Type, IsRestDay = h.IsRestDay }, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "legal.calendar.create", "StatutoryCalendar", calendar.Id.ToString(), actorUserId: actorUserId, details: new { version, effectiveFrom, holidayCount = holidays.Count() }, ct: ct);
        return calendar;
    }

    public async Task<StatutoryCalendar> ApproveCalendarAsync(Guid? tenantId, Guid calendarId, string legalReviewReference, Guid? approvedByUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(legalReviewReference)) throw new ErpException(422, ErrorCodes.LegalReviewRequired, "Legal review reference is required.");
        var calendar = await _legal.GetCalendarByIdAsync(calendarId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Statutory calendar not found.");
        if (calendar.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Statutory calendar belongs to another tenant or platform.");
        calendar.Status = Statuses.LegalApproved; calendar.LegalReviewReference = legalReviewReference; calendar.ApprovedByUserId = approvedByUserId; calendar.ApprovedAtUtc = _clock.UtcNow;
        await _legal.UpdateCalendarAsync(calendar, ct);
        await _uow.SaveChangesAsync(ct);
        await _cacheInvalidateAsync(calendar.TenantId, ct);
        await _audit.AppendAsync(calendar.TenantId, "legal.calendar.approve", "StatutoryCalendar", calendar.Id.ToString(), actorUserId: approvedByUserId, details: new { calendar.Version, legalReviewReference }, ct: ct);
        return calendar;
    }

    public async Task<StatutoryCalendarResolution> ResolveCalendarAsync(Guid? tenantId, DateOnly asOfDate, string? locale, CancellationToken ct = default)
    {
        var calendars = await _legal.ListCalendarsAsync(tenantId, ct);
        var match = calendars.Where(c => c.Status == Statuses.LegalApproved && c.EffectiveFrom <= asOfDate && (c.EffectiveTo == null || asOfDate <= c.EffectiveTo.Value)).OrderByDescending(c => c.Version).FirstOrDefault()
            ?? throw new ErpException(404, ErrorCodes.NotFound, "No approved statutory calendar for date.");
        var holidays = await _legal.ListHolidaysAsync(match.Id, ct);
        return new StatutoryCalendarResolution(match.Id, match.Version, asOfDate, match.Jurisdiction, _formatter.ResolveLocale(locale, null, null), holidays);
    }

    public async Task<StatutoryTemplate> CreateStatutoryTemplateAsync(Guid? tenantId, string templateKey, string locale, int version, string title, string bodyTemplate, DateOnly effectiveFrom, DateOnly? effectiveTo, Guid? actorUserId, CancellationToken ct = default)
    {
        locale = _formatter.ResolveLocale(locale, null, null);
        var validation = TemplateRenderer.ValidateTemplate(bodyTemplate);
        if (!validation.Valid) throw new ErpException(422, ErrorCodes.TemplatePlaceholderInvalid, validation.Error ?? "Invalid template.");
        var existing = await _legal.ListStatutoryTemplatesAsync(tenantId, templateKey, locale, ct);
        if (existing.Any(t => t.Version == version)) throw new ErpException(409, ErrorCodes.Conflict, "Statutory template version already exists.");
        var template = new StatutoryTemplate { TenantId = tenantId, Jurisdiction = DomainConstants.DefaultCountry, TemplateKey = templateKey, Locale = locale, Version = version, Title = title, BodyTemplate = bodyTemplate, Status = Statuses.LegalDraft, EffectiveFrom = effectiveFrom, EffectiveTo = effectiveTo, CreatedAtUtc = _clock.UtcNow };
        await _legal.AddStatutoryTemplateAsync(template, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "legal.template.create", "StatutoryTemplate", template.Id.ToString(), actorUserId: actorUserId, details: new { templateKey, locale, version }, ct: ct);
        return template;
    }

    public async Task<StatutoryTemplate> ApproveStatutoryTemplateAsync(Guid? tenantId, Guid templateId, string legalReviewReference, Guid? approvedByUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(legalReviewReference)) throw new ErpException(422, ErrorCodes.LegalReviewRequired, "Legal review reference is required.");
        var template = await _legal.GetStatutoryTemplateByIdAsync(templateId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Statutory template not found.");
        if (template.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Statutory template belongs to another tenant or platform.");
        template.Status = Statuses.LegalApproved; template.LegalReviewReference = legalReviewReference;
        await _legal.UpdateStatutoryTemplateAsync(template, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(template.TenantId, "legal.template.approve", "StatutoryTemplate", template.Id.ToString(), actorUserId: approvedByUserId, details: new { template.TemplateKey, template.Locale, template.Version }, ct: ct);
        return template;
    }

    public async Task<IReadOnlyList<StatutoryTemplate>> ListStatutoryTemplatesAsync(Guid? tenantId, string? templateKey, string? locale, CancellationToken ct = default) => await _legal.ListStatutoryTemplatesAsync(tenantId, templateKey, locale, ct);

    public async Task<string> RenderStatutoryTemplateAsync(Guid? tenantId, string templateKey, string locale, DateOnly asOfDate, Dictionary<string, string> data, CancellationToken ct = default)
    {
        var normalized = _formatter.ResolveLocale(locale, null, null);
        var templates = await ListStatutoryTemplatesAsync(tenantId, templateKey, normalized, ct);
        var match = templates.Where(t => t.Status == Statuses.LegalApproved && t.EffectiveFrom <= asOfDate && (t.EffectiveTo == null || asOfDate <= t.EffectiveTo.Value)).OrderByDescending(t => t.Version).FirstOrDefault()
            ?? templates.Where(t => t.Status == Statuses.LegalApproved && t.Locale == "en" && t.EffectiveFrom <= asOfDate && (t.EffectiveTo == null || asOfDate <= t.EffectiveTo.Value)).OrderByDescending(t => t.Version).FirstOrDefault()
            ?? throw new ErpException(404, ErrorCodes.NotFound, "Approved statutory template not found.");
        var body = TemplateRenderer.Render(match.BodyTemplate, data, normalized);
        return match.Title + "\n" + body + "\n" + DomainConstants.NotLegalAdviceDisclaimer;
    }

    public async Task<LegalReviewSignoff> AddSignoffAsync(Guid? tenantId, Guid? ruleVersionId, Guid? calendarId, string reviewerName, string reviewerOrganization, string signoffReference, string scope, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reviewerName) || string.IsNullOrWhiteSpace(signoffReference)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Reviewer name and signoff reference are required.");
        var signoff = new LegalReviewSignoff { TenantId = tenantId, RuleVersionId = ruleVersionId, StatutoryCalendarId = calendarId, ReviewerName = reviewerName.Trim(), ReviewerOrganization = reviewerOrganization?.Trim() ?? string.Empty, SignoffReference = signoffReference.Trim(), Scope = scope ?? string.Empty, SignedAtUtc = _clock.UtcNow, Status = "Signed" };
        await _legal.AddSignoffAsync(signoff, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "legal.review.signoff", "LegalReviewSignoff", signoff.Id.ToString(), actorUserId: actorUserId, details: new { reviewerName, signoffReference, scope }, ct: ct);
        return signoff;
    }

    private Task _cacheInvalidatePlatform() => _invalidation.InvalidatePlatformAsync("Configuration");
    private Task _cacheInvalidateAsync(Guid? tenantId, CancellationToken ct) => tenantId.HasValue ? _invalidation.InvalidateTenantAsync(tenantId.Value, "Configuration", ct) : _invalidation.InvalidatePlatformAsync("Configuration", ct);
}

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

    public async Task<SupportAccessGrant> GetAsync(Guid tenantId, Guid grantId, CancellationToken ct = default)
    {
        var grant = await _grants.GetByIdAsync(grantId, ct);
        if (grant is null || grant.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Support access grant not found.");
        return grant;
    }
}

public sealed class DataGovernanceService
{
    private readonly IRetentionPolicyRepository _retention;
    private readonly IExportRepository _exports;
    private readonly IDocumentRepository _documents;
    private readonly IDocumentStorage _storage;
    private readonly ITokenService _tokens;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ITenantRepository _tenants;
    private readonly IUserRepository _users;
    private readonly IOrganizationUnitRepository _orgUnits;
    private readonly IEmailQueueRepository _emailQueue;
    private readonly ITenantLegalDocumentRequirementRepository _legalRequirements;
    private readonly IImportExportCodec _codec;
    public DataGovernanceService(IRetentionPolicyRepository retention, IExportRepository exports, IDocumentRepository documents,
        IDocumentStorage storage, ITokenService tokens, IAuditService audit, IUnitOfWork uow, IClock clock,
        ITenantRepository tenants, IUserRepository users, IOrganizationUnitRepository orgUnits, IEmailQueueRepository emailQueue,
        ITenantLegalDocumentRequirementRepository legalRequirements, IImportExportCodec codec)
    {
        _retention = retention; _exports = exports; _documents = documents; _storage = storage; _tokens = tokens;
        _audit = audit; _uow = uow; _clock = clock; _tenants = tenants; _users = users; _orgUnits = orgUnits;
        _emailQueue = emailQueue; _legalRequirements = legalRequirements; _codec = codec;
    }

    public async Task<IReadOnlyList<RetentionPolicy>> ListRetentionAsync(Guid? tenantId, CancellationToken ct = default) => await _retention.ListAsync(tenantId, ct);

    public async Task<RetentionPolicy> SetRetentionAsync(Guid? tenantId, string dataCategory, int retentionDays, Guid? actorUserId, CancellationToken ct = default)
    {
        if (retentionDays < 1) throw new ErpException(422, ErrorCodes.ValidationFailed, "Retention days must be positive.");
        var policy = await _retention.GetAsync(tenantId, dataCategory, ct);
        if (policy is null || policy.TenantId != tenantId)
        {
            policy = new RetentionPolicy { TenantId = tenantId, DataCategory = dataCategory, RetentionDays = retentionDays, UpdatedByUserId = actorUserId, UpdatedAtUtc = _clock.UtcNow };
            await _retention.AddAsync(policy, ct);
        }
        else
        {
            policy.RetentionDays = retentionDays; policy.UpdatedByUserId = actorUserId; policy.UpdatedAtUtc = _clock.UtcNow;
            await _retention.UpdateAsync(policy, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "retention.set", "RetentionPolicy", policy.Id.ToString(), actorUserId: actorUserId, details: new { dataCategory, retentionDays }, ct: ct);
        return policy;
    }

    public async Task<TenantDataExportResult> RequestTenantExportAsync(Guid tenantId, Guid? actorUserId, string format = "json", CancellationToken ct = default)
    {
        var normalizedFormat = string.IsNullOrWhiteSpace(format) ? "json" : format.Trim().ToLowerInvariant();
        if (normalizedFormat is not ("json" or "csv")) throw new ErpException(422, ErrorCodes.ValidationFailed, "Unsupported export format. Use json or csv.");
        var bytes = await BuildTenantExportAsync(tenantId, normalizedFormat, ct);
        var exportId = Guid.NewGuid();
        var fileName = $"tenant-{tenantId:D}-export-{exportId:N}.{normalizedFormat}";
        var storageKey = await _storage.SaveAsync(tenantId, "exports", fileName, bytes, ct);
        var token = _tokens.GenerateOpaqueToken(32);
        var export = new ExportRequest
        {
            Id = exportId,
            TenantId = tenantId,
            ExportType = "TenantData",
            Format = normalizedFormat,
            Status = "Completed",
            FileName = fileName,
            StorageKey = storageKey,
            DownloadTokenHash = _tokens.Sha256(token),
            ExpiresAtUtc = _clock.UtcNow.AddMinutes(15),
            CreatedByUserId = actorUserId,
            CreatedAtUtc = _clock.UtcNow,
            CompletedAtUtc = _clock.UtcNow
        };
        await _exports.AddAsync(export, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "data-export.request", "ExportRequest", export.Id.ToString(), actorUserId: actorUserId, details: new { export.ExportType, export.Format, expiry = export.ExpiresAtUtc }, ct: ct);
        return new TenantDataExportResult(export, token);
    }

    private async Task<byte[]> BuildTenantExportAsync(Guid tenantId, string format, CancellationToken ct)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        var users = await _users.ListByTenantAsync(tenantId, ct);
        var orgUnits = await _orgUnits.ListByTenantAsync(tenantId, ct);
        var requirements = await _legalRequirements.ListByTenantAsync(tenantId, ct);
        var queueRows = await _emailQueue.ListAsync(tenantId, null, 1, 200, ct);
        var userRows = users.Select(u => new { u.Id, u.Email, u.DisplayName, u.EmployeeId, u.Status, u.PreferredLanguage }).ToList();
        var unitRows = orgUnits.Select(o => new { o.Id, o.Code, o.Name, o.Type, o.ParentId, o.IsActive }).ToList();
        var requirementRows = requirements.Select(r => new { r.Id, r.Category, r.DocumentName, r.IsRequired }).ToList();
        var queueSummary = queueRows.Select(m => new { m.Id, m.ToAddress, m.Subject, m.Status, m.Priority, m.Locale, m.CreatedAtUtc, m.SentAtUtc }).ToList();
        if (format == "csv")
        {
            var rows = new List<IReadOnlyList<string>>
            {
                new[] { "section", "id", "code_or_email", "name", "status_or_type", "extra" },
                new[] { "tenant", tenant.Id.ToString(), tenant.Code, tenant.Name, tenant.Status, $"{tenant.Country};{tenant.Currency};{tenant.TimeZone};{tenant.DefaultLanguage}" }
            };
            rows.AddRange(userRows.Select(u => (IReadOnlyList<string>)new[] { "user", u.Id.ToString(), u.Email, u.DisplayName, u.Status, u.EmployeeId ?? string.Empty }));
            rows.AddRange(unitRows.Select(o => (IReadOnlyList<string>)new[] { "organizationUnit", o.Id.ToString(), o.Code, o.Name, o.Type, o.ParentId?.ToString() ?? string.Empty }));
            rows.AddRange(requirementRows.Select(r => (IReadOnlyList<string>)new[] { "legalDocumentRequirement", r.Id.ToString(), r.Category, r.DocumentName, r.IsRequired ? "Required" : "Optional", string.Empty }));
            rows.AddRange(queueSummary.Select(m => (IReadOnlyList<string>)new[] { "emailQueue", m.Id.ToString(), m.ToAddress, m.Subject, m.Status, m.Locale }));
            return _codec.WriteCsv(rows);
        }
        var payload = new
        {
            tenantId,
            exportType = "TenantData",
            generatedAtUtc = _clock.UtcNow,
            note = "Tenant-scoped non-secret metadata export. Passwords, secrets, tokens, credentials and email bodies are excluded.",
            tenant = new { tenant.Id, tenant.Code, tenant.Name, tenant.LegalName, tenant.Status, tenant.Country, tenant.Currency, tenant.TimeZone, tenant.DefaultLanguage, tenant.SupportedLanguages, tenant.PlanCode, tenant.MaxUsers },
            users = userRows,
            organizationUnits = unitRows,
            legalDocumentRequirements = requirementRows,
            emailQueue = queueSummary
        };
        return JsonSerializer.SerializeToUtf8Bytes(payload, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = true });
    }

    public async Task<TenantExportDownload> DownloadExportAsync(Guid tenantId, Guid exportId, string token, Guid? actorUserId, CancellationToken ct = default)
    {
        var export = await _exports.GetByIdAsync(exportId, ct);
        if (export is not null && export.TenantId != tenantId)
        {
            await _audit.AppendAsync(tenantId, "data-export.download.denied", "ExportRequest", exportId.ToString(), outcome: "Denied", actorUserId: actorUserId, details: new { requestedExportId = exportId, reason = "tenant_mismatch" }, ct: ct);
            throw new ErpException(404, ErrorCodes.NotFound, "Export not found.");
        }
        if (export is null || export.Status != "Completed") throw new ErpException(404, ErrorCodes.NotFound, "Export not found.");
        if (export.ConsumedAtUtc.HasValue || !export.ExpiresAtUtc.HasValue || export.ExpiresAtUtc <= _clock.UtcNow)
        {
            await _audit.AppendAsync(tenantId, "data-export.download.denied", "ExportRequest", export.Id.ToString(), outcome: "Denied", actorUserId: actorUserId, ct: ct);
            throw new ErpException(404, ErrorCodes.NotFound, "Export download expired or already consumed.");
        }
        if (!string.Equals(export.DownloadTokenHash, _tokens.Sha256(token), StringComparison.Ordinal))
        {
            await _audit.AppendAsync(tenantId, "data-export.download.denied", "ExportRequest", export.Id.ToString(), outcome: "Denied", actorUserId: actorUserId, ct: ct);
            throw new ErpException(404, ErrorCodes.NotFound, "Export not found.");
        }
        var storageKey = export.StorageKey ?? throw new ErpException(404, ErrorCodes.NotFound, "Export content is not available.");
        var payload = await _storage.ReadAsync(storageKey, ct);
        export.ConsumedAtUtc = _clock.UtcNow;
        await _exports.UpdateAsync(export, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "data-export.download", "ExportRequest", export.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return new TenantExportDownload(payload, export.Format, export.FileName ?? $"export-{export.Id}.{export.Format}");
    }

    public Task<object> DeleteExpiredDocumentsAsync(Guid tenantId, Guid? actorUserId, CancellationToken ct = default)
        => DeleteExpiredDocumentsAsync(tenantId, actorUserId, null, ct);

    public async Task<object> DeleteExpiredDocumentsAsync(Guid tenantId, Guid? actorUserId, DateTime? asOfUtc, CancellationToken ct = default)
    {
        var docs = await _documents.ListByTenantAsync(tenantId, ct);
        var policy = await _retention.GetAsync(tenantId, "Documents", ct) ?? new RetentionPolicy { RetentionDays = 365 };
        var effectiveNow = (asOfUtc ?? _clock.UtcNow).ToUniversalTime();
        var cutoff = effectiveNow.AddDays(-policy.RetentionDays);
        var held = 0; var deleted = 0; var deletedIds = new List<Guid>();
        foreach (var doc in docs.Where(d => !d.IsDeleted && !d.LegalHold && d.CreatedAtUtc < cutoff))
        {
            doc.IsDeleted = true; deleted++; deletedIds.Add(doc.Id);
            await _documents.UpdateAsync(doc, ct);
        }
        foreach (var doc in docs.Where(d => d.LegalHold)) held++;
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "retention.cleanup", "DocumentMetadata", null, actorUserId: actorUserId, details: new { deleted, held, asOfUtc = effectiveNow }, ct: ct);
        return new { candidateDeleted = deleted, legalHoldSkipped = held, deletedDocumentIds = deletedIds, asOfUtc = effectiveNow };
    }
}
