using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace Erp.Modules.Crm.Application;

public sealed partial class CrmService
{
    private readonly ICrmCustomerRepository _customers;
    private readonly ICrmProductRepository _products;
    private readonly ICrmPriceListRepository _priceLists;
    private readonly ICrmSalespersonRepository _salespeople;
    private readonly ICrmDealRepository _deals;
    private readonly ICrmQuotationRepository _quotations;
    private readonly ICrmIdempotencyRepository _idempotency;
    private readonly ICrmNoticeLogRepository _notices;
    private readonly ICrmSettingsRepository _settings;
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;
    private readonly ICommunicationService _communication;
    private readonly INotificationMessageRepository _notifications;
    private readonly IAuthorizationService _authorization;
    private readonly ITenantContext _context;
    private readonly IClock _clock;
    private readonly ILocaleFormatter _formatter;
    private readonly ILocalizationService _localization;
    private readonly ICacheService _cache;
    private readonly ICacheInvalidationService _invalidation;
    private readonly ICrmPdfRenderer _pdfRenderer;
    private readonly IDocumentStorage _storage;
    private readonly IUserRepository _users;
    private readonly ITenantRepository _tenants;
    private readonly IRoleAssignmentRepository _assignments;
    private readonly IRoleRepository _roles;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IDocumentRepository _documents;
    private readonly CrmDemoDataSeeder _demoSeeder;
    private readonly IConfiguration _configuration;

    public CrmService(
        ICrmCustomerRepository customers,
        ICrmProductRepository products,
        ICrmPriceListRepository priceLists,
        ICrmSalespersonRepository salespeople,
        ICrmDealRepository deals,
        ICrmQuotationRepository quotations,
        ICrmIdempotencyRepository idempotency,
        ICrmNoticeLogRepository notices,
        ICrmSettingsRepository settings,
        IUnitOfWork uow,
        IAuditService audit,
        ICommunicationService communication,
        INotificationMessageRepository notifications,
        IAuthorizationService authorization,
        ITenantContext context,
        IClock clock,
        ILocaleFormatter formatter,
        ILocalizationService localization,
        ICacheService cache,
        ICacheInvalidationService invalidation,
        ICrmPdfRenderer pdfRenderer,
        IDocumentStorage storage,
        IUserRepository users,
        ITenantRepository tenants,
        IRoleAssignmentRepository assignments,
        IRoleRepository roles,
        ITenantMembershipRepository memberships,
        IDocumentRepository documents,
        CrmDemoDataSeeder demoSeeder,
        IConfiguration configuration)
    {
        _customers = customers; _products = products; _priceLists = priceLists; _salespeople = salespeople;
        _deals = deals; _quotations = quotations; _idempotency = idempotency; _notices = notices; _settings = settings;
        _uow = uow; _audit = audit; _communication = communication; _notifications = notifications;
        _authorization = authorization; _context = context; _clock = clock; _formatter = formatter;
        _localization = localization; _cache = cache; _invalidation = invalidation; _pdfRenderer = pdfRenderer;
        _storage = storage; _users = users; _tenants = tenants; _assignments = assignments; _roles = roles; _memberships = memberships; _documents = documents; _demoSeeder = demoSeeder;
        _configuration = configuration;
    }

    private static JsonSerializerOptions JsonOpts => new(JsonSerializerDefaults.Web);

    private (Guid TenantId, Guid UserId) ActorIds()
    {
        var tenantId = _context.TenantId ?? throw new ErpException(403, ErrorCodes.TenantContextRequired, "Tenant context is required.");
        var userId = _context.UserId ?? throw new ErpException(401, ErrorCodes.Unauthenticated, "Authentication is required.");
        return (tenantId, userId);
    }

    private async Task RequireAsync(Guid tenantId, string permission, string? resourceType = null, string? resourceId = null, CancellationToken ct = default)
    {
        var userId = _context.UserId ?? throw new ErpException(401, ErrorCodes.Unauthenticated, "Authentication is required.");
        var decision = await _authorization.AuthorizeAsync(tenantId, userId, _context.MembershipId, permission, resourceType, resourceId, null, ct);
        if (!decision.Allowed)
        {
            var status = decision.Code == ErrorCodes.Unauthenticated ? 401 : 403;
            throw new ErpException(status, decision.Code, decision.Reason);
        }
    }

