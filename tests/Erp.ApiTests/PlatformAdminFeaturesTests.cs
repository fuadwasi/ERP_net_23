using System.Net;
using System.Text.Json;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class PlatformAdminFeaturesTests
{
    private readonly ApiTestFixture _fx;
    public PlatformAdminFeaturesTests(ApiTestFixture fx) { _fx = fx; }

    [Fact]
    public async Task PlatformAdmin_WhenManagingLookupsMfaAddressesLocalizationAndUsers_Works()
    {
        var platform = await _fx.GetPlatformTokenAsync();
        var countries = await _fx.GetJsonAsync("/api/app/countries", platform);
        var bd = countries.EnumerateArray().First(c => c.GetProperty("code").GetString() == "BD");
        var states = await _fx.GetJsonAsync($"/api/app/countries/{bd.GetProperty("id").GetString()}/states", platform);
        Assert.Equal(64, states.GetArrayLength());

        // MFA codes: at least one must remain.
        var codes = await _fx.GetJsonAsync("/api/app/platform/mfa-codes", platform);
        if (codes.GetArrayLength() == 0)
        {
            await _fx.PostJsonAsync("/api/app/platform/mfa-codes", new { code = "135790", label = "Test code" }, platform);
            codes = await _fx.GetJsonAsync("/api/app/platform/mfa-codes", platform);
        }
        var firstId = codes[0].GetProperty("id").GetString()!;
        var removeLast = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/platform/mfa-codes/{firstId}", null, platform);
        if (codes.GetArrayLength() == 1) Assert.Equal(HttpStatusCode.Conflict, removeLast.StatusCode);
        var second = await _fx.PostJsonAsync("/api/app/platform/mfa-codes", new { code = "246802", label = "Second test code" }, platform);
        Assert.Equal("Second test code", second.GetProperty("label").GetString());
        var removeSecond = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/platform/mfa-codes/{second.GetProperty("id").GetString()}", null, platform);
        Assert.Equal(HttpStatusCode.OK, removeSecond.StatusCode);

        // Localization language pack + cell save + XML file synchronization.
        var langCode = "xx-TT";
        var addLang = await _fx.SendAsync(HttpMethod.Post, "/api/app/platform/localization/languages", new { code = langCode, name = "Test Language", nativeName = "Test" }, platform);
        if (addLang.StatusCode != HttpStatusCode.OK && addLang.StatusCode != HttpStatusCode.Conflict)
            throw new InvalidOperationException(await addLang.Content.ReadAsStringAsync());
        var cell = await _fx.PutJsonAsync("/api/app/platform/localization/resources", new
        {
            module = "Core",
            key = "test.xml.resource",
            locale = "en",
            text = "XML synced value " + Guid.NewGuid().ToString("N")[..6]
        }, platform);
        Assert.Equal("Published", cell.GetProperty("status").GetString());
        // Keep completeness balanced by publishing the Bangla pair as well.
        await _fx.PutJsonAsync("/api/app/platform/localization/resources", new
        {
            module = "Core",
            key = "test.xml.resource",
            locale = "bn-BD",
            text = "XML synced bn value"
        }, platform);
        var matrix = await _fx.GetJsonAsync("/api/app/platform/localization/matrix", platform);
        Assert.Contains(matrix.GetProperty("rows").EnumerateArray(), r => r.GetProperty("key").GetString() == "test.xml.resource");
        var xmlPath = Path.Combine(AppContext.BaseDirectory, "App_Data", "Localization", "en.xml");
        Assert.True(File.Exists(xmlPath));
        Assert.Contains("Core:test.xml.resource", await File.ReadAllTextAsync(xmlPath));

        // Tenant detail + addresses.
        var tenants = await _fx.GetJsonAsync("/api/app/platform/tenants", platform);
        var demo = tenants.EnumerateArray().First(t => t.GetProperty("code").GetString() == "DEMO");
        var demoId = demo.GetProperty("id").GetString()!;
        var detail = await _fx.GetJsonAsync($"/api/app/platform/tenants/{demoId}/detail", platform);
        Assert.Equal("DEMO", detail.GetProperty("tenant").GetProperty("code").GetString());
        Assert.Contains(detail.GetProperty("domains").EnumerateArray(), d => d.GetProperty("domain").GetString() == "demo.erp.radiowavehub.com");
        var address = await _fx.PostJsonAsync("/api/app/platform/addresses", new
        {
            tenantId = demoId,
            ownerType = "Tenant",
            ownerId = demoId,
            label = "Head Office",
            recipientName = "Demo Company Ltd.",
            phoneNumber = "+8801711000099",
            line1 = "House 1, Road 1",
            city = "Dhaka",
            countryId = bd.GetProperty("id").GetString(),
            isDefault = true
        }, platform);
        Assert.Equal("Head Office", address.GetProperty("label").GetString());
        var deleteAddress = await _fx.SendAsync(HttpMethod.Delete, $"/api/app/platform/addresses/{address.GetProperty("id").GetString()}", null, platform);
        Assert.Equal(HttpStatusCode.OK, deleteAddress.StatusCode);

        // Tenant users + admin edit/reset password/MFA toggle.
        var users = await _fx.GetJsonAsync($"/api/app/platform/tenants/{demoId}/users?page=1&pageSize=100&search=mahmudul.hasan%40erp.local", platform);
        var employee = users.GetProperty("items").EnumerateArray().First(u => u.GetProperty("email").GetString() == "mahmudul.hasan@erp.local");
        var employeeId = employee.GetProperty("id").GetString()!;
        var updated = await _fx.PutJsonAsync($"/api/app/platform/users/{employeeId}", new
        {
            tenantId = demoId,
            displayName = "Mahmudul Hasan",
            email = "mahmudul.hasan@erp.local",
            phoneNumber = "+8801711000150",
            employeeId = "DEMO-EMP-103",
            preferredLanguage = "en",
            status = (string?)null
        }, platform);
        Assert.Equal("+8801711000150", updated.GetProperty("phoneNumber").GetString());
        var reset = await _fx.PostJsonAsync($"/api/app/platform/users/{employeeId}/reset-password", new { tenantId = demoId, newPassword = "NewDemoPass!2026" }, platform);
        Assert.Equal("mahmudul.hasan@erp.local", reset.GetProperty("email").GetString());
        var mfaOn = await _fx.PostJsonAsync($"/api/app/platform/users/{employeeId}/mfa", new { tenantId = demoId, enabled = true }, platform);
        Assert.True(mfaOn.GetProperty("mfaEnabled").GetBoolean());
        var mfaOff = await _fx.PostJsonAsync($"/api/app/platform/users/{employeeId}/mfa", new { tenantId = demoId, enabled = false }, platform);
        Assert.False(mfaOff.GetProperty("mfaEnabled").GetBoolean());

        // Event logs endpoint returns data.
        var logs = await _fx.GetJsonAsync("/api/app/platform/event-logs?limit=50", platform);
        Assert.Equal(JsonValueKind.Array, logs.ValueKind);
    }

    [Fact]
    public async Task Login_WhenRememberMeRequested_CreatesLongerSession()
    {
        var normal = await _fx.Anonymous().PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = "demo@erp.local",
            ["password"] = ApiTestFixture.DemoPassword
        }));
        Assert.Equal(HttpStatusCode.OK, normal.StatusCode);
        var remembered = await _fx.Anonymous().PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = "demo@erp.local",
            ["password"] = ApiTestFixture.DemoPassword,
            ["remember_me"] = "true"
        }));
        Assert.Equal(HttpStatusCode.OK, remembered.StatusCode);
        var normalBody = JsonSerializer.Deserialize<JsonElement>(await normal.Content.ReadAsStringAsync());
        var rememberedBody = JsonSerializer.Deserialize<JsonElement>(await remembered.Content.ReadAsStringAsync());
        var normalExpiry = DateTime.Parse(normalBody.GetProperty("refresh_expires_at_utc").GetString()!);
        var rememberedExpiry = DateTime.Parse(rememberedBody.GetProperty("refresh_expires_at_utc").GetString()!);
        Assert.True(rememberedExpiry > normalExpiry.AddDays(10));
    }
}
