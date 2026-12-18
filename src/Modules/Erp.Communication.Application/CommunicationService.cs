using System.Text.Json;
using System.Text.RegularExpressions;
using Erp.Domain.Entities;

namespace Erp.Application;

public interface IEmailQueueOptions
{
    string DefaultFromAddress { get; }
}

public sealed class CommunicationService : ICommunicationService
{
    private readonly IEmailQueueRepository _queue;
    private readonly IEmailProviderConfigurationRepository _providers;
    private readonly INotificationTemplateRepository _templates;
    private readonly ITenantRepository _tenants;
    private readonly ILocaleFormatter _formatter;
    private readonly IClock _clock;
    private readonly IUnitOfWork _uow;
    private readonly IEmailQueueMetrics _metrics;
    private readonly ISecretProtector _protector;
    private readonly IEmailQueueOptions _emailOptions;
    private readonly ICacheService _cache;

    public CommunicationService(IEmailQueueRepository queue, IEmailProviderConfigurationRepository providers,
        INotificationTemplateRepository templates, ITenantRepository tenants, ILocaleFormatter formatter,
        IClock clock, IUnitOfWork uow, IEmailQueueMetrics metrics, ISecretProtector protector, IEmailQueueOptions emailOptions, ICacheService cache)
    {
        _queue = queue; _providers = providers; _templates = templates; _tenants = tenants;
        _formatter = formatter; _clock = clock; _uow = uow; _metrics = metrics;
        _protector = protector; _emailOptions = emailOptions; _cache = cache;
    }

    public Task<EmailQueueMessage> EnqueueAsync(EmailEnqueueRequest request, CancellationToken ct = default) => EnqueueCoreAsync(request, save: true, ct);

