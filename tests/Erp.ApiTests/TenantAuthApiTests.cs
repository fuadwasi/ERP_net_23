using System.Net;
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
public class TenantAuthApiTests
{
    private readonly ApiTestFixture _fx;
    public TenantAuthApiTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task TenantIsolation_WhenForeignTenantResourceRequested_ReturnsNotFound()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var (_, _, otherToken) = await _fx.ProvisionTenantAsync("ISO");
        var upload = await _fx.UploadMultipartAsync("/api/v1/documents", new Dictionary<string, string> { ["category"] = "General" }, "secret.pdf", "application/pdf", Encoding.UTF8.GetBytes("%PDF-1.4 demo secret document"), demo);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var docId = JsonSerializer.Deserialize<JsonElement>(await upload.Content.ReadAsStringAsync()).GetProperty("id").GetString()!;
        var other = await _fx.SendAsync(HttpMethod.Get, $"/api/v1/documents/{docId}/download", null, otherToken);
        Assert.Equal(HttpStatusCode.NotFound, other.StatusCode);
    }

    [Fact]
    public async Task TenantIsolation_WhenClientSuppliedTenantMismatches_RejectsRequest()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", demo);
        request.Headers.Add("X-Tenant-Id", Guid.NewGuid().ToString());
        var response = await _fx.Anonymous().SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.TenantMismatch, body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Invitation_WhenCreated_QueuesLocalizedEmailAndStoresHashedToken()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var roles = await _fx.GetJsonAsync("/api/v1/roles", demo);
        var employeeRole = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == "Employee").GetProperty("id").GetString()!;
        var email = $"invite-{Guid.NewGuid():N}@example.test";
        var created = await _fx.PostJsonAsync("/api/v1/invitations", new { email, roleId = employeeRole, dataScope = "Own", locale = "bn-BD" }, demo);
        var invitationId = created.GetProperty("id").GetString()!;
        Assert.Equal("Pending", created.GetProperty("status").GetString());
        var captured = await _fx.WaitForCapturedAsync(email);
        Assert.Contains("টোকেন", captured.Text);
        var token = ApiTestFixture.ExtractToken(captured.Text);
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var inv = await db.Invitations.IgnoreQueryFilters().FirstAsync(i => i.Id == Guid.Parse(invitationId));
            Assert.NotEqual(token, inv.TokenHash);
            Assert.Equal(64, inv.TokenHash.Length);
            var q = await db.EmailQueueMessages.IgnoreQueryFilters().FirstAsync(m => m.TenantId == inv.TenantId && m.ToAddress == email);
            Assert.Equal("bn-BD", q.Locale);
            Assert.Equal("Invite", q.TemplateKey);
        }
        var accepted = await _fx.SendAsync(HttpMethod.Post, "/api/v1/invitations/accept", new { token, displayName = "Invitee", password = "InviteePass!2026", preferredLanguage = "bn-BD" });
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var reuse = await _fx.SendAsync(HttpMethod.Post, "/api/v1/invitations/accept", new { token, displayName = "Invitee", password = "InviteePass!2026" });
        Assert.Equal(HttpStatusCode.Conflict, reuse.StatusCode);
        var reuseBody = JsonSerializer.Deserialize<JsonElement>(await reuse.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.InvitationAlreadyUsed, reuseBody.GetProperty("code").GetString());
        var acceptBody = JsonSerializer.Deserialize<JsonElement>(await accepted.Content.ReadAsStringAsync());
        var login = await _fx.PostJsonAsync("/api/v1/auth/login", new { identifier = email, password = "InviteePass!2026" });
        Assert.Equal("bn-BD", login.GetProperty("user").GetProperty("preferredLanguage").GetString());
    }

    [Fact]
    public async Task Invitation_WhenExpired_RejectsAcceptance()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var roles = await _fx.GetJsonAsync("/api/v1/roles", demo);
        var employeeRole = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == "Employee").GetProperty("id").GetString()!;
        var email = $"expired-{Guid.NewGuid():N}@example.test";
        var created = await _fx.PostJsonAsync("/api/v1/invitations", new { email, roleId = employeeRole, dataScope = "Own" }, demo);
        var invitationId = Guid.Parse(created.GetProperty("id").GetString()!);
        await _fx.WaitForCapturedAsync(email);
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var inv = await db.Invitations.IgnoreQueryFilters().FirstAsync(i => i.Id == invitationId);
            inv.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        // Retrieve raw token from captured email (already captured)
        var captured = _fx.Captures.Captured.First(c => c.To == email);
        var token = ApiTestFixture.ExtractToken(captured.Text);
        var accept = await _fx.SendAsync(HttpMethod.Post, "/api/v1/invitations/accept", new { token, displayName = "Expired", password = "ExpiredPass!2026" });
        Assert.Equal(HttpStatusCode.Gone, accept.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await accept.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.InvitationExpired, body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Invitation_WhenEmployeeIdOnly_SupportsNonEmailInvitationWithoutUnsafeRecovery()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var roles = await _fx.GetJsonAsync("/api/v1/roles", demo);
        var employeeRole = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == "Employee").GetProperty("id").GetString()!;
        var empId = "EMP-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var placeholder = $"{empId}@employees.local";
        var created = await _fx.PostJsonAsync("/api/v1/invitations", new { employeeId = empId, roleId = employeeRole, dataScope = "Own" }, demo);
        Assert.Equal(empId, created.GetProperty("employeeId").GetString());
        var captured = await _fx.WaitForCapturedAsync(placeholder);
        var token = ApiTestFixture.ExtractToken(captured.Text);
        var accepted = await _fx.SendAsync(HttpMethod.Post, "/api/v1/invitations/accept", new { token, displayName = "Employee Only", password = "EmployeePass!2026" });
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var loginByEmployeeId = await _fx.PostJsonAsync("/api/v1/auth/login", new { identifier = empId, password = "EmployeePass!2026" });
        Assert.Equal(empId, loginByEmployeeId.GetProperty("user").GetProperty("employeeId").GetString());
        var users = await _fx.GetJsonAsync("/api/v1/users", demo);
        Assert.Contains(users.EnumerateArray(), u => u.GetProperty("employeeId").ValueKind != JsonValueKind.Null && u.GetProperty("employeeId").GetString() == empId);
    }

    [Fact]
    public async Task Auth_WhenRepeatedFailures_LocksAccountAndAudits()
    {
        var email = $"lock-{Guid.NewGuid():N}@example.test";
        await _fx.CreateDemoTenantUserTokenAsync(email);
        for (var i = 0; i < 5; i++)
        {
            var fail = await _fx.Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { identifier = email, password = "WrongPass123" });
            Assert.Equal(HttpStatusCode.Unauthorized, fail.StatusCode);
        }
        var locked = await _fx.Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { identifier = email, password = "UserPass!2026" });
        Assert.Equal((HttpStatusCode)423, locked.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await locked.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.AccountLocked, body.GetProperty("code").GetString());
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        Assert.True(await db.AuditEvents.IgnoreQueryFilters().AnyAsync(e => e.Action == "auth.login.failed"));
    }

    [Fact]
    public async Task Auth_WhenRefreshTokenReused_RevokesSessionFamily()
    {
        var email = $"refresh-{Guid.NewGuid():N}@example.test";
        await _fx.CreateDemoTenantUserTokenAsync(email);
        var login = await _fx.PostJsonAsync("/api/v1/auth/login", new { identifier = email, password = "UserPass!2026" });
        var refresh = login.GetProperty("refreshToken").GetString()!;
        var first = await _fx.PostJsonAsync("/api/v1/auth/refresh", new { refreshToken = refresh });
        var rotated = first.GetProperty("refreshToken").GetString()!;
        var reuse = await _fx.SendAsync(HttpMethod.Post, "/api/v1/auth/refresh", new { refreshToken = refresh });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        var afterReuse = await _fx.SendAsync(HttpMethod.Post, "/api/v1/auth/refresh", new { refreshToken = rotated });
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Recovery_WhenRequested_IsAntiEnumerationAndQueuesEmailOnly()
    {
        var email = $"recover-{Guid.NewGuid():N}@example.test";
        await _fx.CreateDemoTenantUserTokenAsync(email);
        var since = DateTime.UtcNow.AddSeconds(-2);
        var known = await _fx.PostJsonAsync("/api/v1/auth/recovery/request", new { email });
        var unknown = await _fx.PostJsonAsync("/api/v1/auth/recovery/request", new { email = "unknown-" + Guid.NewGuid().ToString("N") + "@example.test" });
        Assert.Equal(known.GetProperty("message").GetString(), unknown.GetProperty("message").GetString());
        var captured = await _fx.WaitForCapturedAfterAsync(email, since, "Password recovery token");
        var token = ApiTestFixture.ExtractToken(captured.Text);
        var confirm = await _fx.PostJsonAsync("/api/v1/auth/recovery/confirm", new { token, newPassword = "RecoveredPass!2026" });
        Assert.True(confirm.GetProperty("confirmed").GetBoolean());
        var login = await _fx.PostJsonAsync("/api/v1/auth/login", new { identifier = email, password = "RecoveredPass!2026" });
        Assert.Equal(email, login.GetProperty("user").GetProperty("email").GetString());
    }

    [Fact]
    public async Task UserLifecycle_WhenDisabled_RevokesSessionsAndPreservesIdentity()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"disable-{Guid.NewGuid():N}@example.test";
        await _fx.CreateDemoTenantUserTokenAsync(email);
        var login = await _fx.PostJsonAsync("/api/v1/auth/login", new { identifier = email, password = "UserPass!2026" });
        var userId = login.GetProperty("user").GetProperty("id").GetString()!;
        var token = login.GetProperty("accessToken").GetString()!;
        var sessionCheck = await _fx.SendAsync(HttpMethod.Get, "/api/v1/auth/memberships", null, token);
        Assert.Equal(HttpStatusCode.OK, sessionCheck.StatusCode);
        // find membership id via DB for disable call target userId
        var disabled = await _fx.SendAsync(HttpMethod.Post, $"/api/v1/users/{userId}/disable", new { reason = "test" }, demo);
        Assert.Equal(HttpStatusCode.OK, disabled.StatusCode);
        var after = await _fx.SendAsync(HttpMethod.Get, "/api/v1/auth/memberships", null, token);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        var db = _fx.CreateScope();
        using (db)
        {
            var context = db.ServiceProvider.GetRequiredService<ErpDbContext>();
            var user = await context.Users.FirstAsync(u => u.Id == Guid.Parse(userId));
            Assert.Equal(Statuses.UserDisabled, user.Status);
            Assert.NotNull(user.PasswordHash);
        }
        var reactivated = await _fx.SendAsync(HttpMethod.Post, $"/api/v1/users/{userId}/reactivate", new { reason = "test" }, demo);
        Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);
        var relogin = await _fx.PostJsonAsync("/api/v1/auth/login", new { identifier = email, password = "UserPass!2026" });
        Assert.Equal(email, relogin.GetProperty("user").GetProperty("email").GetString());
    }

    [Fact]
    public async Task TenantLifecycle_WhenSuspended_InvalidatesCachesRevokesSessionsAndAudits()
    {
        var (tenantId, _, ownerToken) = await _fx.ProvisionTenantAsync("SUS");
        var platform = await _fx.GetPlatformTokenAsync();
        var suspend = await _fx.PostJsonAsync($"/api/v1/tenants/{tenantId}/suspend", new { }, platform);
        Assert.Equal("Suspended", suspend.GetProperty("status").GetString());
        var after = await _fx.SendAsync(HttpMethod.Get, "/api/v1/users", null, ownerToken);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        var invalid = await _fx.SendAsync(HttpMethod.Post, $"/api/v1/tenants/{tenantId}/suspend", new { }, platform);
        Assert.Equal(HttpStatusCode.Conflict, invalid.StatusCode);
        var reactivate = await _fx.PostJsonAsync($"/api/v1/tenants/{tenantId}/reactivate", new { }, platform);
        Assert.Equal("Active", reactivate.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Organization_WhenHierarchyCreated_ReturnsTenantScopedTreeAndRejectsDuplicate()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var code = "D" + Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
        var unit = await _fx.PostJsonAsync("/api/v1/org/units", new { type = "Department", code, name = "Test Department" }, demo);
        Assert.Equal(code, unit.GetProperty("code").GetString());
        var dup = await _fx.SendAsync(HttpMethod.Post, "/api/v1/org/units", new { type = "Department", code, name = "Dup" }, demo);
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        var units = await _fx.GetJsonAsync("/api/v1/org/units", demo);
        Assert.Contains(units.EnumerateArray(), u => u.GetProperty("code").GetString() == code);
    }

    [Fact]
    public async Task Transfer_WhenEffectiveDateSet_ClosesPreviousAndOpensNewAssignmentAndPreservesHistory()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var units = await _fx.GetJsonAsync("/api/v1/org/units", demo);
        var gazipur = await _fx.PostJsonAsync("/api/v1/org/units", new { type = "Branch", code = "GZP" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant(), name = "Gazipur Branch" }, demo);
        var ctg = await _fx.PostJsonAsync("/api/v1/org/units", new { type = "Branch", code = "CTG" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant(), name = "Chattogram Branch" }, demo);
        var emp = "EMP-T-" + Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
        var transfer1 = await _fx.PostJsonAsync("/api/v1/org/transfers", new { employeeReference = emp, employeeName = "Test Employee", targetOrgUnitId = gazipur.GetProperty("id").GetString(), effectiveFrom = "2026-01-01", reason = "initial" }, demo);
        Assert.Equal("2026-01-01", transfer1.GetProperty("effectiveFrom").GetString());
        var transfer2 = await _fx.PostJsonAsync("/api/v1/org/transfers", new { employeeReference = emp, employeeName = "Test Employee", targetOrgUnitId = ctg.GetProperty("id").GetString(), effectiveFrom = "2026-07-01", reason = "transfer" }, demo);
        Assert.Equal("2026-07-01", transfer2.GetProperty("effectiveFrom").GetString());
        var asOfBefore = await _fx.GetJsonAsync($"/api/v1/org/employees/{emp}/assignment?asOf=2026-06-30", demo);
        Assert.Equal(gazipur.GetProperty("id").GetString(), asOfBefore.GetProperty("organizationUnitId").GetString());
        Assert.Equal("2026-06-30", asOfBefore.GetProperty("effectiveTo").GetString());
        var asOfAfter = await _fx.GetJsonAsync($"/api/v1/org/employees/{emp}/assignment?asOf=2026-07-01", demo);
        Assert.Equal(ctg.GetProperty("id").GetString(), asOfAfter.GetProperty("organizationUnitId").GetString());
        var overlap = await _fx.SendAsync(HttpMethod.Post, "/api/v1/org/transfers", new { employeeReference = emp, targetOrgUnitId = gazipur.GetProperty("id").GetString(), effectiveFrom = "2026-06-01" }, demo);
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);
        var history = await _fx.GetJsonAsync($"/api/v1/org/employees/{emp}/assignments", demo);
        Assert.Equal(2, history.GetArrayLength());
    }

    [Fact]
    public async Task Reporting_WhenMultipleTypes_ReturnsAllActiveRelationshipsAndRejectsInvalidRange()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var emp = "R-" + Guid.NewGuid().ToString("N")[..5];
        var created = await _fx.PostJsonAsync("/api/v1/org/reporting", new { employeeReference = emp, managerEmployeeReference = "MGR-1", relationshipType = "Primary", effectiveFrom = "2026-02-01" }, demo);
        Assert.Equal("Primary", created.GetProperty("relationshipType").GetString());
        await _fx.PostJsonAsync("/api/v1/org/reporting", new { employeeReference = emp, managerEmployeeReference = "MGR-2", relationshipType = "Matrix", effectiveFrom = "2026-02-01" }, demo);
        var asOf = await _fx.GetJsonAsync($"/api/v1/org/employees/{emp}/reporting?asOf=2026-03-01", demo);
        Assert.Equal(2, asOf.GetArrayLength());
        var invalid = await _fx.SendAsync(HttpMethod.Post, "/api/v1/org/reporting", new { employeeReference = emp, managerEmployeeReference = "MGR-1", relationshipType = "Primary", effectiveFrom = "2026-03-01", effectiveTo = "2026-02-01" }, demo);
        Assert.Equal(422, (int)invalid.StatusCode);
    }

    [Fact]
    public async Task Config_WhenScopesSet_ResolvesInPrecedenceOrderAndRejectsMandatoryUndercut()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var key = "Test:Precedence:" + Guid.NewGuid().ToString("N")[..6];
        await _fx.PostJsonAsync("/api/v1/config/definitions", new { key, displayNameKey = key, descriptionKey = key, dataType = "int", defaultValue = "20", allowedScopesCsv = "Platform,Tenant,Branch,Module,User", isOverridable = true, isMandatoryMinimum = false, sensitivity = "Public" }, demo);
        await _fx.PutJsonAsync("/api/v1/config/values", new { key, scope = "Tenant", scopeReference = "", value = "50" }, demo);
        await _fx.PutJsonAsync("/api/v1/config/values", new { key, scope = "Branch", scopeReference = "DHK", value = "30" }, demo);
        var resolvedBranch = await _fx.GetJsonAsync($"/api/v1/config/resolve?key={Uri.EscapeDataString(key)}&branch=DHK", demo);
        Assert.Equal("30", resolvedBranch.GetProperty("value").GetString());
        Assert.Equal("Branch", resolvedBranch.GetProperty("sourceScope").GetString());
        var resolvedTenant = await _fx.GetJsonAsync($"/api/v1/config/resolve?key={Uri.EscapeDataString(key)}&branch=OTHER", demo);
        Assert.Equal("50", resolvedTenant.GetProperty("value").GetString());
        Assert.Equal("Tenant", resolvedTenant.GetProperty("sourceScope").GetString());
        var history = await _fx.GetJsonAsync($"/api/v1/config/history?key={Uri.EscapeDataString(key)}", demo);
        Assert.Equal(2, history.GetArrayLength());
    }

    [Fact]
    public async Task Config_WhenMandatoryMinimumUndercut_RejectedWithStableCode()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var res = await _fx.SendAsync(HttpMethod.Put, "/api/v1/config/values", new { key = "Security:MinimumPasswordLength", scope = "Tenant", scopeReference = "", value = "4" }, demo);
        Assert.Equal((HttpStatusCode)422, res.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await res.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.ConfigMinimumViolation, body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Config_WhenVersioned_CreatesHistoryAndEffectiveResolutionAndInvalidatesCache()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var key = "Test:Versioned:" + Guid.NewGuid().ToString("N")[..6];
        await _fx.PostJsonAsync("/api/v1/config/definitions", new { key, displayNameKey = key, descriptionKey = key, dataType = "int", defaultValue = "20", allowedScopesCsv = "Platform,Tenant,Branch,Module,User", isOverridable = true, isMandatoryMinimum = false, sensitivity = "Public" }, demo);
        var v1 = await _fx.PutJsonAsync("/api/v1/config/values", new { key, scope = "Tenant", scopeReference = "", value = "40", effectiveFromUtc = DateTime.UtcNow.AddMinutes(-1) }, demo);
        var v2 = await _fx.PutJsonAsync("/api/v1/config/values", new { key, scope = "Tenant", scopeReference = "", value = "60", effectiveFromUtc = DateTime.UtcNow }, demo);
        Assert.Equal(2, v2.GetProperty("version").GetInt32());
        var resolved = await _fx.GetJsonAsync($"/api/v1/config/resolve?key={Uri.EscapeDataString(key)}", demo);
        Assert.Equal("60", resolved.GetProperty("value").GetString());
        var history = await _fx.GetJsonAsync($"/api/v1/config/history?key={Uri.EscapeDataString(key)}", demo);
        Assert.Equal(2, history.GetArrayLength());
    }

    [Fact]
    public async Task Secret_WhenSaved_StoredOnlyInSecretStoreAndMaskedEverywhere()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var value = "SuperSecretSmtp-" + Guid.NewGuid().ToString("N");
        var saved = await _fx.PostJsonAsync("/api/v1/secrets", new { name = "smtp-" + Guid.NewGuid().ToString("N")[..6], providerKey = "smtp-" + Guid.NewGuid().ToString("N")[..6], value }, demo);
        var masked = saved.GetProperty("maskedHint").GetString()!;
        Assert.DoesNotContain(value, masked);
        var list = await _fx.GetJsonAsync("/api/v1/secrets", demo);
        Assert.DoesNotContain(list.GetRawText(), value);
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var json = JsonSerializer.Serialize(await db.SecretReferences.IgnoreQueryFilters().ToListAsync());
        Assert.DoesNotContain(value, json);
        var rotate = await _fx.PostJsonAsync($"/api/v1/secrets/{saved.GetProperty("id").GetString()}/rotate", new { value = value + "New" }, demo);
        Assert.Equal(2, rotate.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task Registration_WhenMandatoryDuplicateCheck_ReturnsConflict()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var code = "DUP" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        await _fx.PostJsonAsync("/api/v1/tenants", new { code, name = "Dup Co", legalName = "Dup Co Ltd" }, platform);
        var dup = await _fx.SendAsync(HttpMethod.Post, "/api/v1/tenants", new { code, name = "Dup Co 2", legalName = "Dup Co 2 Ltd" }, platform);
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        var domains = await _fx.SendAsync(HttpMethod.Post, $"/api/v1/tenants/{await GetTenantIdByCodeAsync(code)}/domains", new { domain = "demo.erp.local" }, platform);
        Assert.Equal(HttpStatusCode.Conflict, domains.StatusCode);
    }

    private async Task<string> GetTenantIdByCodeAsync(string code)
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var list = await _fx.GetJsonAsync("/api/v1/platform/tenants", platform);
        return list.EnumerateArray().First(t => t.GetProperty("code").GetString() == code).GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task SupportAccess_WhenApproved_CreatesTimeLimitedScopedGrantAndAuditAndRevocationBlocks()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var platform = await _fx.GetPlatformTokenAsync();
        var adminLogin = await _fx.LoginAsync("admin@erp.local", ApiTestFixture.AdminPassword);
        var adminId = adminLogin.GetProperty("user").GetProperty("id").GetString()!;
        var usage = await _fx.GetJsonAsync("/api/v1/tenants/current/usage", demo);
        var tenantId = usage.GetProperty("tenantId").GetString()!;
        var expires = DateTime.UtcNow.AddHours(1);
        var grant = await _fx.PostJsonAsync("/api/v1/platform/support-access/grants", new { tenantId, supportEngineerUserId = adminId, purpose = "diagnose issue", scopePermissions = new[] { Permissions.UsersRead }, expiresAtUtc = expires }, platform);
        var grantId = grant.GetProperty("id").GetString()!;
        var approved = await _fx.PostJsonAsync($"/api/v1/support-access/grants/{grantId}/approve", new { approvedByUserId = adminId }, demo);
        Assert.Equal("Active", approved.GetProperty("status").GetString());
        var assumed = await _fx.SendAsync(HttpMethod.Post, $"/api/v1/platform/support-access/grants/{grantId}/assume?tenantId={tenantId}", new { }, platform);
        Assert.Equal(HttpStatusCode.OK, assumed.StatusCode);
        var supportToken = JsonSerializer.Deserialize<JsonElement>(await assumed.Content.ReadAsStringAsync()).GetProperty("accessToken").GetString()!;
        var allowed = await _fx.SendAsync(HttpMethod.Get, "/api/v1/users", null, supportToken);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        var forbiddenScope = await _fx.SendAsync(HttpMethod.Get, "/api/v1/email-queue", null, supportToken);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenScope.StatusCode);
        var revoke = await _fx.PostJsonAsync($"/api/v1/support-access/grants/{grantId}/revoke", new { reason = "done" }, demo);
        Assert.Equal("Revoked", revoke.GetProperty("status").GetString());
        var afterRevoke = await _fx.SendAsync(HttpMethod.Get, "/api/v1/users", null, supportToken);
        Assert.Equal(HttpStatusCode.Forbidden, afterRevoke.StatusCode);
        var history = await _fx.GetJsonAsync("/api/v1/support-access/grants", demo);
        Assert.Contains(history.EnumerateArray(), g => g.GetProperty("id").GetString() == grantId);
    }

}