    private async Task<bool> IsDirectorAsync(Guid tenantId, Guid? membershipId, CancellationToken ct = default)
    {
        if (!membershipId.HasValue) return false;
        var assignments = await _assignments.ListByMembershipAsync(membershipId.Value, ct);
        foreach (var assignment in assignments)
        {
            var role = await _roles.GetByIdAsync(assignment.RoleId, ct);
            if (role is not null && string.Equals(role.Code, CrmConstants.RoleCodes.SalesDirector, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private async Task<CrmSalesperson?> CurrentSalespersonAsync(Guid tenantId, Guid userId, Guid? membershipId, CancellationToken ct = default)
    {
        if (membershipId.HasValue)
        {
            var byMembership = await _salespeople.GetByMembershipIdAsync(tenantId, membershipId.Value, ct);
            if (byMembership is not null) return byMembership;
        }
        return await _salespeople.GetByUserIdAsync(tenantId, userId, ct);
    }

    private static ErpException NotFound() => new(404, ErrorCodes.ResourceNotFound, "Resource not found.");

    private async Task<CrmDeal> GetAccessibleDealAsync(Guid tenantId, Guid userId, Guid? membershipId, Guid dealId, CancellationToken ct = default)
    {
        var deal = await _deals.GetByIdAsync(tenantId, dealId, ct) ?? throw NotFound();
        if (await IsDirectorAsync(tenantId, membershipId, ct)) return deal;
        var salesperson = await CurrentSalespersonAsync(tenantId, userId, membershipId, ct);
        if (salesperson is null || deal.OwnerSalespersonId != salesperson.Id) throw NotFound();
        return deal;
    }

    private async Task<CrmQuotation> GetAccessibleQuotationAsync(Guid tenantId, Guid userId, Guid? membershipId, Guid quotationId, CancellationToken ct = default)
    {
        var quotation = await _quotations.GetByIdAsync(tenantId, quotationId, ct) ?? throw NotFound();
        var deal = await _deals.GetByIdAsync(tenantId, quotation.DealId, ct);
        if (deal is null) throw NotFound();
        if (await IsDirectorAsync(tenantId, membershipId, ct)) return quotation;
        var salesperson = await CurrentSalespersonAsync(tenantId, userId, membershipId, ct);
        if (salesperson is null || deal.OwnerSalespersonId != salesperson.Id) throw NotFound();
        return quotation;
    }

    private async Task<T> MetadataAsync<T>(Guid tenantId, string key, Func<Task<T>> loader, CancellationToken ct)
        => await _cache.GetOrCreateAsync(tenantId.ToString("D"), "CrmMetadata", key, _ => loader(), new CachePolicy(600), ct);

    private async Task InvalidateMetadataAsync(Guid tenantId, CancellationToken ct)
    {
        await _invalidation.InvalidateTenantAsync(tenantId, "CrmMetadata", ct);
        await _cache.CacheMetricsAsync("invalidation", "CrmMetadata");
    }

    private async Task<string> ResolveRecipientLocaleAsync(Guid tenantId, Guid recipientUserId, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(recipientUserId, ct);
        var tenant = await _tenants.GetByIdAsync(tenantId, ct);
        return _formatter.ResolveLocale(user?.PreferredLanguage, null, tenant?.DefaultLanguage);
    }

    private async Task<(string Locale, string Text)> LocalizeForUserAsync(Guid tenantId, Guid recipientUserId, string resourceKey, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(recipientUserId, ct);
        var tenant = await _tenants.GetByIdAsync(tenantId, ct);
        var locale = _formatter.ResolveLocale(user?.PreferredLanguage, null, tenant?.DefaultLanguage);
        var text = await _localization.GetTextAsync(tenantId, "CRM", resourceKey, locale, user?.PreferredLanguage, tenant?.DefaultLanguage, ct);
        return (locale, text);
    }

    private async Task<Dictionary<string, string>> GetRawSettingsAsync(Guid tenantId, CancellationToken ct)
    {
        return await MetadataAsync(tenantId, "settings", async () =>
        {
            var stored = await _settings.ListByTenantAsync(tenantId, ct);
            var result = new Dictionary<string, string>(CrmConstants.SettingDefaults, StringComparer.Ordinal);
            foreach (var setting in stored) result[setting.Key] = setting.Value;
            return result;
        }, ct);
    }

    private async Task<decimal> GetDecimalSettingAsync(Guid tenantId, string key, decimal fallback, CancellationToken ct)
    {
        var raw = await GetRawSettingsAsync(tenantId, ct);
        if (raw.TryGetValue(key, out var value) && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)) return parsed;
        return fallback;
    }

    private async Task<int> GetIntSettingAsync(Guid tenantId, string key, int fallback, CancellationToken ct)
    {
        var raw = await GetRawSettingsAsync(tenantId, ct);
        if (raw.TryGetValue(key, out var value) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)) return parsed;
        return fallback;
    }

    private async Task<bool> GetBoolSettingAsync(Guid tenantId, string key, bool fallback, CancellationToken ct)
    {
        var raw = await GetRawSettingsAsync(tenantId, ct);
        if (raw.TryGetValue(key, out var value) && bool.TryParse(value, out var parsed)) return parsed;
        return fallback;
    }

    private async Task<string> GetSettingStringAsync(Guid tenantId, string key, string fallback, CancellationToken ct)
    {
        var raw = await GetRawSettingsAsync(tenantId, ct);
        return raw.TryGetValue(key, out var value) ? value : fallback;
    }

    private async Task<decimal> ThresholdAsync(Guid tenantId, CancellationToken ct) => await GetDecimalSettingAsync(tenantId, "Crm:Quotation:ApprovalThreshold", 100000m, ct);
    private async Task<int> ValidityDaysAsync(Guid tenantId, CancellationToken ct) => Math.Max(1, await GetIntSettingAsync(tenantId, "Crm:Quotation:ValidityDays", 15, ct));
    private async Task<int> IdempotencyLifetimeDaysAsync(Guid tenantId, CancellationToken ct) => Math.Max(1, await GetIntSettingAsync(tenantId, "Crm:Idempotency:LifetimeDays", 30, ct));
    private async Task<int> ExpiringSoonDaysAsync(Guid tenantId, CancellationToken ct) => Math.Max(1, await GetIntSettingAsync(tenantId, "Crm:Quotation:ExpiringSoonDays", 3, ct));

    private async Task AppendAuditAsync(Guid tenantId, string action, string resourceType, Guid resourceId, object? details = null, Guid? actorUserId = null, CancellationToken ct = default)
        => await _audit.AppendAsync(tenantId, action, resourceType, resourceId.ToString(), "Success", details, actorUserId: actorUserId, ct: ct);

    private static string Sha256(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value ?? string.Empty))).ToLowerInvariant();

