using System.Globalization;
using System.Net;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Domain.Localization;
using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Services;
using Erp.Modules.Audit.Infrastructure;
using Erp.Modules.Identity.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;
using Volo.Abp.Identity;
using AbpIdentityUser = Volo.Abp.Identity.IdentityUser;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class AbpIntegrationTests
{
    private readonly ApiTestFixture _fx;
    public AbpIntegrationTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task Abp_WhenResolved_PermissionCatalogAndLocalizationResourcesAreAvailable()
    {
        using var scope = _fx.Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<IPermissionDefinitionManager>();
        var permissions = await manager.GetPermissionsAsync();
        Assert.Contains(permissions, p => p.Name == Permissions.TenantsManage);
        Assert.Contains(permissions, p => p.Name == Permissions.UsersManage);
        Assert.Contains(permissions, p => p.Name == Permissions.DocumentsManage);
        Assert.True(permissions.Count >= ErpPermissionDefinitionProvider.AllPermissionCodes.Count);

        var localizer = scope.ServiceProvider.GetRequiredService<IStringLocalizer<ErpResource>>();
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("en");
            Assert.Equal("ERP Core Platform", localizer["Permission:ErpCore"].Value);
            CultureInfo.CurrentUICulture = new CultureInfo("bn-BD");
            Assert.Contains("ইআরপি", localizer["Permission:ErpCore"].Value);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public async Task Abp_WhenAngularConfigurationRequested_ReturnsLocalizationAndMultiTenancyPayload()
    {
        var client = _fx.Anonymous();
        var enRequest = new HttpRequestMessage(HttpMethod.Get, "/api/abp/application-configuration");
        enRequest.Headers.Add("Accept-Language", "en");
        var enResponse = await client.SendAsync(enRequest);
        Assert.Equal(HttpStatusCode.OK, enResponse.StatusCode);
        var en = JsonSerializer.Deserialize<JsonElement>(await enResponse.Content.ReadAsStringAsync());
        Assert.Equal("en", en.GetProperty("localization").GetProperty("currentCulture").GetProperty("cultureName").GetString());
        Assert.Equal("ERP Core Platform", en.GetProperty("localization").GetProperty("resources").GetProperty("Erp").GetProperty("texts").GetProperty("Permission:ErpCore").GetString());
        Assert.True(en.GetProperty("multiTenancy").GetProperty("isEnabled").GetBoolean());
        Assert.False(en.GetProperty("currentUser").GetProperty("isAuthenticated").GetBoolean());

        var bnRequest = new HttpRequestMessage(HttpMethod.Get, "/api/abp/application-localization?cultureName=bn-BD");
        bnRequest.Headers.Add("Accept-Language", "bn-BD");
        var bnResponse = await client.SendAsync(bnRequest);
        Assert.Equal(HttpStatusCode.OK, bnResponse.StatusCode);
        var bn = JsonSerializer.Deserialize<JsonElement>(await bnResponse.Content.ReadAsStringAsync());
        Assert.Equal("bn-BD", bn.GetProperty("currentCulture").GetProperty("cultureName").GetString());
        Assert.Contains("ইআরপি", bn.GetProperty("resources").GetProperty("Erp").GetProperty("texts").GetProperty("Permission:ErpCore").GetString());

        var definitionResponse = await client.GetAsync("/api/abp/api-definition");
        Assert.Equal(HttpStatusCode.OK, definitionResponse.StatusCode);
        var definition = JsonSerializer.Deserialize<JsonElement>(await definitionResponse.Content.ReadAsStringAsync());
        var controllers = definition.GetProperty("modules").GetProperty("app").GetProperty("controllers");
        var actions = controllers.GetProperty("ErpCompatibility").GetProperty("actions");
        Assert.True(actions.TryGetProperty("GetApplicationConfiguration", out _));
        Assert.True(actions.TryGetProperty("GetApplicationLocalization", out _));

        Assert.True(controllers.EnumerateObject().Count() >= 15, "ERP controllers should be exposed through the ABP API definition.");
        var authAction = controllers.GetProperty("Auth").GetProperty("actions").GetProperty("PostAuthLogin");
        Assert.Equal("POST", authAction.GetProperty("httpMethod").GetString());
        Assert.Equal("connect/token", authAction.GetProperty("url").GetString());
        Assert.Contains(authAction.GetProperty("parameters").EnumerateArray(), p =>
            p.GetProperty("name").GetString() == "req" && p.GetProperty("bindingSourceId").GetString() == "Body");
        Assert.True(controllers.GetProperty("Organization").GetProperty("actions").TryGetProperty("GetOrgUnits", out var orgUnitsAction));
        Assert.Equal("api/app/org/units", orgUnitsAction.GetProperty("url").GetString());
        Assert.True(controllers.GetProperty("Communication").GetProperty("actions").TryGetProperty("GetEmailQueue", out var queueAction));
        Assert.Contains(queueAction.GetProperty("parameters").EnumerateArray(), p =>
            p.GetProperty("name").GetString() == "page" && p.GetProperty("bindingSourceId").GetString() == "Query");
        Assert.True(controllers.GetProperty("Legal").GetProperty("actions").TryGetProperty("GetLegalRuleSets", out _));
        var deleteDocument = controllers.GetProperty("Documents").GetProperty("actions").GetProperty("DeleteDocumentsById");
        Assert.Contains(deleteDocument.GetProperty("parameters").EnumerateArray(), p =>
            p.GetProperty("name").GetString() == "id" && p.GetProperty("bindingSourceId").GetString() == "Path");
    }

    [Fact]
    public async Task Abp_WhenAuthenticatedJwtPresented_CurrentUserAndTenantBridgeResolveErpClaims()
    {
        var token = await _fx.GetDemoTokenAsync();
        var client = _fx.Anonymous();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/abp/application-configuration");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        var currentUser = payload.GetProperty("currentUser");
        Assert.True(currentUser.GetProperty("isAuthenticated").GetBoolean());
        Assert.False(string.IsNullOrWhiteSpace(currentUser.GetProperty("id").GetString()));
        Assert.Equal("demo@erp.local", currentUser.GetProperty("email").GetString());
        Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("currentTenant").GetProperty("id").GetString()));
        Assert.Equal("sub", Volo.Abp.Security.Claims.AbpClaimTypes.UserId);
        Assert.Equal("tenant_id", Volo.Abp.Security.Claims.AbpClaimTypes.TenantId);
    }

    [Fact]
    public async Task Abp_WhenSettingsResolved_ConfigurationCatalogAndAdapterAreAvailable()
    {
        using var scope = _fx.Services.CreateScope();
        var definitionManager = scope.ServiceProvider.GetRequiredService<ISettingDefinitionManager>();
        var definitions = await definitionManager.GetAllAsync();
        Assert.Contains(definitions, d => d.Name == ErpSettings.DefaultPageSize);
        Assert.Contains(definitions, d => d.Name == ErpSettings.EmailDispatchIntervalSeconds);
        Assert.Contains(definitions, d => d.Name == ErpSettings.DefaultCountry);

        var providerManager = scope.ServiceProvider.GetRequiredService<ISettingValueProviderManager>();
        Assert.Contains(providerManager.Providers, p => p.Name == ErpConfigurationSettingValueProvider.ProviderName);

        var settingProvider = scope.ServiceProvider.GetRequiredService<ISettingProvider>();
        Assert.Equal("20", await settingProvider.GetOrNullAsync(ErpSettings.DefaultPageSize));
        Assert.Equal("BD", await settingProvider.GetOrNullAsync(ErpSettings.DefaultCountry));
        Assert.Equal("60", await settingProvider.GetOrNullAsync(ErpSettings.EmailDispatchIntervalSeconds));
    }

    [Fact]
    public async Task Abp_WhenFeatureChecked_EntitlementCatalogAndAdapterResolveTenantModules()
    {
        using var scope = _fx.CreateScope();
        var definitionManager = scope.ServiceProvider.GetRequiredService<IFeatureDefinitionManager>();
        var definitions = await definitionManager.GetAllAsync();
        Assert.Contains(definitions, d => d.Name == "module:core.identity");
        Assert.Contains(definitions, d => d.Name == ErpFeatures.HrEmployees);

        var providerManager = scope.ServiceProvider.GetRequiredService<IFeatureValueProviderManager>();
        Assert.Contains(providerManager.ValueProviders, p => p.Name == ErpFeatureValueProvider.ProviderName);

        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var demo = await db.Tenants.IgnoreQueryFilters().SingleAsync(t => t.Code == "DEMO");
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.TenantId = demo.Id;

        var checker = scope.ServiceProvider.GetRequiredService<IFeatureChecker>();
        Assert.True(await checker.IsEnabledAsync("module:core.identity"));
        Assert.False(await checker.IsEnabledAsync(ErpFeatures.HrEmployees));
    }

    [Fact]
    public void Abp_WhenAuditLogContributed_AddsErpContextWithoutReplacingHashChain()
    {
        using var scope = _fx.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<AbpAuditingOptions>>().Value;
        Assert.Contains(options.Contributors, contributor => contributor is ErpAbpAuditLogContributor);

        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.TenantId = Guid.NewGuid();
        tenantContext.UserId = Guid.NewGuid();
        tenantContext.CorrelationId = "audit-bridge-correlation";
        tenantContext.IpAddress = "127.0.0.1";

        var info = new AuditLogInfo { ApplicationName = "ERP_net_23" };
        var context = new AuditLogContributionContext(scope.ServiceProvider, info);
        var contributor = new ErpAbpAuditLogContributor();
        contributor.PreContribute(context);
        contributor.PostContribute(context);

        Assert.Equal("audit-bridge-correlation", info.CorrelationId);
        Assert.Equal("127.0.0.1", info.ClientIpAddress);
        Assert.Equal(tenantContext.TenantId, info.TenantId);
        Assert.Equal(tenantContext.UserId, info.UserId);
        Assert.Contains(info.Comments, comment => comment.Contains("hash-chain audit remains authoritative"));
        Assert.Equal(true, info.ExtraProperties["ErpHashChainAuditAuthoritative"]);
        Assert.Equal(tenantContext.TenantId.Value.ToString("D"), info.ExtraProperties["ErpTenantId"]);
    }

    [Fact]
    public void Abp_WhenHostStarted_EmailDispatcherIsManagedByAbpBackgroundWorker()
    {
        var hostedServices = _fx.Services.GetServices<IHostedService>().ToList();
        Assert.DoesNotContain(hostedServices, service => service is EmailDispatcher);
        Assert.True(_fx.Dispatcher.GetState().IsRunning);
    }

    [Fact]
    public void Abp_WhenTenantContextChanges_CurrentTenantBridgeTracksAndRestoresTenant()
    {
        using var scope = _fx.Services.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var currentTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();
        Assert.IsType<ErpCurrentTenant>(currentTenant);

        var tenantId = Guid.NewGuid();
        tenantContext.TenantId = tenantId;
        Assert.Equal(tenantId, currentTenant.Id);
        using (currentTenant.Change(null))
        {
            Assert.Null(currentTenant.Id);
            Assert.Null(tenantContext.TenantId);
        }
        Assert.Equal(tenantId, currentTenant.Id);
        Assert.Equal(tenantId, tenantContext.TenantId);
    }

    [Fact]
    public async Task Abp_WhenAuditingStoreSaves_RecordsDiagnosticEntryWithoutPollutingHashChain()
    {
        var store = _fx.Services.GetRequiredService<IAuditingStore>();
        Assert.IsType<ErpAbpAuditStore>(store);
        var adapter = (ErpAbpAuditStore)store;
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var before = await db.AuditEvents.IgnoreQueryFilters().CountAsync();
        var info = new AuditLogInfo
        {
            ApplicationName = "ERP_net_23",
            TenantId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            CorrelationId = "abp-audit-store-test",
            HttpMethod = "GET",
            Url = "/api/app/users",
            HttpStatusCode = 200,
            ExecutionTime = DateTime.UtcNow,
            ExecutionDuration = 12
        };
        await store.SaveAsync(info);
        Assert.True(adapter.SavedCount >= 1);
        var recent = adapter.GetRecent(10);
        Assert.Contains(recent, r => r.CorrelationId == "abp-audit-store-test" && r.HttpStatusCode == 200 && r.ApplicationName == "ERP_net_23");
        var after = await db.AuditEvents.IgnoreQueryFilters().CountAsync();
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Abp_WhenIdentityProjectionRequested_MapsExistingIdentityTablesWithoutDuplicatingStorage()
    {
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var adapter = scope.ServiceProvider.GetRequiredService<ErpIdentityStoreAdapter>();
        var beforeUsers = await db.Users.IgnoreQueryFilters().CountAsync();
        var identityUser = await adapter.FindByEmailAsync("demo@erp.local");
        Assert.NotNull(identityUser);
        Assert.Equal("demo@erp.local", identityUser!.Email);
        Assert.Equal("Demo Administrator", identityUser.Name);
        Assert.True(identityUser.IsActive);
        Assert.Equal("en", identityUser.ExtraProperties["ErpPreferredLanguage"]);
        var demo = await db.Tenants.IgnoreQueryFilters().SingleAsync(t => t.Code == "DEMO");
        var roleNames = await adapter.GetRoleNamesAsync(identityUser.Id, demo.Id);
        Assert.Contains("DemoAdministrator", roleNames);
        var roles = await adapter.ListRolesAsync(demo.Id);
        Assert.Contains(roles, r => r.ExtraProperties["ErpRoleCode"] as string == "DemoAdministrator");
        var afterUsers = await db.Users.IgnoreQueryFilters().CountAsync();
        Assert.Equal(beforeUsers, afterUsers);
    }

    [Fact]
    public async Task Abp_WhenIdentityRepositoriesResolved_UseExistingErpIdentityTables()
    {
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IIdentityUserRepository>();
        var roleRepository = scope.ServiceProvider.GetRequiredService<IIdentityRoleRepository>();
        Assert.IsType<ErpIdentityUserRepository>(userRepository);
        Assert.IsType<ErpIdentityRoleRepository>(roleRepository);

        var identityUser = await userRepository.FindByNormalizedEmailAsync("DEMO@ERP.LOCAL");
        Assert.NotNull(identityUser);
        var persistedUser = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Id == identityUser!.Id);
        Assert.Equal(persistedUser.Email, identityUser!.Email);
        Assert.Equal(persistedUser.DisplayName, identityUser.Name);
        Assert.Equal(persistedUser.PasswordHash, identityUser.PasswordHash);

        var roleNames = await userRepository.GetRoleNamesAsync(identityUser.Id);
        Assert.Contains("DemoAdministrator", roleNames);
        var roles = await userRepository.GetRolesAsync(identityUser.Id);
        Assert.Contains(roles, r => r.Name == "DemoAdministrator");

        var role = await roleRepository.FindByNormalizedNameAsync("DemoAdministrator");
        Assert.NotNull(role);
        Assert.Equal("DemoAdministrator", role!.ExtraProperties["ErpRoleCode"] as string);
        var filteredRoles = await roleRepository.GetListAsync(filter: "Demo");
        Assert.Contains(filteredRoles, r => r.Name == "DemoAdministrator");

        Assert.Equal(await db.Users.IgnoreQueryFilters().CountAsync(), await userRepository.GetCountAsync());
        Assert.Equal(await db.Roles.IgnoreQueryFilters().CountAsync(), await roleRepository.GetCountAsync());
    }

    [Fact]
    public async Task Abp_WhenCredentialVerified_UsesAbpIdentityUserManagerOverExistingUsersTable()
    {
        using var scope = _fx.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AbpIdentityUser>>();
        var identityUser = await userManager.FindByEmailAsync("demo@erp.local");
        Assert.NotNull(identityUser);
        Assert.True(await userManager.CheckPasswordAsync(identityUser!, ApiTestFixture.DemoPassword));
        Assert.False(await userManager.CheckPasswordAsync(identityUser!, "WrongPass!2026"));

        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var erpUser = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Id == identityUser!.Id);
        var verifier = scope.ServiceProvider.GetRequiredService<IIdentityCredentialVerifier>();
        Assert.IsType<AbpIdentityCredentialVerifier>(verifier);
        Assert.True(await verifier.VerifyPasswordAsync(erpUser, ApiTestFixture.DemoPassword));
        Assert.False(await verifier.VerifyPasswordAsync(erpUser, "WrongPass!2026"));
    }

    [Fact]
    public async Task Abp_WhenIdentityProjectionUpdated_PersistsToExistingUserWithoutChangingPasswordOrMfaState()
    {
        var email = $"oidc-identity-{Guid.NewGuid():N}@example.test";
        await _fx.CreateDemoTenantUserTokenAsync(email);
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var adapter = scope.ServiceProvider.GetRequiredService<ErpIdentityStoreAdapter>();
        var user = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.NormalizedEmail == email.ToUpperInvariant());
        var originalPasswordHash = user.PasswordHash;
        var originalSecurityStamp = user.SecurityStamp;
        var originalMfaEnabled = user.MfaEnabled;

        var projected = await adapter.FindByEmailAsync(email);
        Assert.NotNull(projected);
        projected!.Name = "Updated Identity Projection";
        projected.ExtraProperties["ErpPreferredLanguage"] = "bn-BD";
        var updated = await adapter.UpdateFromIdentityAsync(projected);
        Assert.Equal("Updated Identity Projection", updated.Name);

        db.ChangeTracker.Clear();
        var persisted = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Id == user.Id);
        Assert.Equal("Updated Identity Projection", persisted.DisplayName);
        Assert.Equal("bn-BD", persisted.PreferredLanguage);
        Assert.Equal(originalPasswordHash, persisted.PasswordHash);
        Assert.Equal(originalSecurityStamp, persisted.SecurityStamp);
        Assert.Equal(originalMfaEnabled, persisted.MfaEnabled);

        // Existing custom password/MFA authentication contract remains authoritative.
        var login = await _fx.Anonymous().PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = email,
            ["password"] = "UserPass!2026"
        }));
        Assert.Equal(System.Net.HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Abp_WhenOrganizationRoutesRequested_UsesAppRouteAndRetiresV1Compatibility()
    {
        var demo = await _fx.GetDemoTokenAsync();
        var appRoute = await _fx.SendAsync(HttpMethod.Get, "/api/app/org/units", null, demo);
        Assert.Equal(HttpStatusCode.OK, appRoute.StatusCode);
        var retired = await _fx.SendAsync(HttpMethod.Get, "/api/v1/org/units", null, demo);
        Assert.Equal(HttpStatusCode.NotFound, retired.StatusCode);
    }

    [Fact]
    public async Task Abp_WhenPlatformAdminCallsTenantScopedRoute_ReturnsTenantContextRequiredAndPlatformRoutesWork()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var platformUsers = await _fx.SendAsync(HttpMethod.Get, "/api/app/users", null, platform);
        Assert.Equal(HttpStatusCode.Forbidden, platformUsers.StatusCode);
        var platformUsersBody = JsonSerializer.Deserialize<JsonElement>(await platformUsers.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.TenantContextRequired, platformUsersBody.GetProperty("code").GetString());
        var platformTenants = await _fx.SendAsync(HttpMethod.Get, "/api/app/platform/tenants", null, platform);
        Assert.Equal(HttpStatusCode.OK, platformTenants.StatusCode);
        var retiredUsers = await _fx.SendAsync(HttpMethod.Get, "/api/v1/users", null, platform);
        Assert.Equal(HttpStatusCode.NotFound, retiredUsers.StatusCode);
        var retiredTenants = await _fx.SendAsync(HttpMethod.Get, "/api/v1/platform/tenants", null, platform);
        Assert.Equal(HttpStatusCode.NotFound, retiredTenants.StatusCode);
    }

    [Fact]
    public async Task Abp_WhenMigratedCapabilityRoutesRequested_UseAppRoutesAndRetireV1Compatibility()
    {
        var demo = await _fx.GetDemoTokenAsync();
        foreach (var path in new[]
        {
            "/api/app/config/definitions",
            "/api/app/secrets",
            "/api/app/workflow/definitions",
            "/api/app/numbering/sequences",
            "/api/app/jobs",
            "/api/app/roles",
            "/api/app/permissions",
            "/api/app/approval-limits",
            "/api/app/delegations",
            "/api/app/audit",
            "/api/app/modules",
            "/api/app/retention-policies",
            "/api/app/documents",
            "/api/app/imports/templates/users",
            "/api/app/api-clients",
            "/api/app/webhook-subscriptions",
            "/api/app/entitlements",
            "/api/app/search?q=Demo",
            "/api/app/notifications",
            "/api/app/email/providers",
            "/api/app/email-queue",
            "/api/app/communications/templates",
            "/api/app/localization/resources",
            "/api/app/legal/rule-sets",
            "/api/app/tenants/current/usage",
            "/api/app/users",
            "/api/app/support-access/grants"
        })
        {
            var appRoute = await _fx.SendAsync(HttpMethod.Get, path, null, demo);
            Assert.Equal(HttpStatusCode.OK, appRoute.StatusCode);
            var retired = await _fx.SendAsync(HttpMethod.Get, path.Replace("/api/app/", "/api/v1/", StringComparison.Ordinal), null, demo);
            Assert.Equal(HttpStatusCode.NotFound, retired.StatusCode);
        }
    }

    [Fact]
    public async Task Abp_WhenPagedListEndpointsRequested_ReturnsServerPagedEnvelopeAndLegacyArraysRemain()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var tenants = await _fx.GetJsonAsync("/api/app/platform/tenants?page=1&pageSize=1", platform);
        Assert.Equal(1, tenants.GetProperty("page").GetInt32());
        Assert.Equal(1, tenants.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, tenants.GetProperty("items").GetArrayLength());
        Assert.True(tenants.GetProperty("totalCount").GetInt32() >= 1);
        Assert.True(tenants.GetProperty("totalPages").GetInt32() >= 1);

        var platformAudit = await _fx.GetJsonAsync("/api/app/platform/audit?page=1&pageSize=1", platform);
        Assert.Equal(1, platformAudit.GetProperty("items").GetArrayLength());
        Assert.True(platformAudit.GetProperty("totalCount").GetInt32() >= 1);

        var modules = await _fx.GetJsonAsync("/api/app/modules?page=1&pageSize=2", platform);
        Assert.Equal(2, modules.GetProperty("items").GetArrayLength());
        Assert.True(modules.GetProperty("totalCount").GetInt32() >= 2);

        var demo = await _fx.GetDemoTokenAsync();
        var users = await _fx.GetJsonAsync("/api/app/users?page=1&pageSize=1", demo);
        Assert.Equal(1, users.GetProperty("items").GetArrayLength());
        Assert.True(users.GetProperty("totalCount").GetInt32() >= 1);
        var audit = await _fx.GetJsonAsync("/api/app/audit?page=1&pageSize=1", demo);
        Assert.Equal(1, audit.GetProperty("items").GetArrayLength());
        Assert.True(audit.GetProperty("totalCount").GetInt32() >= 1);

        var legacy = await _fx.GetJsonAsync("/api/app/platform/tenants", platform);
        Assert.Equal(JsonValueKind.Array, legacy.ValueKind);
    }

    [Fact]
    public void Abp_WhenDbContextModelBuilt_ModuleModelConfigurationsProvideEntityIndexesAndKeys()
    {
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var user = db.Model.FindEntityType(typeof(User));
        Assert.NotNull(user);
        Assert.Contains(user!.GetIndexes(), i => i.IsUnique && i.Properties.Any(p => p.Name == nameof(User.NormalizedEmail)));
        var emailQueue = db.Model.FindEntityType(typeof(EmailQueueMessage));
        Assert.NotNull(emailQueue);
        Assert.Contains(emailQueue!.GetIndexes(), i => i.Properties.Any(p => p.Name == nameof(EmailQueueMessage.Status)));
        var audit = db.Model.FindEntityType(typeof(AuditEvent));
        Assert.NotNull(audit);
        Assert.Contains(audit!.GetIndexes(), i => i.Properties.Any(p => p.Name == nameof(AuditEvent.SequenceNumber)));
        var rolePermission = db.Model.FindEntityType(typeof(RolePermission));
        Assert.NotNull(rolePermission);
        Assert.Contains(rolePermission!.GetKeys(), k => k.Properties.Count == 2);
        var discovered = ErpModelConfigurationDiscovery.Discover();
        Assert.True(discovered.Count >= 10);
        Assert.Contains(discovered, c => c.GetType().Name == "IdentityModelConfiguration");
    }

    [Fact]
    public async Task FreshSeed_WhenProvisioned_ContainsDeterministicDemoTenantsAndModuleSamples()
    {
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();

        Assert.True(await db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Code == "DEMO" && t.Status == "Active"));
        Assert.True(await db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Code == "DEMO2" && t.Status == "Active"));
        Assert.True(await db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Code == "DEMO2" && t.Country == "BD" && t.Currency == "BDT" && t.TimeZone == "Asia/Dhaka"));

        var demo = await db.Tenants.IgnoreQueryFilters().SingleAsync(t => t.Code == "DEMO");
        Assert.True(await db.OrganizationUnits.IgnoreQueryFilters().AnyAsync(u => u.TenantId == demo.Id && u.Code == "FIN"));
        Assert.True(await db.OrganizationUnits.IgnoreQueryFilters().AnyAsync(u => u.TenantId == demo.Id && u.Code == "IT"));
        Assert.True(await db.Positions.IgnoreQueryFilters().AnyAsync(p => p.TenantId == demo.Id && p.Code == "HR-MGR"));
        Assert.True(await db.EmployeeOrganizationAssignments.IgnoreQueryFilters().AnyAsync(a => a.TenantId == demo.Id && a.EmployeeReference == "DEMO-EMP-001"));
        Assert.True(await db.ReportingRelationships.IgnoreQueryFilters().AnyAsync(r => r.TenantId == demo.Id && r.EmployeeReference == "DEMO-EMP-001"));
        Assert.True(await db.WorkflowDefinitions.IgnoreQueryFilters().AnyAsync(w => w.TenantId == demo.Id && w.Code == "DEMO-DOC-APPROVAL"));
        Assert.True(await db.NumberSequences.IgnoreQueryFilters().AnyAsync(n => n.TenantId == demo.Id && n.DocumentType == "DEMO-DOC"));
        Assert.True(await db.ConfigurationValues.IgnoreQueryFilters().AnyAsync(v => v.TenantId == demo.Id && v.Key == "Pagination:DefaultPageSize" && v.Value == "20"));
        Assert.True(await db.WebhookSubscriptions.IgnoreQueryFilters().AnyAsync(w => w.TenantId == demo.Id && w.TargetUrl == "https://example.invalid/webhooks/erp-demo" && !w.IsActive));
        Assert.True(await db.ScheduledJobs.IgnoreQueryFilters().AnyAsync(j => j.TenantId == demo.Id && j.Name == "Demo Daily Reminder" && !j.IsEnabled));
        Assert.True(await db.Users.AnyAsync(u => u.NormalizedEmail == "DEMO2@ERP.LOCAL"));
    }
}
