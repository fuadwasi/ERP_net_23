using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using OpenIddict.Abstractions;
using Volo.Abp.Users;

namespace Erp.Api;

/// <summary>
/// ERP account/MFA/session extension endpoints under /connect. Protocol
/// discovery and token endpoints are served by the OpenIddict server middleware
/// pipeline configured in <see cref="OpenIddictServerPipeline"/>; revocation
/// delegates to AuthService and this class keeps the ERP-specific endpoints.
/// </summary>
public static class EndpointsOpenIddict
{
    public static void MapOpenIddict(this WebApplication app)
    {
        app.MapPost("/connect/revocation", async (HttpContext ctx, AuthService svc, CancellationToken ct) =>
        {
            var parameters = await ReadParametersAsync(ctx, ct);
            var token = Get(parameters, OpenIddictConstants.Parameters.Token);
            if (string.IsNullOrWhiteSpace(token))
            {
                return Results.Json(new
                {
                    error = OpenIddictConstants.Errors.InvalidRequest,
                    error_description = "token is required."
                }, statusCode: 400);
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

    private static async Task<Dictionary<string, string>> ReadParametersAsync(HttpContext ctx, CancellationToken ct)
    {
        if (ctx.Request.HasFormContentType)
        {
            var form = await ctx.Request.ReadFormAsync(ct);
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in form) result[pair.Key] = pair.Value.ToString();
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
            catch (JsonException) { }
        }
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    private static string? Get(Dictionary<string, string> parameters, string name)
        => parameters.TryGetValue(name, out var value) && !string.IsNullOrEmpty(value) ? value : null;

    private static object SafeUser(User user) => new
    {
        user.Id,
        user.Email,
        user.EmployeeId,
        user.PhoneNumber,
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
}
