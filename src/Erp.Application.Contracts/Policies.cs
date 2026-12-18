using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Erp.Domain.Entities;

namespace Erp.Application;

public static class Permissions
{
    public const string TenantsManage = "platform.tenants.manage";
    public const string UsersRead = "users.read";
    public const string UsersManage = "users.manage";
    public const string InvitationsManage = "invitations.manage";
    public const string OrganizationRead = "organization.read";
    public const string OrganizationManage = "organization.manage";
    public const string AuthorizationRead = "authorization.read";
    public const string AuthorizationManage = "authorization.manage";
    public const string ConfigRead = "config.read";
    public const string ConfigManage = "config.manage";
    public const string SecretsManage = "secrets.manage";
    public const string EmailQueueRead = "communication.email.queue.read";
    public const string EmailQueueManage = "communication.email.queue.manage";
    public const string EmailProviderManage = "communication.email.provider.manage";
    public const string AuditRead = "audit.read";
    public const string SupportAccessManage = "support.access.manage";
    public const string DataGovernanceManage = "data-governance.manage";
    public const string WorkflowRead = "workflow.read";
    public const string WorkflowManage = "workflow.manage";
    public const string DocumentsRead = "documents.read";
    public const string DocumentsManage = "documents.manage";
    public const string NumberingManage = "numbering.manage";
    public const string JobsManage = "jobs.manage";
    public const string IntegrationsManage = "integrations.manage";
    public const string EntitlementsManage = "entitlements.manage";
    public const string LocalizationRead = "localization.read";
    public const string LocalizationManage = "localization.manage";
    public const string LegalRead = "legal.read";
    public const string LegalManage = "legal.manage";
    public const string ModulesManage = "modules.manage";
    public const string ImportsManage = "imports.manage";
    public const string ExportsManage = "exports.manage";
    public const string CrmCustomersRead = "crm.customers.read";
    public const string CrmCustomersManage = "crm.customers.manage";
    public const string CrmProductsRead = "crm.products.read";
    public const string CrmProductsManage = "crm.products.manage";
    public const string CrmPriceListsRead = "crm.price_lists.read";
    public const string CrmPriceListsManage = "crm.price_lists.manage";
    public const string CrmSalespeopleRead = "crm.salespeople.read";
    public const string CrmSalespeopleManage = "crm.salespeople.manage";
    public const string CrmDealsRead = "crm.deals.read";
    public const string CrmDealsCreate = "crm.deals.create";
    public const string CrmDealsUpdate = "crm.deals.update";
    public const string CrmDealsReassign = "crm.deals.reassign";
    public const string CrmDealsMarkLost = "crm.deals.mark_lost";
    public const string CrmDealsDiscard = "crm.deals.discard";
    public const string CrmQuotationsRead = "crm.quotations.read";
    public const string CrmQuotationsManage = "crm.quotations.manage";
    public const string CrmQuotationsApprove = "crm.quotations.approve";
    public const string CrmQuotationsPdf = "crm.quotations.pdf";
    public const string CrmDashboardDirector = "crm.dashboard.director";
    public const string CrmAuditRead = "crm.audit.read";
    public const string CrmSettingsManage = "crm.settings.manage";
    public const string CrmDemoDataManage = "crm.demo_data.manage";
}

