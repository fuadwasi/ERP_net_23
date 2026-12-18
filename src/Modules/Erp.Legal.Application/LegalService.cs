using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Erp.Domain.Entities;

namespace Erp.Application;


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
        var siblings = await _legal.ListVersionsAsync(version.RuleSetId, tenantId, ct);
        var activeSiblings = siblings.Where(v => v.Id != version.Id && v.Status == Statuses.LegalApproved).ToList();
        var versionEnd = version.EffectiveTo ?? DateOnly.MaxValue;
        var overlappingNonSuperseded = activeSiblings.Where(v =>
            v.EffectiveFrom >= version.EffectiveFrom
            && v.EffectiveFrom <= versionEnd
            && (v.EffectiveTo == null || v.EffectiveTo >= version.EffectiveFrom)).ToList();
        if (overlappingNonSuperseded.Count > 0)
            throw new ErpException(409, ErrorCodes.LegalRuleAmbiguous, "Approved legal rule versions have overlapping effective dates.");
        version.Status = Statuses.LegalApproved; version.LegalReviewReference = reference; version.ApprovedByUserId = approvedByUserId; version.ApprovedAtUtc = _clock.UtcNow;
        foreach (var prior in activeSiblings.Where(v => (v.EffectiveTo == null || v.EffectiveTo >= version.EffectiveFrom) && v.EffectiveFrom < version.EffectiveFrom))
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
    public async Task<IReadOnlyList<StatutoryHoliday>> ListHolidaysAsync(Guid calendarId, CancellationToken ct = default) => await _legal.ListHolidaysAsync(calendarId, ct);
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
