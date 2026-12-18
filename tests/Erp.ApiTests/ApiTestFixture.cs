using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Erp.ApiTests;

public sealed class ApiTestFixture : WebApplicationFactory<Program>
{
    public const string AdminPassword = "TestAdmin!2026";
    public const string DemoPassword = "TestDemo!2026";
    public readonly string StoragePath = Path.Combine(Path.GetTempPath(), "erpnet-test-docs-" + Guid.NewGuid().ToString("N"));
    private string? _platformToken;
    private string? _demoToken;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = LoadConnectionString();
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", connection);
        builder.UseSetting("Jwt:SigningKey", "Integration-Test-Signing-Key-At-Least-32-Bytes-Long-2026");
        builder.UseSetting("Seed:AdminEmail", "admin@erp.local");
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Seed:DemoTenant", "true");
        builder.UseSetting("Seed:DemoEmail", "demo@erp.local");
        builder.UseSetting("Seed:DemoPassword", DemoPassword);
        builder.UseSetting("Communication:EmailQueue:Enabled", "false");
        builder.UseSetting("Communication:EmailQueue:DispatchIntervalSeconds", "15");
        builder.UseSetting("Communication:EmailQueue:BatchSize", "50");
        builder.UseSetting("Communication:EmailQueue:MaxAttempts", "3");
        builder.UseSetting("Communication:EmailQueue:RetryBaseDelaySeconds", "1");
        builder.UseSetting("Communication:EmailQueue:LockLeaseSeconds", "2");
        builder.UseSetting("Communication:EmailQueue:RetentionDays", "30");
        builder.UseSetting("RateLimit:PermitLimit", "100000");
        builder.UseSetting("Storage:LocalPath", StoragePath);
        builder.UseSetting("Bulk:BackgroundWorkerEnabled", "true");
        builder.UseSetting("Crm:DemoData:Enabled", "true");
        builder.UseSetting("Crm:DemoData:ResetEnabled", "false");
        builder.UseSetting("Crm:ExpiryJob:IntervalSeconds", "3600");
        // Guarantee deterministic queue/policy tests: the background email timer must never dispatch
        // concurrently with tests that assert manual dispatch order/idempotency.
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Communication:EmailQueue:Enabled"] = "false",
            ["Communication:EmailQueue:DispatchIntervalSeconds"] = "15",
            ["Crm:ExpiryJob:IntervalSeconds"] = "3600"
        }));
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        // The shared integration database accumulates DEMO test users across runs, so raise its
        // seat cap in the test database only. Dedicated plan-limit tests create their own plans.
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ITenantContext>().IsGlobalAccess = true;
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        const int testSeatCap = 5000;
        var changed = false;
        var demo = db.Tenants.FirstOrDefault(t => t.Code == "DEMO");
        if (demo is not null && demo.MaxUsers < testSeatCap)
        {
            demo.MaxUsers = testSeatCap;
            changed = true;
        }
        var standard = db.Plans.FirstOrDefault(p => p.Code == "Standard");
        if (standard is not null && standard.MaxUsers < testSeatCap)
        {
            standard.MaxUsers = testSeatCap;
            changed = true;
        }
        if (changed) db.SaveChanges();
        return host;
    }

    private static string LoadConnectionString()
    {
        var env = Environment.GetEnvironmentVariable("ERPNET_TEST_CONNECTION");
        if (!string.IsNullOrWhiteSpace(env)) return env;
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var envFile = Path.Combine(dir.FullName, ".env");
            if (File.Exists(envFile))
            {
                foreach (var line in File.ReadAllLines(envFile))
                {
                    if (line.StartsWith("ERPNET_TEST_CONNECTION=", StringComparison.Ordinal))
                        return line["ERPNET_TEST_CONNECTION=".Length..].Trim();
                }
                break;
            }
            dir = dir.Parent;
        }
        return "Server=localhost;Database=ErpNet_Test;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False";
    }

    public CaptureEmailStore Captures => Services.GetRequiredService<CaptureEmailStore>();
    public IEmailDispatcher Dispatcher => Services.GetRequiredService<IEmailDispatcher>();
    public HttpClient Anonymous() => CreateClient();

    public async Task<string> GetPlatformTokenAsync()
    {
        if (_platformToken is not null) return _platformToken;
        var login = await LoginAsync("admin@erp.local", AdminPassword);
        var token = login.GetProperty("accessToken").GetString()!;
        // Enroll and verify MFA for platform admin if not already enabled
        var enroll = await SendAsync(HttpMethod.Post, "/connect/mfa/enroll", null, token);
        if (enroll.IsSuccessStatusCode)
        {
            var enrollment = await enroll.Content.ReadFromJsonAsync<JsonElement>();
            var secret = enrollment.GetProperty("secret").GetString()!;
            var code = TotpHelper.ComputeCode(secret, DateTime.UtcNow);
            var verify = await SendAsync(HttpMethod.Post, "/connect/mfa/verify", new { code }, token);
            verify.EnsureSuccessStatusCode();
            // Verifying MFA rotates the security stamp, so obtain a fresh token.
            var relogin = await LoginAsync("admin@erp.local", AdminPassword);
            token = relogin.GetProperty("accessToken").GetString()!;
        }
        _platformToken = token;
        return token;
    }

    public async Task<string> GetDemoTokenAsync()
    {
        if (_demoToken is not null) return _demoToken;
        var login = await LoginAsync("demo@erp.local", DemoPassword);
        var token = login.GetProperty("accessToken").GetString()!;
        var memberships = await GetJsonAsync("/connect/memberships", token);
        var tenantId = memberships.EnumerateArray().First().GetProperty("tenantId").GetString()!;
        var selected = await SendAsync(HttpMethod.Post, "/connect/session/tenant", new { tenantId }, token);
        selected.EnsureSuccessStatusCode();
        var body = await selected.Content.ReadFromJsonAsync<JsonElement>();
        _demoToken = body.GetProperty("accessToken").GetString()!;
        return _demoToken;
    }

    public async Task<JsonElement> LoginAsync(string email, string password)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync("/connect/token", new { identifier = email, password });
        var text = await response.Content.ReadAsStringAsync();
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest && text.Contains("MFA_REQUIRED"))
        {
            using var scope = CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var user = db.Users.FirstOrDefault(u => u.NormalizedEmail == email.ToUpperInvariant());
            if (user?.MfaSecretProtected is not null)
            {
                var protector = scope.ServiceProvider.GetRequiredService<ISecretProtector>();
                var secret = protector.Unprotect(user.MfaSecretProtected);
                var code = TotpHelper.ComputeCode(secret, DateTime.UtcNow);
                response = await client.PostAsJsonAsync("/connect/token", new { identifier = email, password, mfaCode = code });
                text = await response.Content.ReadAsStringAsync();
            }
        }
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Login failed {response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, string? token = null, string? language = null, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (language is not null) request.Headers.AcceptLanguage.ParseAdd(language);
        if (idempotencyKey is not null) request.Headers.Add("Idempotency-Key", idempotencyKey);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await CreateClient().SendAsync(request);
    }

    public async Task<JsonElement> GetJsonAsync(string path, string? token = null, string? language = null)
    {
        var response = await SendAsync(HttpMethod.Get, path, null, token, language);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"GET {path} failed {response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    public async Task<JsonElement> PutJsonAsync(string path, object body, string? token = null, string? language = null)
    {
        var response = await SendAsync(HttpMethod.Put, path, body, token, language);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"PUT {path} failed {response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    public async Task<JsonElement> PostJsonAsync(string path, object body, string? token = null, string? language = null, string? idempotencyKey = null)
    {
        var response = await SendAsync(HttpMethod.Post, path, body, token, language, idempotencyKey);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"POST {path} failed {response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    public async Task<string> CreateAndAcceptInviteAsync(string tenantCode, string roleCode, string email, string password)
    {
        var platform = await GetPlatformTokenAsync();
        var demo = await GetDemoTokenAsync();
        var roles = await GetJsonAsync("/api/app/roles", demo);
        var roleId = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == roleCode).GetProperty("id").GetString()!;
        var created = await PostJsonAsync("/api/app/invitations", new { email, roleId, dataScope = "AllTenant" }, demo);
        var invitationId = created.GetProperty("id").GetString()!;
        // capture token
        var captured = await WaitForCapturedAsync(email);
        var rawToken = ExtractToken(captured.Text);
        var accept = await SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new { token = rawToken, displayName = email.Split('@')[0], password, preferredLanguage = "en" });
        var acceptText = await accept.Content.ReadAsStringAsync();
        if (!accept.IsSuccessStatusCode) throw new InvalidOperationException($"Accept failed {accept.StatusCode}: {acceptText}");
        return invitationId;
    }

    public async Task<CapturedEmail> WaitForCapturedAsync(string recipient, string? subjectContains = null)
    {
        for (var i = 0; i < 100; i++)
        {
            var found = Captures.Captured.FirstOrDefault(c => c.To == recipient && (subjectContains is null || c.Subject.Contains(subjectContains) || c.Text.Contains(subjectContains)));
            if (found is not null) return found;
            try { await Dispatcher.DispatchDueAsync(); } catch { }
            await Task.Delay(100);
        }
        throw new TimeoutException($"Captured email for {recipient} not found.");
    }

    public async Task<CapturedEmail> WaitForCapturedAfterAsync(string recipient, DateTime sinceUtc, string? containsText = null)
    {
        for (var i = 0; i < 100; i++)
        {
            var found = Captures.Captured.Where(c => c.To == recipient && c.CapturedAtUtc >= sinceUtc.AddSeconds(-1) && (containsText is null || c.Text.Contains(containsText) || c.Subject.Contains(containsText))).OrderByDescending(c => c.CapturedAtUtc).FirstOrDefault();
            if (found is not null) return found;
            try { await Dispatcher.DispatchDueAsync(); } catch { }
            await Task.Delay(100);
        }
        throw new TimeoutException($"Captured email for {recipient} after {sinceUtc:o} not found.");
    }

    public async Task<(string TenantId, string OwnerEmail, string Token)> ProvisionTenantAsync(string codePrefix, string planCode = "Standard")
    {
        var platform = await GetPlatformTokenAsync();
        var code = codePrefix + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var email = $"owner-{code.ToLowerInvariant()}@example.test";
        var created = await PostJsonAsync("/api/app/tenants", new { code, name = code + " Ltd", legalName = code + " Limited" }, platform);
        var tenantId = created.GetProperty("id").GetString()!;
        await PostJsonAsync($"/api/app/tenants/{tenantId}/provision", new { planCode, ownerEmail = email, ownerName = "Owner " + code }, platform);
        var captured = await WaitForCapturedAsync(email);
        var token = ExtractToken(captured.Text);
        var accept = await SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new { token, displayName = "Owner " + code, password = "OwnerPass!2026" });
        if (!accept.IsSuccessStatusCode) throw new InvalidOperationException("Accept failed: " + await accept.Content.ReadAsStringAsync());
        var login = await LoginAsync(email, "OwnerPass!2026");
        var userToken = login.GetProperty("accessToken").GetString()!;
        var selected = await PostJsonAsync("/connect/session/tenant", new { tenantId }, userToken);
        var tenantToken = selected.GetProperty("accessToken").GetString()!;
        var enroll = await PostJsonAsync("/connect/mfa/enroll", new { }, tenantToken);
        var secret = enroll.GetProperty("secret").GetString()!;
        var codeValue = TotpHelper.ComputeCode(secret, DateTime.UtcNow);
        await PostJsonAsync("/connect/mfa/verify", new { code = codeValue }, tenantToken);
        // Verifying MFA rotates the security stamp; obtain a fresh tenant-scoped token.
        var refreshedLogin = await LoginAsync(email, "OwnerPass!2026");
        var refreshedUserToken = refreshedLogin.GetProperty("accessToken").GetString()!;
        var refreshedSelected = await PostJsonAsync("/connect/session/tenant", new { tenantId }, refreshedUserToken);
        tenantToken = refreshedSelected.GetProperty("accessToken").GetString()!;
        return (tenantId, email, tenantToken);
    }

    public async Task<string> CreateDemoTenantUserTokenAsync(string email, string roleCode = "DemoAdministrator", string password = "UserPass!2026")
    {
        var demo = await GetDemoTokenAsync();
        var roles = await GetJsonAsync("/api/app/roles", demo);
        var roleId = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == roleCode).GetProperty("id").GetString()!;
        await PostJsonAsync("/api/app/invitations", new { email, roleId, dataScope = "AllTenant" }, demo);
        var captured = await WaitForCapturedAsync(email);
        var token = ExtractToken(captured.Text);
        var accept = await SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new { token, displayName = email.Split('@')[0], password, preferredLanguage = "en" });
        if (!accept.IsSuccessStatusCode) throw new InvalidOperationException("Accept failed: " + await accept.Content.ReadAsStringAsync());
        var login = await LoginAsync(email, password);
        var userToken = login.GetProperty("accessToken").GetString()!;
        var memberships = await GetJsonAsync("/connect/memberships", userToken);
        var demoMembership = memberships.EnumerateArray().First();
        var tenantId = demoMembership.GetProperty("tenantId").GetString()!;
        var selected = await PostJsonAsync("/connect/session/tenant", new { tenantId }, userToken);
        return selected.GetProperty("accessToken").GetString()!;
    }

    public async Task<HttpResponseMessage> UploadMultipartAsync(string path, Dictionary<string, string> fields, string fileName, string contentType, byte[] content, string? token = null, string? idempotencyKey = null, string? language = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (idempotencyKey is not null) request.Headers.Add("Idempotency-Key", idempotencyKey);
        if (language is not null) request.Headers.AcceptLanguage.ParseAdd(language);
        var form = new MultipartFormDataContent();
        foreach (var kv in fields) form.Add(new StringContent(kv.Value), kv.Key);
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(fileContent, "file", fileName);
        request.Content = form;
        return await CreateClient().SendAsync(request);
    }

    public IServiceScope CreateScope()
    {
        var scope = Services.CreateScope();
        var tenantContext = scope.ServiceProvider.GetService<ITenantContext>();
        if (tenantContext is not null) tenantContext.IsGlobalAccess = true;
        return scope;
    }

    public static string ExtractToken(string body)
    {
        var match = System.Text.RegularExpressions.Regex.Match(body, @"(?:Token|টোকেন)[\s:：]*([A-Za-z0-9_\-]{20,})", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success) throw new InvalidOperationException("Token not found in email body: " + body);
        return match.Groups[1].Value;
    }
}
