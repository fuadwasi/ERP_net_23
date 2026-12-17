using System.Text.Json;
using Erp.Application;
using OpenIddict.Abstractions;
using Volo.Abp.Users;

namespace Erp.Api;

/// <summary>
/// OpenIddict-compatible authentication adapter for the ERP identity services.
/// It exposes the standard discovery, token, revocation and userinfo endpoints
/// while delegating all credential, MFA, recovery, session and token lifecycle
/// behavior to the existing AuthService. This keeps the custom two-step MFA,
/// refresh-token reuse detection, session revocation and fail-closed test-code
/// policy authoritative until the full ABP Identity/OpenIddict store migration
/// replaces the /api/v1 auth facade.
/// </summary>
public static class EndpointsOpenIddict
{
    public static void MapOpenIddict(this WebApplication app)
    {
        app.MapGet("/.well-known/openid-configuration", (HttpContext ctx) =>
        {
            var issuer = Issuer(ctx);
            return Results.Ok(new
            {
                issuer,
                token_endpoint = $"{issuer}/connect/token",
                revocation_endpoint = $"{issuer}/connect/revocation",
                userinfo_endpoint = $"{issuer}/connect/userinfo",
                grant_types_supported = new[]
                {
                    OpenIddictConstants.GrantTypes.Password,
                    OpenIddictConstants.GrantTypes.RefreshToken
                },
                response_types_supported = Array.Empty<string>(),
                token_endpoint_auth_methods_supported = new[] { "none", "client_secret_post" },
                scopes_supported = new[]
                {
                    OpenIddictConstants.Scopes.OpenId,
                    OpenIddictConstants.Scopes.Profile,
                    OpenIddictConstants.Scopes.Email
                },
                subject_types_supported = new[] { "public" },
                claims_supported = new[]
                {
                    OpenIddictConstants.Claims.Subject,
                    OpenIddictConstants.Claims.Email,
                    OpenIddictConstants.Claims.Name,
                    "tenant_id"
                }
            });
        });

        app.MapPost("/connect/token", async (HttpContext ctx, AuthService svc, CancellationToken ct) =>
        {
            var parameters = await ReadParametersAsync(ctx, ct);
            var grantType = Get(parameters, OpenIddictConstants.Parameters.GrantType);
            try
            {
                if (string.Equals(grantType, OpenIddictConstants.GrantTypes.Password, StringComparison.OrdinalIgnoreCase))
                {
                    var username = Get(parameters, OpenIddictConstants.Parameters.Username)
                        ?? Get(parameters, "email")
                        ?? Get(parameters, "identifier")
                        ?? string.Empty;
                    var password = Get(parameters, OpenIddictConstants.Parameters.Password) ?? string.Empty;
                    var mfaCode = Get(parameters, "mfa_code") ?? Get(parameters, "mfaCode");
                    var tenantRaw = Get(parameters, "tenant_id") ?? Get(parameters, "tenantId");
                    Guid? tenantId = Guid.TryParse(tenantRaw, out var parsedTenant) ? parsedTenant : null;
                    var tokens = await svc.LoginAsync(username, password, mfaCode, tenantId, ct);
                    return Results.Ok(TokenResponse(tokens));
                }

                if (string.Equals(grantType, OpenIddictConstants.GrantTypes.RefreshToken, StringComparison.OrdinalIgnoreCase))
                {
                    var refreshToken = Get(parameters, OpenIddictConstants.Parameters.RefreshToken)
                        ?? Get(parameters, "refreshToken")
                        ?? string.Empty;
                    var tokens = await svc.RefreshAsync(refreshToken, ct);
                    return Results.Ok(TokenResponse(tokens));
                }

                return OAuthError(OpenIddictConstants.Errors.UnsupportedGrantType, "Unsupported grant type.");
            }
            catch (ErpException ex)
            {
                return OAuthError(ex);
            }
        });

        app.MapPost("/connect/revocation", async (HttpContext ctx, AuthService svc, CancellationToken ct) =>
        {
            var parameters = await ReadParametersAsync(ctx, ct);
            var token = Get(parameters, OpenIddictConstants.Parameters.Token);
            if (string.IsNullOrWhiteSpace(token))
            {
                return OAuthError(OpenIddictConstants.Errors.InvalidRequest, "token is required.");
            }
            await svc.RevokeByRefreshTokenAsync(token, ct);
            return Results.Ok(new { revoked = true });
        });

        app.MapGet("/connect/userinfo", async (HttpContext ctx, ICurrentUser currentUser, ITenantContext tc) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(new Dictionary<string, object?>
            {
                [OpenIddictConstants.Claims.Subject] = currentUser.Id?.ToString(),
                [OpenIddictConstants.Claims.Email] = currentUser.Email,
                [OpenIddictConstants.Claims.Name] = currentUser.Name,
                ["tenant_id"] = tc.TenantId?.ToString(),
                ["membership_id"] = tc.MembershipId?.ToString(),
                ["platform_admin"] = tc.IsPlatformAdmin
            });
        });
    }

    private static object TokenResponse(AuthTokens tokens)
    {
        var expiresIn = Math.Max(1, (int)Math.Ceiling((tokens.AccessExpiresAtUtc - DateTime.UtcNow).TotalSeconds));
        return new
        {
            access_token = tokens.AccessToken,
            token_type = "Bearer",
            expires_in = expiresIn,
            refresh_token = tokens.RefreshToken,
            scope = "openid profile email",
            tenant_id = tokens.TenantId,
            membership_id = tokens.MembershipId,
            session_id = tokens.SessionId,
            access_expires_at_utc = tokens.AccessExpiresAtUtc,
            refresh_expires_at_utc = tokens.RefreshExpiresAtUtc
        };
    }

    private static IResult OAuthError(ErpException ex)
    {
        var error = ex.Code switch
        {
            ErrorCodes.MfaRequired => "mfa_required",
            ErrorCodes.AccountLocked => OpenIddictConstants.Errors.InvalidGrant,
            ErrorCodes.Unauthenticated => OpenIddictConstants.Errors.InvalidGrant,
            ErrorCodes.ValidationFailed => OpenIddictConstants.Errors.InvalidRequest,
            ErrorCodes.Forbidden => OpenIddictConstants.Errors.InvalidGrant,
            _ => OpenIddictConstants.Errors.InvalidRequest
        };
        var status = ex.StatusCode == 429 ? 429 : 400;
        return Results.Json(new
        {
            error,
            error_description = ex.Message,
            code = ex.Code
        }, statusCode: status);
    }

    private static IResult OAuthError(string error, string description) =>
        Results.Json(new { error, error_description = description }, statusCode: 400);

    private static async Task<Dictionary<string, string>> ReadParametersAsync(HttpContext ctx, CancellationToken ct)
    {
        if (ctx.Request.HasFormContentType)
        {
            var form = await ctx.Request.ReadFormAsync(ct);
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in form)
            {
                result[pair.Key] = pair.Value.ToString();
            }
            return result;
        }

        if (ctx.Request.ContentLength is > 0)
        {
            try
            {
                using var document = await JsonDocument.ParseAsync(ctx.Request.Body, cancellationToken: ct);
                if (document.RootElement.ValueKind == JsonValueKind.Object)
                {
                    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var property in document.RootElement.EnumerateObject())
                    {
                        result[property.Name] = property.Value.ValueKind switch
                        {
                            JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                            JsonValueKind.Null => string.Empty,
                            _ => property.Value.GetRawText()
                        };
                    }
                    return result;
                }
            }
            catch (JsonException)
            {
                // Fall through to an empty parameter set and a protocol error.
            }
        }

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    private static string? Get(Dictionary<string, string> parameters, string name)
        => parameters.TryGetValue(name, out var value) && !string.IsNullOrEmpty(value) ? value : null;

    private static string Issuer(HttpContext ctx)
    {
        var scheme = ctx.Request.Headers["X-Forwarded-Proto"].FirstOrDefault() ?? ctx.Request.Scheme;
        var host = ctx.Request.Headers["X-Forwarded-Host"].FirstOrDefault() ?? ctx.Request.Host.Value;
        return $"{scheme}://{host}".TrimEnd('/');
    }
}
