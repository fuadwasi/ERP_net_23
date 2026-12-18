using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class PlatformAdminEnhancementsTests
{
    private readonly ApiTestFixture _fx;
    public PlatformAdminEnhancementsTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task PlatformPlans_WhenCreatedUpdatedDeactivated_RejectsProvisioningAndKeepsExistingTenants()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var code = "PLAN" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var created = await _fx.PostJsonAsync("/api/app/platform/plans", new
        {
            code,
            name = "Test Plan",
            maxUsers = 25,
            featuresJson = "[\"module:core.identity\"]",
            isActive = true
        }, platform);
        var planId = created.GetProperty("id").GetString()!;
        Assert.Equal(code, created.GetProperty("code").GetString());
        Assert.True(created.GetProperty("isActive").GetBoolean());

        var updated = await _fx.PutJsonAsync($"/api/app/platform/plans/{planId}", new
        {
            name = "Test Plan Updated",
            maxUsers = 40,
            featuresJson = "[\"module:core.identity\",\"module:core.audit\"]",
            isActive = true
        }, platform);
        Assert.Equal("Test Plan Updated", updated.GetProperty("name").GetString());
        Assert.Equal(40, updated.GetProperty("maxUsers").GetInt32());

        // Existing tenants keep their assigned plan even after plan updates/deactivation.
        var before = await _fx.GetJsonAsync("/api/app/platform/tenants", platform);
        var demoBefore = before.EnumerateArray().First(t => t.GetProperty("code").GetString() == "DEMO");
        var demoPlanBefore = demoBefore.GetProperty("planCode").GetString();

        var deactivated = await _fx.PostJsonAsync($"/api/app/platform/plans/{planId}/deactivate", new { }, platform);
        Assert.False(deactivated.GetProperty("isActive").GetBoolean());

        var tenantCode = "T" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var tenant = await _fx.PostJsonAsync("/api/app/tenants", new { code = tenantCode, name = "Inactive Plan Tenant" }, platform);
        var tenantId = tenant.GetProperty("id").GetString()!;
        var provision = await _fx.SendAsync(HttpMethod.Post, $"/api/app/tenants/{tenantId}/provision", new
        {
            planCode = code,
            ownerEmail = $"owner-{tenantCode.ToLowerInvariant()}@example.test",
            ownerName = "Owner"
        }, platform);
        Assert.Equal(HttpStatusCode.Conflict, provision.StatusCode);

        var reactivated = await _fx.PostJsonAsync($"/api/app/platform/plans/{planId}/activate", new { }, platform);
        Assert.True(reactivated.GetProperty("isActive").GetBoolean());

        var after = await _fx.GetJsonAsync("/api/app/platform/tenants", platform);
        var demoAfter = after.EnumerateArray().First(t => t.GetProperty("code").GetString() == "DEMO");
        Assert.Equal(demoPlanBefore, demoAfter.GetProperty("planCode").GetString());
        Assert.True(demoAfter.GetProperty("userCount").GetInt32() >= 1);
    }

    [Fact]
    public async Task PlatformTenants_WhenUsersAndDomainsRequested_ReturnsTenantScopedData()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var tenants = await _fx.GetJsonAsync("/api/app/platform/tenants", platform);
        var demo = tenants.EnumerateArray().First(t => t.GetProperty("code").GetString() == "DEMO");
        var tenantId = demo.GetProperty("id").GetString()!;
        var users = await _fx.GetJsonAsync($"/api/app/platform/tenants/{tenantId}/users?page=1&pageSize=20&search=demo%40erp.local", platform);
        Assert.True(users.GetProperty("totalCount").GetInt32() >= 1);
        Assert.Contains(users.GetProperty("items").EnumerateArray(), u => u.GetProperty("email").GetString() == "demo@erp.local");
        var domains = await _fx.GetJsonAsync($"/api/app/platform/tenants/{tenantId}/domains", platform);
        Assert.Equal(JsonValueKind.Array, domains.ValueKind);
    }

    [Fact]
    public async Task PlatformModules_WhenGlobalToggleUsed_DisablesForTenantUntilReenabled()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var demo = await _fx.GetDemoTokenAsync();
        var moduleId = "test.mod." + Guid.NewGuid().ToString("N")[..8];
        await _fx.PostJsonAsync("/api/app/modules/register", new
        {
            manifest = new
            {
                moduleId,
                displayName = "Global Toggle Test",
                version = "1.0.0",
                coreCompatibilityRange = ">=1.0.0 <2.0.0",
                localizationLocales = new[] { "bn-BD", "en" },
                permissions = new[] { "test.mod.read" },
                entitlementFeatureKey = "module:" + moduleId,
                dataOwnership = moduleId
            }
        }, platform);
        await _fx.PostJsonAsync($"/api/app/modules/{moduleId}/global-disable", new { }, platform);
        var disabled = await _fx.GetJsonAsync($"/api/app/modules/{moduleId}/enabled", demo);
        Assert.False(disabled.GetProperty("enabled").GetBoolean());
        await _fx.PostJsonAsync($"/api/app/modules/{moduleId}/global-enable", new { }, platform);
        var enabled = await _fx.GetJsonAsync($"/api/app/modules/{moduleId}/enabled", demo);
        Assert.True(enabled.GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public async Task PlatformPlanUserLimit_WhenInvitingBeyondMaxUsers_RejectsCleanly()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var planCode = "LIMIT" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        await _fx.PostJsonAsync("/api/app/platform/plans", new
        {
            code = planCode,
            name = "Limit Test Plan",
            maxUsers = 2,
            featuresJson = "[\"module:core.identity\"]",
            isActive = true
        }, platform);

        var (tenantId, _, ownerToken) = await _fx.ProvisionTenantAsync("LIM", planCode);
        var roles = await _fx.GetJsonAsync("/api/app/roles", ownerToken);
        var roleId = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == "Employee").GetProperty("id").GetString()!;

        // Owner occupies one seat; the first invitation consumes the second seat.
        var firstEmail = $"limit-first-{Guid.NewGuid():N}@example.test";
        var first = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations", new { email = firstEmail, roleId, dataScope = "Own" }, ownerToken);
        Assert.True(first.IsSuccessStatusCode, $"First invitation within MaxUsers failed: {first.StatusCode} {await first.Content.ReadAsStringAsync()}");

        // The next invitation must be rejected cleanly with the stable plan-limit error code.
        var secondEmail = $"limit-second-{Guid.NewGuid():N}@example.test";
        var second = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations", new { email = secondEmail, roleId, dataScope = "Own" }, ownerToken);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var body = await second.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("PLAN_USER_LIMIT_EXCEEDED", body.GetProperty("code").GetString());

        var usage = await _fx.GetJsonAsync($"/api/app/platform/tenants/{tenantId}/usage", platform);
        Assert.Equal(2, usage.GetProperty("maxUsers").GetInt32());
        Assert.Equal(2, usage.GetProperty("currentUsers").GetInt32());
    }

    [Fact]
    public async Task MultiTenantMembership_AfterSelectingTenant_ListsAllMembershipsAndAllowsSwitching()
    {
        var email = $"multitenant-{Guid.NewGuid():N}@example.test";
        const string initialPassword = "InitialPass!2026";
        const string multiPassword = "MultiPass!2026";
        await _fx.CreateDemoTenantUserTokenAsync(email, "Employee", initialPassword);
        // Ensure the previous DEMO invitation capture is outside WaitForCapturedAfterAsync's 1s lookback window.
        await Task.Delay(1500);

        var (secondTenantId, _, secondOwnerToken) = await _fx.ProvisionTenantAsync("MT");
        var roles = await _fx.GetJsonAsync("/api/app/roles", secondOwnerToken);
        var roleId = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == "Employee").GetProperty("id").GetString()!;
        var since = DateTime.UtcNow;
        var invited = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations", new { email, roleId, dataScope = "Own" }, secondOwnerToken);
        Assert.True(invited.IsSuccessStatusCode, $"Invitation to second tenant failed: {invited.StatusCode} {await invited.Content.ReadAsStringAsync()}");
        var captured = await _fx.WaitForCapturedAfterAsync(email, since);
        var invitationToken = ApiTestFixture.ExtractToken(captured.Text);
        var accept = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new
        {
            token = invitationToken,
            displayName = "Multi Tenant User",
            password = multiPassword,
            preferredLanguage = "en",
            phoneNumber = "+8801711000088"
        });
        Assert.True(accept.IsSuccessStatusCode, $"Accepting second membership failed: {accept.StatusCode} {await accept.Content.ReadAsStringAsync()}");

        var login = await _fx.LoginAsync(email, multiPassword);
        var userToken = login.GetProperty("accessToken").GetString()!;
        var beforeSelection = await _fx.GetJsonAsync("/connect/memberships", userToken);
        Assert.Equal(2, beforeSelection.GetArrayLength());
        var demoTenantId = beforeSelection.EnumerateArray().First(m => m.GetProperty("tenantCode").GetString() == "DEMO").GetProperty("tenantId").GetString()!;

        // Selecting the first tenant must not hide the user's other active memberships from /connect/memberships.
        var selectedDemo = await _fx.PostJsonAsync("/connect/session/tenant", new { tenantId = demoTenantId }, userToken);
        var demoTenantToken = selectedDemo.GetProperty("accessToken").GetString()!;
        var afterSelectingDemo = await _fx.GetJsonAsync("/connect/memberships", demoTenantToken);
        Assert.Equal(2, afterSelectingDemo.GetArrayLength());

        // The tenant-switcher endpoint must allow switching to the other active membership while tenant-scoped.
        var selectedSecond = await _fx.PostJsonAsync("/connect/session/tenant", new { tenantId = secondTenantId }, demoTenantToken);
        var secondTenantToken = selectedSecond.GetProperty("accessToken").GetString()!;
        var afterSwitching = await _fx.GetJsonAsync("/connect/memberships", secondTenantToken);
        Assert.Equal(2, afterSwitching.GetArrayLength());
        var usage = await _fx.GetJsonAsync("/api/app/tenants/current/usage", secondTenantToken);
        Assert.Equal(secondTenantId, usage.GetProperty("tenantId").GetString());
        Assert.NotEqual(demoTenantId, usage.GetProperty("tenantId").GetString());
    }

    [Fact]
    public async Task PlatformConfigAndTheme_WhenSaved_AreListedAndResolved()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var set = await _fx.PutJsonAsync("/api/app/platform/ui/theme", new { theme = "indigo" }, platform);
        Assert.Equal("indigo", set.GetProperty("theme").GetString());
        var theme = await _fx.GetJsonAsync("/api/app/ui/theme", platform);
        Assert.Equal("indigo", theme.GetProperty("theme").GetString());
        var values = await _fx.GetJsonAsync("/api/app/config/platform-values", platform);
        Assert.Contains(values.EnumerateArray(), v => v.GetProperty("key").GetString() == "UI:Theme" && v.GetProperty("value").GetString() == "indigo");
        var reset = await _fx.PutJsonAsync("/api/app/platform/ui/theme", new { theme = "warm" }, platform);
        Assert.Equal("warm", reset.GetProperty("theme").GetString());
    }
}
