using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp.Application;
using Xunit;

namespace Erp.ApiTests;

[Collection("api")]
public class OpenIddictContractTests
{
    private readonly ApiTestFixture _fx;
    public OpenIddictContractTests(ApiTestFixture fx) { _fx = fx; }

    private static FormUrlEncodedContent Form(params (string Key, string Value)[] values) =>
        new(values.Select(v => new KeyValuePair<string, string>(v.Key, v.Value)));

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostFormAsync(string path, params (string Key, string Value)[] values)
    {
        var response = await _fx.Anonymous().PostAsync(path, Form(values));
        var text = await response.Content.ReadAsStringAsync();
        var body = string.IsNullOrWhiteSpace(text) ? default : JsonSerializer.Deserialize<JsonElement>(text);
        return (response.StatusCode, body);
    }

    [Fact]
    public async Task OpenIddict_WhenDiscoveryRequested_AdvertisesTokenRevocationAndUserinfoEndpoints()
    {
        var response = await _fx.Anonymous().GetAsync("/.well-known/openid-configuration");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("issuer").GetString()));
        Assert.EndsWith("/connect/token", body.GetProperty("token_endpoint").GetString());
        Assert.EndsWith("/connect/revocation", body.GetProperty("revocation_endpoint").GetString());
        Assert.EndsWith("/connect/userinfo", body.GetProperty("userinfo_endpoint").GetString());
        var grants = body.GetProperty("grant_types_supported").EnumerateArray().Select(x => x.GetString()).ToList();
        Assert.Contains("password", grants);
        Assert.Contains("refresh_token", grants);
        var scopes = body.GetProperty("scopes_supported").EnumerateArray().Select(x => x.GetString()).ToList();
        Assert.Contains("openid", scopes);
        Assert.Contains("profile", scopes);
        Assert.Contains("email", scopes);
    }

    [Fact]
    public async Task OpenIddict_WhenPasswordAndRefreshGrantUsed_IssuesErpTokensAndRotatesRefresh()
    {
        var email = $"oidc-{Guid.NewGuid():N}@example.test";
        await _fx.CreateDemoTenantUserTokenAsync(email);

        var tokenResult = await PostFormAsync("/connect/token",
            ("grant_type", "password"),
            ("username", email),
            ("password", "UserPass!2026"),
            ("scope", "openid profile email"));
        Assert.Equal(HttpStatusCode.OK, tokenResult.Status);
        var accessToken = tokenResult.Body.GetProperty("access_token").GetString();
        var refreshToken = tokenResult.Body.GetProperty("refresh_token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.False(string.IsNullOrWhiteSpace(refreshToken));
        Assert.Equal("Bearer", tokenResult.Body.GetProperty("token_type").GetString());
        Assert.True(tokenResult.Body.GetProperty("expires_in").GetInt32() > 0);

        var userInfo = await _fx.SendAsync(HttpMethod.Get, "/connect/userinfo", null, accessToken);
        Assert.Equal(HttpStatusCode.OK, userInfo.StatusCode);
        var userInfoBody = JsonSerializer.Deserialize<JsonElement>(await userInfo.Content.ReadAsStringAsync());
        Assert.Equal(email, userInfoBody.GetProperty("email").GetString());
        Assert.False(string.IsNullOrWhiteSpace(userInfoBody.GetProperty("sub").GetString()));

        var rotatedResult = await PostFormAsync("/connect/token",
            ("grant_type", "refresh_token"),
            ("refresh_token", refreshToken!));
        Assert.Equal(HttpStatusCode.OK, rotatedResult.Status);
        var rotatedAccess = rotatedResult.Body.GetProperty("access_token").GetString();
        var rotatedRefresh = rotatedResult.Body.GetProperty("refresh_token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(rotatedAccess));
        Assert.NotEqual(refreshToken, rotatedRefresh);

        // Reuse of the rotated refresh token triggers the existing session-family revocation.
        var reuse = await PostFormAsync("/connect/token",
            ("grant_type", "refresh_token"),
            ("refresh_token", refreshToken!));
        Assert.Equal(HttpStatusCode.BadRequest, reuse.Status);
        Assert.Equal("invalid_grant", reuse.Body.GetProperty("error").GetString());
        var afterReuse = await PostFormAsync("/connect/token",
            ("grant_type", "refresh_token"),
            ("refresh_token", rotatedRefresh!));
        Assert.Equal(HttpStatusCode.BadRequest, afterReuse.Status);
        Assert.Equal("invalid_grant", afterReuse.Body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task OpenIddict_WhenRevocationRequested_RevokesSessionForAccessAndRefreshTokens()
    {
        var email = $"oidc-revoke-{Guid.NewGuid():N}@example.test";
        await _fx.CreateDemoTenantUserTokenAsync(email);
        var tokenResult = await PostFormAsync("/connect/token",
            ("grant_type", "password"),
            ("username", email),
            ("password", "UserPass!2026"));
        Assert.Equal(HttpStatusCode.OK, tokenResult.Status);
        var accessToken = tokenResult.Body.GetProperty("access_token").GetString()!;
        var refreshToken = tokenResult.Body.GetProperty("refresh_token").GetString()!;

        var before = await _fx.SendAsync(HttpMethod.Get, "/api/v1/auth/memberships", null, accessToken);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        var revoke = await PostFormAsync("/connect/revocation",
            ("token", refreshToken),
            ("token_type_hint", "refresh_token"));
        Assert.Equal(HttpStatusCode.OK, revoke.Status);

        var afterRevoke = await _fx.SendAsync(HttpMethod.Get, "/api/v1/auth/memberships", null, accessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, afterRevoke.StatusCode);
        var refresh = await PostFormAsync("/connect/token",
            ("grant_type", "refresh_token"),
            ("refresh_token", refreshToken));
        Assert.Equal(HttpStatusCode.BadRequest, refresh.Status);
        Assert.Equal("invalid_grant", refresh.Body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task OpenIddict_WhenMfaEnabled_RequiresSecondStepAndFailsClosedForUnconfiguredTestCode()
    {
        var email = $"oidc-mfa-{Guid.NewGuid():N}@example.test";
        var tenantToken = await _fx.CreateDemoTenantUserTokenAsync(email);
        var enroll = await _fx.PostJsonAsync("/api/v1/auth/mfa/enroll", new { }, tenantToken);
        var secret = enroll.GetProperty("secret").GetString()!;
        var verifyCode = TotpHelper.ComputeCode(secret, DateTime.UtcNow);
        await _fx.PostJsonAsync("/api/v1/auth/mfa/verify", new { code = verifyCode }, tenantToken);

        // Existing two-step /api/v1 login contract is preserved.
        var legacy = await _fx.Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { identifier = email, password = "UserPass!2026" });
        Assert.Equal(HttpStatusCode.Forbidden, legacy.StatusCode);
        var legacyBody = JsonSerializer.Deserialize<JsonElement>(await legacy.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.MfaRequired, legacyBody.GetProperty("code").GetString());

        // OpenIddict token endpoint exposes the same MFA challenge and no token.
        var missingMfa = await PostFormAsync("/connect/token",
            ("grant_type", "password"),
            ("username", email),
            ("password", "UserPass!2026"));
        Assert.Equal(HttpStatusCode.BadRequest, missingMfa.Status);
        Assert.Equal("mfa_required", missingMfa.Body.GetProperty("error").GetString());
        Assert.Equal(ErrorCodes.MfaRequired, missingMfa.Body.GetProperty("code").GetString());
        Assert.False(missingMfa.Body.TryGetProperty("access_token", out _));

        // Test MFA codes are disabled by default and fail closed when not configured.
        var fixedCode = await PostFormAsync("/connect/token",
            ("grant_type", "password"),
            ("username", email),
            ("password", "UserPass!2026"),
            ("mfa_code", "246810"));
        Assert.Equal(HttpStatusCode.BadRequest, fixedCode.Status);
        Assert.Equal("invalid_grant", fixedCode.Body.GetProperty("error").GetString());
        Assert.False(fixedCode.Body.TryGetProperty("access_token", out _));

        var totpCode = TotpHelper.ComputeCode(secret, DateTime.UtcNow);
        var withMfa = await PostFormAsync("/connect/token",
            ("grant_type", "password"),
            ("username", email),
            ("password", "UserPass!2026"),
            ("mfa_code", totpCode));
        Assert.Equal(HttpStatusCode.OK, withMfa.Status);
        Assert.False(string.IsNullOrWhiteSpace(withMfa.Body.GetProperty("access_token").GetString()));
    }

    [Fact]
    public async Task OpenIddict_WhenRecoveryUsed_ExistingRecoveryFlowRemainsAuthoritative()
    {
        var email = $"oidc-recovery-{Guid.NewGuid():N}@example.test";
        await _fx.CreateDemoTenantUserTokenAsync(email);
        var since = DateTime.UtcNow.AddSeconds(-2);
        var request = await _fx.PostJsonAsync("/api/v1/auth/recovery/request", new { email });
        Assert.False(string.IsNullOrWhiteSpace(request.GetProperty("message").GetString()));
        var captured = await _fx.WaitForCapturedAfterAsync(email, since, "Password recovery token");
        var token = ApiTestFixture.ExtractToken(captured.Text);
        var confirm = await _fx.PostJsonAsync("/api/v1/auth/recovery/confirm", new { token, newPassword = "OidcRecovered!2026" });
        Assert.True(confirm.GetProperty("confirmed").GetBoolean());
        var login = await PostFormAsync("/connect/token",
            ("grant_type", "password"),
            ("username", email),
            ("password", "OidcRecovered!2026"));
        Assert.Equal(HttpStatusCode.OK, login.Status);
        Assert.False(string.IsNullOrWhiteSpace(login.Body.GetProperty("access_token").GetString()));
    }
}