public static class CrmPermissions
{
    public const string CustomersRead = Permissions.CrmCustomersRead;
    public const string CustomersManage = Permissions.CrmCustomersManage;
    public const string ProductsRead = Permissions.CrmProductsRead;
    public const string ProductsManage = Permissions.CrmProductsManage;
    public const string PriceListsRead = Permissions.CrmPriceListsRead;
    public const string PriceListsManage = Permissions.CrmPriceListsManage;
    public const string SalespeopleRead = Permissions.CrmSalespeopleRead;
    public const string SalespeopleManage = Permissions.CrmSalespeopleManage;
    public const string DealsRead = Permissions.CrmDealsRead;
    public const string DealsCreate = Permissions.CrmDealsCreate;
    public const string DealsUpdate = Permissions.CrmDealsUpdate;
    public const string DealsReassign = Permissions.CrmDealsReassign;
    public const string DealsMarkLost = Permissions.CrmDealsMarkLost;
    public const string DealsDiscard = Permissions.CrmDealsDiscard;
    public const string QuotationsRead = Permissions.CrmQuotationsRead;
    public const string QuotationsManage = Permissions.CrmQuotationsManage;
    public const string QuotationsApprove = Permissions.CrmQuotationsApprove;
    public const string QuotationsPdf = Permissions.CrmQuotationsPdf;
    public const string DashboardDirector = Permissions.CrmDashboardDirector;
    public const string AuditRead = Permissions.CrmAuditRead;
    public const string SettingsManage = Permissions.CrmSettingsManage;
    public const string DemoDataManage = Permissions.CrmDemoDataManage;
}

public static class Statuses
{
    public const string TenantPending = "PendingProvisioning";
    public const string TenantActive = "Active";
    public const string TenantSuspended = "Suspended";
    public const string TenantRetired = "Retired";

    public const string MembershipInvited = "Invited";
    public const string MembershipActive = "Active";
    public const string MembershipSuspended = "TemporarilySuspended";
    public const string MembershipDisabled = "Disabled";
    public const string MembershipTerminated = "Terminated";

    public const string UserActive = "Active";
    public const string UserInvited = "Invited";
    public const string UserSuspended = "TemporarilySuspended";
    public const string UserDisabled = "Disabled";
    public const string UserTerminated = "Terminated";

    public const string EmailQueued = "Queued";
    public const string EmailProcessing = "Processing";
    public const string EmailSent = "Sent";
    public const string EmailFailed = "Failed";
    public const string EmailDeadLettered = "DeadLettered";
    public const string EmailCancelled = "Cancelled";
    public const string EmailSuppressed = "Suppressed";

    public const string LegalDraft = "Draft";
    public const string LegalPendingReview = "PendingLegalReview";
    public const string LegalApproved = "Approved";
    public const string LegalRetired = "Retired";
}

public sealed class PasswordPolicy
{
    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "password1", "12345678", "123456789", "qwerty123", "admin123", "letmein1", "welcome1"
    };

    public static IReadOnlyList<ValidationErrorItem> Validate(string? password)
    {
        var errors = new List<ValidationErrorItem>();
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            errors.Add(new ValidationErrorItem("password", "PASSWORD_TOO_SHORT", "PASSWORD_TOO_SHORT"));
        if (!string.IsNullOrEmpty(password) && CommonPasswords.Contains(password))
            errors.Add(new ValidationErrorItem("password", "PASSWORD_TOO_COMMON", "PASSWORD_TOO_COMMON"));
        if (!string.IsNullOrEmpty(password) && !password.Any(char.IsLetter))
            errors.Add(new ValidationErrorItem("password", "PASSWORD_REQUIRES_LETTER", "PASSWORD_REQUIRES_LETTER"));
        if (!string.IsNullOrEmpty(password) && !password.Any(char.IsDigit))
            errors.Add(new ValidationErrorItem("password", "PASSWORD_REQUIRES_DIGIT", "PASSWORD_REQUIRES_DIGIT"));
        return errors;
    }
}

public sealed class LocaleFormatter : ILocaleFormatter
{
    private static readonly string[] BanglaDigits = ["০", "১", "২", "৩", "৪", "৫", "৬", "৭", "৮", "৯"];

    public string ResolveLocale(string? requestedLocale, string? userPreference, string? tenantDefault)
    {
        foreach (var candidate in new[] { requestedLocale, userPreference, tenantDefault, "en" })
        {
            var selected = PickSupported(candidate);
            if (selected is not null) return selected;
        }
        return "en";
    }

