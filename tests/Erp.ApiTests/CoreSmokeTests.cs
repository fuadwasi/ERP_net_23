using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp.Application;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Erp.ApiTests;

[CollectionDefinition("api")]
public sealed class ApiCollection : ICollectionFixture<ApiTestFixture> { }

[Collection("api")]
public class CoreSmokeTests
{
    private readonly ApiTestFixture _fx;
    public CoreSmokeTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task Ops_WhenRunning_HealthReadinessAndMetricsReportServiceState()
    {
        var client = _fx.Anonymous();
        var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        var metrics = await _fx.GetJsonAsync("/metrics");
        Assert.True(metrics.TryGetProperty("queue", out _));
        Assert.True(metrics.TryGetProperty("cache", out _));
        Assert.Equal("max-age=31536000; includeSubDomains", health.Headers.GetValues("Strict-Transport-Security").First());
        Assert.Equal("nosniff", health.Headers.GetValues("X-Content-Type-Options").First());
        Assert.Equal("DENY", health.Headers.GetValues("X-Frame-Options").First());
        Assert.True(health.Headers.Contains("Content-Security-Policy"));
        Assert.True(health.Headers.Contains("Referrer-Policy"));
    }

    [Fact]
    public async Task Localization_WhenErrorRequested_ReturnsStableCodeAndLocalizedMessage()
    {
        var client = _fx.Anonymous();
        var enReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login") { Content = JsonContent.Create(new { identifier = "missing@example.test", password = "WrongPass123" }) };
        enReq.Headers.Add("Accept-Language", "en");
        var en = await client.SendAsync(enReq);
        Assert.Equal(HttpStatusCode.Unauthorized, en.StatusCode);
        var enBody = JsonSerializer.Deserialize<JsonElement>(await en.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.Unauthenticated, enBody.GetProperty("code").GetString());
        var enMessage = enBody.GetProperty("message").GetString();
        var bnReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login") { Content = JsonContent.Create(new { identifier = "missing@example.test", password = "WrongPass123" }) };
        bnReq.Headers.Add("Accept-Language", "bn-BD");
        var bn = await client.SendAsync(bnReq);
        var bnBody = JsonSerializer.Deserialize<JsonElement>(await bn.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.Unauthenticated, bnBody.GetProperty("code").GetString());
        var bnMessage = bnBody.GetProperty("message").GetString();
        Assert.NotEqual(enMessage, bnMessage);
        Assert.DoesNotContain("Authentication is required", bnMessage);
    }

    [Fact]
    public async Task TenantProvisioning_WhenApproved_DefaultsToBangladeshJurisdictionAndLocale()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var code = "BD" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var created = await _fx.PostJsonAsync("/api/v1/tenants", new { code, name = "Bengal Test Ltd", legalName = "Bengal Test Limited", registrationDetails = "RJSC-123", domain = $"{code.ToLowerInvariant()}.example.test" }, platform);
        var tenantId = created.GetProperty("id").GetString()!;
        var provisioned = await _fx.PostJsonAsync($"/api/v1/tenants/{tenantId}/provision", new { planCode = "Standard", ownerEmail = $"owner-{code.ToLowerInvariant()}@example.test", ownerName = "Owner", legalCategory = "Garments", requiredDocuments = new[] { "Trade License", "TIN" }, locale = "bn-BD" }, platform);
        var tenant = provisioned.GetProperty("tenant");
        Assert.Equal("Active", tenant.GetProperty("status").GetString());
        Assert.Equal("BD", tenant.GetProperty("country").GetString());
        Assert.Equal("BDT", tenant.GetProperty("currency").GetString());
        Assert.Equal("Asia/Dhaka", tenant.GetProperty("timeZone").GetString());
        Assert.Equal("bn-BD", tenant.GetProperty("defaultLanguage").GetString());
        Assert.Equal("bn-BD,en", tenant.GetProperty("supportedLanguages").GetString());
        var email = $"owner-{code.ToLowerInvariant()}@example.test";
        var captured = await _fx.WaitForCapturedAsync(email);
        Assert.False(string.IsNullOrWhiteSpace(captured.Subject));
        // accept invitation using token from queued/captured email
        var token = ApiTestFixture.ExtractToken(captured.Text);
        var accept = await _fx.SendAsync(HttpMethod.Post, "/api/v1/invitations/accept", new { token, displayName = "Owner", password = "OwnerPass!2026" });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
    }

    [Fact]
    public async Task AdminBoundary_WhenTenantAdminWithoutMfaCallsProtectedEndpoint_ReturnsMfaRequired()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var code = "MF" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var email = $"owner-{code.ToLowerInvariant()}@example.test";
        var created = await _fx.PostJsonAsync("/api/v1/tenants", new { code, name = "MFA Co", legalName = "MFA Co Ltd" }, platform);
        var tenantId = created.GetProperty("id").GetString()!;
        await _fx.PostJsonAsync($"/api/v1/tenants/{tenantId}/provision", new { planCode = "Standard", ownerEmail = email, ownerName = "Owner" }, platform);
        var captured = await _fx.WaitForCapturedAsync(email);
        var token = ApiTestFixture.ExtractToken(captured.Text);
        var accept = await _fx.SendAsync(HttpMethod.Post, "/api/v1/invitations/accept", new { token, displayName = "Owner", password = "OwnerPass!2026" });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        var login = await _fx.LoginAsync(email, "OwnerPass!2026");
        var userToken = login.GetProperty("accessToken").GetString()!;
        var memberships = await _fx.GetJsonAsync("/api/v1/auth/memberships", userToken);
        var selected = await _fx.PostJsonAsync("/api/v1/auth/session/tenant", new { tenantId }, userToken);
        var tenantToken = selected.GetProperty("accessToken").GetString()!;
        var users = await _fx.SendAsync(HttpMethod.Get, "/api/v1/users", null, tenantToken);
        Assert.Equal(HttpStatusCode.Forbidden, users.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await users.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.MfaRequired, body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Demo_WhenSignedIn_CanReadDashboardData()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var usage = await _fx.GetJsonAsync("/api/v1/tenants/current/usage", demo);
        Assert.Equal("DEMO", usage.GetProperty("tenantCode").GetString());
        Assert.Equal("BDT", usage.GetProperty("currency").GetString());
        var users = await _fx.GetJsonAsync("/api/v1/users", demo);
        Assert.True(users.GetArrayLength() >= 1);
    }
}

