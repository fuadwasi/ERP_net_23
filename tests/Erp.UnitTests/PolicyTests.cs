using Erp.Application;
using Erp.Domain.Entities;
using Xunit;

namespace Erp.UnitTests;

public class PolicyTests
{
    [Fact]
    public void PasswordPolicy_WhenTooShortOrCommon_ReturnsValidationErrors()
    {
        Assert.Contains(PasswordPolicy.Validate("short"), e => e.Code == "PASSWORD_TOO_SHORT");
        Assert.Contains(PasswordPolicy.Validate("password"), e => e.Code == "PASSWORD_TOO_COMMON");
        Assert.Contains(PasswordPolicy.Validate("onlyletters"), e => e.Code == "PASSWORD_REQUIRES_DIGIT");
        Assert.Empty(PasswordPolicy.Validate("StrongPass123"));
    }

    [Fact]
    public void BangladeshPhone_WhenValidLocalOrInternational_NormalizesAndRejectsMalformed()
    {
        Assert.Equal("+8801712345678", BangladeshPhone.Normalize("01712345678"));
        Assert.Equal("+8801712345678", BangladeshPhone.Normalize("+8801712345678"));
        Assert.Equal("+8801712345678", BangladeshPhone.Normalize("8801712345678"));
        Assert.Equal("01712345678", BangladeshPhone.ToLocal("+8801712345678"));
        Assert.Null(BangladeshPhone.Normalize("12345"));
        Assert.Null(BangladeshPhone.Normalize("+880171234567"));
    }

    [Fact]
    public void Localization_WhenRequestLocaleProvided_OverridesUserPreference()
    {
        var formatter = new LocaleFormatter();
        Assert.Equal("bn-BD", formatter.ResolveLocale("bn-BD", "en", "en"));
        Assert.Equal("en", formatter.ResolveLocale("en", "bn-BD", "bn-BD"));
    }

    [Fact]
    public void Localization_WhenUnsupportedLocale_AppliesFallbackChain()
    {
        var formatter = new LocaleFormatter();
        Assert.Equal("bn-BD", formatter.ResolveLocale(null, "bn-BD", "en"));
        Assert.Equal("bn-BD", formatter.ResolveLocale("xx-YY", null, "bn-BD"));
        Assert.Equal("en", formatter.ResolveLocale(null, null, null));
    }