    private static string? PickSupported(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate)) return null;
        var parts = candidate.Split(',');
        var tags = new List<(string Tag, double Quality, int Index)>();
        for (var i = 0; i < parts.Length; i++)
        {
            var segment = parts[i].Trim();
            if (segment.Length == 0) continue;
            var pieces = segment.Split(';');
            var tag = pieces[0].Trim();
            var quality = 1d;
            foreach (var piece in pieces.Skip(1))
            {
                var trimmed = piece.Trim();
                if (trimmed.StartsWith("q=", StringComparison.OrdinalIgnoreCase) && double.TryParse(trimmed[2..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var q))
                    quality = q;
            }
            tags.Add((tag, quality, i));
        }
        foreach (var tag in tags.OrderByDescending(t => t.Quality).ThenBy(t => t.Index))
        {
            var normalized = NormalizeLocale(tag.Tag);
            if (normalized is "bn-BD" or "en") return normalized;
        }
        return null;
    }

    public static string? ResolveRequestLocale(string? explicitLocale, string? acceptLanguage)
    {
        var explicitSelected = PickSupported(explicitLocale);
        if (explicitSelected is not null) return explicitSelected;
        var acceptSelected = PickSupported(acceptLanguage);
        if (acceptSelected is not null) return acceptSelected;
        if (!string.IsNullOrWhiteSpace(explicitLocale)) return NormalizeLocale(explicitLocale);
        if (!string.IsNullOrWhiteSpace(acceptLanguage)) return NormalizeLocale(acceptLanguage);
        return null;
    }

    public static string NormalizeLocale(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale)) return string.Empty;
        var first = locale.Split(',')[0].Split(';')[0].Trim();
        if (first.StartsWith("bn", StringComparison.OrdinalIgnoreCase)) return "bn-BD";
        if (first.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return "en";
        return first;
    }

    public string FormatDate(DateTime utc, string locale, bool banglaNumerals = false)
    {
        var dhaka = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), BdTimeZone());
        var text = dhaka.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        return banglaNumerals && locale == "bn-BD" ? ToBanglaNumerals(text) : text;
    }

    public string FormatNumber(decimal value, string locale, bool banglaNumerals = false)
    {
        var text = value.ToString("N2", CultureInfo.InvariantCulture);
        return banglaNumerals && locale == "bn-BD" ? ToBanglaNumerals(text) : text;
    }

    public string FormatCurrency(decimal value, string currency, string locale, bool banglaNumerals = false)
    {
        var number = FormatNumber(value, locale, banglaNumerals);
        return currency == "BDT" ? $"BDT {number}" : $"{currency} {number}";
    }

    public string ToBanglaNumerals(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
            sb.Append(ch is >= '0' and <= '9' ? BanglaDigits[ch - '0'] : ch);
        return sb.ToString();
    }

    public string NormalizeSearch(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        var normalized = input.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        return Regex.Replace(normalized, "\\s+", " ");
    }

    private static TimeZoneInfo BdTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka"); }
        catch { return TimeZoneInfo.CreateCustomTimeZone("Asia/Dhaka", TimeSpan.FromHours(6), "Bangladesh Standard Time", "Bangladesh Standard Time"); }
    }
}

public static class EmailRetryPolicy
{
    public static string DecideStatus(int attemptCount, int maxAttempts, bool transient)
    {
        if (!transient) return Statuses.EmailDeadLettered;
        return attemptCount >= maxAttempts ? Statuses.EmailDeadLettered : Statuses.EmailQueued;
    }

    public static DateTime ComputeNextAttempt(DateTime nowUtc, int attemptNumber, int baseDelaySeconds, double jitterFactor = 0)
    {
        var exponent = Math.Max(0, attemptNumber - 1);
        var delaySeconds = Math.Min(3600, baseDelaySeconds * Math.Pow(2, exponent));
        var jitter = Math.Clamp(jitterFactor, -0.2, 0.2);
        delaySeconds = Math.Max(1, delaySeconds * (1 + jitter));
        return nowUtc.AddSeconds(delaySeconds);
    }
}

