using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class EmailLegalLocalizationApiTests
{
    private readonly ApiTestFixture _fx;
    public EmailLegalLocalizationApiTests(ApiTestFixture fx) { _fx = fx; }

    private async Task<JsonElement> ApproveRuleVersionWithSignoffAsync(string token, string versionId, string reference)
    {
        await _fx.PostJsonAsync("/api/app/legal/signoffs", new { ruleVersionId = versionId, reviewerName = "Barrister Test", reviewerOrganization = "Legal Review Chambers", signoffReference = reference, scope = "Test rule pack" }, token);
        return await _fx.PostJsonAsync($"/api/app/legal/rule-versions/{versionId}/approve", new { legalReviewReference = reference }, token);
    }

    [Fact]
    public void Dispatcher_WhenUnset_DefaultsTo60SecondsAndConfigurationOverrides()
    {
        var empty = new ConfigurationBuilder().Build();
        var dispatcherDefault = new EmailDispatcher(null!, empty, new EmailQueueMetrics());
        Assert.Equal(60, dispatcherDefault.ResolveIntervalSeconds());
        var configured = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Communication:EmailQueue:DispatchIntervalSeconds"] = "15" }).Build();
        Assert.Equal(15, new EmailDispatcher(null!, configured, new EmailQueueMetrics()).ResolveIntervalSeconds());
        var invalid = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Communication:EmailQueue:DispatchIntervalSeconds"] = "abc" }).Build();
        Assert.Equal(60, new EmailDispatcher(null!, invalid, new EmailQueueMetrics()).ResolveIntervalSeconds());
    }

    [Fact]
    public async Task EmailQueue_WhenEnqueued_PersistsRowAndNeverSendsInlineThenDispatcherSends()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"queue-{Guid.NewGuid():N}@example.test";
        var response = await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = email, locale = "en" }, demo);
        Assert.True(response.GetProperty("queued").GetBoolean());
        Assert.Equal("Queued", response.GetProperty("status").GetString());
        Assert.DoesNotContain(_fx.Captures.Captured, c => c.To == email);
        var messageId = response.GetProperty("messageId").GetString()!;
        var dispatched = await _fx.Dispatcher.DispatchDueAsync();
        Assert.True(dispatched.Sent >= 1);
        var sent = await _fx.WaitForCapturedAsync(email);
        Assert.Contains("test email", sent.Text);
        var inspect = await _fx.GetJsonAsync($"/api/app/email-queue/{messageId}", demo);
        Assert.Equal("Sent", inspect.GetProperty("status").GetString());
        Assert.Equal(1, inspect.GetProperty("attemptCount").GetInt32());
        Assert.True(inspect.GetProperty("attempts").GetArrayLength() >= 1);
        Assert.Equal(15, _fx.Dispatcher.GetState().IntervalSeconds);
    }

    [Fact]
    public async Task EmailQueue_WhenScheduledFutureAndAdminCancels_AuditedAndNotDispatched()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"sched-{Guid.NewGuid():N}@example.test";
        var future = DateTime.UtcNow.AddHours(2);
        var queued = await _fx.PostJsonAsync("/api/app/communications/enqueue", new { toAddress = email, subject = "future", htmlBody = "<p>future</p>", textBody = "future", locale = "en", scheduledForUtc = future }, demo);
        var id = queued.GetProperty("messageId").GetString()!;
        await _fx.Dispatcher.DispatchDueAsync();
        Assert.DoesNotContain(_fx.Captures.Captured, c => c.To == email);
        var inspect = await _fx.GetJsonAsync($"/api/app/email-queue/{id}", demo);
        Assert.Equal("Queued", inspect.GetProperty("status").GetString());
        var cancel = await _fx.PostJsonAsync($"/api/app/email-queue/{id}/cancel", new { }, demo);
        Assert.Equal("Cancelled", cancel.GetProperty("status").GetString());
        await _fx.Dispatcher.DispatchDueAsync();
        Assert.DoesNotContain(_fx.Captures.Captured, c => c.To == email);
        var audit = await _fx.GetJsonAsync("/api/app/audit?limit=500", demo);
        Assert.Contains(audit.EnumerateArray(), e => e.GetProperty("action").GetString() == "email.queue.cancel");
    }

    [Fact]
    public async Task EmailQueue_WhenTransientFailure_RetriesWithBackoffAndRecordsAttempt()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"retry-{Guid.NewGuid():N}@example.test";
        _fx.Captures.TransientFailuresRemaining[email] = 1;
        var queued = await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = email, locale = "en" }, demo);
        var id = Guid.Parse(queued.GetProperty("messageId").GetString()!);
        await _fx.Dispatcher.DispatchDueAsync();
        var inspect = await _fx.GetJsonAsync($"/api/app/email-queue/{id}", demo);
        Assert.Equal("Queued", inspect.GetProperty("status").GetString());
        Assert.Equal("TRANSIENT_CAPTURE_FAILURE", inspect.GetProperty("lastErrorCode").GetString());
        Assert.Equal(1, inspect.GetProperty("attempts").GetArrayLength());
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var msg = await db.EmailQueueMessages.IgnoreQueryFilters().FirstAsync(m => m.Id == id);
            msg.AvailableAtUtc = DateTime.UtcNow.AddSeconds(-1);
            msg.NextAttemptAtUtc = DateTime.UtcNow.AddSeconds(-1);
            await db.SaveChangesAsync();
        }
        await _fx.Dispatcher.DispatchDueAsync();
        var done = await _fx.GetJsonAsync($"/api/app/email-queue/{id}", demo);
        Assert.Equal("Sent", done.GetProperty("status").GetString());
        Assert.Equal(2, done.GetProperty("attempts").GetArrayLength());
    }

    [Fact]
    public async Task EmailQueue_WhenPermanentFailureAndAdminRetries_DeadLettersThenSendsAudited()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"dead-{Guid.NewGuid():N}@example.test";
        _fx.Captures.PermanentFailureFor[email] = "permanent";
        var queued = await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = email, locale = "en" }, demo);
        var id = queued.GetProperty("messageId").GetString()!;
        await _fx.Dispatcher.DispatchDueAsync();
        var dead = await _fx.GetJsonAsync($"/api/app/email-queue/{id}", demo);
        Assert.Equal("DeadLettered", dead.GetProperty("status").GetString());
        Assert.Equal("PERMANENT_CAPTURE_FAILURE", dead.GetProperty("lastErrorCode").GetString());
        var retried = await _fx.PostJsonAsync($"/api/app/email-queue/{id}/retry", new { }, demo);
        Assert.Equal("Queued", retried.GetProperty("status").GetString());
        await _fx.WaitForCapturedAsync(email);
        var audit = await _fx.GetJsonAsync("/api/app/audit?limit=500", demo);
        Assert.Contains(audit.EnumerateArray(), e => e.GetProperty("action").GetString() == "email.queue.retry");
    }

    [Fact]
    public async Task EmailQueue_WhenSuppressed_IsNotSentAndMarksSuppressed()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"supp-{Guid.NewGuid():N}@example.test";
        await _fx.PostJsonAsync("/api/app/email-queue/suppressions", new { email, reason = "Bounce" }, demo);
        var queued = await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = email, locale = "en" }, demo);
        var id = queued.GetProperty("messageId").GetString()!;
        await _fx.Dispatcher.DispatchDueAsync();
        var inspect = await _fx.GetJsonAsync($"/api/app/email-queue/{id}", demo);
        Assert.Equal("Suppressed", inspect.GetProperty("status").GetString());
        Assert.DoesNotContain(_fx.Captures.Captured, c => c.To == email);
    }

    [Fact]
    public async Task EmailQueue_WhenProviderConfiguredWithSecret_DispatchesWithoutExposingSecret()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var secretValue = "ProviderSecret-" + Guid.NewGuid().ToString("N");
        var secret = await _fx.PostJsonAsync("/api/app/secrets", new { name = "provider-" + Guid.NewGuid().ToString("N")[..5], providerKey = "provider-" + Guid.NewGuid().ToString("N")[..5], value = secretValue }, demo);
        var provider = await _fx.PostJsonAsync("/api/app/email/providers", new { host = "capture-tenant-a.test", port = 587, useTls = true, username = "mailer", fromAddress = "tenant-a@example.test", fromName = "Tenant A", replyTo = "tenant-a@example.test", secretReferenceId = secret.GetProperty("id").GetString(), maxPerCycle = 10 }, demo);
        Assert.Equal("capture-tenant-a.test", provider.GetProperty("host").GetString());
        var email = $"provider-{Guid.NewGuid():N}@example.test";
        var queued = await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = email, locale = "en" }, demo);
        Assert.Equal(System.Net.HttpStatusCode.OK, (await _fx.SendAsync(HttpMethod.Get, "/api/app/email/providers", null, demo)).StatusCode);
        await _fx.WaitForCapturedAsync(email);
        var captured = _fx.Captures.Captured.First(c => c.To == email);
        Assert.Equal("capture-tenant-a.test", captured.ProviderKey);
        var providersJson = await _fx.GetJsonAsync("/api/app/email/providers", demo);
        Assert.DoesNotContain(secretValue, providersJson.GetRawText());
    }

    [Fact]
    public async Task LegalRule_WhenApproved_ResolvesForEffectiveDateWithAuditAndDisclaimer()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var code = "TEST-RULE-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var set = await _fx.PostJsonAsync("/api/app/legal/rule-sets", new { code, jurisdiction = "BD", legalSourceTitle = "Bangladesh Labour Act, 2006; Bangladesh Labour Rules, 2015", name = "Test Annual Leave Rule" }, demo);
        var setId = set.GetProperty("id").GetString()!;
        var version = await _fx.PostJsonAsync($"/api/app/legal/rule-sets/{setId}/versions", new { version = 1, effectiveFrom = "2026-01-01", parametersJson = "{\"annualLeaveDaysMin\":20}", labelsJson = "{\"en\":\"Annual leave minimum 20 days\",\"bn-BD\":\"বার্ষিক ছুটি ন্যূনতম ২০ দিন\"}", status = "Draft" }, demo);
        var versionId = version.GetProperty("id").GetString()!;
        var noRef = await _fx.SendAsync(HttpMethod.Post, $"/api/app/legal/rule-versions/{versionId}/approve", new { legalReviewReference = "" }, demo);
        Assert.Equal((HttpStatusCode)422, noRef.StatusCode);
        Assert.Equal(ErrorCodes.LegalReviewRequired, JsonSerializer.Deserialize<JsonElement>(await noRef.Content.ReadAsStringAsync()).GetProperty("code").GetString());
        var approved = await ApproveRuleVersionWithSignoffAsync(demo, versionId, "LR-TEST-001");
        Assert.Equal("Approved", approved.GetProperty("status").GetString());
        var resolved = await _fx.GetJsonAsync($"/api/app/legal/rules/resolve?key={Uri.EscapeDataString(code)}&asOf=2026-06-01", demo);
        Assert.Equal(1, resolved.GetProperty("version").GetInt32());
        Assert.Equal(20, resolved.GetProperty("parameters").GetProperty("annualLeaveDaysMin").GetDecimal());
        Assert.Contains("not legal advice", resolved.GetProperty("disclaimer").GetString());
        // second version effective 2027 and historical resolution still works
        var v2 = await _fx.PostJsonAsync($"/api/app/legal/rule-sets/{setId}/versions", new { version = 2, effectiveFrom = "2027-01-01", parametersJson = "{\"annualLeaveDaysMin\":21}", labelsJson = "{}", status = "Draft" }, demo);
        await ApproveRuleVersionWithSignoffAsync(demo, v2.GetProperty("id").GetString()!, "LR-TEST-002");
        var historical = await _fx.GetJsonAsync($"/api/app/legal/rules/resolve?key={Uri.EscapeDataString(code)}&asOf=2026-06-01", demo);
        Assert.Equal(1, historical.GetProperty("version").GetInt32());
        var future = await _fx.GetJsonAsync($"/api/app/legal/rules/resolve?key={Uri.EscapeDataString(code)}&asOf=2027-01-02", demo);
        Assert.Equal(2, future.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task LegalRule_WhenApprovedOverlapCannotSupersede_RejectsConflict()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var code = "OVL-RULE-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var set = await _fx.PostJsonAsync("/api/app/legal/rule-sets", new { code, jurisdiction = "BD", legalSourceTitle = "Bangladesh Labour Act, 2006", name = "Overlap Rule" }, demo);
        var setId = set.GetProperty("id").GetString()!;
        var v1 = await _fx.PostJsonAsync($"/api/app/legal/rule-sets/{setId}/versions", new { version = 1, effectiveFrom = "2026-06-01", effectiveTo = "2027-06-01", parametersJson = "{\"annualLeaveDaysMin\":20}", labelsJson = "{}", status = "Draft" }, demo);
        await ApproveRuleVersionWithSignoffAsync(demo, v1.GetProperty("id").GetString()!, "LR-OVL-1");
        var v2 = await _fx.PostJsonAsync($"/api/app/legal/rule-sets/{setId}/versions", new { version = 2, effectiveFrom = "2026-01-01", effectiveTo = "2026-12-31", parametersJson = "{\"annualLeaveDaysMin\":22}", labelsJson = "{}", status = "Draft" }, demo);
        var v2id = v2.GetProperty("id").GetString()!;
        await _fx.PostJsonAsync("/api/app/legal/signoffs", new { ruleVersionId = v2id, reviewerName = "Barrister Test", reviewerOrganization = "Legal Review Chambers", signoffReference = "LR-OVL-2", scope = "Test rule pack" }, demo);
        var conflict = await _fx.SendAsync(HttpMethod.Post, $"/api/app/legal/rule-versions/{v2id}/approve", new { legalReviewReference = "LR-OVL-2" }, demo);
        Assert.Equal((HttpStatusCode)409, conflict.StatusCode);
        Assert.Equal(ErrorCodes.LegalRuleAmbiguous, JsonSerializer.Deserialize<JsonElement>(await conflict.Content.ReadAsStringAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task LegalRule_WhenTenantUndercutsMandatoryMinimum_RejectsWithRuleKeyAndVersion()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var code = "MIN-RULE-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var set = await _fx.PostJsonAsync("/api/app/legal/rule-sets", new { code, jurisdiction = "BD", legalSourceTitle = "Bangladesh Labour Act, 2006", name = "Minimum Leave Rule" }, demo);
        var version = await _fx.PostJsonAsync($"/api/app/legal/rule-sets/{set.GetProperty("id").GetString()}/versions", new { version = 1, effectiveFrom = "2026-01-01", parametersJson = "{\"annualLeaveDaysMin\":20}", labelsJson = "{}", status = "Draft" }, demo);
        await ApproveRuleVersionWithSignoffAsync(demo, version.GetProperty("id").GetString()!, "LR-MIN-1");
        var rejectedResponse = await _fx.SendAsync(HttpMethod.Post, "/api/app/legal/tenant-policy/validate", new { ruleKey = code, value = 15, asOfDate = "2026-06-01" }, demo);
        Assert.Equal((HttpStatusCode)422, rejectedResponse.StatusCode);
        var rejected = JsonSerializer.Deserialize<JsonElement>(await rejectedResponse.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.LegalMinimumViolation, rejected.GetProperty("code").GetString());
        Assert.False(rejected.GetProperty("details").GetProperty("allowed").GetBoolean());
        Assert.Equal(code, rejected.GetProperty("details").GetProperty("ruleKey").GetString());
        Assert.Equal(1, rejected.GetProperty("details").GetProperty("version").GetInt32());
        Assert.Equal(20, rejected.GetProperty("details").GetProperty("requiredMinimum").GetDecimal());
        var accepted = await _fx.PostJsonAsync("/api/app/legal/tenant-policy/validate", new { ruleKey = code, value = 25, asOfDate = "2026-06-01" }, demo);
        Assert.True(accepted.GetProperty("allowed").GetBoolean());
    }

    [Fact]
    public async Task StatutoryCalendar_WhenResolvedAsOf_ReturnsVersionedHolidaysInBanglaAndEnglish()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var calendar = await _fx.PostJsonAsync("/api/app/legal/calendars", new { version = 100 + Random.Shared.Next(1, 900), effectiveFrom = "2026-01-01", legalReviewReference = "LR-CAL-1", holidays = new[] { new { date = "2026-03-26", nameBn = "স্বাধীনতা দিবস", nameEn = "Independence Day", type = "Statutory", isRestDay = true }, new { date = "2026-03-27", nameBn = "শুক্রবার", nameEn = "Friday", type = "WeeklyRest", isRestDay = true } } }, demo);
        var approve = await _fx.PostJsonAsync($"/api/app/legal/calendars/{calendar.GetProperty("id").GetString()}/approve", new { legalReviewReference = "LR-CAL-1" }, demo);
        Assert.Equal("Approved", approve.GetProperty("status").GetString());
        var resolved = await _fx.GetJsonAsync("/api/app/legal/calendars/resolve?asOf=2026-03-26&locale=bn-BD", demo);
        Assert.Equal("BD", resolved.GetProperty("jurisdiction").GetString());
        Assert.Contains(resolved.GetProperty("holidays").EnumerateArray(), h => h.GetProperty("nameBn").GetString() == "স্বাধীনতা দিবস" && h.GetProperty("nameEn").GetString() == "Independence Day");
    }

    [Fact]
    public async Task StatutoryTemplate_WhenRendered_SupportsBanglaAndEnglishWithPlaceholders()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var key = "Notice-" + Guid.NewGuid().ToString("N")[..5];
        var bn = await _fx.PostJsonAsync("/api/app/legal/templates", new { templateKey = key, locale = "bn-BD", version = 1, title = "বিধিবদ্ধ নোটিশ", bodyTemplate = "প্রাপক: {{name}}\nবিষয়: {{subject}}", effectiveFrom = "2026-01-01" }, demo);
        await _fx.PostJsonAsync($"/api/app/legal/templates/{bn.GetProperty("id").GetString()}/approve", new { legalReviewReference = "LR-TPL-1" }, demo);
        var en = await _fx.PostJsonAsync("/api/app/legal/templates", new { templateKey = key, locale = "en", version = 1, title = "Statutory Notice", bodyTemplate = "Recipient: {{name}}\nSubject: {{subject}}", effectiveFrom = "2026-01-01" }, demo);
        await _fx.PostJsonAsync($"/api/app/legal/templates/{en.GetProperty("id").GetString()}/approve", new { legalReviewReference = "LR-TPL-2" }, demo);
        var renderedBn = await _fx.PostJsonAsync("/api/app/legal/templates/render", new { templateKey = key, locale = "bn-BD", asOfDate = "2026-06-01", data = new Dictionary<string, string> { ["name"] = "হাসান", ["subject"] = "ছুটি" } }, demo);
        Assert.Contains("বিধিবদ্ধ নোটিশ", renderedBn.GetProperty("rendered").GetString());
        Assert.Contains("হাসান", renderedBn.GetProperty("rendered").GetString());
        Assert.Contains("not legal advice", renderedBn.GetProperty("rendered").GetString());
        var renderedEn = await _fx.PostJsonAsync("/api/app/legal/templates/render", new { templateKey = key, locale = "en", asOfDate = "2026-06-01", data = new Dictionary<string, string> { ["name"] = "Hasan", ["subject"] = "Leave" } }, demo);
        Assert.Contains("Statutory Notice", renderedEn.GetProperty("rendered").GetString());
        Assert.Contains("Hasan", renderedEn.GetProperty("rendered").GetString());
    }

    [Fact]
    public async Task LegalSignoff_WhenRecorded_IsListedWithReviewerAndReference()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var reference = "SIGNOFF-" + Guid.NewGuid().ToString("N")[..6];
        var created = await _fx.PostJsonAsync("/api/app/legal/signoffs", new { reviewerName = "Barrister Test", reviewerOrganization = "Legal Review Chambers", signoffReference = reference, scope = "BD labour rule pack" }, demo);
        Assert.Equal("Signed", created.GetProperty("status").GetString());
        var list = await _fx.GetJsonAsync("/api/app/legal/signoffs", demo);
        Assert.Contains(list.EnumerateArray(), s => s.GetProperty("signoffReference").GetString() == reference);
    }

    [Fact]
    public async Task Localization_WhenResourcesPublished_ServesBanglaAndEnglishAndPassesCompleteness()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var resources = await _fx.GetJsonAsync("/api/app/localization/resources?module=Core&locale=bn-BD", demo);
        Assert.True(resources.GetArrayLength() > 10);
        var bn = await _fx.GetJsonAsync("/api/app/localization/resolve?key=auth.signIn&locale=bn-BD", demo);
        Assert.Equal("সাইন ইন", bn.GetProperty("text").GetString());
        var en = await _fx.GetJsonAsync("/api/app/localization/resolve?key=auth.signIn&locale=en", demo);
        Assert.Equal("Sign in", en.GetProperty("text").GetString());
        var check = await _fx.GetJsonAsync("/api/app/localization/check", demo);
        Assert.True(check.GetProperty("complete").GetBoolean());
    }

    [Fact]
    public async Task Localization_WhenBaselineKeyMissing_FailsCompletenessCheckUntilBothLocalesPublished()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var key = "test.key." + Guid.NewGuid().ToString("N")[..6];
        var bnDraft = await _fx.PostJsonAsync("/api/app/localization/resources", new { module = "Core", key, locale = "bn-BD", text = "বাংলা মান" }, demo);
        var bnPublished = await _fx.PostJsonAsync($"/api/app/localization/resources/{bnDraft.GetProperty("id").GetString()}/publish", new { }, demo);
        Assert.Equal("Published", bnPublished.GetProperty("status").GetString());
        var incomplete = await _fx.GetJsonAsync("/api/app/localization/check", demo);
        Assert.False(incomplete.GetProperty("complete").GetBoolean());
        var enDraft = await _fx.PostJsonAsync("/api/app/localization/resources", new { module = "Core", key, locale = "en", text = "English value" }, demo);
        await _fx.PostJsonAsync($"/api/app/localization/resources/{enDraft.GetProperty("id").GetString()}/publish", new { }, demo);
        var complete = await _fx.GetJsonAsync("/api/app/localization/check", demo);
        Assert.True(complete.GetProperty("complete").GetBoolean());
    }

    [Fact]
    public async Task Template_WhenInvalidPlaceholder_IsRejectedWithStableCode()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var bad = await _fx.SendAsync(HttpMethod.Post, "/api/app/communications/templates", new { module = "Core", templateKey = "BadTemplate", locale = "en", subject = "{{plural}} items", html = "<p>{{plural}}</p>", text = "{{plural}}" }, demo);
        Assert.Equal((HttpStatusCode)422, bad.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await bad.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.TemplatePlaceholderInvalid, body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Pdf_WhenBanglaTextRendered_PreservesUnicodeAndFontEmbedding()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var response = await _fx.SendAsync(HttpMethod.Post, "/api/app/localization/pdf", new { title = "বিধিবদ্ধ নোটিশ", body = "প্রাপক: হাসান\nবিষয়: ছুটির আবেদন—অনুমোদিত।\nStatutory notice text.", locale = "bn-BD" }, demo);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 1500);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        using var pdf = UglyToad.PdfPig.PdfDocument.Open(bytes);
        var page = pdf.GetPage(1);
        var extracted = page!.Text;
        Assert.Contains("Statutory", extracted);
        Assert.Contains("প্রাপক", extracted);
        Assert.Matches("[\\u0980-\\u09FF]", extracted);
        Assert.NotEmpty(page.Letters);
        Assert.True(page.Letters.Count(l => l.Value.Any(ch => ch >= '\u0980' && ch <= '\u09FF')) > 5);
        Assert.Equal(1, pdf.NumberOfPages);
    }

    [Fact]
    public async Task Audit_WhenChainIntact_VerificationPassesAndTamperDetectionFails()
    {
        var demo = await _fx.GetDemoTokenAsync();
        await _fx.PostJsonAsync("/api/app/org/units", new { type = "Team", code = "AUD" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant(), name = "Audit Team" }, demo);
        var before = await _fx.GetJsonAsync("/api/app/audit/verify", demo);
        Assert.True(before.GetProperty("valid").GetBoolean());
        Guid eventId; string originalDetails;
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var ev = await db.AuditEvents.IgnoreQueryFilters().Where(e => e.TenantId != null).OrderByDescending(e => e.OccurredAtUtc).FirstAsync();
            eventId = ev.Id; originalDetails = ev.DetailsJson;
            ev.DetailsJson = originalDetails + "{\"tampered\":true}";
            await db.SaveChangesAsync();
        }
        var tampered = await _fx.GetJsonAsync("/api/app/audit/verify", demo);
        Assert.False(tampered.GetProperty("valid").GetBoolean());
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var ev = await db.AuditEvents.IgnoreQueryFilters().FirstAsync(e => e.Id == eventId);
            ev.DetailsJson = originalDetails;
            await db.SaveChangesAsync();
        }
        var restored = await _fx.GetJsonAsync("/api/app/audit/verify", demo);
        Assert.True(restored.GetProperty("valid").GetBoolean());
    }

    [Fact]
    public async Task Workflow_WhenSelfApprovalAttempted_RejectsAndMultiLevelApprovalRoutesAndAudits()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var code = "WF-" + Guid.NewGuid().ToString("N")[..6];
        await _fx.PostJsonAsync("/api/app/workflow/definitions", new { code, name = "Expense Approval", version = 1, stepsJson = "[{\"step\":1},{\"step\":2}]", conditionsJson = "{\"thresholdAmount\":50000,\"highStep\":2,\"requiredSteps\":2}" }, demo);
        var sim = await _fx.PostJsonAsync("/api/app/workflow/simulate", new { code, amount = 75000 }, demo);
        Assert.Equal(2, sim.GetProperty("requiredSteps").GetInt32());
        var instance = await _fx.PostJsonAsync("/api/app/workflow/instances", new { code, entityType = "ExpenseClaim", entityId = "CLM-" + Guid.NewGuid().ToString("N")[..5], amount = 75000, currency = "BDT" }, demo);
        var id = instance.GetProperty("id").GetString()!;
        var self = await _fx.SendAsync(HttpMethod.Post, $"/api/app/workflow/instances/{id}/approve", new { comment = "self" }, demo);
        Assert.Equal(HttpStatusCode.Forbidden, self.StatusCode);
        Assert.Equal(ErrorCodes.SelfApprovalNotAllowed, JsonSerializer.Deserialize<JsonElement>(await self.Content.ReadAsStringAsync()).GetProperty("code").GetString());
        var approverEmail = $"approver-{Guid.NewGuid():N}@example.test";
        var approverToken = await _fx.CreateDemoTenantUserTokenAsync(approverEmail);
        var approve1 = await _fx.PostJsonAsync($"/api/app/workflow/instances/{id}/approve", new { comment = "first" }, approverToken);
        Assert.Equal("InProgress", approve1.GetProperty("status").GetString());
        Assert.Equal(2, approve1.GetProperty("currentStep").GetInt32());
        var approve2 = await _fx.PostJsonAsync($"/api/app/workflow/instances/{id}/approve", new { comment = "second" }, approverToken);
        Assert.Equal("Approved", approve2.GetProperty("status").GetString());
        var detail = await _fx.GetJsonAsync($"/api/app/workflow/instances/{id}", demo);
        Assert.True(detail.GetProperty("transitions").GetArrayLength() >= 3);
        // reject/resubmit flow
        var low = await _fx.PostJsonAsync("/api/app/workflow/instances", new { code, entityType = "ExpenseClaim", entityId = "LOW-" + Guid.NewGuid().ToString("N")[..5], amount = 1000, currency = "BDT" }, demo);
        var lowId = low.GetProperty("id").GetString()!;
        var rejected = await _fx.PostJsonAsync($"/api/app/workflow/instances/{lowId}/reject", new { comment = "missing receipt" }, approverToken);
        Assert.Equal("Rejected", rejected.GetProperty("status").GetString());
        var resubmitted = await _fx.PostJsonAsync($"/api/app/workflow/instances/{lowId}/resubmit", new { }, demo);
        Assert.Equal("InProgress", resubmitted.GetProperty("status").GetString());
        var approvedLow = await _fx.PostJsonAsync($"/api/app/workflow/instances/{lowId}/approve", new { comment = "ok" }, approverToken);
        Assert.Equal("Approved", approvedLow.GetProperty("status").GetString());
    }

    [Fact]
    public async Task EmailQueue_WhenPriorityDiffers_DeliversHigherPriorityMessageFirst()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var lowEmail = $"low-{suffix}@example.test";
        var highEmail = $"high-{suffix}@example.test";
        await _fx.PostJsonAsync("/api/app/communications/enqueue", new { toAddress = lowEmail, subject = "low", htmlBody = "<p>low</p>", textBody = "low", locale = "en", priority = 1 }, demo);
        await _fx.PostJsonAsync("/api/app/communications/enqueue", new { toAddress = highEmail, subject = "high", htmlBody = "<p>high</p>", textBody = "high", locale = "en", priority = 9 }, demo);
        await _fx.Dispatcher.DispatchDueAsync();
        await _fx.WaitForCapturedAsync(highEmail);
        await _fx.WaitForCapturedAsync(lowEmail);
        var captured = _fx.Captures.Captured.ToList();
        var highIndex = captured.FindIndex(c => c.To == highEmail);
        var lowIndex = captured.FindIndex(c => c.To == lowEmail);
        Assert.True(highIndex >= 0 && lowIndex >= 0);
        Assert.True(highIndex < lowIndex, $"Expected priority 9 message before priority 1 message (high={highIndex}, low={lowIndex}).");
    }

    [Fact]
    public async Task EmailQueue_WhenConcurrentDispatchersRun_SendsEachDueMessageOnce()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var emails = Enumerable.Range(0, 4).Select(i => $"conc-{i}-{Guid.NewGuid().ToString("N")[..8]}@example.test").ToArray();
        foreach (var email in emails)
            await _fx.PostJsonAsync("/api/app/communications/enqueue", new { toAddress = email, subject = "concurrent", htmlBody = "<p>concurrent</p>", textBody = "concurrent", locale = "en", priority = 5 }, demo);
        var dispatches = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => _fx.Dispatcher.DispatchDueAsync()));
        Assert.Contains(dispatches, d => d.Claimed >= 1);
        var captured = _fx.Captures.Captured.ToList();
        foreach (var email in emails)
        {
            await _fx.WaitForCapturedAsync(email);
            captured = _fx.Captures.Captured.ToList();
            Assert.Equal(1, captured.Count(c => c.To == email));
        }
    }

    [Fact]
    public async Task EmailQueue_WhenTenantRetentionPolicyConfigured_DeletesOnlyRowsBeyondPolicy()
    {
        var demo = await _fx.GetDemoTokenAsync();
        await _fx.PutJsonAsync("/api/app/retention-policies", new { dataCategory = "EmailQueue", retentionDays = 10 }, demo);
        var oldEmail = $"retention-old-{Guid.NewGuid():N}@example.test";
        var recentEmail = $"retention-recent-{Guid.NewGuid():N}@example.test";
        var oldQueued = await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = oldEmail, locale = "en" }, demo);
        var recentQueued = await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = recentEmail, locale = "en" }, demo);
        await _fx.Dispatcher.DispatchDueAsync();
        await _fx.WaitForCapturedAsync(oldEmail);
        await _fx.WaitForCapturedAsync(recentEmail);
        var oldId = Guid.Parse(oldQueued.GetProperty("messageId").GetString()!);
        var recentId = Guid.Parse(recentQueued.GetProperty("messageId").GetString()!);
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var oldRow = await db.EmailQueueMessages.IgnoreQueryFilters().FirstAsync(m => m.Id == oldId);
            oldRow.UpdatedAtUtc = DateTime.UtcNow.AddDays(-11);
            var recentRow = await db.EmailQueueMessages.IgnoreQueryFilters().FirstAsync(m => m.Id == recentId);
            recentRow.UpdatedAtUtc = DateTime.UtcNow.AddDays(-5);
            await db.SaveChangesAsync();
        }
        await _fx.Dispatcher.DispatchDueAsync();
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            Assert.False(await db.EmailQueueMessages.IgnoreQueryFilters().AnyAsync(m => m.Id == oldId));
            Assert.True(await db.EmailQueueMessages.IgnoreQueryFilters().AnyAsync(m => m.Id == recentId));
        }
    }

    [Fact]
    public async Task EmailQueue_WhenHostedDispatcherLoopEnabled_DeliversWithoutManualDispatch()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"hosted-{Guid.NewGuid():N}@example.test";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Communication:EmailQueue:Enabled"] = "true",
            ["Communication:EmailQueue:DispatchIntervalSeconds"] = "1",
            ["Communication:EmailQueue:BatchSize"] = "20",
            ["Communication:EmailQueue:MaxAttempts"] = "2",
            ["Communication:EmailQueue:RetryBaseDelaySeconds"] = "1",
            ["Communication:EmailQueue:LockLeaseSeconds"] = "2",
            ["Communication:EmailQueue:RetentionDays"] = "30",
            ["Communication:EmailQueue:MaxConcurrency"] = "2"
        }).Build();
        var dispatcher = new EmailDispatcher(_fx.Services.GetRequiredService<IServiceScopeFactory>(), configuration, new EmailQueueMetrics());
        await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = email, locale = "en" }, demo);
        await dispatcher.StartAsync(CancellationToken.None);
        try
        {
            for (var i = 0; i < 80 && !_fx.Captures.Captured.Any(c => c.To == email); i++) await Task.Delay(100);
        }
        finally
        {
            await dispatcher.StopAsync(CancellationToken.None);
            dispatcher.Dispose();
        }
        Assert.Contains(_fx.Captures.Captured, c => c.To == email);
    }
}
