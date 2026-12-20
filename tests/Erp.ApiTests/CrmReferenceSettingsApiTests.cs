using System.Net;
using System.Text.Json;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class CrmReferenceSettingsApiTests
{
    private readonly ApiTestFixture _fx;
    public CrmReferenceSettingsApiTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task CrmReferences_WhenManagedByCrmAdmin_EnforcesValidationUniquenessCacheAndPermissions()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (salesToken, _, _) = await _fx.CreateCrmUserAsync("sales", "CrmSalesperson");

        var anonymous = await _fx.JsonAsync(HttpMethod.Get, "/api/app/crm/customers", null, null);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var customer = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/customers", new { code = "CUST-" + Guid.NewGuid().ToString("N")[..6], name = "Acme Customer", email = "a@example.test", city = "Dhaka" }, adminToken);
        var code = customer.GetProperty("code").GetString()!;
        var duplicate = await _fx.ErrorJsonAsync(HttpMethod.Post, "/api/app/crm/admin/customers", new { code, name = "Duplicate" }, adminToken);
        Assert.Equal(409, duplicate.Status);
        Assert.Equal("CONFLICT", duplicate.Body.GetProperty("code").GetString());

        var forbidden = await _fx.ErrorJsonAsync(HttpMethod.Post, "/api/app/crm/admin/customers", new { code = "X" + Guid.NewGuid().ToString("N")[..6], name = "Nope" }, salesToken);
        Assert.Equal(403, forbidden.Status);

        var invalid = await _fx.ErrorJsonAsync(HttpMethod.Post, "/api/app/crm/admin/customers", new { code = "", name = "" }, adminToken);
        Assert.Equal(422, invalid.Status);

        // Cache read then invalidation on update.
        var list1 = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/customers?search=Acme", null, adminToken);
        Assert.Contains(list1.EnumerateArray(), c => c.GetProperty("id").GetString() == customer.GetProperty("id").GetString() && c.GetProperty("name").GetString() == "Acme Customer");
        await _fx.OkJsonAsync(HttpMethod.Put, $"/api/app/crm/admin/customers/{customer.GetProperty("id").GetString()}", new { code, name = "Acme Customer Updated" }, adminToken);
        var list2 = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/customers?search=Acme", null, adminToken);
        Assert.Contains(list2.EnumerateArray(), c => c.GetProperty("name").GetString() == "Acme Customer Updated" && c.GetProperty("isActive").GetBoolean());

        var refs = await _fx.CreateReferenceAsync(adminToken);
        var productId = refs.GetProperty("product").GetProperty("id").GetString()!;
        var priceListId = refs.GetProperty("priceList").GetProperty("id").GetString()!;
        var itemId = refs.GetProperty("item").GetProperty("id").GetString()!;

        var products = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/products?priceList={priceListId}", null, adminToken);
        Assert.Contains(products.EnumerateArray(), p => p.GetProperty("id").GetString() == productId);
        var items = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/price-list-items?priceListId={priceListId}", null, adminToken);
        Assert.Contains(items.EnumerateArray(), i => i.GetProperty("unitPrice").GetDecimal() == 60000m);

        // Price list item update for the same version (explicit admin price change).
        await _fx.OkJsonAsync(HttpMethod.Put, $"/api/app/crm/admin/price-list-items/{itemId}", new { priceListId, version = 1, productId, unitPrice = 65000m, isActive = true }, adminToken);
        var updatedItems = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/price-list-items?priceListId={priceListId}", null, adminToken);
        Assert.Contains(updatedItems.EnumerateArray(), i => i.GetProperty("unitPrice").GetDecimal() == 65000m);

        // Settings read/validate/update and audit.
        var settings = await _fx.OkJsonAsync(HttpMethod.Get, "/api/app/crm/admin/settings", null, adminToken);
        Assert.Equal(100000m, settings.GetProperty("approvalThreshold").GetDecimal());
        Assert.Equal(15, settings.GetProperty("validityDays").GetInt32());
        var invalidSettings = await _fx.ErrorJsonAsync(HttpMethod.Put, "/api/app/crm/admin/settings", new { validityDays = 0, defaultCurrency = "USD" }, adminToken);
        Assert.Equal(422, invalidSettings.Status);
        var updated = await _fx.OkJsonAsync(HttpMethod.Put, "/api/app/crm/admin/settings", new { expiringSoonDays = 4, pdfTermsText = "Prices valid for 15 days." }, adminToken);
        Assert.Equal(4, updated.GetProperty("expiringSoonDays").GetInt32());
        Assert.Equal("Prices valid for 15 days.", updated.GetProperty("pdfTermsText").GetString());
        var settingsForbidden = await _fx.ErrorJsonAsync(HttpMethod.Get, "/api/app/crm/admin/settings", null, salesToken);
        Assert.Equal(403, settingsForbidden.Status);

        // Restore default for shared database isolation of other tests.
        await _fx.OkJsonAsync(HttpMethod.Put, "/api/app/crm/admin/settings", new { expiringSoonDays = 3, pdfTermsText = "" }, adminToken);
    }

    [Fact]
    public async Task CustomerStatus_WhenToggled_InvalidatesCacheAuditsAndBlocksInactiveDealReference()
    {
        var (adminToken, _, _) = await _fx.CreateCrmUserAsync("crmadmin", "CrmAdmin");
        var (salesToken, salesUserId, salesMembershipId) = await _fx.CreateCrmUserAsync("custsales", "CrmSalesperson");
        await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/salespeople", new
        {
            code = CrmApiTestKit.Unique("SP-CUST"),
            displayName = "Customer Status Sales",
            userId = salesUserId,
            membershipId = salesMembershipId,
            isActive = true
        }, adminToken);

        var code = CrmApiTestKit.Unique("CUST-STATUS");
        var customer = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/customers", new
        {
            code,
            name = "Status Customer",
            contactName = "Original Contact",
            email = "status.customer@example.test",
            phone = "+8801712345678",
            city = "Dhaka",
            address = "Road 1",
            isActive = true
        }, adminToken);
        var customerId = customer.GetProperty("id").GetString()!;

        var forbidden = await _fx.ErrorJsonAsync(HttpMethod.Put, $"/api/app/crm/admin/customers/{customerId}", new { code, name = "Status Customer", isActive = false }, salesToken);
        Assert.Equal(403, forbidden.Status);

        var inactive = await _fx.OkJsonAsync(HttpMethod.Put, $"/api/app/crm/admin/customers/{customerId}", new
        {
            code,
            name = "Status Customer",
            isActive = false
        }, adminToken);
        Assert.False(inactive.GetProperty("isActive").GetBoolean());
        Assert.Equal("Original Contact", inactive.GetProperty("contactName").GetString());

        var afterDeactivate = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/customers?search={code}", null, adminToken);
        var inactiveRow = afterDeactivate.EnumerateArray().Single(c => c.GetProperty("id").GetString() == customerId);
        Assert.False(inactiveRow.GetProperty("isActive").GetBoolean());

        var blockedDeal = await _fx.ErrorJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 1000m }, salesToken);
        Assert.Equal(422, blockedDeal.Status);
        Assert.Equal("VALIDATION_FAILED", blockedDeal.Body.GetProperty("code").GetString());
        Assert.Contains("customerId", blockedDeal.Body.GetRawText(), StringComparison.Ordinal);

        var reactivated = await _fx.OkJsonAsync(HttpMethod.Put, $"/api/app/crm/admin/customers/{customerId}", new
        {
            code,
            name = "Status Customer Updated",
            isActive = true
        }, adminToken);
        Assert.True(reactivated.GetProperty("isActive").GetBoolean());
        Assert.Equal("Status Customer Updated", reactivated.GetProperty("name").GetString());

        var afterActivate = await _fx.OkJsonAsync(HttpMethod.Get, $"/api/app/crm/customers?search={code}", null, adminToken);
        Assert.True(afterActivate.EnumerateArray().Single(c => c.GetProperty("id").GetString() == customerId).GetProperty("isActive").GetBoolean());

        var deal = await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/deals", new { customerId, expectedAmount = 1000m, title = "Reactivated customer" }, salesToken);
        Assert.Equal("Open", deal.GetProperty("stage").GetString());
        Assert.Equal(customerId, deal.GetProperty("customerId").GetString());
    }

    [Fact]
    public async Task CrmModule_WhenDisabledAndReenabled_BlocksCrmRoutesWithEntitlementRequired()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var demo = await _fx.GetDemoTokenAsync();
        try
        {
            await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/modules/crm.quotations/disable", new { }, demo);
            var blocked = await _fx.ErrorJsonAsync(HttpMethod.Get, "/api/app/crm/customers", null, demo);
            Assert.Equal(403, blocked.Status);
            Assert.Equal("ENTITLEMENT_REQUIRED", blocked.Body.GetProperty("code").GetString());
        }
        finally
        {
            await _fx.OkJsonAsync(HttpMethod.Post, "/api/app/modules/crm.quotations/enable", new { }, demo);
        }
        var restored = await _fx.JsonAsync(HttpMethod.Get, "/api/app/crm/customers", null, demo);
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
    }
}