public static class CacheKeyPolicy
{
    public static string TenantKey(Guid tenantId, string feature, string key, long version, long platformVersion = 1)
        => platformVersion > 1
            ? $"tenant:{tenantId:D}:{feature}:{key}:v{version}:p{platformVersion}"
            : $"tenant:{tenantId:D}:{feature}:{key}:v{version}";
    public static string PlatformKey(string feature, string key, long version) => $"platform:{feature}:{key}:v{version}";

    public static bool IsSecretLike(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return false;
        var lower = key.ToLowerInvariant();
        return lower.Contains("password") || lower.Contains("secret") || lower.Contains("token") || lower.Contains("credential") || lower.Contains("smtp-password");
    }

    public static bool IsSecretLikeValue(object? value)
    {
        if (value is string s)
        {
            var lower = s.ToLowerInvariant();
            return lower.Contains("password=") || lower.Contains("secret=") || lower.Contains("bearer ");
        }
        return false;
    }

    public static int ResolveTtlSeconds(string feature, int featureTtlSeconds, int defaultTtlSeconds) => featureTtlSeconds > 0 ? featureTtlSeconds : defaultTtlSeconds;

    public static IReadOnlyDictionary<string, int> DefaultFeatureTtls => new Dictionary<string, int>
    {
        ["Localization"] = 3600,
        ["Configuration"] = 300,
        ["Modules"] = 600,
        ["Entitlements"] = 300,
        ["Permissions"] = 60,
        ["EmailTemplates"] = 600,
        ["Organization"] = 300,
        ["CrmMetadata"] = 600
    };
}

public static class LegalPolicyEvaluator
{
    public static BangladeshLegalRuleVersion? ResolveVersion(IEnumerable<BangladeshLegalRuleVersion> versions, DateOnly asOfDate)
    {
        var accessible = versions.Where(v => (v.Status == Statuses.LegalApproved || (v.Status == Statuses.LegalRetired && v.SupersededByVersion.HasValue))
                && v.EffectiveFrom <= asOfDate && (v.EffectiveTo == null || asOfDate <= v.EffectiveTo.Value))
            .ToList();
        if (accessible.Count > 1)
            throw new ErpException(409, ErrorCodes.LegalRuleAmbiguous, $"Multiple approved legal rule versions are effective on {asOfDate:yyyy-MM-dd}.");
        return accessible.OrderByDescending(v => v.EffectiveFrom).ThenByDescending(v => v.Version).FirstOrDefault();
    }

    public static LegalRuleValidationResult EvaluateMinimum(string ruleKey, int version, decimal? mandatoryMinimum, decimal tenantValue)
    {
        if (mandatoryMinimum.HasValue && tenantValue < mandatoryMinimum.Value)
            return new LegalRuleValidationResult(false, ErrorCodes.LegalMinimumViolation, $"LEGAL_MINIMUM_VIOLATION: {ruleKey} version {version} requires at least {mandatoryMinimum.Value}", ruleKey, version, mandatoryMinimum);
        return new LegalRuleValidationResult(true, "OK", "Allowed", ruleKey, version, mandatoryMinimum);
    }
}

public static class TemplateRenderer
{
    private static readonly Regex PlaceholderRegex = new(@"\{\{\s*([a-zA-Z0-9_]+)\s*\}\}", RegexOptions.Compiled);
    private static readonly Regex PluralRegex = new(@"\{\{\s*count\s*\}\}", RegexOptions.Compiled);

    public static (bool Valid, string? Error, string MessageKey) ValidateTemplate(string template)
    {
        if (string.IsNullOrWhiteSpace(template)) return (false, "Template is empty", ErrorCodes.TemplatePlaceholderInvalid);
        foreach (Match match in PlaceholderRegex.Matches(template))
        {
            var key = match.Groups[1].Value;
            if (key == "plural") return (false, "Use count plus plural form, not bare plural placeholder.", ErrorCodes.TemplatePlaceholderInvalid);
        }
        if (template.Contains("{{") && !PlaceholderRegex.IsMatch(template))
            return (false, "Malformed placeholder syntax.", ErrorCodes.TemplatePlaceholderInvalid);
        if (template.Contains("{{", StringComparison.Ordinal) && template.Contains("}}", StringComparison.Ordinal) && Regex.IsMatch(template, @"\{\{[^}]*$"))
            return (false, "Unclosed placeholder syntax.", ErrorCodes.TemplatePlaceholderInvalid);
        return (true, null, "OK");
    }

