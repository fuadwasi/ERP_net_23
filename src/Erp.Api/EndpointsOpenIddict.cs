using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using OpenIddict.Abstractions;
using Volo.Abp.Users;

namespace Erp.Api;

/// <summary>
/// OpenIddict-compatible authentication endpoints for the ERP identity services.
/// It exposes discovery, token, revocation, userinfo and the ERP account/MFA/
/// session extension endpoints under /connect while delegating all credential,
/// MFA, recovery, session and token lifecycle behavior to AuthService.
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
            var username = Get(parameters, OpenIddictConstants.Parameters.Username)
                ?? Get(parameters, "email")
                ?? Get(parameters, "identifier");
            var password = Get(parameters, OpenIddictConstants.Parameters.Password);
            var refreshToken = Get(parameters, OpenIddictConstants.Parameters.RefreshToken)
                ?? Get(parameters, "refreshToken");

            // Allow JSON clients that omit grant_type to use the standard password
            // or refresh_token flow without needing a legacy /api/v1/auth route.
            if (string.IsNullOrWhiteSpace(grantType))
            {
                if (!string.IsNullOrWhiteSpace(username) && password is not null)
                    grantType = OpenIddictConstants.GrantTypes.Password;
                else if (!string.IsNullOrWhiteSpace(refreshToken))
                    grantType = OpenIddictConstants.GrantTypes.RefreshToken;
            }

            try
            {
                if (string.Equals(grantType, OpenIddictConstants.GrantTypes.Password, StringComparison.OrdinalIgnoreCase))
                {
                    var mfaCode = Get(parameters, "mfa_code") ?? Get(parameters, "mfaCode");
                    var tenantRaw = Get(parameters, "tenant_id") ?? Get(parameters, "tenantId");
                    Guid? tenantId = Guid.TryParse(tenantRaw, out var parsedTenant) ? parsedTenant : null;
                    var tokens = await svc.LoginAsync(username ?? string.Empty, password ?? string.Empty, mfaCode, tenantId, ct);
                    return Results.Ok(TokenResponse(tokens));
                }

                if (string.Equals(grantType, OpenIddictConstants.GrantTypes.RefreshToken, StringComparison.OrdinalIgnoreCase))
                {
                    var tokens = await svc.RefreshAsync(refreshToken ?? string.Empty, ct);
                    return Results.Ok(TokenResponse(tokens));
                }

                return OAuthError(OpenIddictConstants.Errors.UnsupportedGrantType, "Unsupported grant type.");
            }
            catch (ErpException ex)
            {
                return await OAuthErrorAsync(ctx, ex);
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

        app.MapPost("/connect/logout", async (HttpContext ctx, AuthService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            await svc.LogoutAsync(tc.UserId!.Value, tc.SessionId, ct);
            return Results.Ok(new { loggedOut = true });
        });

        app.MapGet("/connect/memberships", async (HttpContext ctx, AuthService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.ListMembershipsAsync(tc.UserId!.Value, ct));
        });

        app.MapPost("/connect/session/tenant", async (SelectTenantRequest req, HttpContext ctx, AuthService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var result = await svc.SelectTenantAsync(tc.UserId!.Value, tc.SessionId, req.TenantId, ct);
            return Results.Ok(SafeTokens(result));
        });

        app.MapPost("/connect/mfa/enroll", async (HttpContext ctx, AuthService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(await svc.EnrollMfaAsync(tc.UserId!.Value, ct));
        });

        app.MapPost("/connect/mfa/verify", async (MfaVerifyRequest req, HttpContext ctx, AuthService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            return Results.Ok(new { verified = await svc.VerifyMfaAsync(tc.UserId!.Value, req.Code, ct) });
        });

        app.MapPost("/connect/recovery/request", async (RecoveryRequestDto req, AuthService svc, HttpContext ctx, CancellationToken ct) =>
        {
            await svc.RecoveryRequestAsync(req.Email, ct);
            var locale = await ctx.ResolveLocaleAsync(null, null, ct);
            var localization = ctx.RequestServices.GetRequiredService<ILocalizationService>();
            var message = await localization.GetMessageAsync(null, "RECOVERY_QUEUED", locale, null, null, ct);
            return Results.Ok(new { message });
        });

        app.MapPost("/connect/recovery/confirm", async (RecoveryConfirmRequest req, AuthService svc, CancellationToken ct) =>
            Results.Ok(new { confirmed = await svc.RecoveryConfirmAsync(req.Token, req.NewPassword, ct) }));

        app.MapGet("/connect/sessions", async (HttpContext ctx, AuthService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            var sessions = await svc.ListSessionsAsync(tc.UserId!.Value, ct);
            return Results.Ok(sessions.Select(s => new { s.Id, s.TenantId, s.CreatedAtUtc, s.ExpiresAtUtc, s.RevokedAtUtc }));
        });

        app.MapDelete("/connect/sessions/{id:guid}", async (Guid id, HttpContext ctx, AuthService svc, ITenantContext tc, CancellationToken ct) =>
        {
            await ctx.RequireAuthAsync();
            await svc.RevokeSessionAsync(tc.UserId!.Value, id, ct);
            return Results.Ok(new { revoked = true });
        });
    }

    private static object SafeUser(User user) => new
    {
        user.Id,
        user.Email,
        user.EmployeeId,
        user.DisplayName,
        user.PreferredLanguage,
        user.Status,
        user.MfaEnabled,
        user.IsPlatformAdmin
    };

    private static object SafeTokens(AuthTokens t) => new
    {
        accessToken = t.AccessToken,
        refreshToken = t.RefreshToken,
        accessExpiresAtUtc = t.AccessExpiresAtUtc,
        refreshExpiresAtUtc = t.RefreshExpiresAtUtc,
        user = SafeUser(t.User),
        tenantId = t.TenantId,
        membershipId = t.MembershipId,
        sessionId = t.SessionId
    };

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
            refresh_expires_at_utc = tokens.RefreshExpiresAtUtc,
            // Compatibility fields retained for the Angular client and API tests
            // while the protocol fields above remain the OpenIddict contract.
            accessToken = tokens.AccessToken,
            refreshToken = tokens.RefreshToken,
            accessExpiresAtUtc = tokens.AccessExpiresAtUtc,
            refreshExpiresAtUtc = tokens.RefreshExpiresAtUtc,
            user = SafeUser(tokens.User),
            tenantId = tokens.TenantId,
            membershipId = tokens.MembershipId,
            sessionId = tokens.SessionId
        };
    }

    private static IResult OAuthError(string error, string description) =>
        Results.Json(new { error, error_description = description }, statusCode: 400);

    private static async Task<IResult> OAuthErrorAsync(HttpContext ctx, ErpException ex)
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
        var message = ex.Message;
        if (!ex.PreserveMessage)
        {
            try
            {
                var localization = ctx.RequestServices.GetService<ILocalizationService>();
                var tc = ctx.RequestServices.GetService<ITenantContext>();
                if (localization is not null)
                {
                    var resolved = await localization.ResolveLocaleAsync(tc?.TenantId, tc?.UserId,
                        ctx.Request.Headers["X-Locale"].ToString(), ctx.Request.Headers["Accept-Language"].ToString(), CancellationToken.None);
                    message = await localization.GetMessageAsync(tc?.TenantId, ex.Code, resolved, null, null, CancellationToken.None);
                }
            }
            catch
            {
                message = ex.Message;
            }
        }
        var status = ex.StatusCode is 423 or 429 ? ex.StatusCode : 400;
        return Results.Json(new
        {
            error,
            error_description = message,
            code = ex.Code,
            message
        }, statusCode: status);
    }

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
