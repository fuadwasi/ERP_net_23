using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class CrmBulkImportDemoApiTests
{
    private readonly ApiTestFixture _fx;
    public CrmBulkImportDemoApiTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task CrmReferenceImport_WhenCsvUploaded_ValidatesDryRunErrorsIdempotencyAndBanglaUtf8()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var code = "IMP-" + suffix;
        var csv = "code,name,email,isActive\n" +
                  $"{code},\u0997\u09cd\u09b0\u09be\u09b9\u0995 \u09ac\u09be\u0982\u09b2\u09be,import-{suffix}@example.test,true\n" +
                  $"BAD-{suffix},Bad Email,not-an-email,true\n";
        var bytes = Encoding.UTF8.GetBytes(csv);
        var dryKey = "crm-import-dry-" + suffix;
        var dry = await _fx.UploadMultipartAsync("/api/app/imports",
            new Dictionary<string, string> { ["importType"] = "crm-customers", ["mode"] = "PartialSuccess", ["dryRun"] = "true", ["locale"] = "en" },
            "customers.csv", "text/csv", bytes, adminToken, dryKey);
        var dryText = await dry.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, dry.StatusCode);
        var dryBody = JsonSerializer.Deserialize<JsonElement>(dryText);
        Assert.True(dryBody.GetProperty("dryRun").GetBoolean());
        Assert.Equal(2, dryBody.GetProperty("totalRows").GetInt32());
        Assert.Equal(1, dryBody.GetProperty("validRows").GetInt32());
        Assert.Equal(1, dryBody.GetProperty("errorRows").GetInt32());
        Assert.Equal(0, dryBody.GetProperty("committedRows").GetInt32());
        var dryBatchId = dryBody.GetProperty("batchId").GetString()!;
        var errors = await _fx.JsonAsync(HttpMethod.Get, $"/api/app/imports/{dryBatchId}/errors?format=csv&locale=en", null, adminToken);
        Assert.Equal(HttpStatusCode.OK, errors.StatusCode);
        var errorCsv = await errors.Content.ReadAsStringAsync();
        Assert.Contains("INVALID_EMAIL", errorCsv);
        Assert.Contains("email", errorCsv);

        // Populate the CRM metadata cache with an empty result before the import to prove invalidation on commit.
        var beforeImport = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/customers?search={Uri.EscapeDataString(code)}", null, adminToken);
        Assert.Empty(beforeImport.EnumerateArray());
        var commitKey = "crm-import-commit-" + suffix;
        var commit = await _fx.UploadMultipartAsync("/api/app/imports",
            new Dictionary<string, string> { ["importType"] = "crm-customers", ["mode"] = "PartialSuccess", ["dryRun"] = "false", ["locale"] = "en" },
            "customers.csv", "text/csv", bytes, adminToken, commitKey);
        var commitText = await commit.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, commit.StatusCode);
        var commitBody = JsonSerializer.Deserialize<JsonElement>(commitText);
        Assert.Equal(1, commitBody.GetProperty("committedRows").GetInt32());
        var replay = await _fx.UploadMultipartAsync("/api/app/imports",
            new Dictionary<string, string> { ["importType"] = "crm-customers", ["mode"] = "PartialSuccess", ["dryRun"] = "false", ["locale"] = "en" },
            "customers.csv", "text/csv", bytes, adminToken, commitKey);
        var replayBody = JsonSerializer.Deserialize<JsonElement>(await replay.Content.ReadAsStringAsync());
        Assert.Equal(commitBody.GetProperty("batchId").GetString(), replayBody.GetProperty("batchId").GetString());
        var conflict = await _fx.UploadMultipartAsync("/api/app/imports",
            new Dictionary<string, string> { ["importType"] = "crm-customers", ["mode"] = "PartialSuccess", ["dryRun"] = "true", ["locale"] = "en" },
            "customers.csv", "text/csv", bytes, adminToken, commitKey);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        var customers = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/customers?search={Uri.EscapeDataString("বাংলা")}", null, adminToken);
        var cachedNow = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/customers?search={Uri.EscapeDataString(code)}", null, adminToken);
        Assert.Contains(cachedNow.EnumerateArray(), c => c.GetProperty("code").GetString() == code);
        var imported = customers.EnumerateArray().SingleOrDefault(c => c.GetProperty("code").GetString() == code);
        Assert.True(imported.ValueKind != JsonValueKind.Undefined);
        Assert.Contains("\u09ac\u09be\u0982\u09b2\u09be", imported.GetProperty("name").GetString());

        // Templates are localized and include canonical headers for upload.
        foreach (var (importType, header) in new[] { ("crm-customers", "code,name"), ("crm-products", "code,name"), ("crm-price-list-items", "priceListCode,version"), ("crm-salespeople", "code,displayName") })
        {
            var template = await _fx.JsonAsync(HttpMethod.Get, $"/api/app/imports/templates/{importType}?format=csv&locale=en", null, adminToken);
            Assert.Equal(HttpStatusCode.OK, template.StatusCode);
            var templateText = Encoding.UTF8.GetString(await template.Content.ReadAsByteArrayAsync());
            Assert.Contains(header, templateText);
        }
    }

    [Fact]
    public async Task BulkVolume_WhenSeeded_CreatesConfigurableVolumeIsIdempotentAndIsolatesFromOtherTenants()
    {
        var (tenantId, _, ownerToken) = await _fx.ProvisionTenantAsync("BULK");
        // Prime the CRM metadata cache before seeding to prove the guarded seed invalidates cached reads.
        var preSeedCustomers = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/customers?search=BLK-CUST", null, ownerToken);
        Assert.Empty(preSeedCustomers.EnumerateArray());
        var seed = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/demo-data", new { profile = "BulkVolume", reset = false }, ownerToken);
        Assert.False(seed.GetProperty("alreadySeeded").GetBoolean());
        var created = seed.GetProperty("created");
        Assert.Equal(100, created.GetProperty("customers").GetInt32());
        Assert.Equal(50, created.GetProperty("products").GetInt32());
        Assert.Equal(1, created.GetProperty("priceLists").GetInt32());
        Assert.Equal(200, created.GetProperty("priceListItems").GetInt32());
        Assert.Equal(500, created.GetProperty("deals").GetInt32());
        Assert.Equal(900, created.GetProperty("quotations").GetInt32());
        Assert.Equal(2500, created.GetProperty("lines").GetInt32());
        Assert.Equal(150, created.GetProperty("approvals").GetInt32());
        Assert.Equal(100, created.GetProperty("evidence").GetInt32());
        Assert.True(created.GetProperty("auditEvents").GetInt32() >= 900);

        var postSeedCustomers = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/customers?search=BLK-CUST", null, ownerToken);
        Assert.NotEmpty(postSeedCustomers.EnumerateArray());
        var again = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/demo-data", new { profile = "BulkVolume", reset = false }, ownerToken);
        Assert.True(again.GetProperty("alreadySeeded").GetBoolean());
        Assert.Equal(0, again.GetProperty("created").EnumerateObject().Sum(p => p.Value.GetInt32()));

        var directorToken = await _fx.CreateTenantUserTokenAsync(tenantId, ownerToken, "bulkdirector", "CrmSalesDirector");
        var page = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/deals?page=1&pageSize=50", null, directorToken);
        Assert.Equal(500, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(50, page.GetProperty("items").GetArrayLength());
        var maxPage = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/deals?page=1&pageSize=1000", null, directorToken);
        Assert.Equal(200, maxPage.GetProperty("pageSize").GetInt32());
        Assert.Equal(200, maxPage.GetProperty("items").GetArrayLength());
        var dashboard = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/dashboard/director?month=2026-12", null, directorToken);
        Assert.Equal(0, dashboard.GetProperty("dealsWonCount").GetInt32());
        Assert.True(dashboard.GetProperty("needsReassignment").GetInt32() >= 1);
        var lostDrill = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/dashboard/director/drill?metric=lost&month=2026-10", null, directorToken);
        Assert.True(lostDrill.GetProperty("totalCount").GetInt32() >= 1);

        // Isolation: DEMO tenant cannot see BULK tenant records.
        var demo = await _fx.GetDemoTokenAsync();
        var (demoAdminToken, _, _) = await _fx.CreateCrmUserAsync("isolation", "CrmAdmin");
        var demoCustomers = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/customers?search=BLK-CUST", null, demoAdminToken);
        Assert.DoesNotContain(demoCustomers.EnumerateArray(), c => c.GetProperty("code").GetString()!.StartsWith("BLK-CUST"));
        var bulkTokenSales = await _fx.CreateTenantUserTokenAsync(tenantId, ownerToken, "bulksales", "CrmSalesperson");
        var randomId = Guid.NewGuid();
        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Erp.Infrastructure.Persistence.ErpDbContext>();
            var bulkDeal = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstAsync(db.CrmDeals.IgnoreQueryFilters(), d => d.TenantId == Guid.Parse(tenantId));
            var demoDealAttempt = await _fx.ErrorJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{bulkDeal.Id}", null, demoAdminToken);
            Assert.Equal(403, demoDealAttempt.Status); // Demo CrmAdmin has no deal permission.
            var crossTenantSales = await _fx.ErrorJsonAsync(HttpMethod.Get, $"/api/app/crm/deals/{bulkDeal.Id}", null, bulkTokenSales);
            Assert.Equal(404, crossTenantSales.Status);
        }
    }
}