    public static string Render(string template, IReadOnlyDictionary<string, string> data, string locale)
    {
        var validation = ValidateTemplate(template);
        if (!validation.Valid) throw new ErpException(422, validation.MessageKey, validation.Error ?? "Invalid template");
        var result = template;
        foreach (var pair in data)
            result = result.Replace("{{" + pair.Key + "}}", pair.Value, StringComparison.Ordinal).Replace("{{ " + pair.Key + " }}", pair.Value, StringComparison.Ordinal);
        if (template.Contains("{{count}}") && !data.ContainsKey("count"))
            throw new ErpException(422, ErrorCodes.TemplatePlaceholderInvalid, "Missing count placeholder value");
        return result;
    }
}

public static class TotpHelper
{
    public static string GenerateSecret() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(20));

    public static string ComputeCode(string base64Secret, DateTime utcNow, int stepSeconds = 30)
    {
        var key = Convert.FromBase64String(base64Secret);
        var counter = (long)Math.Floor(new DateTimeOffset(utcNow.ToUniversalTime()).ToUnixTimeSeconds() / (double)stepSeconds);
        Span<byte> counterBytes = stackalloc byte[8];
        for (var i = 7; i >= 0; i--) { counterBytes[i] = (byte)(counter & 0xFF); counter >>= 8; }
        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(counterBytes.ToArray());
        var offset = hash[^1] & 0x0F;
        var code = ((hash[offset] & 0x7F) << 24) | ((hash[offset + 1] & 0xFF) << 16) | ((hash[offset + 2] & 0xFF) << 8) | (hash[offset + 3] & 0xFF);
        return (code % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    public static bool VerifyCode(string base64Secret, string code, DateTime utcNow, int window = 1)
    {
        for (var offset = -window; offset <= window; offset++)
            if (ComputeCode(base64Secret, utcNow.AddSeconds(offset * 30)) == code) return true;
        return false;
    }
}

public static class BangladeshPhone
{
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var raw = input.Trim();
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (raw.StartsWith("+") && !raw.StartsWith("+880")) return null;
        string local;
        if (raw.StartsWith("+880"))
        {
            if (digits.Length != 13) return null;
            local = digits[3..];
        }
        else if (digits.StartsWith("880") && digits.Length == 13)
        {
            local = digits[3..];
        }
        else if (digits.StartsWith("0") && digits.Length == 11)
        {
            local = digits[1..];
        }
        else if (digits.Length == 10)
        {
            local = digits;
        }
        else return null;
        if (local.Length != 10 || local[0] != '1' || local[1] < '3' || local[1] > '9') return null;
        return "+880" + local;
    }

    public static string? ToLocal(string? normalized) =>
        normalized is not null && normalized.StartsWith("+880") && normalized.Length == 14 ? "0" + normalized[4..] : null;
}

public static class MfaTestCodeGate
{
    private static readonly Regex SixDigits = new(@"^\d{6}$", RegexOptions.Compiled);

    public static bool Validate(bool enabled, string? configuredCode, string? configuredEmails, string? email, string? candidateCode)
    {
        if (!enabled || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(configuredCode)) return false;
        var expected = configuredCode.Trim();
        var candidate = (candidateCode ?? string.Empty).Trim();
        if (!SixDigits.IsMatch(expected) || !SixDigits.IsMatch(candidate)) return false;
        var allowed = (configuredEmails ?? string.Empty)
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (allowed.Length == 0 || !allowed.Any(a => string.Equals(a, email.Trim(), StringComparison.OrdinalIgnoreCase))) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(candidate));
    }
}

public static class CollectionExtensions
{
    public static string ToCsv(this IEnumerable<string> values) => string.Join(',', values);
}
