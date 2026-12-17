using System.Globalization;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Domain.Localization;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;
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
