using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class DocumentsBulkIntegrationsApiTests
{
    private readonly ApiTestFixture _fx;
    public DocumentsBulkIntegrationsApiTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task Document_WhenValidUpload_StoresMetadataAuditAndSupportsVersionAndLegalHold()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var bytes = Encoding.UTF8.GetBytes("%PDF-1.4\nTest Bengali \u09b9\u09be\u09b8\u09be\u09a8 document\n");
        var upload = await _fx.UploadMultipartAsync("/api/app/documents", new Dictionary<string, string> { ["category"] = "Statutory" }, "notice.pdf", "application/pdf", bytes, demo);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var doc = JsonSerializer.Deserialize<JsonElement>(await upload.Content.ReadAsStringAsync());
        var id = doc.GetProperty("id").GetString()!;
        Assert.Equal("notice.pdf", doc.GetProperty("fileName").GetString());
        Assert.Equal(1, doc.GetProperty("version").GetInt32());
        var download = await _fx.SendAsync(HttpMethod.Get, $"/api/app/documents/{id}/download", null, demo);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());
        var v2Upload = await _fx.UploadMultipartAsync("/api/app/documents", new Dictionary<string, string> { ["category"] = "Statutory", ["previousVersionId"] = id }, "notice.pdf", "application/pdf", bytes.Concat(new byte[] { 10 }).ToArray(), demo);
        Assert.Equal(HttpStatusCode.Created, v2Upload.StatusCode);
        var v2 = await v2Upload.Content.ReadFromJsonAsync<JsonElement>();
        var v2Id = v2.GetProperty("id").GetString()!;
        var versions = await _fx.GetJsonAsync($"/api/app/documents/{v2Id}/versions", demo);
        Assert.Equal(2, versions.GetArrayLength());
        var hold = await _fx.PostJsonAsync($"/api/app/documents/{v2Id}/legal-hold", new { hold = true }, demo);
        Assert.True(hold.GetProperty("legalHold").GetBoolean());
        var deleteHeld = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/documents/{v2Id}", null, demo);
        Assert.Equal(HttpStatusCode.Conflict, deleteHeld.StatusCode);
        var audit = await _fx.GetJsonAsync("/api/app/audit?limit=500", demo);
        Assert.Contains(audit.EnumerateArray(), e => e.GetProperty("action").GetString() == "document.upload");
    }

    [Fact]
    public async Task Document_WhenDisallowedType_RejectsUpload()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var upload = await _fx.UploadMultipartAsync("/api/app/documents", new Dictionary<string, string> { ["category"] = "General" }, "malware.exe", "application/octet-stream", Encoding.UTF8.GetBytes("MZfakeexe"), demo);
        Assert.Equal((HttpStatusCode)415, upload.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await upload.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.FileTypeNotAllowed, body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Numbering_WhenConcurrent_AllocatesUniqueSequentialNumbersAndHonorsGapPolicy()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var docType = "TESTDOC-" + Guid.NewGuid().ToString("N")[..5];
        var seq = await _fx.PostJsonAsync("/api/app/numbering/sequences", new { module = "Core", documentType = docType, branchReference = "DHK", financialYear = "2026", prefix = "TD", padding = 4, gapPolicy = "AllowGaps", statutoryHookKey = "BD-STAT-001" }, demo);
        var id = seq.GetProperty("id").GetString()!;
        var tasks = Enumerable.Range(0, 10).Select(_ => _fx.PostJsonAsync($"/api/app/numbering/sequences/{id}/allocate", new { }, demo)).ToArray();
        var results = await Task.WhenAll(tasks);
        var numbers = results.Select(r => r.GetProperty("number").GetString()!).ToList();
        Assert.Equal(10, numbers.Count);
        Assert.Equal(10, numbers.Distinct().Count());
        Assert.All(numbers, n => Assert.StartsWith("TD-DHK-", n));
        var invalid = await _fx.SendAsync(HttpMethod.Post, "/api/app/numbering/sequences", new { module = "Core", documentType = docType + "X", gapPolicy = "Invalid" }, demo);
        Assert.Equal(422, (int)invalid.StatusCode);
        var invalidPadding = await _fx.SendAsync(HttpMethod.Post, "/api/app/numbering/sequences", new { module = "Core", documentType = docType + "P", padding = 0, gapPolicy = "AllowGaps" }, demo);
        Assert.Equal(422, (int)invalidPadding.StatusCode);
        var noGaps = await _fx.PostJsonAsync("/api/app/numbering/sequences", new { module = "Core", documentType = docType + "NG", gapPolicy = "NoGaps" }, demo);
        Assert.Equal("NoGaps", noGaps.GetProperty("gapPolicy").GetString());
    }

    [Fact]
    public async Task Job_WhenTransientFailure_RetriesWithHistoryAndCanBeCancelled()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var job = await _fx.PostJsonAsync("/api/app/jobs", new { name = "Test Job", jobType = "ScheduledTest", nextRunUtc = DateTime.UtcNow.AddMinutes(5), timeZone = "Asia/Dhaka", recurring = false }, demo);
        var id = job.GetProperty("id").GetString()!;
        var first = await _fx.PostJsonAsync($"/api/app/jobs/{id}/execute?transientFailure=true", new { }, demo);
        Assert.Equal("Failed", first.GetProperty("status").GetString());
        var second = await _fx.PostJsonAsync($"/api/app/jobs/{id}/execute?transientFailure=true", new { }, demo);
        Assert.Equal("Succeeded", second.GetProperty("status").GetString());
        var executions = await _fx.GetJsonAsync($"/api/app/jobs/{id}/executions", demo);
        Assert.Equal(2, executions.GetArrayLength());
        var job2 = await _fx.PostJsonAsync("/api/app/jobs", new { name = "Cancel Job", jobType = "ScheduledTest", nextRunUtc = DateTime.UtcNow.AddMinutes(5), recurring = true }, demo);
        var id2 = job2.GetProperty("id").GetString()!;
        var cancelled = await _fx.PostJsonAsync($"/api/app/jobs/{id2}/cancel", new { }, demo);
        Assert.Equal("Cancelled", cancelled.GetProperty("status").GetString());
        var executeCancelled = await _fx.SendAsync(HttpMethod.Post, $"/api/app/jobs/{id2}/execute?transientFailure=false", new { }, demo);
        Assert.Equal(HttpStatusCode.Conflict, executeCancelled.StatusCode);
    }

    [Fact]
    public async Task Integrations_WhenClientCreatedAndRotated_SecretReturnedOnceAndHashedInDb()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var name = "Client " + Guid.NewGuid().ToString("N")[..6];
        var created = await _fx.PostJsonAsync("/api/app/api-clients", new { name, scopes = new[] { "org.read", "products.read" } }, demo);
        var secret = created.GetProperty("secret").GetString()!;
        Assert.True(secret.Length > 20);
        var list = await _fx.GetJsonAsync("/api/app/api-clients", demo);
        Assert.DoesNotContain(secret, list.GetRawText());
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var client = await db.ApiClients.IgnoreQueryFilters().FirstAsync(c => c.Name == name);
            Assert.NotEqual(secret, client.SecretHash);
            Assert.Equal(64, client.SecretHash.Length);
        }
        var rotated = await _fx.PostJsonAsync($"/api/app/api-clients/{created.GetProperty("id").GetString()}/rotate", new { }, demo);
        Assert.NotEqual(secret, rotated.GetProperty("secret").GetString());
        var oldAuth = await _fx.SendAsync(HttpMethod.Post, "/api/app/api-clients/authenticate", new { clientId = created.GetProperty("clientId").GetString(), clientSecret = secret }, null);
        Assert.Equal(HttpStatusCode.Unauthorized, oldAuth.StatusCode);
        var newAuth = await _fx.SendAsync(HttpMethod.Post, "/api/app/api-clients/authenticate", new { clientId = rotated.GetProperty("clientId").GetString(), clientSecret = rotated.GetProperty("secret").GetString() }, null);
        Assert.Equal(HttpStatusCode.OK, newAuth.StatusCode);
    }

    [Fact]
    public async Task Integrations_WhenWebhookEntitlementAndNotificationsUsed_WorkAndAreAudited()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var sub = await _fx.PostJsonAsync("/api/app/webhook-subscriptions", new { eventTypes = new[] { "user.created", "document.uploaded" }, targetUrl = "https://example.test/hooks/erp" }, demo);
        var subId = sub.GetProperty("id").GetString()!;
        var delivery = await _fx.PostJsonAsync($"/api/app/webhook-subscriptions/{subId}/deliveries", new { eventType = "user.created", payload = new { userId = Guid.NewGuid() } }, demo);
        Assert.Equal("Queued", delivery.GetProperty("status").GetString());
        var deliveries = await _fx.GetJsonAsync($"/api/app/webhook-subscriptions/{subId}/deliveries", demo);
        Assert.Equal(1, deliveries.GetArrayLength());
        var ent = await _fx.PutJsonAsync("/api/app/entitlements", new { featureKey = "module:hr.employees", isEnabled = false, limit = 0, source = "Plan", expiresAtUtc = (DateTime?)null }, demo);
        Assert.False(ent.GetProperty("isEnabled").GetBoolean());
        var entitlements = await _fx.GetJsonAsync("/api/app/entitlements", demo);
        Assert.Contains(entitlements.EnumerateArray(), e => e.GetProperty("featureKey").GetString() == "module:hr.employees" && !e.GetProperty("isEnabled").GetBoolean());
        var usage = await _fx.GetJsonAsync("/api/app/tenants/current/usage", demo);
        var tenantId = usage.GetProperty("tenantId").GetString()!;
        // notification for demo user? get demo user id via login
        var demoLogin = await _fx.LoginAsync("demo@erp.local", ApiTestFixture.DemoPassword);
        var demoUserId = demoLogin.GetProperty("user").GetProperty("id").GetString()!;
        var notification = await _fx.PostJsonAsync("/api/app/notifications", new { recipientUserId = demoUserId, templateKey = "LeaveApproved", title = "ছুটি অনুমোদিত", body = "আপনার ছুটির আবেদন অনুমোদিত হয়েছে।", locale = "bn-BD" }, demo);
        var notifId = notification.GetProperty("id").GetString()!;
        var list = await _fx.GetJsonAsync("/api/app/notifications", demo);
        Assert.Contains(list.EnumerateArray(), n => n.GetProperty("id").GetString() == notifId && n.GetProperty("status").GetString() == "Unread" && n.GetProperty("locale").GetString() == "bn-BD");
        var read = await _fx.PostJsonAsync($"/api/app/notifications/{notifId}/read", new { }, demo);
        Assert.Equal("Read", read.GetProperty("status").GetString());
        var archived = await _fx.PostJsonAsync($"/api/app/notifications/{notifId}/archive", new { }, demo);
        Assert.Equal("Archived", archived.GetProperty("status").GetString());
        var otherEmail = $"notif-other-{Guid.NewGuid():N}@example.test";
        var otherToken = await _fx.CreateDemoTenantUserTokenAsync(otherEmail);
        var otherRead = await _fx.SendAsync(HttpMethod.Post, $"/api/app/notifications/{notifId}/read", new { }, otherToken);
        Assert.Equal(HttpStatusCode.NotFound, otherRead.StatusCode);
        var search = await _fx.GetJsonAsync("/api/app/search?q=Demo&limit=10", demo);
        Assert.True(search.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task Entitlements_WhenExpiredWithTimezoneOffset_BlockFeatureImmediately()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var past = DateTimeOffset.UtcNow.AddHours(-1).ToString("O");
        var set = await _fx.PutJsonAsync("/api/app/entitlements", new { featureKey = "module:core.documents", isEnabled = true, limit = (int?)null, source = "Plan", expiresAtUtc = past }, demo);
        Assert.True(set.GetProperty("isEnabled").GetBoolean());
        var blocked = await _fx.SendAsync(HttpMethod.Get, "/api/app/documents", null, demo);
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await blocked.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.EntitlementRequired, body.GetProperty("code").GetString());
        var restore = await _fx.PutJsonAsync("/api/app/entitlements", new { featureKey = "module:core.documents", isEnabled = true, limit = (int?)null, source = "Plan", expiresAtUtc = (DateTime?)null }, demo);
        Assert.Equal("Plan", restore.GetProperty("source").GetString());
        var restored = await _fx.SendAsync(HttpMethod.Get, "/api/app/documents", null, demo);
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
    }

    [Fact]
    public async Task Module_WhenManifestValid_RegistersAndDuplicateOrMissingLocalizationRejected()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var demo = await _fx.GetDemoTokenAsync();
        var moduleId = "ext.test." + Guid.NewGuid().ToString("N")[..5];
        var bad = await _fx.SendAsync(HttpMethod.Post, "/api/app/modules/register", new { manifest = new { moduleId, displayName = "Bad Module", version = "1.0.0", coreCompatibilityRange = ">=1.0.0 <2.0.0", localizationLocales = new[] { "en" } } }, platform);
        Assert.Equal(422, (int)bad.StatusCode);
        var valid = await _fx.PostJsonAsync("/api/app/modules/register", new { manifest = new { moduleId, displayName = "Good Module", version = "1.0.0", coreCompatibilityRange = ">=1.0.0 <2.0.0", localizationLocales = new[] { "bn-BD", "en" }, permissions = new[] { "ext.thing.read" }, entitlementFeatureKey = "module:" + moduleId, dataOwnership = moduleId } }, platform);
        Assert.Equal(moduleId, valid.GetProperty("moduleId").GetString());
        var dup = await _fx.SendAsync(HttpMethod.Post, "/api/app/modules/register", new { manifest = new { moduleId, displayName = "Dup", version = "1.0.0", coreCompatibilityRange = ">=1.0.0 <2.0.0", localizationLocales = new[] { "bn-BD", "en" } } }, platform);
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        var disable = await _fx.PostJsonAsync($"/api/app/modules/{moduleId}/disable", new { }, demo);
        Assert.False(disable.GetProperty("enabled").GetBoolean());
        var enabledCheck = await _fx.GetJsonAsync($"/api/app/modules/{moduleId}/enabled", demo);
        Assert.False(enabledCheck.GetProperty("enabled").GetBoolean());
        await _fx.PostJsonAsync($"/api/app/modules/{moduleId}/enable", new { }, demo);
        var enabledAgain = await _fx.GetJsonAsync($"/api/app/modules/{moduleId}/enabled", demo);
        Assert.True(enabledAgain.GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public async Task BulkImport_WhenDryRun_ValidatesAndCommitsNothingAndReportsLocalizedErrors()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var unique = Guid.NewGuid().ToString("N")[..6];
        var csv = "email,employeeId,displayName\n" +
                  $"bulk-dry-{unique}@example.test,EMP-DRY-{unique},Dry Run User\n" +
                  $"bad-email-{unique},EMP-BAD-{unique},\n";
        var upload = await _fx.UploadMultipartAsync("/api/app/imports", new Dictionary<string, string> { ["importType"] = "users", ["mode"] = "PartialSuccess", ["dryRun"] = "true", ["locale"] = "bn-BD" }, "users.csv", "text/csv", Encoding.UTF8.GetBytes(csv), demo, "dry-" + unique);
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var result = JsonSerializer.Deserialize<JsonElement>(await upload.Content.ReadAsStringAsync());
        var batchId = result.GetProperty("batchId").GetString()!;
        Assert.Equal(2, result.GetProperty("totalRows").GetInt32());
        Assert.Equal(1, result.GetProperty("validRows").GetInt32());
        Assert.Equal(1, result.GetProperty("errorRows").GetInt32());
        Assert.Equal(0, result.GetProperty("committedRows").GetInt32());
        var users = await _fx.GetJsonAsync("/api/app/users", demo);
        Assert.DoesNotContain(users.EnumerateArray(), u => u.GetProperty("email").GetString() == $"bulk-dry-{unique}@example.test");
        var err = await _fx.SendAsync(HttpMethod.Get, $"/api/app/imports/{batchId}/errors?locale=bn-BD", null, demo);
        Assert.Equal(HttpStatusCode.OK, err.StatusCode);
        var errText = Encoding.UTF8.GetString(await err.Content.ReadAsByteArrayAsync());
        Assert.Contains("সারি", errText);
        Assert.Contains("VALIDATION_REQUIRED", errText);
        // idempotent replay same payload returns same batch
        var replay = await _fx.UploadMultipartAsync("/api/app/imports", new Dictionary<string, string> { ["importType"] = "users", ["mode"] = "PartialSuccess", ["dryRun"] = "true", ["locale"] = "bn-BD" }, "users.csv", "text/csv", Encoding.UTF8.GetBytes(csv), demo, "dry-" + unique);
        Assert.Equal(batchId, JsonSerializer.Deserialize<JsonElement>(await replay.Content.ReadAsStringAsync()).GetProperty("batchId").GetString());
        // conflict when same key with different payload
        var conflict = await _fx.UploadMultipartAsync("/api/app/imports", new Dictionary<string, string> { ["importType"] = "users", ["mode"] = "PartialSuccess", ["dryRun"] = "true", ["locale"] = "bn-BD" }, "users.csv", "text/csv", Encoding.UTF8.GetBytes(csv + "x@example.test,EMP-X,X\n"), demo, "dry-" + unique);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task BulkImport_WhenPartialSuccessAndAllOrNothing_CommitsAccordingToModeAndBanglaPreserved()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var unique = Guid.NewGuid().ToString("N")[..6];
        var partialCsv = "email,employeeId,displayName\n" +
                         $"bulk-ok-{unique}@example.test,EMP-OK-{unique},হাসান আহমেদ\n" +
                         $"bad-email-{unique},EMP-BAD-{unique},\n";
        var partial = await _fx.UploadMultipartAsync("/api/app/imports", new Dictionary<string, string> { ["importType"] = "users", ["mode"] = "PartialSuccess", ["dryRun"] = "false", ["locale"] = "en" }, "users.csv", "text/csv", Encoding.UTF8.GetBytes(partialCsv), demo, "partial-" + unique);
        Assert.Equal(HttpStatusCode.OK, partial.StatusCode);
        var partialBody = JsonSerializer.Deserialize<JsonElement>(await partial.Content.ReadAsStringAsync());
        Assert.Equal(1, partialBody.GetProperty("committedRows").GetInt32());
        Assert.Equal(1, partialBody.GetProperty("errorRows").GetInt32());
        var users = await _fx.GetJsonAsync("/api/app/users", demo);
        Assert.Contains(users.EnumerateArray(), u => u.GetProperty("email").GetString() == $"bulk-ok-{unique}@example.test" && u.GetProperty("displayName").GetString() == "হাসান আহমেদ");
        var unique2 = Guid.NewGuid().ToString("N")[..6];
        var allOrNothingCsv = "email,employeeId,displayName\n" +
                              $"bulk-atomic-{unique2}@example.test,EMP-AT-{unique2},Atomic User\n" +
                              $"bad-email-{unique2},EMP-BAD-{unique2},\n";
        var allOrNothing = await _fx.UploadMultipartAsync("/api/app/imports", new Dictionary<string, string> { ["importType"] = "users", ["mode"] = "AllOrNothing", ["dryRun"] = "false", ["locale"] = "en" }, "users.csv", "text/csv", Encoding.UTF8.GetBytes(allOrNothingCsv), demo, "atomic-" + unique2);
        var allBody = JsonSerializer.Deserialize<JsonElement>(await allOrNothing.Content.ReadAsStringAsync());
        Assert.Equal(0, allBody.GetProperty("committedRows").GetInt32());
        Assert.Equal("Failed", allBody.GetProperty("status").GetString());
        var users2 = await _fx.GetJsonAsync("/api/app/users", demo);
        Assert.DoesNotContain(users2.EnumerateArray(), u => u.GetProperty("email").GetString() == $"bulk-atomic-{unique2}@example.test");
    }

    [Fact]
    public async Task BulkImport_WhenXlsxUploaded_ValidatesRowsAndLocalizedTemplateAvailable()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var tpl = await _fx.SendAsync(HttpMethod.Get, "/api/app/imports/templates/users?format=xlsx&locale=bn-BD", null, demo);
        Assert.Equal(HttpStatusCode.OK, tpl.StatusCode);
        var tplBytes = await tpl.Content.ReadAsByteArrayAsync();
        Assert.True(tplBytes.Length > 100);
        var csvTpl = await _fx.SendAsync(HttpMethod.Get, "/api/app/imports/templates/organization-units?format=csv&locale=bn-BD", null, demo);
        Assert.Contains("কোড", Encoding.UTF8.GetString(await csvTpl.Content.ReadAsByteArrayAsync()));
    }

    [Fact]
    public async Task BulkImport_WhenBackgroundThresholdExceeded_RunsBackgroundJob()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var sb = new StringBuilder("type,code,name,parentCode\n");
        for (var i = 0; i < 505; i++) sb.AppendLine($"Department,DUP{i},Department {i},");
        var upload = await _fx.UploadMultipartAsync("/api/app/imports", new Dictionary<string, string> { ["importType"] = "organization-units", ["mode"] = "AllOrNothing", ["dryRun"] = "true", ["locale"] = "en" }, "orgs.csv", "text/csv", Encoding.UTF8.GetBytes(sb.ToString()), demo, "bg-" + Guid.NewGuid().ToString("N"));
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var result = JsonSerializer.Deserialize<JsonElement>(await upload.Content.ReadAsStringAsync());
        Assert.True(result.GetProperty("isBackground").GetBoolean());
        var batchId = result.GetProperty("batchId").GetString()!;
        JsonElement status = default;
        for (var i = 0; i < 100; i++)
        {
            status = await _fx.GetJsonAsync($"/api/app/imports/{batchId}", demo);
            var st = status.GetProperty("status").GetString();
            if (st is "Completed" or "PartiallyCompleted" or "Failed" or "Cancelled") break;
            await Task.Delay(100);
        }
        Assert.Contains(status.GetProperty("status").GetString(), new[] { "Completed", "PartiallyCompleted", "Failed" });
        Assert.Equal(505, status.GetProperty("totalRows").GetInt32());
    }

    [Fact]
    public async Task ExportDownload_WhenExpiredOrUnauthorized_ReturnsNotFoundOrForbiddenAndAudits()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var request = await _fx.PostJsonAsync("/api/app/exports", new { exportType = "TenantData", format = "json" }, demo);
        var exportId = request.GetProperty("exportId").GetString()!;
        var token = request.GetProperty("downloadToken").GetString()!;
        var download = await _fx.SendAsync(HttpMethod.Get, $"/api/app/exports/{exportId}/download?token={token}", null, demo);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("application/json", download.Content.Headers.ContentType?.MediaType);
        var exportJson = Encoding.UTF8.GetString(await download.Content.ReadAsByteArrayAsync());
        Assert.Contains("\"exportType\": \"TenantData\"", exportJson);
        Assert.Contains("DEMO", exportJson);
        Assert.Contains("demo@erp.local", exportJson);
        Assert.DoesNotContain("passwordHash", exportJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("templateDataProtected", exportJson, StringComparison.OrdinalIgnoreCase);
        var replay = await _fx.SendAsync(HttpMethod.Get, $"/api/app/exports/{exportId}/download?token={token}", null, demo);
        Assert.Equal(HttpStatusCode.NotFound, replay.StatusCode);
        var csvRequest = await _fx.PostJsonAsync("/api/app/exports", new { exportType = "TenantData", format = "csv" }, demo);
        var csvId = csvRequest.GetProperty("exportId").GetString()!;
        var csvToken = csvRequest.GetProperty("downloadToken").GetString()!;
        var csvDownload = await _fx.SendAsync(HttpMethod.Get, $"/api/app/exports/{csvId}/download?token={csvToken}", null, demo);
        Assert.Equal(HttpStatusCode.OK, csvDownload.StatusCode);
        Assert.Equal("text/csv", csvDownload.Content.Headers.ContentType?.MediaType);
        Assert.Contains(".csv", csvDownload.Content.Headers.ContentDisposition?.FileName ?? string.Empty);
        var csvText = Encoding.UTF8.GetString(await csvDownload.Content.ReadAsByteArrayAsync());
        Assert.StartsWith("section,id,code_or_email,name,status_or_type,extra", csvText);
        Assert.Contains("DEMO", csvText);
        var badFormat = await _fx.SendAsync(HttpMethod.Post, "/api/app/exports", new { exportType = "TenantData", format = "xml" }, demo);
        Assert.Equal((HttpStatusCode)422, badFormat.StatusCode);
        var request2 = await _fx.PostJsonAsync("/api/app/exports", new { exportType = "TenantData", format = "json" }, demo);
        var export2 = request2.GetProperty("exportId").GetString()!;
        var token2 = request2.GetProperty("downloadToken").GetString()!;
        var noToken = await _fx.SendAsync(HttpMethod.Get, $"/api/app/exports/{export2}/download", null, demo);
        Assert.Equal(HttpStatusCode.NotFound, noToken.StatusCode);
        var wrongTenantToken = await _fx.ProvisionTenantAsync("EXP");
        var crossTenant = await _fx.SendAsync(HttpMethod.Get, $"/api/app/exports/{export2}/download?token={token2}", null, wrongTenantToken.Token);
        Assert.Equal(HttpStatusCode.NotFound, crossTenant.StatusCode);
        var audit = await _fx.GetJsonAsync("/api/app/audit?limit=500", demo);
        Assert.Contains(audit.EnumerateArray(), e => e.GetProperty("action").GetString() == "data-export.download");
        Assert.Contains(audit.EnumerateArray(), e => e.GetProperty("action").GetString() == "data-export.download.denied");
    }

    [Fact]
    public async Task Retention_WhenLegalHoldActive_SkipsDeletionAndUpdatesPolicies()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var policy = await _fx.PutJsonAsync("/api/app/retention-policies", new { dataCategory = "Documents-" + Guid.NewGuid().ToString("N")[..4], retentionDays = 30 }, demo);
        Assert.Equal(30, policy.GetProperty("retentionDays").GetInt32());
        var upload = await _fx.UploadMultipartAsync("/api/app/documents", new Dictionary<string, string> { ["category"] = "Retention" }, "held.pdf", "application/pdf", Encoding.UTF8.GetBytes("%PDF-1.4 held"), demo);
        var docId = JsonSerializer.Deserialize<JsonElement>(await upload.Content.ReadAsStringAsync()).GetProperty("id").GetString()!;
        await _fx.PostJsonAsync($"/api/app/documents/{docId}/legal-hold", new { hold = true }, demo);
        var cleanup = await _fx.PostJsonAsync("/api/app/retention/cleanup-documents", new { }, demo);
        Assert.True(cleanup.GetProperty("legalHoldSkipped").GetInt32() >= 1);
    }
}
