using System.Data;
using System.Data.Common;
using System.Net;
using System.Text;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class SecurityAndCacheIsolationTests
{
    private readonly ApiTestFixture _fx;
    public SecurityAndCacheIsolationTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task Rls_WhenSessionContextNull_DeniesTenantRowsAndTenantSessionCannotWritePlatformCatalog()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var usage = await _fx.GetJsonAsync("/api/app/tenants/current/usage", demo);
        var demoTenantId = usage.GetProperty("tenantId").GetString()!;
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        try
        {
            await ExecuteNonQueryAsync(connection, "EXEC sp_set_session_context @key=N'TenantId', @value=NULL; EXEC sp_set_session_context @key=N'IsPlatformAdmin', @value=0;");
            var withoutContext = await ScalarLongAsync(connection, "SELECT COUNT(*) FROM dbo.TenantMemberships;");
            Assert.Equal(0, withoutContext);
            await ExecuteNonQueryAsync(connection, $"EXEC sp_set_session_context @key=N'TenantId', @value='{demoTenantId}'; EXEC sp_set_session_context @key=N'IsPlatformAdmin', @value=0;");
            var tenantScoped = await ScalarLongAsync(connection, "SELECT COUNT(*) FROM dbo.TenantMemberships;");
            Assert.True(tenantScoped >= 1);
            var otherTenants = await ScalarLongAsync(connection, $"SELECT COUNT(*) FROM dbo.TenantMemberships WHERE TenantId <> '{demoTenantId}';");
            Assert.Equal(0, otherTenants);
            using var tx = connection.BeginTransaction();
            var blocked = false;
            try
            {
                await ExecuteNonQueryAsync(connection, "UPDATE dbo.Roles SET Name = Name WHERE TenantId IS NULL;", tx);
            }
            catch (SqlException)
            {
                blocked = true;
            }
            finally
            {
                tx.Rollback();
            }
            Assert.True(blocked, "Tenant session must be blocked by RLS from modifying platform catalog rows.");
        }
        finally
        {
            await connection.CloseAsync();
        }
    }

    [Fact]
    public async Task Cache_WhenRealDbValueChanges_ReturnsCachedValueUntilVersionInvalidated()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var key = "cache.bypass." + Guid.NewGuid().ToString("N")[..8];
        var created = await _fx.PostJsonAsync("/api/app/localization/resources", new { module = "Core", key, locale = "en", text = "Cached-A" }, demo);
        var resourceId = created.GetProperty("id").GetString()!;
        await _fx.PostJsonAsync($"/api/app/localization/resources/{resourceId}/publish", new { }, demo);
        var bnCreated = await _fx.PostJsonAsync("/api/app/localization/resources", new { module = "Core", key, locale = "bn-BD", text = "ক্যাশ-ক" }, demo);
        await _fx.PostJsonAsync($"/api/app/localization/resources/{bnCreated.GetProperty("id").GetString()}/publish", new { }, demo);
        var first = await _fx.GetJsonAsync($"/api/app/localization/resolve?key={key}&locale=en", demo);
        Assert.Equal("Cached-A", first.GetProperty("text").GetString());
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var resource = await db.LocalizationResources.IgnoreQueryFilters().FirstAsync(r => r.Id == Guid.Parse(resourceId));
            resource.Text = "Database-B";
            await db.SaveChangesAsync();
        }
        var second = await _fx.GetJsonAsync($"/api/app/localization/resolve?key={key}&locale=en", demo);
        Assert.Equal("Cached-A", second.GetProperty("text").GetString());
        await _fx.PostJsonAsync($"/api/app/localization/resources/{resourceId}/publish", new { }, demo);
        var third = await _fx.GetJsonAsync($"/api/app/localization/resolve?key={key}&locale=en", demo);
        Assert.Equal("Database-B", third.GetProperty("text").GetString());
    }

    [Fact]
    public async Task Cache_WhenTwoInstancesSharePersistedVersionStamp_InvalidatesThroughDatabase()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var usage = await _fx.GetJsonAsync("/api/app/tenants/current/usage", demo);
        var demoTenantId = Guid.Parse(usage.GetProperty("tenantId").GetString()!);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Platform:Cache:VersionCheckSeconds"] = "0",
            ["Platform:Cache:DefaultTtlSeconds"] = "300"
        }).Build();
        var scopeFactory = _fx.Services.GetRequiredService<IServiceScopeFactory>();
        var cacheA = new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()), new CacheVersionTracker(), configuration, scopeFactory);
        var cacheB = new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()), new CacheVersionTracker(), configuration, scopeFactory);
        var key = "coherence-key";
        var callsA = 0; var callsB = 0;
        Task<string> LoadA(CancellationToken _) { callsA++; return Task.FromResult("A" + callsA); }
        Task<string> LoadB(CancellationToken _) { callsB++; return Task.FromResult("B" + callsB); }
        Assert.Equal("A1", await cacheA.GetOrCreateAsync(demoTenantId.ToString("D"), "Localization", key, LoadA));
        Assert.Equal("A1", await cacheA.GetOrCreateAsync(demoTenantId.ToString("D"), "Localization", key, LoadA));
        Assert.Equal(1, callsA);
        using (var scope = _fx.CreateScope())
        {
            var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tc.TenantId = demoTenantId;
            var invalidation = scope.ServiceProvider.GetRequiredService<ICacheInvalidationService>();
            await invalidation.InvalidateTenantAsync(demoTenantId, "Localization");
        }
        Assert.Equal("B1", await cacheB.GetOrCreateAsync(demoTenantId.ToString("D"), "Localization", key, LoadB));
        Assert.Equal("A2", await cacheA.GetOrCreateAsync(demoTenantId.ToString("D"), "Localization", key, LoadA));
        using (var scope = _fx.CreateScope())
        {
            var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tc.TenantId = demoTenantId;
            var invalidation = scope.ServiceProvider.GetRequiredService<ICacheInvalidationService>();
            await invalidation.InvalidatePlatformAsync("Localization");
        }
        Assert.Equal("A3", await cacheA.GetOrCreateAsync(demoTenantId.ToString("D"), "Localization", key, LoadA));
    }

    [Fact]
    public async Task LocalizationAndTemplates_WhenTenantOverridesPublished_AreIsolatedFromOtherTenants()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var demoUsage = await _fx.GetJsonAsync("/api/app/tenants/current/usage", demo);
        var demoTenantId = Guid.Parse(demoUsage.GetProperty("tenantId").GetString()!);
        var (otherTenantId, _, otherToken) = await _fx.ProvisionTenantAsync("OVR");
        var en = await _fx.PostJsonAsync("/api/app/localization/resources", new { module = "Core", key = "nav.audit", locale = "en", text = "TenantA Audit" }, demo);
        await _fx.PostJsonAsync($"/api/app/localization/resources/{en.GetProperty("id").GetString()}/publish", new { }, demo);
        var bn = await _fx.PostJsonAsync("/api/app/localization/resources", new { module = "Core", key = "nav.audit", locale = "bn-BD", text = "টেন্যান্ট-এ অডিট" }, demo);
        await _fx.PostJsonAsync($"/api/app/localization/resources/{bn.GetProperty("id").GetString()}/publish", new { }, demo);
        var own = await _fx.GetJsonAsync("/api/app/localization/resolve?key=nav.audit&locale=en", demo);
        Assert.Equal("TenantA Audit", own.GetProperty("text").GetString());
        var other = await _fx.GetJsonAsync("/api/app/localization/resolve?key=nav.audit&locale=en", otherToken);
        Assert.Equal("Audit", other.GetProperty("text").GetString());
        var overrideTemplateKey = "OverrideTemplate" + Guid.NewGuid().ToString("N")[..5];
        var template = await _fx.PostJsonAsync("/api/app/communications/templates", new { module = "Core", templateKey = overrideTemplateKey, locale = "en", subject = "TenantA {{time}}", html = "<p>TenantA {{time}}</p>", text = "TenantA {{time}}" }, demo);
        await _fx.PostJsonAsync($"/api/app/communications/templates/{template.GetProperty("id").GetString()}/publish", new { }, demo);
        using var scope = _fx.CreateScope();
        var templates = scope.ServiceProvider.GetRequiredService<INotificationTemplateRepository>();
        var demoTemplate = await templates.GetPublishedAsync(demoTenantId, overrideTemplateKey, "en", DateTime.UtcNow);
        var otherTemplate = await templates.GetPublishedAsync(Guid.Parse(otherTenantId), overrideTemplateKey, "en", DateTime.UtcNow);
        Assert.NotNull(demoTemplate);
        Assert.StartsWith("TenantA", demoTemplate!.SubjectTemplate);
        Assert.Null(otherTemplate);
    }

    [Fact]
    public async Task Legal_WhenOtherTenantAttemptsCrossTenantApprovalOrListing_IsDenied()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var code = "ISO-" + Guid.NewGuid().ToString("N")[..5];
        var set = await _fx.PostJsonAsync("/api/app/legal/rule-sets", new { code, jurisdiction = "BD", legalSourceTitle = "Bangladesh Labour Act, 2006", name = "Isolation Rule" }, demo);
        var setId = set.GetProperty("id").GetString()!;
        var version = await _fx.PostJsonAsync($"/api/app/legal/rule-sets/{setId}/versions", new { version = 1, effectiveFrom = "2026-01-01", parametersJson = "{\"min\":10}", labelsJson = "{}", status = "Draft" }, demo);
        var versionId = version.GetProperty("id").GetString()!;
        var calendar = await _fx.PostJsonAsync("/api/app/legal/calendars", new { version = 500 + Random.Shared.Next(1, 400), effectiveFrom = "2026-01-01", holidays = Array.Empty<object>() }, demo);
        var calendarId = calendar.GetProperty("id").GetString()!;
        var template = await _fx.PostJsonAsync("/api/app/legal/templates", new { templateKey = "ISO-" + Guid.NewGuid().ToString("N")[..5], locale = "en", version = 1, title = "Notice", bodyTemplate = "Hello {{name}}", effectiveFrom = "2026-01-01" }, demo);
        var templateId = template.GetProperty("id").GetString()!;
        var (_, _, otherToken) = await _fx.ProvisionTenantAsync("ISO");
        var versions = await _fx.GetJsonAsync($"/api/app/legal/rule-sets/{setId}/versions", otherToken);
        Assert.Equal(0, versions.GetArrayLength());
        var approveVersion = await _fx.SendAsync(HttpMethod.Post, $"/api/app/legal/rule-versions/{versionId}/approve", new { legalReviewReference = "LR-X" }, otherToken);
        Assert.Contains(approveVersion.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
        var retireVersion = await _fx.SendAsync(HttpMethod.Post, $"/api/app/legal/rule-versions/{versionId}/retire", new { }, otherToken);
        Assert.Contains(retireVersion.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
        var approveCalendar = await _fx.SendAsync(HttpMethod.Post, $"/api/app/legal/calendars/{calendarId}/approve", new { legalReviewReference = "LR-X" }, otherToken);
        Assert.Contains(approveCalendar.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
        var approveTemplate = await _fx.SendAsync(HttpMethod.Post, $"/api/app/legal/templates/{templateId}/approve", new { legalReviewReference = "LR-X" }, otherToken);
        Assert.Contains(approveTemplate.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
    }

    [Fact]
    public async Task Legal_WhenSignoffMissing_RejectsRuleVersionApproval()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var code = "SIGN-" + Guid.NewGuid().ToString("N")[..5];
        var set = await _fx.PostJsonAsync("/api/app/legal/rule-sets", new { code, jurisdiction = "BD", legalSourceTitle = "Bangladesh Labour Act, 2006", name = "Signoff Rule" }, demo);
        var version = await _fx.PostJsonAsync($"/api/app/legal/rule-sets/{set.GetProperty("id").GetString()}/versions", new { version = 1, effectiveFrom = "2026-01-01", parametersJson = "{}", labelsJson = "{}", status = "Draft" }, demo);
        var rejected = await _fx.SendAsync(HttpMethod.Post, $"/api/app/legal/rule-versions/{version.GetProperty("id").GetString()}/approve", new { legalReviewReference = "LR-MISSING" }, demo);
        Assert.Equal((HttpStatusCode)422, rejected.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await rejected.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.LegalReviewRequired, body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task LegalDocumentRequirements_WhenManaged_SupportsPerDocumentCrud()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var list = await _fx.GetJsonAsync("/api/app/tenants/current/legal-document-requirements", demo);
        Assert.True(list.GetArrayLength() >= 0);
        var created = await _fx.PostJsonAsync("/api/app/tenants/current/legal-document-requirements", new { category = "Garments", documentName = "Trade License", isRequired = true }, demo);
        var id = created.GetProperty("id").GetString()!;
        Assert.Equal("Trade License", created.GetProperty("documentName").GetString());
        var updated = await _fx.PutJsonAsync($"/api/app/tenants/current/legal-document-requirements/{id}", new { category = "Garments", documentName = "TIN Certificate", isRequired = false }, demo);
        Assert.Equal("TIN Certificate", updated.GetProperty("documentName").GetString());
        Assert.False(updated.GetProperty("isRequired").GetBoolean());
        var deleted = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/tenants/current/legal-document-requirements/{id}", null, demo);
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        var after = await _fx.GetJsonAsync("/api/app/tenants/current/legal-document-requirements", demo);
        Assert.DoesNotContain(after.EnumerateArray(), r => r.GetProperty("id").GetString() == id);
    }

    [Fact]
    public async Task Localization_WhenHeaderTagsWeightedAndUserPreferenceSet_ResolvesInPrecedenceOrder()
    {
        var email = $"locale-{Guid.NewGuid():N}@example.test";
        var token = await _fx.CreateDemoTenantUserTokenAsync(email);
        await _fx.PutJsonAsync("/api/app/users/me/preferences", new { language = "bn-BD" }, token);
        var weighted = await _fx.GetJsonAsync("/api/app/localization/resolve?key=common.save", token, "en;q=0.5, bn-BD;q=0.9");
        Assert.Equal("bn-BD", weighted.GetProperty("locale").GetString());
        var unsupported = await _fx.GetJsonAsync("/api/app/localization/resolve?key=common.save", token, "fr-FR");
        Assert.Equal("bn-BD", unsupported.GetProperty("locale").GetString());
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/app/localization/resolve?key=common.save");
        req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        req.Headers.Add("X-Locale", "en");
        req.Headers.Add("Accept-Language", "bn-BD");
        var explicitRes = await _fx.Anonymous().SendAsync(req);
        explicitRes.EnsureSuccessStatusCode();
        var explicitBody = JsonSerializer.Deserialize<JsonElement>(await explicitRes.Content.ReadAsStringAsync());
        Assert.Equal("en", explicitBody.GetProperty("locale").GetString());
        Assert.Equal("Save", explicitBody.GetProperty("text").GetString());
    }

    [Fact]
    public async Task Communication_WhenTemplateDataProvided_IsEncryptedAndNeverStoredPlaintext()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var usage = await _fx.GetJsonAsync("/api/app/tenants/current/usage", demo);
        var demoTenantId = Guid.Parse(usage.GetProperty("tenantId").GetString()!);
        var email = $"protected-{Guid.NewGuid():N}@example.test";
        using var scope = _fx.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tc.TenantId = demoTenantId;
        var communication = scope.ServiceProvider.GetRequiredService<ICommunicationService>();
        var message = await communication.EnqueueAsync(new EmailEnqueueRequest(demoTenantId, email, "Test", null, null, "no-reply@example.test", "ERP", null,
            "Subject", "<p>Body</p>", "Body", "Custom", "en", 1, "{\"name\":\"হাসান\"}", null, Statuses.EmailQueued, 5, DateTime.UtcNow.AddHours(2), 3,
            "protected-" + Guid.NewGuid().ToString("N"), "corr-1", null));
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var stored = await db.EmailQueueMessages.IgnoreQueryFilters().FirstAsync(m => m.Id == message.Id);
        Assert.NotNull(stored.TemplateDataProtected);
        Assert.DoesNotContain("হাসান", stored.TemplateDataProtected!);
        Assert.DoesNotContain("\"name\"", stored.TemplateDataProtected!);
        var protector = scope.ServiceProvider.GetRequiredService<ISecretProtector>();
        Assert.Equal("{\"name\":\"হাসান\"}", protector.Unprotect(stored.TemplateDataProtected!));
    }

    [Fact]
    public async Task Retention_WhenTenantSetsOverrideOnSeededCategory_CreatesTenantOwnedPolicyWithoutMutatingPlatformRow()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var created = await _fx.PutJsonAsync("/api/app/retention-policies", new { dataCategory = "Documents", retentionDays = 45 }, demo);
        var id = created.GetProperty("id").GetString()!;
        Assert.Equal(45, created.GetProperty("retentionDays").GetInt32());
        Assert.Equal("Documents", created.GetProperty("dataCategory").GetString());
        var updated = await _fx.PutJsonAsync("/api/app/retention-policies", new { dataCategory = "Documents", retentionDays = 46 }, demo);
        Assert.Equal(id, updated.GetProperty("id").GetString());
        Assert.Equal(46, updated.GetProperty("retentionDays").GetInt32());
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var platform = await db.RetentionPolicies.IgnoreQueryFilters().FirstAsync(p => p.TenantId == null && p.DataCategory == "Documents");
        Assert.Equal(365, platform.RetentionDays);
        var tenant = await db.RetentionPolicies.IgnoreQueryFilters().FirstAsync(p => p.Id == Guid.Parse(id));
        Assert.NotEqual(Guid.Empty, tenant.TenantId ?? Guid.Empty);
        Assert.Equal(46, tenant.RetentionDays);
    }

    [Fact]
    public async Task Localization_WhenTenantTargetsPlatformResourceOrTemplateId_IsForbidden()
    {
        var demo = await _fx.GetDemoTokenAsync();
        Guid platformResourceId; Guid platformTemplateId;
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            platformResourceId = (await db.LocalizationResources.IgnoreQueryFilters().FirstAsync(r => r.TenantId == null && r.Module == "Core" && r.ResourceKey == "app.title" && r.Locale == "en")).Id;
            platformTemplateId = (await db.NotificationTemplates.IgnoreQueryFilters().FirstAsync(t => t.TenantId == null && t.TemplateKey == "TestEmail" && t.Locale == "en")).Id;
        }
        var publish = await _fx.SendAsync(HttpMethod.Post, $"/api/app/localization/resources/{platformResourceId}/publish", new { }, demo);
        Assert.Equal(HttpStatusCode.Forbidden, publish.StatusCode);
        var retire = await _fx.SendAsync(HttpMethod.Post, $"/api/app/localization/resources/{platformResourceId}/retire", new { }, demo);
        Assert.Equal(HttpStatusCode.Forbidden, retire.StatusCode);
        var publishTemplate = await _fx.SendAsync(HttpMethod.Post, $"/api/app/communications/templates/{platformTemplateId}/publish", new { }, demo);
        Assert.Equal(HttpStatusCode.Forbidden, publishTemplate.StatusCode);
    }

    private static async Task ExecuteNonQueryAsync(DbConnection connection, string sql, DbTransaction? tx = null)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        if (tx is not null) cmd.Transaction = tx;
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<long> ScalarLongAsync(DbConnection connection, string sql)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        var value = await cmd.ExecuteScalarAsync();
        return Convert.ToInt64(value);
    }
}
