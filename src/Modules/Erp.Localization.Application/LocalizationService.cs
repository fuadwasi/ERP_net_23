using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class LocalizationService : ILocalizationService
{
    private readonly ILocalizationResourceRepository _resources;
    private readonly INotificationTemplateRepository _templates;
    private readonly ICacheService _cache;
    private readonly ICacheInvalidationService _invalidation;
    private readonly ILocaleFormatter _formatter;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ITenantRepository _tenants;
    private readonly IUserRepository _users;
    private readonly ITenantContext _tenantContext;

    public LocalizationService(ILocalizationResourceRepository resources, INotificationTemplateRepository templates,
        ICacheService cache, ICacheInvalidationService invalidation, ILocaleFormatter formatter,
        IAuditService audit, IUnitOfWork uow, IClock clock, ITenantRepository tenants, IUserRepository users, ITenantContext tenantContext)
    {
        _resources = resources; _templates = templates; _cache = cache; _invalidation = invalidation; _formatter = formatter;
        _audit = audit; _uow = uow; _clock = clock; _tenants = tenants; _users = users; _tenantContext = tenantContext;
    }

    public async Task<string> ResolveLocaleAsync(Guid? tenantId, Guid? userId, string? explicitLocale, string? acceptLanguage, CancellationToken ct = default)
    {
        string? userPreference = null;
        string? tenantDefault = null;
        if (userId.HasValue)
        {
            var user = await _users.GetByIdAsync(userId.Value, ct);
            userPreference = user?.PreferredLanguage;
        }
        if (tenantId.HasValue)
        {
            var tenant = await _tenants.GetByIdAsync(tenantId.Value, ct);
            tenantDefault = tenant?.DefaultLanguage;
        }
        var requested = LocaleFormatter.ResolveRequestLocale(explicitLocale, acceptLanguage);
        return _formatter.ResolveLocale(requested, userPreference, tenantDefault);
    }

    public async Task<string> GetTextAsync(Guid? tenantId, string module, string key, string? requestedLocale, string? userPreference, string? tenantDefault, CancellationToken ct = default)
    {
        var locale = _formatter.ResolveLocale(requestedLocale, userPreference, tenantDefault);
        var cacheKey = $"{module}:{key}:{locale}";
        return await _cache.GetOrCreateAsync(tenantId?.ToString("D") ?? "platform", "Localization", cacheKey, async token =>
        {
            var resource = await _resources.GetPublishedAsync(tenantId, module, key, locale, token);
            if (resource is null && locale != "en") resource = await _resources.GetPublishedAsync(tenantId, module, key, "en", token);
            return resource?.Text ?? key;
        }, new CachePolicy(3600), ct);
    }

    public async Task<string> GetMessageAsync(Guid? tenantId, string code, string? requestedLocale, string? userPreference, string? tenantDefault, CancellationToken ct = default)
    {
        var locale = _formatter.ResolveLocale(requestedLocale, userPreference, tenantDefault);
        var tenantKey = tenantId?.ToString("D") ?? "platform";
        var text = await _cache.GetOrCreateAsync(tenantKey, "Localization", $"error:{code}:{locale}", async token =>
        {
            var r = await _resources.GetPublishedAsync(tenantId, "Core", "error." + code, locale, token) ?? await _resources.GetPublishedAsync(tenantId, "Core", "error." + code, "en", token);
            return r?.Text ?? DefaultMessage(locale, code);
        }, new CachePolicy(3600), ct);
        return text;
    }

    public static IReadOnlyDictionary<string, (string Bn, string En)> FallbackMessages = new Dictionary<string, (string Bn, string En)>
    {
        [ErrorCodes.ValidationFailed] = ("যাচাইকরণ ব্যর্থ হয়েছে।", "Validation failed."),
        [ErrorCodes.Unauthenticated] = ("প্রমাণীকরণ প্রয়োজন।", "Authentication is required."),
        [ErrorCodes.Forbidden] = ("আপনার এই কাজটি করার অনুমতি নেই।", "You are not permitted to perform this action."),
        [ErrorCodes.NotFound] = ("রিসোর্সটি পাওয়া যায়নি।", "Resource not found."),
        [ErrorCodes.Conflict] = ("অনুরোধটি বর্তমান অবস্থার সাথে সংঘর্ষে রয়েছে।", "The request conflicts with the current state."),
        [ErrorCodes.TenantMismatch] = ("টেন্যান্ট প্রসঙ্গ মেলেনি।", "Tenant context mismatch."),
        [ErrorCodes.TenantContextRequired] = ("????????? ??????? ????????? ?????? ???? ????????? ???????? ?????", "Tenant context is required. Select a tenant first."),
        [ErrorCodes.TenantCodeConflict] = ("টেন্যান্ট কোড ইতিমধ্যে বিদ্যমান।", "Tenant code already exists."),
        [ErrorCodes.DomainAlreadyAssigned] = ("ডোমেইনটি ইতিমধ্যে অন্যত্র নির্ধারিত।", "Domain is already assigned."),
        [ErrorCodes.InvalidTenantTransition] = ("বর্তমান অবস্থা থেকে এই টেন্যান্ট রূপান্তরটি অনুমোদিত নয়।", "This tenant transition is not allowed from the current state."),
        [ErrorCodes.AccountLocked] = ("অ্যাকাউন্টটি সাময়িকভাবে লক করা হয়েছে।", "Account is locked."),
        [ErrorCodes.MfaRequired] = ("প্রশাসক অ্যাকাউন্টের জন্য MFA নিবন্ধন ও যাচাইকরণ প্রয়োজন।", "MFA enrollment and verification is required for administrator accounts."),
        [ErrorCodes.InvitationAlreadyUsed] = ("আমন্ত্রণটি ইতিমধ্যে ব্যবহৃত হয়েছে।", "Invitation has already been used."),
        [ErrorCodes.InvitationExpired] = ("আমন্ত্রণের মেয়াদ শেষ হয়েছে।", "Invitation expired."),
        [ErrorCodes.LegalReviewRequired] = ("অনুমোদনের আগে আইনি পর্যালোচনা রেফারেন্স প্রয়োজন।", "Legal review reference is required before approval."),
        [ErrorCodes.LegalMinimumViolation] = ("মানটি বাংলাদেশের বাধ্যতামূলক আইনি সর্বনিম্ন সীমার নিচে হতে পারবে না।", "Value cannot be below the mandatory Bangladesh legal minimum."),
        [ErrorCodes.LegalRuleUnavailable] = ("এই তারিখের জন্য কোনো অনুমোদিত আইনি বিধি পাওয়া যায়নি।", "No approved legal rule is available for this date."),
        [ErrorCodes.LegalRuleNotFound] = ("আইনি বিধিটি পাওয়া যায়নি।", "Legal rule not found."),
        [ErrorCodes.LegalRuleAmbiguous] = ("একাধিক অনুমোদিত আইনি বিধি একই তারিখে প্রযোজ্য।", "Multiple approved legal rule versions are effective for this date."),
        [ErrorCodes.TemplatePlaceholderInvalid] = ("টেমপ্লেট প্লেসহোল্ডারটি অবৈধ।", "Template placeholder is invalid."),
        [ErrorCodes.PermissionDenied] = ("অনুমতি প্রত্যাখ্যাত হয়েছে।", "Permission denied."),
        [ErrorCodes.SelfApprovalNotAllowed] = ("নিজের অনুরোধ নিজে অনুমোদন করা যাবে না।", "Self-approval is not allowed."),
        [ErrorCodes.DelegationExpired] = ("প্রতিনিধিত্বের মেয়াদ শেষ বা বাতিল হয়েছে।", "Delegation is expired or revoked."),
        [ErrorCodes.IdempotencyConflict] = ("একই আইডেম্পটেন্সি কী ভিন্ন অনুরোধের সাথে পুনর্ব্যবহার করা হয়েছে।", "Idempotency key reused with a different request."),
        [ErrorCodes.RateLimitExceeded] = ("অনেক বেশি অনুরোধ পাঠানো হয়েছে।", "Too many requests."),
        [ErrorCodes.FileTypeNotAllowed] = ("এই ফাইল ধরনটি অনুমোদিত নয়।", "File type is not allowed."),
        [ErrorCodes.EntitlementRequired] = ("এই বৈশিষ্ট্যটি এই টেন্যান্টের জন্য সক্রিয় নয়।", "This feature is not enabled for this tenant."),
        [ErrorCodes.OrgCodeConflict] = ("সাংগঠনিক ইউনিট কোড ইতিমধ্যে বিদ্যমান।", "Organization unit code already exists."),
        [ErrorCodes.OrgUnitInUse] = ("সাংগঠনিক ইউনিটটি ব্যবহৃত হচ্ছে এবং মুছে ফেলা যাবে না।", "Organization unit is in use and cannot be deleted."),
        [ErrorCodes.AssignmentOverlap] = ("কার্যকর তারিখের সীমা বিদ্যমান নির্ধারণের সাথে ওভারল্যাপ করে।", "Effective date range overlaps an existing assignment."),
        [ErrorCodes.InvalidEffectiveRange] = ("কার্যকর তারিখের সীমা অবৈধ।", "Effective date range is invalid."),
        [ErrorCodes.ConfigMinimumViolation] = ("কনফিগারেশন মান বাধ্যতামূলক সর্বনিম্ন সীমার নিচে হতে পারবে না।", "Configuration value cannot be below the mandatory minimum."),
        [ErrorCodes.SecretAccessDenied] = ("গোপন তথ্য অ্যাক্সেস প্রত্যাখ্যাত হয়েছে।", "Secret access denied."),
        [ErrorCodes.SupportGrantExpired] = ("সহায়তা অ্যাক্সেস অনুদানটির মেয়াদ শেষ বা বাতিল হয়েছে।", "Support access grant is expired or revoked."),
        [ErrorCodes.PlatformAccessRequired] = ("প্ল্যাটফর্ম প্রশাসক অ্যাক্সেস প্রয়োজন।", "Platform administrator access is required."),
        ["PASSWORD_TOO_SHORT"] = ("পাসওয়ার্ড কমপক্ষে ৮ অক্ষরের হতে হবে।", "Password must be at least 8 characters long."),
        ["PASSWORD_TOO_COMMON"] = ("পাসওয়ার্ডটি খুব সাধারণ।", "Password is too common."),
        ["PASSWORD_REQUIRES_LETTER"] = ("পাসওয়ার্ডে অন্তত একটি অক্ষর থাকতে হবে।", "Password must contain a letter."),
        ["PASSWORD_REQUIRES_DIGIT"] = ("পাসওয়ার্ডে অন্তত একটি সংখ্যা থাকতে হবে।", "Password must contain a digit."),
        ["RECOVERY_QUEUED"] = ("অ্যাকাউন্টটি বিদ্যমান থাকলে পুনরুদ্ধার নির্দেশাবলী সারিবদ্ধ করা হয়েছে।", "If the account exists, recovery instructions have been queued."),
        ["VALIDATION_REQUIRED"] = ("প্রয়োজনীয় ফিল্ড অনুপস্থিত।", "Required field is missing."),
        ["INVALID_EMAIL"] = ("ইমেইল ঠিকানাটি অবৈধ।", "Email address is invalid."),
        ["INVALID_ORG_TYPE"] = ("সাংগঠনিক ইউনিটের ধরনটি অবৈধ।", "Organization unit type is invalid.")
        ,
        ["PLAN_USER_LIMIT_EXCEEDED"] = ("টেন্যান্টের ব্যবহারকারী সীমা অতিক্রম করা হয়েছে।", "Tenant user limit has been exceeded.")
        ,
        ["APPROVAL_LIMIT_EXCEEDED"] = ("অনুমোদনের সীমা অতিক্রম করা হয়েছে।", "Approval limit has been exceeded.")
        ,
        ["ABAC_POLICY_DENIED"] = ("অ্যাক্সেস নীতির শর্ত পূরণ হয়নি।", "Access policy conditions were not met.")
    };

    private static string DefaultMessage(string locale, string code)
    {
        if (FallbackMessages.TryGetValue(code, out var message)) return locale == "bn-BD" ? message.Bn : message.En;
        return locale == "bn-BD" ? "অনুরোধটি ব্যর্থ হয়েছে।" : "Request failed.";
    }

    public async Task<bool> CheckCompletenessAsync(CancellationToken ct = default)
    {
        var resources = await _resources.ListAsync(module: null, locale: null, tenantId: _tenantContext.TenantId, ct: ct);
        var published = resources.Where(r => r.Status == "Published").ToList();
        var keys = published.Select(r => (r.Module, r.ResourceKey, r.Version)).Distinct().ToList();
        return keys.Count > 0 && keys.All(k => published.Any(r => r.Module == k.Module && r.ResourceKey == k.ResourceKey && r.Version == k.Version && r.Locale == "bn-BD") && published.Any(r => r.Module == k.Module && r.ResourceKey == k.ResourceKey && r.Version == k.Version && r.Locale == "en"));
    }

    public async Task<LocalizationResource> SaveResourceAsync(Guid? tenantId, string module, string key, string locale, string text, Guid? actorUserId, int? version = null, CancellationToken ct = default)
    {
        locale = new LocaleFormatter().ResolveLocale(locale, null, null);
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(text)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Key and localized text are required.");
        var existing = (await _resources.ListAsync(module, locale, tenantId, ct)).Where(r => r.ResourceKey == key && r.Status == "Draft" && r.TenantId == tenantId).OrderByDescending(r => r.Version).FirstOrDefault();
        var next = version ?? ((await _resources.ListAsync(module, locale, tenantId, ct)).Where(r => r.ResourceKey == key).Max(r => (int?)r.Version) ?? 0) + 1;
        if (existing is not null)
        {
            existing.Text = text; existing.UpdatedByUserId = actorUserId; existing.UpdatedAtUtc = _clock.UtcNow;
            await _resources.UpdateAsync(existing, ct);
            await _uow.SaveChangesAsync(ct);
            return existing;
        }
        var resource = new LocalizationResource { TenantId = tenantId, Module = module, ResourceKey = key, Locale = locale, Version = next, Text = text, Status = "Draft", UpdatedByUserId = actorUserId, CreatedAtUtc = _clock.UtcNow, UpdatedAtUtc = _clock.UtcNow };
        await _resources.AddAsync(resource, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "localization.resource.save", "LocalizationResource", resource.Id.ToString(), actorUserId: actorUserId, details: new { module, key, locale, next }, ct: ct);
        return resource;
    }

    public async Task<LocalizationResource> PublishResourceAsync(Guid? tenantId, Guid resourceId, Guid? actorUserId, CancellationToken ct = default)
    {
        var resource = await _resources.GetByIdAsync(resourceId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Localization resource not found.");
        if (resource.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Localization resource belongs to another tenant or platform.");
        if (resource.Status == "Retired") throw new ErpException(409, ErrorCodes.Conflict, "Retired resource cannot be published.");
        resource.Status = "Published"; resource.PublishedAtUtc = _clock.UtcNow; resource.UpdatedAtUtc = _clock.UtcNow;
        await _resources.UpdateAsync(resource, ct);
        await _uow.SaveChangesAsync(ct);
        if (resource.TenantId.HasValue) await _invalidation.InvalidateTenantAsync(resource.TenantId.Value, "Localization", ct); else await _invalidation.InvalidatePlatformAsync("Localization", ct);
        if (resource.TenantId.HasValue) await _invalidation.InvalidateTenantAsync(resource.TenantId.Value, "EmailTemplates", ct); else await _invalidation.InvalidatePlatformAsync("EmailTemplates", ct);
        await _audit.AppendAsync(resource.TenantId, "localization.resource.publish", "LocalizationResource", resource.Id.ToString(), actorUserId: actorUserId, details: new { resource.Module, resource.ResourceKey, resource.Locale, resource.Version }, ct: ct);
        return resource;
    }

    public async Task<LocalizationResource> RetireResourceAsync(Guid? tenantId, Guid resourceId, Guid? actorUserId, CancellationToken ct = default)
    {
        var resource = await _resources.GetByIdAsync(resourceId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Localization resource not found.");
        if (resource.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Localization resource belongs to another tenant or platform.");
        resource.Status = "Retired"; resource.UpdatedAtUtc = _clock.UtcNow;
        await _resources.UpdateAsync(resource, ct);
        await _uow.SaveChangesAsync(ct);
        if (resource.TenantId.HasValue) await _invalidation.InvalidateTenantAsync(resource.TenantId.Value, "Localization", ct); else await _invalidation.InvalidatePlatformAsync("Localization", ct);
        await _audit.AppendAsync(resource.TenantId, "localization.resource.retire", "LocalizationResource", resource.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return resource;
    }

    public async Task<IReadOnlyList<LocalizationResource>> ListResourcesAsync(string? module, string? locale, Guid? tenantId, CancellationToken ct = default) => await _resources.ListAsync(module, locale, tenantId, ct);

    public async Task<NotificationTemplate> SaveTemplateAsync(Guid? tenantId, string module, string templateKey, string locale, string subject, string html, string text, Guid? actorUserId, CancellationToken ct = default)
    {
        locale = new LocaleFormatter().ResolveLocale(locale, null, null);
        var validation = TemplateRenderer.ValidateTemplate(subject + "\n" + html + "\n" + text);
        if (!validation.Valid) throw new ErpException(422, ErrorCodes.TemplatePlaceholderInvalid, validation.Error ?? "Invalid template");
        var existingList = await _templates.ListAsync(tenantId, templateKey, ct);
        var nextVersion = existingList.Where(t => t.TemplateKey == templateKey && t.Locale == locale && t.Module == module && t.TenantId == tenantId).Max(t => (int?)t.Version) ?? 0;
        var template = new NotificationTemplate { TenantId = tenantId, Module = module, TemplateKey = templateKey, Locale = locale, Version = nextVersion + 1, SubjectTemplate = subject, HtmlTemplate = html, TextTemplate = text, Status = "Draft", CreatedAtUtc = _clock.UtcNow };
        await _templates.AddAsync(template, ct);
        await _uow.SaveChangesAsync(ct);
        return template;
    }

    public async Task<NotificationTemplate> PublishTemplateAsync(Guid? tenantId, Guid templateId, Guid? actorUserId, CancellationToken ct = default)
    {
        var template = await _templates.GetByIdAsync(templateId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Template not found.");
        if (template.TenantId != tenantId) throw new ErpException(403, ErrorCodes.Forbidden, "Notification template belongs to another tenant or platform.");
        template.Status = "Published"; template.PublishedAtUtc = _clock.UtcNow;
        await _templates.UpdateAsync(template, ct);
        await _uow.SaveChangesAsync(ct);
        if (template.TenantId.HasValue) await _invalidation.InvalidateTenantAsync(template.TenantId.Value, "EmailTemplates", ct); else await _invalidation.InvalidatePlatformAsync("EmailTemplates", ct);
        await _audit.AppendAsync(template.TenantId, "localization.template.publish", "NotificationTemplate", template.Id.ToString(), actorUserId: actorUserId, details: new { template.TemplateKey, template.Locale, template.Version }, ct: ct);
        return template;
    }

    public async Task<IReadOnlyList<NotificationTemplate>> ListTemplatesAsync(Guid? tenantId, string? templateKey, CancellationToken ct = default) => await _templates.ListAsync(tenantId, templateKey, ct);
}