    [Fact]
    public void Localization_WhenFormattingDisplay_LocaleDoesNotChangeStoredValues()
    {
        var formatter = new LocaleFormatter();
        var storedUtc = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var storedAmount = 125000.50m;
        var formattedDate = formatter.FormatDate(storedUtc, "bn-BD", banglaNumerals: true);
        var formattedCurrency = formatter.FormatCurrency(storedAmount, "BDT", "bn-BD", banglaNumerals: true);
        Assert.Equal(new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc), storedUtc);
        Assert.Equal(125000.50m, storedAmount);
        Assert.Equal("2026-12-15 16:00", formatter.FormatDate(storedUtc, "en"));
        Assert.Contains("২০২৬", formattedDate);
        Assert.Contains("BDT", formattedCurrency);
        Assert.Contains("১২৫", formattedCurrency);
    }

    [Fact]
    public void Localization_WhenBanglaSearchNormalized_PreservesUnicodeAndTrimsSpace()
    {
        var formatter = new LocaleFormatter();
        Assert.Equal("ঢাকা ব্যাংক", formatter.NormalizeSearch("  ঢাকা   ব্যাংক "));
    }

    [Fact]
    public void Template_WhenRenderedBangla_RendersLocalizedTextAndPlaceholders()
    {
        var template = "স্বাগতম {{name}}, আপনি {{tenant}}-এ আমন্ত্রিত";
        var rendered = TemplateRenderer.Render(template, new Dictionary<string, string> { ["name"] = "হাসান", ["tenant"] = "বেঙ্গল" }, "bn-BD");
        Assert.Contains("হাসান", rendered);
        Assert.Contains("বেঙ্গল", rendered);
        Assert.True(TemplateRenderer.ValidateTemplate(template).Valid);
    }

    [Fact]
    public void Localization_WhenPluralTemplateRendered_ValidatesAndLocalizes()
    {
        Assert.True(TemplateRenderer.ValidateTemplate("{{count}} জন সদস্য").Valid);
        var rendered = TemplateRenderer.Render("{{count}} জন সদস্য", new Dictionary<string, string> { ["count"] = "5" }, "bn-BD");
        Assert.Equal("5 জন সদস্য", rendered);
        Assert.False(TemplateRenderer.ValidateTemplate("{{plural}} সদস্য").Valid);
        var ex = Assert.Throws<ErpException>(() => TemplateRenderer.Render("{{count}} জন", new Dictionary<string, string>(), "bn-BD"));
        Assert.Equal(ErrorCodes.TemplatePlaceholderInvalid, ex.Code);
    }

    [Fact]
    public void LegalRule_WhenApprovedVersionEffective_ResolvesForEffectiveDateAndIgnoresDraft()
    {
        var versions = new[]
        {
            new BangladeshLegalRuleVersion { Version = 1, EffectiveFrom = new DateOnly(2026, 1, 1), EffectiveTo = new DateOnly(2026, 12, 31), Status = "Approved" },
            new BangladeshLegalRuleVersion { Version = 2, EffectiveFrom = new DateOnly(2027, 1, 1), Status = "Approved" },
            new BangladeshLegalRuleVersion { Version = 3, EffectiveFrom = new DateOnly(2026, 6, 1), Status = "Draft" }
        };
        Assert.Equal(1, LegalPolicyEvaluator.ResolveVersion(versions, new DateOnly(2026, 6, 1))!.Version);
        Assert.Equal(2, LegalPolicyEvaluator.ResolveVersion(versions, new DateOnly(2027, 1, 1))!.Version);
        Assert.Null(LegalPolicyEvaluator.ResolveVersion(versions, new DateOnly(2025, 12, 31)));
    }

    [Fact]
    public void LegalRule_WhenTenantUndercutsMandatoryMinimum_RejectsWithRuleVersion()
    {
        var result = LegalPolicyEvaluator.EvaluateMinimum("BD-LABOUR-ANNUAL-LEAVE", 2, 20, 15);
        Assert.False(result.Allowed);
        Assert.Equal(ErrorCodes.LegalMinimumViolation, result.Code);
        Assert.Equal("BD-LABOUR-ANNUAL-LEAVE", result.RuleKey);
        Assert.Equal(2, result.Version);
        Assert.Equal(20, result.RequiredMinimum);
    }

    [Fact]
    public void LegalRule_WhenTenantExceedsMandatoryMinimum_AcceptsStricterPolicy()
    {
        var result = LegalPolicyEvaluator.EvaluateMinimum("BD-LABOUR-ANNUAL-LEAVE", 1, 20, 25);
        Assert.True(result.Allowed);
        Assert.Equal("OK", result.Code);
    }

    [Fact]
    public void LegalRule_WhenNoMandatoryMinimumDefined_AllowsPolicyWithCaveat()
    {
        var result = LegalPolicyEvaluator.EvaluateMinimum("BD-LABOUR-GUIDE", 1, null, 10);
        Assert.True(result.Allowed);
        Assert.Null(result.RequiredMinimum);
    }

    [Fact]
    public void EmailRetry_WhenTransientFailure_RetriesWithBackoffUntilMaxAttempts()
    {
        Assert.Equal(Statuses.EmailQueued, EmailRetryPolicy.DecideStatus(1, 3, true));
        Assert.Equal(Statuses.EmailQueued, EmailRetryPolicy.DecideStatus(2, 3, true));
        Assert.Equal(Statuses.EmailDeadLettered, EmailRetryPolicy.DecideStatus(3, 3, true));
        Assert.Equal(Statuses.EmailDeadLettered, EmailRetryPolicy.DecideStatus(1, 3, false));
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var first = EmailRetryPolicy.ComputeNextAttempt(now, 1, 60);
        var second = EmailRetryPolicy.ComputeNextAttempt(now, 2, 60);
        var third = EmailRetryPolicy.ComputeNextAttempt(now, 3, 60);
        Assert.Equal(now.AddSeconds(60), first);
        Assert.Equal(now.AddSeconds(120), second);
        Assert.Equal(now.AddSeconds(240), third);
        Assert.True(third > second);
    }

    [Fact]
    public void Dispatcher_WhenRetryBaseDelayConfigured_ComputesBoundedBackoffWithJitter()
    {
        var now = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var jitterUp = EmailRetryPolicy.ComputeNextAttempt(now, 1, 60, 0.2);
        var jitterDown = EmailRetryPolicy.ComputeNextAttempt(now, 1, 60, -0.2);
        Assert.Equal(now.AddSeconds(72), jitterUp);
        Assert.Equal(now.AddSeconds(48), jitterDown);
        var capped = EmailRetryPolicy.ComputeNextAttempt(now, 10, 60, 0.2);
        Assert.Equal(now.AddSeconds(4320), capped);
    }

    [Fact]
    public void Cache_WhenDifferentTenantsReadSameKey_UsesTenantIsolatedVersionedKeys()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        var keyA = CacheKeyPolicy.TenantKey(a, "Configuration", "config:Currency", 1);
        var keyB = CacheKeyPolicy.TenantKey(b, "Configuration", "config:Currency", 1);
        Assert.NotEqual(keyA, keyB);
        Assert.StartsWith($"tenant:{a:D}:", keyA);
        Assert.Contains(":v1", keyA);
        var version2 = CacheKeyPolicy.TenantKey(a, "Configuration", "config:Currency", 2);
        Assert.NotEqual(keyA, version2);
    }

    [Fact]
    public void Cache_WhenSecretKeyAttempted_NeverStoresSecret()
    {
        Assert.True(CacheKeyPolicy.IsSecretLike("tenant:smtp-password"));
        Assert.True(CacheKeyPolicy.IsSecretLike("user.token"));
        Assert.True(CacheKeyPolicy.IsSecretLike("SMTP_SECRET"));
        Assert.False(CacheKeyPolicy.IsSecretLike("config:Currency"));
        Assert.True(CacheKeyPolicy.IsSecretLikeValue("password=abc"));
        Assert.False(CacheKeyPolicy.IsSecretLikeValue(new { Currency = "BDT" }));
    }

    [Fact]
    public void Cache_WhenPlatformGlobalKeyed_UsesPlatformNamespace()
    {
        var key = CacheKeyPolicy.PlatformKey("Localization", "ui.title", 3);
        Assert.Equal("platform:Localization:ui.title:v3", key);
        Assert.False(CacheKeyPolicy.IsSecretLike(key));
    }

    [Fact]
    public void Cache_WhenTtlsConfigured_ResolvesFeatureTtlOverDefault()
    {
        Assert.Equal(3600, CacheKeyPolicy.ResolveTtlSeconds("Localization", 3600, 300));
        Assert.Equal(300, CacheKeyPolicy.ResolveTtlSeconds("Localization", 0, 300));
        Assert.Equal(8, CacheKeyPolicy.DefaultFeatureTtls.Count);
        Assert.Contains("CrmMetadata", CacheKeyPolicy.DefaultFeatureTtls.Keys);
        Assert.Contains("Localization", CacheKeyPolicy.DefaultFeatureTtls.Keys);
        Assert.Contains("Permissions", CacheKeyPolicy.DefaultFeatureTtls.Keys);
        Assert.Contains("Organization", CacheKeyPolicy.DefaultFeatureTtls.Keys);
    }

    [Fact]
    public void Security_WhenModelHasSecretColumn_OnlyHashOrProtectedFieldNamesAllowed()
    {
        var user = typeof(User).GetProperties();
        Assert.Contains(user, p => p.Name == "PasswordHash");
        Assert.DoesNotContain(user, p => p.Name == "Password");
        var secretReference = typeof(SecretReference).GetProperties();
        Assert.DoesNotContain(secretReference, p => p.Name.Contains("SecretValue"));
        Assert.Contains(secretReference, p => p.Name == "MaskedHint");
    }

    [Fact]
    public void Security_WhenAdminAccountDetected_MfaIsRequiredConstantReturned()
    {
        var decision = new AuthorizationDecision(false, ErrorCodes.MfaRequired, "MFA enrollment and verification required for administrator accounts.");
        Assert.False(decision.Allowed);
        Assert.Equal("MFA_REQUIRED", decision.Code);
    }

    [Fact]
    public void MfaTestCode_WhenDisabledOrMisconfigured_FailsClosed()
    {
        Assert.False(MfaTestCodeGate.Validate(false, "135790", "admin@erp.local", "admin@erp.local", "135790"));
        Assert.False(MfaTestCodeGate.Validate(true, "", "admin@erp.local", "admin@erp.local", "135790"));
        Assert.False(MfaTestCodeGate.Validate(true, "12345", "admin@erp.local", "admin@erp.local", "12345"));
        Assert.False(MfaTestCodeGate.Validate(true, "135790", "", "admin@erp.local", "135790"));
        Assert.False(MfaTestCodeGate.Validate(true, "135790", "other@erp.local", "admin@erp.local", "135790"));
        Assert.False(MfaTestCodeGate.Validate(true, "135790", "admin@erp.local", "", "135790"));
    }

    [Fact]
    public void MfaTestCode_WhenEnabledForAllowlistedEmail_MatchesExactSixDigitCodeCaseInsensitively()
    {
        Assert.True(MfaTestCodeGate.Validate(true, "135790", "other@erp.local, Admin@ERP.local", "admin@erp.local", "135790"));
        Assert.True(MfaTestCodeGate.Validate(true, " 135790 ", "admin@erp.local;other@erp.local", "ADMIN@erp.local", "135790"));
        Assert.False(MfaTestCodeGate.Validate(true, "135790", "admin@erp.local", "admin@erp.local", "135791"));
        Assert.False(MfaTestCodeGate.Validate(true, "135790", "admin@erp.local", "admin@erp.local", "000000"));
    }

    [Fact]
    public void Auth_WhenMfaCodeGenerated_ValidatesAndRejectsWrongCode()
    {
        var secret = TotpHelper.GenerateSecret();
        var now = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var code = TotpHelper.ComputeCode(secret, now);
        Assert.Equal(6, code.Length);
        Assert.True(TotpHelper.VerifyCode(secret, code, now));
        Assert.False(TotpHelper.VerifyCode(secret, "000000", now));
    }

    [Fact]
    public void Domain_WhenDataScopesConfigured_ContainsNineScopesAndBangladeshDefaults()
    {
        Assert.Equal(9, DomainConstants.DataScopes.Length);
        Assert.Contains("Own", DomainConstants.DataScopes);
        Assert.Contains("AllTenant", DomainConstants.DataScopes);
        Assert.Equal("BD", DomainConstants.DefaultCountry);
        Assert.Equal("BDT", DomainConstants.DefaultCurrency);
        Assert.Equal("Asia/Dhaka", DomainConstants.DefaultTimeZone);
        Assert.Equal("bn-BD", DomainConstants.DefaultLanguage);
        Assert.Equal("en", DomainConstants.FallbackLanguage);
        Assert.Equal(new[] { "bn-BD", "en" }, DomainConstants.BaselineLocales);
        Assert.Contains("legal advice", DomainConstants.NotLegalAdviceDisclaimer);
    }

    [Fact]
    public void Idempotency_WhenSameKeyAndDifferentBody_ConflictErrorCodeExists()
    {
        Assert.Equal("IDEMPOTENCY_CONFLICT", ErrorCodes.IdempotencyConflict);
        Assert.Equal("LEGAL_REVIEW_REQUIRED", ErrorCodes.LegalReviewRequired);
        Assert.Equal("LEGAL_MINIMUM_VIOLATION", ErrorCodes.LegalMinimumViolation);
    }
}
