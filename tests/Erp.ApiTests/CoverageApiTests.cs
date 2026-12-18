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
public class CoverageApiTests
{
    private readonly ApiTestFixture _fx;
    public CoverageApiTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task Account_WhenUserManaged_PreferencesSessionsResendSuspendReactivateTerminateWork()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"managed-{Guid.NewGuid():N}@example.test";
        var roles = await _fx.GetJsonAsync("/api/app/roles", demo);
        var employeeRole = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == "Employee").GetProperty("id").GetString()!;
        var invitation = await _fx.PostJsonAsync("/api/app/invitations", new { email, roleId = employeeRole, dataScope = "Own" }, demo);
        var invitationId = invitation.GetProperty("id").GetString()!;
        var resendSince = DateTime.UtcNow;
        var resend = await _fx.PostJsonAsync($"/api/app/invitations/{invitationId}/resend", new { }, demo);
        Assert.Equal("Pending", resend.GetProperty("status").GetString());
        // accept latest invitation token
        var captured = await _fx.WaitForCapturedAfterAsync(email, resendSince);
        var token = ApiTestFixture.ExtractToken(captured.Text);
        var accept = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new { token, displayName = "Managed User", password = "ManagedPass!2026", preferredLanguage = "en" });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        var acceptBody = JsonSerializer.Deserialize<JsonElement>(await accept.Content.ReadAsStringAsync());
        var userId = acceptBody.GetProperty("user").GetProperty("id").GetString()!;
        var login = await _fx.PostJsonAsync("/connect/token", new { identifier = email, password = "ManagedPass!2026" });
        var userToken = login.GetProperty("accessToken").GetString()!;
        var sessionId = login.GetProperty("sessionId").GetString()!;
        var sessions = await _fx.GetJsonAsync("/connect/sessions", userToken);
        Assert.True(sessions.GetArrayLength() >= 1);
        var deleteSession = await _fx.SendAsync(HttpMethod.Delete, $"/connect/sessions/{sessionId}", null, userToken);
        Assert.Equal(HttpStatusCode.OK, deleteSession.StatusCode);
        var login2 = await _fx.PostJsonAsync("/connect/token", new { identifier = email, password = "ManagedPass!2026" });
        var userToken2 = login2.GetProperty("accessToken").GetString()!;
        var logout = await _fx.PostJsonAsync("/connect/logout", new { }, userToken2);
        Assert.True(logout.GetProperty("loggedOut").GetBoolean());
        // preferences self-service
        var login3 = await _fx.PostJsonAsync("/connect/token", new { identifier = email, password = "ManagedPass!2026" });
        var userToken3 = login3.GetProperty("accessToken").GetString()!;
        var prefs = await _fx.PutJsonAsync("/api/app/users/me/preferences", new { language = "bn-BD" }, userToken3);
        Assert.Equal("bn-BD", prefs.GetProperty("preferredLanguage").GetString());
        var suspend = await _fx.PostJsonAsync($"/api/app/users/{userId}/suspend", new { reason = "review" }, demo);
        Assert.Equal("TemporarilySuspended", suspend.GetProperty("status").GetString());
        var reactivate = await _fx.PostJsonAsync($"/api/app/users/{userId}/reactivate", new { reason = "clear" }, demo);
        Assert.Equal("Active", reactivate.GetProperty("status").GetString());
        var terminate = await _fx.PostJsonAsync($"/api/app/users/{userId}/terminate", new { reason = "exit" }, demo);
        Assert.Equal("Terminated", terminate.GetProperty("status").GetString());
        var terminateAgain = await _fx.SendAsync(HttpMethod.Post, $"/api/app/users/{userId}/terminate", new { reason = "again" }, demo);
        Assert.Equal(HttpStatusCode.Conflict, terminateAgain.StatusCode);
    }

    [Fact]
    public async Task Timestamps_WhenSerializedInApiResponses_AreUtcWithDesignator()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var profile = await _fx.GetJsonAsync("/api/app/tenants/current/profile", demo);
        var timestamp = profile.GetProperty("createdAtUtc").GetString()!;
        Assert.True(timestamp.EndsWith('Z') || timestamp.EndsWith("+00:00"), $"Expected UTC designator on {timestamp}");
    }

    [Fact]
    public async Task Authorization_WhenRolePermissionsUpdated_ActiveSessionLosesAccessImmediately()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var role = await _fx.PostJsonAsync("/api/app/roles", new { code = "PERM" + suffix, name = "Permission Cache Role", permissionCodes = new[] { Permissions.OrganizationRead } }, demo);
        var roleId = role.GetProperty("id").GetString()!;
        var email = $"permcache-{suffix}@example.test";
        await _fx.PostJsonAsync("/api/app/invitations", new { email, roleId, dataScope = "Own" }, demo);
        var invitations = await _fx.GetJsonAsync("/api/app/invitations", demo);
        var invitationId = invitations.EnumerateArray().First(i => i.GetProperty("email").GetString() == email).GetProperty("id").GetString()!;
        var resendSince = DateTime.UtcNow;
        await _fx.PostJsonAsync($"/api/app/invitations/{invitationId}/resend", new { }, demo);
        var captured = await _fx.WaitForCapturedAfterAsync(email, resendSince);
        var token = ApiTestFixture.ExtractToken(captured.Text);
        var accepted = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new { token, displayName = "Permission Cache User", password = "CachePass!2026", preferredLanguage = "en" });
        accepted.EnsureSuccessStatusCode();
        var tenantId = JsonSerializer.Deserialize<JsonElement>(await accepted.Content.ReadAsStringAsync()).GetProperty("tenantId").GetString()!;
        var login = await _fx.PostJsonAsync("/connect/token", new { identifier = email, password = "CachePass!2026" }, null);
        var loginToken = login.GetProperty("accessToken").GetString()!;
        var selected = await _fx.SendAsync(HttpMethod.Post, "/connect/session/tenant", new { tenantId }, loginToken);
        selected.EnsureSuccessStatusCode();
        var userToken = JsonSerializer.Deserialize<JsonElement>(await selected.Content.ReadAsStringAsync()).GetProperty("accessToken").GetString()!;
        var before = await _fx.SendAsync(HttpMethod.Get, "/api/app/org/units?page=1&pageSize=10", null, userToken);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        await _fx.PutJsonAsync($"/api/app/roles/{roleId}", new { name = "Permission Cache Role", permissionCodes = new[] { Permissions.UsersRead } }, demo);
        var after = await _fx.SendAsync(HttpMethod.Get, "/api/app/org/units?page=1&pageSize=10", null, userToken);
        Assert.Equal(HttpStatusCode.Forbidden, after.StatusCode);
    }

    [Fact]
    public async Task Users_WhenSortedAcrossPages_AreGloballyOrdered()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var page1 = await _fx.GetJsonAsync("/api/app/users?page=1&pageSize=2&sortBy=displayName&sortDir=asc", demo);
        var page2 = await _fx.GetJsonAsync("/api/app/users?page=2&pageSize=2&sortBy=displayName&sortDir=asc", demo);
        var names1 = page1.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("displayName").GetString() ?? string.Empty).ToList();
        var names2 = page2.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("displayName").GetString() ?? string.Empty).ToList();
        Assert.NotEmpty(names1);
        Assert.NotEmpty(names2);
        Assert.True(string.Compare(names1[^1], names2[0], StringComparison.OrdinalIgnoreCase) <= 0, $"Page 1 ended with {names1[^1]} but page 2 started with {names2[0]}");
    }

    [Fact]
    public async Task Config_WhenPlatformValueInvalidTypeOrBelowMinimum_Rejects()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var invalidType = await _fx.SendAsync(HttpMethod.Put, "/api/app/config/values", new { key = "Security:MinimumPasswordLength", scope = "Platform", scopeReference = "", value = "abc" }, platform);
        Assert.Equal((HttpStatusCode)422, invalidType.StatusCode);
        var belowMin = await _fx.SendAsync(HttpMethod.Put, "/api/app/config/values", new { key = "Security:MinimumPasswordLength", scope = "Platform", scopeReference = "", value = "4" }, platform);
        Assert.Equal((HttpStatusCode)422, belowMin.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await belowMin.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.ConfigMinimumViolation, body.GetProperty("code").GetString());
        var values = await _fx.GetJsonAsync("/api/app/config/platform-values?page=1&pageSize=100", platform);
        var items = values.TryGetProperty("items", out var paged) ? paged : values;
        Assert.Contains(items.EnumerateArray(), v => v.GetProperty("key").GetString() == "Security:MinimumPasswordLength" && v.GetProperty("value").GetString() != "abc");
    }

    [Fact]
    public async Task Invitations_WhenPhoneInvalidOrMemberAlreadyActive_RejectCleanly()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"invite-validation-{Guid.NewGuid():N}@example.test";
        var roles = await _fx.GetJsonAsync("/api/app/roles", demo);
        var employeeRole = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == "Employee").GetProperty("id").GetString()!;
        await _fx.PostJsonAsync("/api/app/invitations", new { email, roleId = employeeRole, dataScope = "Own" }, demo);
        var invitations = await _fx.GetJsonAsync("/api/app/invitations", demo);
        var invitationId = invitations.EnumerateArray().First(i => i.GetProperty("email").GetString() == email).GetProperty("id").GetString()!;
        var resendSince = DateTime.UtcNow;
        await _fx.PostJsonAsync($"/api/app/invitations/{invitationId}/resend", new { }, demo);
        var captured = await _fx.WaitForCapturedAfterAsync(email, resendSince);
        var inviteToken = ApiTestFixture.ExtractToken(captured.Text);
        var invalidPhone = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new { token = inviteToken, displayName = "Invalid Phone", password = "InvitePass!2026", preferredLanguage = "en", phoneNumber = "123" });
        Assert.Equal((HttpStatusCode)422, invalidPhone.StatusCode);
        var valid = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new { token = inviteToken, displayName = "Valid Phone", password = "InvitePass!2026", preferredLanguage = "en", phoneNumber = "+8801711114444" });
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        var acceptBody = JsonSerializer.Deserialize<JsonElement>(await valid.Content.ReadAsStringAsync());
        Assert.Equal("+8801711114444", acceptBody.GetProperty("user").GetProperty("phoneNumber").GetString());
        var reInvite = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations", new { email, roleId = employeeRole, dataScope = "Own" }, demo);
        Assert.Equal(HttpStatusCode.Conflict, reInvite.StatusCode);
    }

    [Fact]
    public async Task SelfService_WhenEmployeeUsesWorkspace_ProfileAndPasswordChangeWork()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"selfservice-{Guid.NewGuid():N}@example.test";
        var roles = await _fx.GetJsonAsync("/api/app/roles", demo);
        var employeeRole = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == "Employee").GetProperty("id").GetString()!;
        var invitation = await _fx.PostJsonAsync("/api/app/invitations", new { email, roleId = employeeRole, dataScope = "Own" }, demo);
        var invitationId = invitation.GetProperty("id").GetString()!;
        var resendSince = DateTime.UtcNow;
        await _fx.PostJsonAsync($"/api/app/invitations/{invitationId}/resend", new { }, demo);
        var captured = await _fx.WaitForCapturedAfterAsync(email, resendSince);
        var inviteToken = ApiTestFixture.ExtractToken(captured.Text);
        var accept = await _fx.SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new { token = inviteToken, displayName = "Self Service User", password = "InitialPass!2026", preferredLanguage = "en", phoneNumber = "+8801711112222" });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        var login = await _fx.PostJsonAsync("/connect/token", new { identifier = email, password = "InitialPass!2026" });
        var userToken = login.GetProperty("accessToken").GetString()!;
        var membership = await _fx.SendAsync(HttpMethod.Post, "/connect/session/tenant", new { tenantId = JsonSerializer.Deserialize<JsonElement>(await accept.Content.ReadAsStringAsync()).GetProperty("tenantId").GetString() }, userToken);
        membership.EnsureSuccessStatusCode();
        userToken = JsonSerializer.Deserialize<JsonElement>(await membership.Content.ReadAsStringAsync()).GetProperty("accessToken").GetString()!;

        var workspace = await _fx.GetJsonAsync("/api/app/me/workspace", userToken);
        Assert.Contains(workspace.GetProperty("permissions").EnumerateArray(), p => p.GetString() == Permissions.UsersRead);
        var deniedEventLogs = await _fx.SendAsync(HttpMethod.Get, "/api/app/event-logs?page=1&pageSize=10", null, userToken);
        Assert.Equal(HttpStatusCode.Forbidden, deniedEventLogs.StatusCode);
        var profile = await _fx.GetJsonAsync("/api/app/me/profile", userToken);
        Assert.Equal(email, profile.GetProperty("user").GetProperty("email").GetString());
        Assert.True(profile.GetProperty("attendance").GetProperty("records").ValueKind == JsonValueKind.Array);

        var updated = await _fx.PutJsonAsync("/api/app/users/me/profile", new { displayName = "Updated Self User", phoneNumber = "+8801711113333", preferredLanguage = "bn-BD" }, userToken);
        Assert.Equal("Updated Self User", updated.GetProperty("displayName").GetString());
        var invalidProfilePhone = await _fx.SendAsync(HttpMethod.Put, "/api/app/users/me/profile", new { displayName = "Updated Self User", phoneNumber = "123", preferredLanguage = "en" }, userToken);
        Assert.Equal((HttpStatusCode)422, invalidProfilePhone.StatusCode);
        var demoLogin = await _fx.LoginAsync("demo@erp.local", ApiTestFixture.DemoPassword);
        var demoUserId = demoLogin.GetProperty("user").GetProperty("id").GetString()!;
        var countries = await _fx.GetJsonAsync("/api/app/countries", demo);
        var bd = countries.EnumerateArray().First(c => c.GetProperty("code").GetString() == "BD");
        var states = await _fx.GetJsonAsync($"/api/app/countries/{bd.GetProperty("id").GetString()}/states", demo);
        var address = await _fx.PostJsonAsync("/api/app/addresses", new
        {
            ownerType = "User",
            ownerId = demoUserId,
            label = "Admin Address",
            recipientName = "Demo Admin",
            phoneNumber = "+8801711000001",
            line1 = "House 1",
            city = "Dhaka",
            countryId = bd.GetProperty("id").GetString(),
            stateProvinceId = states.EnumerateArray().First().GetProperty("id").GetString(),
            postalCode = "1207",
            isDefault = false
        }, demo);
        var addressId = address.GetProperty("id").GetString()!;
        var crossDelete = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/addresses/{addressId}", null, userToken);
        Assert.Equal(HttpStatusCode.Forbidden, crossDelete.StatusCode);
        var adminDelete = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/addresses/{addressId}", null, demo);
        Assert.Equal(HttpStatusCode.OK, adminDelete.StatusCode);

        var wrongCurrent = await _fx.SendAsync(HttpMethod.Post, "/api/app/users/me/change-password", new { currentPassword = "WrongPass!2026", newPassword = "NewSelfPass!2026" }, userToken);
        Assert.Equal(422, (int)wrongCurrent.StatusCode);
        var changed = await _fx.SendAsync(HttpMethod.Post, "/api/app/users/me/change-password", new { currentPassword = "InitialPass!2026", newPassword = "NewSelfPass!2026" }, userToken);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var oldLogin = await _fx.SendAsync(HttpMethod.Post, "/connect/token", new { identifier = email, password = "InitialPass!2026" });
        Assert.False(oldLogin.IsSuccessStatusCode);
        var newLogin = await _fx.PostJsonAsync("/connect/token", new { identifier = email, password = "NewSelfPass!2026" });
        Assert.Equal(email, newLogin.GetProperty("user").GetProperty("email").GetString());

    }

    [Fact]
    public async Task Organization_WhenPositionsUnitsAndDeletionRequested_HandlesInUseAndReportsInvalidType()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
        var unit = await _fx.PostJsonAsync("/api/app/org/units", new { type = "Department", code = "POSU" + suffix, name = "Positions Unit" }, demo);
        var unitId = unit.GetProperty("id").GetString()!;
        var pos = await _fx.PostJsonAsync("/api/app/org/positions", new { code = "POS" + suffix, title = "Supervisor", grade = "G-3", organizationUnitId = unitId }, demo);
        Assert.Equal("Supervisor", pos.GetProperty("title").GetString());
        var positions = await _fx.GetJsonAsync("/api/app/org/positions", demo);
        Assert.Contains(positions.EnumerateArray(), p => p.GetProperty("code").GetString() == "POS" + suffix);
        await _fx.PostJsonAsync("/api/app/org/transfers", new { employeeReference = "EMP-INUSE-" + suffix, targetOrgUnitId = unitId, effectiveFrom = "2026-01-01" }, demo);
        var inUse = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/org/units/{unitId}", null, demo);
        Assert.Equal(HttpStatusCode.Conflict, inUse.StatusCode);
        var unused = await _fx.PostJsonAsync("/api/app/org/units", new { type = "Team", code = "UNUSED" + suffix, name = "Unused Team" }, demo);
        var deleted = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/org/units/{unused.GetProperty("id").GetString()}", null, demo);
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        var invalidReport = await _fx.SendAsync(HttpMethod.Post, "/api/app/org/reporting", new { employeeReference = "E1", managerEmployeeReference = "M1", relationshipType = "Bogus", effectiveFrom = "2026-01-01" }, demo);
        Assert.Equal(422, (int)invalidReport.StatusCode);
    }

    [Fact]
    public async Task Authorization_WhenRolesAndPoliciesManaged_ListsAndCreatesAllControls()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
        var role = await _fx.PostJsonAsync("/api/app/roles", new { code = "CUSTOM" + suffix, name = "Custom Role", permissionCodes = new[] { Permissions.UsersRead, Permissions.OrganizationRead } }, demo);
        var roleId = role.GetProperty("id").GetString()!;
        var duplicate = await _fx.SendAsync(HttpMethod.Post, "/api/app/roles", new { code = "CUSTOM" + suffix, name = "Duplicate", permissionCodes = new[] { Permissions.UsersRead } }, demo);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var roles = await _fx.GetJsonAsync("/api/app/roles", demo);
        Assert.Contains(roles.EnumerateArray(), r => r.GetProperty("code").GetString() == "CUSTOM" + suffix);
        var permissions = await _fx.GetJsonAsync("/api/app/permissions", demo);
        Assert.True(permissions.GetArrayLength() > 10);
        var memberships = await _fx.GetJsonAsync("/connect/memberships", demo);
        var membershipId = memberships.EnumerateArray().First().GetProperty("membershipId").GetString()!;
        var assignment = await _fx.PostJsonAsync("/api/app/roles/assignments", new { membershipId, roleId, dataScope = "AllTenant" }, demo);
        Assert.Equal("AllTenant", assignment.GetProperty("dataScope").GetString());
        var assignments = await _fx.GetJsonAsync("/api/app/roles/assignments", demo);
        Assert.True(assignments.GetArrayLength() >= 1);
        var limit = await _fx.PostJsonAsync("/api/app/approval-limits", new { roleId, currency = "BDT", maxAmount = 125000m }, demo);
        Assert.Equal(125000m, limit.GetProperty("maxAmount").GetDecimal());
        var limits = await _fx.GetJsonAsync("/api/app/approval-limits", demo);
        Assert.True(limits.GetArrayLength() >= 1);
        var users = await _fx.GetJsonAsync("/api/app/users?page=1&pageSize=50", demo);
        var delegateMembershipId = users.GetProperty("items").EnumerateArray().First(u => u.GetProperty("membershipId").GetString() != membershipId).GetProperty("membershipId").GetString()!;
        var delegation = await _fx.PostJsonAsync("/api/app/delegations", new { delegatorMembershipId = membershipId, delegateMembershipId, startsAtUtc = DateTime.UtcNow.AddMinutes(-1), endsAtUtc = DateTime.UtcNow.AddHours(1), scopeJson = "{}" }, demo);
        Assert.Equal(delegateMembershipId, delegation.GetProperty("delegateMembershipId").GetString());
        var delegations = await _fx.GetJsonAsync("/api/app/delegations", demo);
        Assert.True(delegations.GetArrayLength() >= 1);
        var selfDelegation = await _fx.SendAsync(HttpMethod.Post, "/api/app/delegations", new { delegatorMembershipId = membershipId, delegateMembershipId = membershipId, startsAtUtc = DateTime.UtcNow.AddMinutes(-1), endsAtUtc = DateTime.UtcNow.AddHours(1), scopeJson = "{}" }, demo);
        Assert.Equal((HttpStatusCode)422, selfDelegation.StatusCode);
        var policy = await _fx.PostJsonAsync("/api/app/data-access-policies", new { roleId, resourceType = "Document", dataScope = "Branch", conditionsJson = "{}" }, demo);
        Assert.Equal("Branch", policy.GetProperty("dataScope").GetString());
        var invalidDelegation = await _fx.SendAsync(HttpMethod.Post, "/api/app/delegations", new { delegatorMembershipId = membershipId, delegateMembershipId, startsAtUtc = DateTime.UtcNow.AddHours(1), endsAtUtc = DateTime.UtcNow }, demo);
        Assert.Equal(422, (int)invalidDelegation.StatusCode);
    }

    [Fact]
    public async Task ConfigLegalAndLocalizationAdmin_WhenListsAndRetirementsRequested_Work()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var defs = await _fx.GetJsonAsync("/api/app/config/definitions", demo);
        Assert.True(defs.GetArrayLength() > 5);
        var ruleSets = await _fx.GetJsonAsync("/api/app/legal/rule-sets", demo);
        Assert.True(ruleSets.GetArrayLength() >= 1);
        var code = "RET-" + Guid.NewGuid().ToString("N")[..6];
        var set = await _fx.PostJsonAsync("/api/app/legal/rule-sets", new { code, jurisdiction = "BD", legalSourceTitle = "Bangladesh Labour Act, 2006", name = "Retirable Rule" }, demo);
        var version = await _fx.PostJsonAsync($"/api/app/legal/rule-sets/{set.GetProperty("id").GetString()}/versions", new { version = 1, effectiveFrom = "2026-01-01", parametersJson = "{}", labelsJson = "{}", status = "Draft" }, demo);
        await _fx.PostJsonAsync("/api/app/legal/signoffs", new { ruleVersionId = version.GetProperty("id").GetString(), reviewerName = "Barrister Test", reviewerOrganization = "Legal Review Chambers", signoffReference = "LR-RET-1", scope = "Test rule pack" }, demo);
        await _fx.PostJsonAsync($"/api/app/legal/rule-versions/{version.GetProperty("id").GetString()}/approve", new { legalReviewReference = "LR-RET-1" }, demo);
        var versions = await _fx.GetJsonAsync($"/api/app/legal/rule-sets/{set.GetProperty("id").GetString()}/versions", demo);
        Assert.Equal(1, versions.GetArrayLength());
        var retired = await _fx.PostJsonAsync($"/api/app/legal/rule-versions/{version.GetProperty("id").GetString()}/retire", new { }, demo);
        Assert.Equal("Retired", retired.GetProperty("status").GetString());
        var calendars = await _fx.GetJsonAsync("/api/app/legal/calendars", demo);
        Assert.True(calendars.GetArrayLength() >= 1);
        var signoffs = await _fx.GetJsonAsync("/api/app/legal/signoffs", demo);
        Assert.True(signoffs.GetArrayLength() >= 1);
        // localization templates and resources lifecycle
        var templates = await _fx.GetJsonAsync("/api/app/communications/templates", demo);
        Assert.True(templates.GetArrayLength() >= 3);
        var tpl = await _fx.PostJsonAsync("/api/app/communications/templates", new { module = "Core", templateKey = "Lifecycle" + Guid.NewGuid().ToString("N")[..4], locale = "en", subject = "Hello {{name}}", html = "<p>Hello {{name}}</p>", text = "Hello {{name}}" }, demo);
        var published = await _fx.PostJsonAsync($"/api/app/communications/templates/{tpl.GetProperty("id").GetString()}/publish", new { }, demo);
        Assert.Equal("Published", published.GetProperty("status").GetString());
        var key = "lifecycle.key." + Guid.NewGuid().ToString("N")[..6];
        var bn = await _fx.PostJsonAsync("/api/app/localization/resources", new { module = "Core", key, locale = "bn-BD", text = "বাংলা" }, demo);
        var en = await _fx.PostJsonAsync("/api/app/localization/resources", new { module = "Core", key, locale = "en", text = "English" }, demo);
        var bnId = bn.GetProperty("id").GetString()!;
        var enId = en.GetProperty("id").GetString()!;
        await _fx.PostJsonAsync($"/api/app/localization/resources/{bnId}/publish", new { }, demo);
        await _fx.PostJsonAsync($"/api/app/localization/resources/{enId}/publish", new { }, demo);
        var resources = await _fx.GetJsonAsync("/api/app/localization/resources?module=Core", demo);
        Assert.Contains(resources.EnumerateArray(), r => r.GetProperty("resourceKey").GetString() == key && r.GetProperty("locale").GetString() == "bn-BD");
        var retiredBn = await _fx.PostJsonAsync($"/api/app/localization/resources/{bnId}/retire", new { }, demo);
        Assert.Equal("Retired", retiredBn.GetProperty("status").GetString());
        var retiredEn = await _fx.PostJsonAsync($"/api/app/localization/resources/{enId}/retire", new { }, demo);
        Assert.Equal("Retired", retiredEn.GetProperty("status").GetString());
    }

    [Fact]
    public async Task EmailAdmin_WhenQueueInspectedAndIdempotencyReplayed_WorksAndConflictsOnDifferentBody()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var email = $"idem-{Guid.NewGuid():N}@example.test";
        var key = "idem-" + Guid.NewGuid().ToString("N");
        var first = await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = email, locale = "en" }, demo, idempotencyKey: key);
        var second = await _fx.PostJsonAsync("/api/app/email/test", new { toAddress = email, locale = "en" }, demo, idempotencyKey: key);
        Assert.Equal(first.GetProperty("messageId").GetString(), second.GetProperty("messageId").GetString());
        var conflict = await _fx.SendAsync(HttpMethod.Post, "/api/app/email/test", new { toAddress = "other-" + email, locale = "en" }, demo, idempotencyKey: key);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(ErrorCodes.IdempotencyConflict, JsonSerializer.Deserialize<JsonElement>(await conflict.Content.ReadAsStringAsync()).GetProperty("code").GetString());
        var messageId = first.GetProperty("messageId").GetString()!;
        var queue = await _fx.GetJsonAsync("/api/app/email-queue", demo);
        Assert.True(queue.GetProperty("items").GetArrayLength() >= 1);
        var attempts = await _fx.GetJsonAsync($"/api/app/email-queue/{messageId}/attempts", demo);
        Assert.True(attempts.GetArrayLength() >= 0);
        var suppressions = await _fx.GetJsonAsync("/api/app/email-queue/suppressions", demo);
        Assert.True(suppressions.GetArrayLength() >= 1);
        var providers = await _fx.GetJsonAsync("/api/app/email/providers", demo);
        Assert.True(providers.GetArrayLength() >= 1);
        var inspect = await _fx.GetJsonAsync($"/api/app/email-queue/{messageId}", demo);
        Assert.Equal("Queued", inspect.GetProperty("status").GetString());
    }

    [Fact]
    public async Task WorkflowAndJobs_WhenListedAndCancelled_CoverAdminManagementPaths()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var code = "L-" + Guid.NewGuid().ToString("N")[..5];
        await _fx.PostJsonAsync("/api/app/workflow/definitions", new { code, name = "List Workflow", version = 1, stepsJson = "[{\"step\":1}]", conditionsJson = "{}" }, demo);
        var defs = await _fx.GetJsonAsync("/api/app/workflow/definitions", demo);
        Assert.Contains(defs.EnumerateArray(), d => d.GetProperty("code").GetString() == code);
        var inst = await _fx.PostJsonAsync("/api/app/workflow/instances", new { code, entityType = "Doc", entityId = "D1", amount = 100m, currency = "BDT" }, demo);
        var instances = await _fx.GetJsonAsync("/api/app/workflow/instances", demo);
        Assert.True(instances.GetArrayLength() >= 1);
        var cancel = await _fx.PostJsonAsync($"/api/app/workflow/instances/{inst.GetProperty("id").GetString()}/cancel", new { }, demo);
        Assert.Equal("Cancelled", cancel.GetProperty("status").GetString());
        var job = await _fx.PostJsonAsync("/api/app/jobs", new { name = "List Job", jobType = "Sample", nextRunUtc = DateTime.UtcNow.AddMinutes(5), recurring = false }, demo);
        var jobs = await _fx.GetJsonAsync("/api/app/jobs", demo);
        Assert.Contains(jobs.EnumerateArray(), j => j.GetProperty("id").GetString() == job.GetProperty("id").GetString());
        var modules = await _fx.GetJsonAsync("/api/app/modules", demo);
        Assert.True(modules.GetArrayLength() >= 10);
        var clients = await _fx.GetJsonAsync("/api/app/api-clients", demo);
        Assert.True(clients.GetArrayLength() >= 0);
        var hooks = await _fx.GetJsonAsync("/api/app/webhook-subscriptions", demo);
        Assert.True(hooks.GetArrayLength() >= 0);
        var retention = await _fx.GetJsonAsync("/api/app/retention-policies", demo);
        Assert.True(retention.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task Document_WhenNotHeld_CanBeDeletedAndTenantDomainAddedAndRetired()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var upload = await _fx.UploadMultipartAsync("/api/app/documents", new Dictionary<string, string> { ["category"] = "General" }, "delete-me.txt", "text/plain", Encoding.UTF8.GetBytes("plain text"), demo);
        var id = JsonSerializer.Deserialize<JsonElement>(await upload.Content.ReadAsStringAsync()).GetProperty("id").GetString()!;
        var delete = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/documents/{id}", null, demo);
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        // tenant domain and retire via platform admin
        var platform = await _fx.GetPlatformTokenAsync();
        var (tenantId, _, _) = await _fx.ProvisionTenantAsync("DOM");
        var domain = $"dom-{Guid.NewGuid().ToString("N")[..8]}.example.test";
        var added = await _fx.PostJsonAsync($"/api/app/tenants/{tenantId}/domains", new { domain }, platform);
        Assert.Equal(domain, added.GetProperty("domain").GetString());
        var retired = await _fx.PostJsonAsync($"/api/app/tenants/{tenantId}/retire", new { }, platform);
        Assert.Equal("Retired", retired.GetProperty("status").GetString());
    }

    [Fact]
    public async Task UserPreferences_WhenUpdated_PersistsLanguagePreference()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var login = await _fx.PostJsonAsync("/connect/token", new { identifier = "demo@erp.local", password = ApiTestFixture.DemoPassword });
        var userId = login.GetProperty("user").GetProperty("id").GetString()!;
        var updated = await _fx.PutJsonAsync("/api/app/users/me/preferences", new { language = "bn-BD" }, demo);
        Assert.Equal("bn-BD", updated.GetProperty("preferredLanguage").GetString());
        Assert.Equal(userId, updated.GetProperty("id").GetString());
        var reset = await _fx.PutJsonAsync("/api/app/users/me/preferences", new { language = "en" }, demo);
        Assert.Equal("en", reset.GetProperty("preferredLanguage").GetString());
        var invalid = await _fx.SendAsync(HttpMethod.Put, "/api/app/users/me/preferences", new { language = "fr-FR" }, demo);
        Assert.Equal(422, (int)invalid.StatusCode);
    }

    [Fact]
    public async Task BulkImport_WhenOrganizationUnitsCommitted_ImportsUnitsByCodeAndParent()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var suffix = Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
        var csv = "type,code,name,parentCode\nBranch,BR" + suffix + ",Imported Branch,\nDepartment,DP" + suffix + ",Imported Department,BR" + suffix + "\n";
        await _fx.GetJsonAsync("/api/app/org/units", demo);
        var upload = await _fx.UploadMultipartAsync("/api/app/imports", new Dictionary<string, string> { ["importType"] = "organization-units", ["mode"] = "AllOrNothing", ["dryRun"] = "false", ["locale"] = "en" }, "orgs.csv", "text/csv", Encoding.UTF8.GetBytes(csv), demo, "org-" + suffix);
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var result = JsonSerializer.Deserialize<JsonElement>(await upload.Content.ReadAsStringAsync());
        Assert.Equal(2, result.GetProperty("committedRows").GetInt32());
        var units = await _fx.GetJsonAsync("/api/app/org/units", demo);
        Assert.Contains(units.EnumerateArray(), u => u.GetProperty("code").GetString() == "BR" + suffix);
        Assert.Contains(units.EnumerateArray(), u => u.GetProperty("code").GetString() == "DP" + suffix);
    }

    [Fact]
    public async Task BulkImport_WhenCancelBeforeProcessing_CancelsBatch()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var usage = await _fx.GetJsonAsync("/api/app/tenants/current/usage", demo);
        var tenantId = Guid.Parse(usage.GetProperty("tenantId").GetString()!);
        Guid batchId;
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var batch = new ImportBatch { Id = Guid.NewGuid(), TenantId = tenantId, ImportType = "users", FileName = "stub.csv", Mode = "PartialSuccess", Status = "Queued", IdempotencyKey = "stub-" + Guid.NewGuid().ToString("N"), RequestHash = "x", CreatedAtUtc = DateTime.UtcNow };
            batchId = batch.Id;
            db.ImportBatches.Add(batch);
            await db.SaveChangesAsync();
        }
        var cancel = await _fx.PostJsonAsync($"/api/app/imports/{batchId}/cancel", new { }, demo);
        Assert.True(cancel.GetProperty("cancelled").GetBoolean());
        var status = await _fx.GetJsonAsync($"/api/app/imports/{batchId}", demo);
        Assert.Equal("Cancelled", status.GetProperty("status").GetString());
    }

}