    private async Task<string> NotifyAsync(Guid tenantId, Guid recipientUserId, string templateKey, string titleKey, string bodyKey, Dictionary<string, string> data, string? linkUrl, string? dedupeKey, Guid? actorUserId, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(recipientUserId, ct);
        if (user is null) return string.Empty;
        var tenant = await _tenants.GetByIdAsync(tenantId, ct);
        var locale = _formatter.ResolveLocale(user.PreferredLanguage, null, tenant?.DefaultLanguage);
        var title = await _localization.GetTextAsync(tenantId, "CRM", titleKey, locale, user.PreferredLanguage, tenant?.DefaultLanguage, ct);
        var bodyTemplate = await _localization.GetTextAsync(tenantId, "CRM", bodyKey, locale, user.PreferredLanguage, tenant?.DefaultLanguage, ct);
        string body;
        try { body = TemplateRenderer.Render(bodyTemplate, data, locale); } catch { body = bodyTemplate; }
        var message = new NotificationMessage
        {
            TenantId = tenantId,
            RecipientUserId = recipientUserId,
            TemplateKey = templateKey,
            Locale = locale,
            TemplateVersion = 1,
            Title = title,
            Body = body,
            LinkUrl = linkUrl,
            Status = "Unread",
            CreatedAtUtc = _clock.UtcNow
        };
        await _notifications.AddAsync(message, ct);
        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            var templateData = new Dictionary<string, string>(data, StringComparer.Ordinal)
            {
                ["name"] = user.DisplayName,
                ["tenant"] = tenant?.Name ?? "ERP_net_23"
            };
            try
            {
                await _communication.EnqueueLocalizedAsync(tenantId, user.Email, user.DisplayName, locale, templateKey, templateData, dedupeKey, actorUserId, priority: 5, deferSave: true, ct: ct);
            }
            catch (ErpException)
            {
                // Notification creation must not fail the business operation if a recipient email is invalid.
            }
        }
        return locale;
    }

    /// <summary>Test-only seam used by integration tests to inject a failure at the atomic acceptance boundary.</summary>
    public Func<CancellationToken, Task>? AcceptanceAfterQuotationUpdateHook { get; set; }

    private async Task<T> ExecuteIdempotentTransactionalAsync<T>(
        Guid tenantId, Guid userId, string? idempotencyKey, string operationScope, string requestHash,
        Func<CancellationToken, Task<T>> action, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return await _uow.ExecuteInTransactionAsync(action, ct);
        var key = idempotencyKey.Trim();
        var existing = await _idempotency.GetAsync(tenantId, key, operationScope, userId, ct);
        var now = _clock.UtcNow;
        if (existing is not null && existing.ExpiresAtUtc > now)
        {
            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
                throw new ErpException(409, ErrorCodes.IdempotencyKeyReused, "IDEMPOTENCY_KEY_REUSED: idempotency key was already used with a different request.");
            return JsonSerializer.Deserialize<T>(existing.ResponseJson, JsonOpts)!;
        }
        var lifetimeDays = await IdempotencyLifetimeDaysAsync(tenantId, ct);
        try
        {
            return await _uow.ExecuteInTransactionAsync(async token =>
            {
                // Reserve the key row inside the transaction before running the business action so that
                // concurrent retries with the same key serialize on the unique index; the loser replays
                // the winner's stored response in the catch block below instead of re-running the action.
                var reservedAt = _clock.UtcNow;
                if (existing is null)
                {
                    existing = new CrmIdempotencyKey
                    {
                        TenantId = tenantId,
                        Key = key,
                        OperationScope = operationScope,
                        ActorUserId = userId,
                        RequestHash = requestHash,
                        StatusCode = 200,
                        ResponseJson = "{}",
                        CreatedAtUtc = reservedAt,
                        ExpiresAtUtc = reservedAt.AddDays(lifetimeDays)
                    };
                    await _idempotency.AddAsync(existing, token);
                }
                else
                {
                    existing.RequestHash = requestHash; existing.StatusCode = 200; existing.ResponseJson = "{}";
                    existing.CreatedAtUtc = reservedAt; existing.ExpiresAtUtc = reservedAt.AddDays(lifetimeDays);
                    await _idempotency.UpdateAsync(existing, token);
                }
                await _uow.SaveChangesAsync(token);

                var result = await action(token);
                var json = JsonSerializer.Serialize(result, JsonOpts);
                var completedAt = _clock.UtcNow;
                existing.RequestHash = requestHash; existing.StatusCode = 200; existing.ResponseJson = json;
                existing.CreatedAtUtc = completedAt; existing.ExpiresAtUtc = completedAt.AddDays(lifetimeDays);
                await _idempotency.UpdateAsync(existing, token);
                await _uow.SaveChangesAsync(token);
                return result;
            }, ct);
        }
        catch (Exception ex) when (ex.GetType().Name == "DbUpdateException" && (ex.InnerException?.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) == true || ex.InnerException?.Message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) == true))
        {
            var raced = await _idempotency.GetAsync(tenantId, key, operationScope, userId, ct);
            if (raced is not null && raced.ExpiresAtUtc > _clock.UtcNow)
            {
                if (!string.Equals(raced.RequestHash, requestHash, StringComparison.Ordinal)) throw new ErpException(409, ErrorCodes.IdempotencyKeyReused, "IDEMPOTENCY_KEY_REUSED: idempotency key was already used with a different request.");
                return JsonSerializer.Deserialize<T>(raced.ResponseJson, JsonOpts)!;
            }
            throw;
        }
    }
}