    private async Task<EmailQueueMessage> EnqueueCoreAsync(EmailEnqueueRequest request, bool save, CancellationToken ct = default)
    {
        if (request.TenantId == Guid.Empty) throw new ErpException(422, ErrorCodes.ValidationFailed, "Tenant context is required for email.");
        if (string.IsNullOrWhiteSpace(request.ToAddress) || !Regex.IsMatch(request.ToAddress, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Valid recipient email is required.");
        if (string.IsNullOrWhiteSpace(request.Subject) || (string.IsNullOrWhiteSpace(request.HtmlBody) && string.IsNullOrWhiteSpace(request.TextBody)))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Subject and content are required.");
        var provider = request.ProviderConfigurationId.HasValue
            ? await _providers.GetByIdAsync(request.ProviderConfigurationId.Value, ct)
            : await _providers.GetActiveDefaultAsync(request.TenantId, ct);
        if (provider is not null && provider.TenantId != request.TenantId)
            throw new ErpException(404, ErrorCodes.NotFound, "Email provider configuration not found for tenant.");
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await _queue.FindByIdempotencyAsync(request.TenantId, request.IdempotencyKey!, ct);
            if (existing is not null)
            {
                var samePayload = string.Equals(existing.ToAddress, request.ToAddress.Trim(), StringComparison.OrdinalIgnoreCase)
                    && string.Equals(existing.Subject, request.Subject, StringComparison.Ordinal)
                    && string.Equals(existing.HtmlBody, request.HtmlBody, StringComparison.Ordinal)
                    && string.Equals(existing.TextBody, request.TextBody, StringComparison.Ordinal)
                    && string.Equals(existing.TemplateKey, request.TemplateKey ?? "Custom", StringComparison.OrdinalIgnoreCase);
                if (!samePayload) throw new ErpException(409, ErrorCodes.IdempotencyConflict, "Idempotency key reused with different email payload.");
                return existing;
            }
        }
        var templateValidation = TemplateRenderer.ValidateTemplate(request.Subject + "\n" + request.HtmlBody + "\n" + request.TextBody);
        if (!templateValidation.Valid) throw new ErpException(422, ErrorCodes.TemplatePlaceholderInvalid, templateValidation.Error ?? "Invalid template placeholder.");
        var defaultFrom = _emailOptions.DefaultFromAddress;
        var message = new EmailQueueMessage
        {
            TenantId = request.TenantId,
            ToAddress = request.ToAddress.Trim(),
            ToDisplayName = request.ToDisplayName,
            Cc = request.Cc,
            Bcc = request.Bcc,
            FromAddress = string.IsNullOrWhiteSpace(request.FromAddress) ? provider?.FromAddress ?? defaultFrom : request.FromAddress,
            FromName = request.FromName ?? provider?.FromName,
            ReplyTo = request.ReplyTo ?? provider?.ReplyTo,
            Subject = request.Subject,
            HtmlBody = request.HtmlBody,
            TextBody = request.TextBody,
            TemplateKey = request.TemplateKey ?? "Custom",
            Locale = _formatter.ResolveLocale(request.Locale, null, null),
            TemplateVersion = request.TemplateVersion,
            TemplateDataProtected = string.IsNullOrWhiteSpace(request.TemplateData) ? null : _protector.Protect(request.TemplateData),
            ProviderConfigurationId = request.ProviderConfigurationId ?? provider?.Id,
            Status = Statuses.EmailQueued,
            Priority = request.Priority,
            ScheduledForUtc = request.ScheduledForUtc,
            AvailableAtUtc = request.ScheduledForUtc ?? _clock.UtcNow,
            MaxAttempts = request.MaxAttempts ?? 5,
            IdempotencyKey = request.IdempotencyKey,
            CorrelationId = request.CorrelationId,
            CreatedByUserId = request.CreatedByUserId,
            CreatedAtUtc = _clock.UtcNow,
            UpdatedAtUtc = _clock.UtcNow
        };
        await _queue.AddAsync(message, ct);
        if (save) await _uow.SaveChangesAsync(ct);
        return message;
    }

    public async Task<EmailQueueMessage> EnqueueLocalizedAsync(Guid tenantId, string toAddress, string? toName, string recipientLocale, string templateKey, Dictionary<string, string> data, string? idempotencyKey, Guid? createdByUserId, int priority = 5, DateTime? scheduledForUtc = null, bool deferSave = false, int maxAttempts = 5, CancellationToken ct = default)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct);
        var locale = _formatter.ResolveLocale(recipientLocale, null, tenant?.DefaultLanguage);
        var tenantKey = tenantId.ToString("D");
        var templateCacheKey = "tpl:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(templateKey + ":" + locale))).ToLowerInvariant()[..24];
        var template = await _cache.GetOrCreateAsync(tenantKey, "EmailTemplates", templateCacheKey, async token =>
                await _templates.GetPublishedAsync(tenantId, templateKey, locale, _clock.UtcNow, token)
                ?? await _templates.GetPublishedAsync(tenantId, templateKey, "en", _clock.UtcNow, token), new CachePolicy(600), ct);
        string subject, html, text; int version;
        if (template is not null)
        {
            subject = TemplateRenderer.Render(template.SubjectTemplate, data, locale);
            html = TemplateRenderer.Render(template.HtmlTemplate, data, locale);
            text = TemplateRenderer.Render(template.TextTemplate, data, locale);
            version = template.Version;
        }
        else
        {
            (subject, html, text, version) = BuildFallback(templateKey, locale, data);
        }
        var provider = await _providers.GetActiveDefaultAsync(tenantId, ct);
        var defaultFrom = _emailOptions.DefaultFromAddress;
        return await EnqueueCoreAsync(new EmailEnqueueRequest(tenantId, toAddress, toName, null, null,
            provider?.FromAddress ?? defaultFrom, provider?.FromName ?? "ERP Core Platform", provider?.ReplyTo,
            subject, html, text, templateKey, locale, version, null, provider?.Id, Statuses.EmailQueued, priority, scheduledForUtc, maxAttempts, idempotencyKey, Guid.NewGuid().ToString("N"), createdByUserId), save: !deferSave, ct);
    }

    public async Task<EmailQueueMessage> EnqueueTestAsync(Guid tenantId, string toAddress, string locale, Guid? createdByUserId, CancellationToken ct = default)
    {
        if (!Regex.IsMatch(toAddress ?? string.Empty, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Valid recipient email is required.");
        return await EnqueueLocalizedAsync(tenantId, toAddress ?? string.Empty, null, locale, "TestEmail",
            new Dictionary<string, string> { ["tenant"] = "ERP_net_23", ["time"] = _formatter.FormatDate(_clock.UtcNow, locale) },
            "test-email-" + Guid.NewGuid().ToString("N"), createdByUserId, priority: 10, deferSave: false, ct: ct);
    }

    private (string Subject, string Html, string Text, int Version) BuildFallback(string templateKey, string locale, Dictionary<string, string> data)
    {
        var isBn = locale == "bn-BD";
        var name = data.TryGetValue("name", out var n) ? n : "";
        var tenant = data.TryGetValue("tenant", out var t) ? t : "ERP_net_23";
        var token = data.TryGetValue("token", out var tk) ? tk : "";
        return templateKey switch
        {
            "Invite" when isBn => ($"আপনাকে {tenant}-এ আমন্ত্রণ জানানো হয়েছে", $"<p>স্বাগতম {name}, আপনি {tenant}-এ যোগদানের জন্য আমন্ত্রিত হয়েছেন। টোকেন: {token}</p>", $"স্বাগতম {name}, আপনি {tenant}-এ যোগদানের জন্য আমন্ত্রিত হয়েছেন। টোকেন: {token}", 1),
            "Invite" => ($"You are invited to {tenant}", $"<p>Welcome {name}, you have been invited to join {tenant}. Token: {token}</p>", $"Welcome {name}, you have been invited to join {tenant}. Token: {token}", 1),
            "PasswordRecovery" when isBn => ($"{tenant} পাসওয়ার্ড পুনরুদ্ধার", $"<p>পাসওয়ার্ড পুনরুদ্ধারের টোকেন: {token}</p>", $"পাসওয়ার্ড পুনরুদ্ধারের টোকেন: {token}", 1),
            "PasswordRecovery" => ($"{tenant} password recovery", $"<p>Password recovery token: {token}</p>", $"Password recovery token: {token}", 1),
            "TestEmail" when isBn => ($"{tenant} পরীক্ষামূলক ইমেইল", $"<p>এটি একটি পরীক্ষামূলক ইমেইল।</p>", "এটি একটি পরীক্ষামূলক ইমেইল।", 1),
            "TestEmail" => ($"{tenant} test email", "<p>This is a test email.</p>", "This is a test email.", 1),
            _ when isBn => ($"{tenant} বিজ্ঞপ্তি", $"<p>{System.Net.WebUtility.HtmlEncode(data.GetValueOrDefault("message", ""))}</p>", data.GetValueOrDefault("message", ""), 1),
            _ => ($"{tenant} notification", $"<p>{System.Net.WebUtility.HtmlEncode(data.GetValueOrDefault("message", ""))}</p>", data.GetValueOrDefault("message", ""), 1)
        };
    }
}

public sealed class EmailQueueAdminService
{
    private readonly IEmailQueueRepository _queue;
    private readonly IEmailDeliveryAttemptRepository _attempts;
    private readonly IEmailSuppressionRepository _suppressions;
    private readonly IEmailProviderConfigurationRepository _providers;
    private readonly IAuditService _audit;
    private readonly IClock _clock;
    private readonly IUnitOfWork _uow;

    public EmailQueueAdminService(IEmailQueueRepository queue, IEmailDeliveryAttemptRepository attempts, IEmailSuppressionRepository suppressions,
        IEmailProviderConfigurationRepository providers, IAuditService audit, IClock clock, IUnitOfWork uow)
    { _queue = queue; _attempts = attempts; _suppressions = suppressions; _providers = providers; _audit = audit; _clock = clock; _uow = uow; }

    public async Task<EmailProviderConfiguration> SaveProviderAsync(Guid tenantId, string host, int port, bool useTls, string username, string fromAddress, string fromName, string replyTo, Guid? secretReferenceId, int maxPerCycle, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(fromAddress)) throw new ErpException(422, ErrorCodes.ValidationFailed, "From address is required.");
        var existing = (await _providers.ListByTenantAsync(tenantId, ct)).FirstOrDefault(p => p.IsDefault && p.IsActive);
        EmailProviderConfiguration config;
        var isNew = existing is null;
        if (isNew)
        {
            config = new EmailProviderConfiguration { TenantId = tenantId, IsDefault = true, IsActive = true };
        }
        else config = existing!;
        config.Host = host; config.Port = port; config.UseTls = useTls; config.Username = username; config.FromAddress = fromAddress; config.FromName = fromName; config.ReplyTo = replyTo; config.SecretReferenceId = secretReferenceId; config.MaxPerCycle = maxPerCycle > 0 ? maxPerCycle : 50;
        if (isNew) await _providers.AddAsync(config, ct);
        else await _providers.UpdateAsync(config, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "email.provider.save", "EmailProviderConfiguration", config.Id.ToString(), actorUserId: actorUserId, details: new { host, port, useTls, fromAddress, secretReferenceId }, ct: ct);
        return config;
    }

    public async Task<IReadOnlyList<EmailProviderConfiguration>> ListProvidersAsync(Guid tenantId, CancellationToken ct = default) => await _providers.ListByTenantAsync(tenantId, ct);

    public async Task<EmailProviderConfiguration> UpdateProviderAsync(Guid tenantId, Guid id, string host, int port, bool useTls, string username, string fromAddress, string fromName, string replyTo, Guid? secretReferenceId, int maxPerCycle, bool isActive, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(fromAddress)) throw new ErpException(422, ErrorCodes.ValidationFailed, "From address is required.");
        var config = await _providers.GetByIdAsync(id, ct);
        if (config is null || config.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Email provider not found.");
        config.Host = host; config.Port = port; config.UseTls = useTls; config.Username = username; config.FromAddress = fromAddress; config.FromName = fromName;
        config.ReplyTo = replyTo; config.SecretReferenceId = secretReferenceId; config.MaxPerCycle = maxPerCycle > 0 ? maxPerCycle : 50; config.IsActive = isActive;
        await _providers.UpdateAsync(config, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "email.provider.update", "EmailProviderConfiguration", config.Id.ToString(), actorUserId: actorUserId, details: new { host, port, isActive, fromAddress }, ct: ct);
        return config;
    }

    public async Task DeleteProviderAsync(Guid tenantId, Guid id, Guid? actorUserId, CancellationToken ct = default)
    {
        var config = await _providers.GetByIdAsync(id, ct);
        if (config is null || config.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Email provider not found.");
        await _providers.DeleteAsync(config, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "email.provider.delete", "EmailProviderConfiguration", id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public async Task<IReadOnlyList<EmailQueueMessage>> ListQueueAsync(Guid tenantId, string? status, int page, int pageSize, CancellationToken ct = default) => await _queue.ListAsync(tenantId, status, page, pageSize, ct);
    public async Task<int> CountQueueAsync(Guid tenantId, string? status, CancellationToken ct = default) => await _queue.CountAsync(tenantId, status, ct);
    public async Task<IReadOnlyList<EmailQueueMessage>> ListQueueFilteredAsync(Guid tenantId, string? status, string? recipientSearch, int page, int pageSize, CancellationToken ct = default) => await _queue.ListFilteredAsync(tenantId, status, recipientSearch, page, pageSize, ct);
    public async Task<int> CountQueueFilteredAsync(Guid tenantId, string? status, string? recipientSearch, CancellationToken ct = default) => await _queue.CountFilteredAsync(tenantId, status, recipientSearch, ct);

    public async Task<object> InspectAsync(Guid tenantId, Guid messageId, CancellationToken ct = default)
    {
        var message = await _queue.GetByIdWithTenantAsync(tenantId, messageId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Queue message not found.");
        var attempts = await _attempts.ListByMessageAsync(message.Id, ct);
        return new
        {
            message.Id,
            message.TenantId,
            message.Status,
            message.Priority,
            message.ToAddress,
            message.FromAddress,
            message.Subject,
            message.TemplateKey,
            message.Locale,
            message.TemplateVersion,
            message.ScheduledForUtc,
            message.AvailableAtUtc,
            message.NextAttemptAtUtc,
            message.AttemptCount,
            message.MaxAttempts,
            message.ProviderMessageId,
            message.IdempotencyKey,
            message.CorrelationId,
            message.CreatedAtUtc,
            message.UpdatedAtUtc,
            message.SentAtUtc,
            message.LastErrorCode,
            message.LastErrorMessageMasked,
            SafePreview = message.TextBody.Length > 200 ? message.TextBody[..200] + "..." : message.TextBody,
            Attempts = attempts
        };
    }

    public async Task<EmailQueueMessage> CancelAsync(Guid tenantId, Guid messageId, Guid? actorUserId, CancellationToken ct = default)
    {
        var message = await _queue.GetByIdWithTenantAsync(tenantId, messageId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Queue message not found.");
        if (message.Status is Statuses.EmailSent or Statuses.EmailCancelled or Statuses.EmailDeadLettered or Statuses.EmailSuppressed)
            throw new ErpException(409, ErrorCodes.Conflict, "Message is already terminal.");
        if (message.Status == Statuses.EmailProcessing)
            throw new ErpException(409, ErrorCodes.Conflict, "Message is currently being processed.");
        message.Status = Statuses.EmailCancelled; message.UpdatedAtUtc = _clock.UtcNow;
        await _queue.UpdateAsync(message, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "email.queue.cancel", "EmailQueueMessage", message.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return message;
    }

    public async Task<EmailQueueMessage> RetryAsync(Guid tenantId, Guid messageId, Guid? actorUserId, CancellationToken ct = default)
    {
        var message = await _queue.GetByIdWithTenantAsync(tenantId, messageId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Queue message not found.");
        if (message.Status is not (Statuses.EmailDeadLettered or Statuses.EmailFailed))
            throw new ErpException(409, ErrorCodes.Conflict, "Only failed or dead-lettered messages can be retried.");
        message.Status = Statuses.EmailQueued; message.AvailableAtUtc = _clock.UtcNow; message.NextAttemptAtUtc = null; message.AttemptCount = 0;
        message.LockOwner = null; message.LockLeaseExpiresAtUtc = null; message.LastErrorCode = null; message.LastErrorMessageMasked = null; message.UpdatedAtUtc = _clock.UtcNow;
        await _queue.UpdateAsync(message, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "email.queue.retry", "EmailQueueMessage", message.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return message;
    }

    public async Task<EmailSuppression> AddSuppressionAsync(Guid tenantId, string email, string reason, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Email is required.");
        var normalized = email.Trim().ToLowerInvariant();
        if (await _suppressions.GetByEmailAsync(tenantId, normalized, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Email already suppressed.");
        var suppression = new EmailSuppression { TenantId = tenantId, EmailAddress = normalized, Reason = string.IsNullOrWhiteSpace(reason) ? "Manual" : reason, CreatedAtUtc = _clock.UtcNow };
        await _suppressions.AddAsync(suppression, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "email.suppression.add", "EmailSuppression", suppression.Id.ToString(), actorUserId: actorUserId, details: new { email = normalized, reason }, ct: ct);
        return suppression;
    }

    public async Task<IReadOnlyList<EmailSuppression>> ListSuppressionsAsync(Guid tenantId, CancellationToken ct = default) => await _suppressions.ListByTenantAsync(tenantId, ct);

    public async Task RemoveSuppressionAsync(Guid tenantId, Guid id, Guid? actorUserId, CancellationToken ct = default)
    {
        var suppression = (await _suppressions.ListByTenantAsync(tenantId, ct)).FirstOrDefault(s => s.Id == id);
        if (suppression is null) throw new ErpException(404, ErrorCodes.NotFound, "Email suppression not found.");
        await _suppressions.DeleteAsync(suppression, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "email.suppression.remove", "EmailSuppression", id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public async Task<IReadOnlyList<EmailDeliveryAttempt>> ListAttemptsAsync(Guid tenantId, Guid messageId, CancellationToken ct = default)
    {
        var message = await _queue.GetByIdWithTenantAsync(tenantId, messageId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Queue message not found.");
        return await _attempts.ListByMessageAsync(message.Id, ct);
    }
}
