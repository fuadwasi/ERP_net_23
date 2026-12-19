using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Erp.ApiTests;

public static class CrmApiTestKit
{
    public static string Unique(string prefix) => prefix + "-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    public static (string UserId, string? MembershipId, string? TenantId) Claims(string token)
    {
        var payload = token.Split('.')[1];
        var padded = payload.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(padded)));
        var root = doc.RootElement;
        string? Get(string key) => root.TryGetProperty(key, out var v) ? v.GetString() : null;
        return (Get("sub")!, Get("membership_id"), Get("tenant_id"));
    }

    public static async Task<HttpResponseMessage> JsonAsync(this ApiTestFixture fx, HttpMethod method, string path, object? body, string? token = null, string? idempotencyKey = null, string? locale = null)
    {
        var req = new HttpRequestMessage(method, path);
        if (token is not null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (idempotencyKey is not null) req.Headers.Add("Idempotency-Key", idempotencyKey);
        if (locale is not null) req.Headers.TryAddWithoutValidation("X-Locale", locale);
        if (body is not null) req.Content = JsonContent.Create(body);
        return await fx.CreateClient().SendAsync(req);
    }

    public static async Task<JsonElement> OkJsonAsync(this ApiTestFixture fx, HttpMethod method, string path, object? body, string? token = null, string? idempotencyKey = null, string? locale = null)
    {
        var res = await fx.JsonAsync(method, path, body, token, idempotencyKey, locale);
        var text = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode) throw new InvalidOperationException($"{method} {path} failed {(int)res.StatusCode}: {text}");
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    public static async Task<(int Status, JsonElement Body)> ErrorJsonAsync(this ApiTestFixture fx, HttpMethod method, string path, object? body, string? token = null, string? idempotencyKey = null)
    {
        var res = await fx.JsonAsync(method, path, body, token, idempotencyKey);
        var text = await res.Content.ReadAsStringAsync();
        var parsed = string.IsNullOrWhiteSpace(text) ? default : JsonSerializer.Deserialize<JsonElement>(text);
        return ((int)res.StatusCode, parsed);
    }

    public static async Task<(string Token, string UserId, string MembershipId)> CreateCrmUserAsync(this ApiTestFixture fx, string prefix, string roleCode)
    {
        var email = $"{prefix.ToLowerInvariant()}-{Guid.NewGuid().ToString("N")[..8]}@example.test";
        var token = await fx.CreateDemoTenantUserTokenAsync(email, roleCode);
        var claims = Claims(token);
        return (token, claims.UserId, claims.MembershipId!);
    }

    public static async Task<string> CreateTenantUserTokenAsync(this ApiTestFixture fx, string tenantId, string adminToken, string prefix, string roleCode, string password = "TenantUser!2026")
    {
        var email = $"{prefix.ToLowerInvariant()}-{Guid.NewGuid().ToString("N")[..8]}@example.test";
        var roles = await fx.GetJsonAsync("/api/app/roles", adminToken);
        var roleId = roles.EnumerateArray().First(r => r.GetProperty("code").GetString() == roleCode).GetProperty("id").GetString()!;
        await fx.PostJsonAsync("/api/app/invitations", new { email, roleId, dataScope = roleCode == "CrmSalesDirector" ? "AllTenant" : "Own" }, adminToken);
        var captured = await fx.WaitForCapturedAsync(email);
        var token = ApiTestFixture.ExtractToken(captured.Text);
        var accept = await fx.SendAsync(HttpMethod.Post, "/api/app/invitations/accept", new { token, displayName = prefix, password, preferredLanguage = "en" });
        accept.EnsureSuccessStatusCode();
        var login = await fx.LoginAsync(email, password);
        var userToken = login.GetProperty("accessToken").GetString()!;
        var selected = await fx.PostJsonAsync("/connect/session/tenant", new { tenantId }, userToken);
        return selected.GetProperty("accessToken").GetString()!;
    }

    public static async Task<JsonElement> CreateReferenceAsync(this ApiTestFixture fx, string adminToken, string? productName = null, decimal price = 60000m)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var customer = await fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/customers", new { code = "C" + suffix, name = "Customer " + suffix, contactName = "Contact", email = $"c{suffix}@example.test", phone = "+8801712345678", city = "Dhaka", isActive = true }, adminToken);
        var product = await fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/products", new { code = "P" + suffix, name = productName ?? ("Product " + suffix), isActive = true }, adminToken);
        var priceList = await fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/price-lists", new { code = "PL" + suffix, name = "Price List " + suffix, currency = "BDT", isActive = true }, adminToken);
        var item = await fx.OkJsonAsync(HttpMethod.Post, "/api/app/crm/admin/price-list-items", new { priceListId = priceList.GetProperty("id").GetString(), version = 1, productId = product.GetProperty("id").GetString(), unitPrice = price, isActive = true }, adminToken);
        return JsonDocument.Parse(JsonSerializer.Serialize(new { customer, product, priceList, item })).RootElement.Clone();
    }
}
