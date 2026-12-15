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

    public async Task<string> GetTextAsync(Guid? tenantId, string module, string key, string? requestedLocale, string? userPreference, string? tenantDefault, CancellationToken ct = default)
    {
        var locale = _formatter.ResolveLocale(requestedLocale, userPreference, tenantDefault);
        var cacheKey = $"{module}:{key}:{locale}";
        return await _cache.GetOrCreateAsync(tenantId?.ToString("D") ?? "platform", "Localization", cacheKey, async token =>
        {
            var resource = await _resources.GetPublishedAsync(module, key, locale, token);
            if (resource is null && locale != "en") resource = await _resources.GetPublishedAsync(module, key, "en", token);
            return resource?.Text ?? key;
        }, new CachePolicy(3600), ct);
    }

    public async Task<string> GetMessageAsync(Guid? tenantId, string code, string? requestedLocale, string? userPreference, string? tenantDefault, CancellationToken ct = default)
    {
        var locale = _formatter.ResolveLocale(requestedLocale, userPreference, tenantDefault);
        var tenantKey = tenantId?.ToString("D") ?? "platform";
        var text = await _cache.GetOrCreateAsync(tenantKey, "Localization", $"error:{code}:{locale}", async token =>
        {
            var r = await _resources.GetPublishedAsync("Core", "error." + code, locale, token) ?? await _resources.GetPublishedAsync("Core", "error." + code, "en", token);
            return r?.Text ?? DefaultMessages(locale, code);
        }, new CachePolicy(3600), ct);
        return text;
    }

    private static string DefaultMessages(string locale, string code)
    {
        var isBn = locale == "bn-BD";
        return code switch
        {
            ErrorCodes.Unauthenticated => isBn ? "প্রমাণীকরণ প্রয়োজন।" : "Authentication is required.",
            ErrorCodes.Forbidden => isBn ? "এই কাজের অনুমতি নেই।" : "You are not permitted to perform this action.",
            ErrorCodes.NotFound => isBn ? "রিসোর্সটি পাওয়া যায়নি।" : "Resource not found.",
            ErrorCodes.Conflict => isBn ? "বর্তমান অবস্থার সাথে সংঘর্ষ হয়েছে।" : "The request conflicts with the current state.",
            ErrorCodes.ValidationFailed => isBn ? "ইনপুট যাচাই ব্যর্থ হয়েছে।" : "Validation failed.",
            ErrorCodes.MfaRequired => isBn ? "প্রশাসক অ্যাকাউন্টের জন্য MFA প্রয়োজন।" : "MFA enrollment and verification is required for administrator accounts.",
            ErrorCodes.AccountLocked => isBn ? "অ্যাকাউন্ট লক করা হয়েছে।" : "Account is locked.",
            ErrorCodes.TenantMismatch => isBn ? "টেন্যান্ট প্রসঙ্গ মেলেনি।" : "Tenant context mismatch.",
            ErrorCodes.TenantCodeConflict => isBn ? "টেন্যান্ট কোড ইতিমধ্যে ব্যবহৃত।" : "Tenant code already exists.",
            ErrorCodes.LegalReviewRequired => isBn ? "আইনগত পর্যালোচনা রেফারেন্স প্রয়োজন।" : "Legal review reference is required before approval.",
            ErrorCodes.LegalMinimumViolation => isBn ? "বাংলাদেশের বাধ্যতামূলক আইনগত ন্যূনতমের নিচে মান নির্ধারণ করা যায় না।" : "Value cannot be below the mandatory Bangladesh legal minimum.",
            ErrorCodes.PermissionDenied => isBn ? "অনুমতি নেই।" : "Permission denied.",
            ErrorCodes.SelfApprovalNotAllowed => isBn ? "নিজের অনুমোদন দেওয়া যাবে না।" : "Self-approval is not allowed.",
            ErrorCodes.InvitationExpired => isBn ? "আমন্ত্রণের সময় শেষ হয়েছে।" : "Invitation expired.",
            ErrorCodes.TemplatePlaceholderInvalid => isBn ? "টেমপ্লেট প্লেসহোল্ডার অবৈধ।" : "Template placeholder is invalid.",
            _ => isBn ? "অনুরোধ ব্যর্থ হয়েছে।" : "Request failed."
        };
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
        var existing = (await _resources.ListAsync(module, locale, tenantId, ct)).Where(r => r.ResourceKey == key && r.Status == "Draft").OrderByDescending(r => r.Version).FirstOrDefault();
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

    public async Task<LocalizationResource> PublishResourceAsync(Guid resourceId, Guid? actorUserId, CancellationToken ct = default)
    {
        var resource = await _resources.GetByIdAsync(resourceId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Localization resource not found.");
        if (resource.Status == "Retired") throw new ErpException(409, ErrorCodes.Conflict, "Retired resource cannot be published.");
        resource.Status = "Published"; resource.PublishedAtUtc = _clock.UtcNow; resource.UpdatedAtUtc = _clock.UtcNow;
        await _resources.UpdateAsync(resource, ct);
        await _uow.SaveChangesAsync(ct);
        if (resource.TenantId.HasValue) await _invalidation.InvalidateTenantAsync(resource.TenantId.Value, "Localization", ct); else await _invalidation.InvalidatePlatformAsync("Localization", ct);
        if (resource.TenantId.HasValue) await _invalidation.InvalidateTenantAsync(resource.TenantId.Value, "EmailTemplates", ct); else await _invalidation.InvalidatePlatformAsync("EmailTemplates", ct);
        await _audit.AppendAsync(resource.TenantId, "localization.resource.publish", "LocalizationResource", resource.Id.ToString(), actorUserId: actorUserId, details: new { resource.Module, resource.ResourceKey, resource.Locale, resource.Version }, ct: ct);
        return resource;
    }

    public async Task<LocalizationResource> RetireResourceAsync(Guid resourceId, Guid? actorUserId, CancellationToken ct = default)
    {
        var resource = await _resources.GetByIdAsync(resourceId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Localization resource not found.");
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

    public async Task<NotificationTemplate> PublishTemplateAsync(Guid templateId, Guid? actorUserId, CancellationToken ct = default)
    {
        var template = await _templates.GetByIdAsync(templateId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Template not found.");
        template.Status = "Published"; template.PublishedAtUtc = _clock.UtcNow;
        await _templates.UpdateAsync(template, ct);
        await _uow.SaveChangesAsync(ct);
        if (template.TenantId.HasValue) await _invalidation.InvalidateTenantAsync(template.TenantId.Value, "EmailTemplates", ct); else await _invalidation.InvalidatePlatformAsync("EmailTemplates", ct);
        await _audit.AppendAsync(template.TenantId, "localization.template.publish", "NotificationTemplate", template.Id.ToString(), actorUserId: actorUserId, details: new { template.TemplateKey, template.Locale, template.Version }, ct: ct);
        return template;
    }

    public async Task<IReadOnlyList<NotificationTemplate>> ListTemplatesAsync(Guid? tenantId, string? templateKey, CancellationToken ct = default) => await _templates.ListAsync(tenantId, templateKey, ct);
}
