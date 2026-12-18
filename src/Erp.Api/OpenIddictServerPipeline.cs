using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Erp.Api;

/// <summary>
/// Wires the OpenIddict server middleware pipeline for discovery, token and
/// revocation endpoints while keeping the ERP AuthService authoritative for
/// credentials, MFA, refresh rotation/reuse revocation and session lifecycle.
/// Custom tokens issued by AuthService are passed through OpenIddict's sign-in
/// response pipeline instead of duplicating session state.
/// </summary>
public static class OpenIddictServerPipeline
{
    private const string TokensItemKey = "erp.openiddict.tokens";

    public static IServiceCollection AddErpOpenIddictServer(this IServiceCollection services, IConfiguration configuration)
    {
        var issuer = configuration["OpenIddict:Issuer"];
        if (string.IsNullOrWhiteSpace(issuer)) issuer = "https://erp.radiowavehub.com";

        services.AddOpenIddict()
            .AddServer(options =>
            {
                options.SetIssuer(issuer);
                options.SetConfigurationEndpointUris("/.well-known/openid-configuration");
                options.SetTokenEndpointUris("/connect/token");
                options.AcceptAnonymousClients();
                options.AllowPasswordFlow();
                options.AllowRefreshTokenFlow();
                options.DisableAccessTokenEncryption();
                options.DisableTokenStorage();
                options.DisableAuthorizationStorage();
                options.AddEphemeralSigningKey();
                options.AddEphemeralEncryptionKey();
                options.RegisterScopes(
                    OpenIddictConstants.Scopes.OpenId,
                    OpenIddictConstants.Scopes.Profile,
                    OpenIddictConstants.Scopes.Email);
                options.RegisterClaims(
                    OpenIddictConstants.Claims.Email,
                    OpenIddictConstants.Claims.Name,
                    "tenant_id",
                    "membership_id",
                    "platform_admin");
                options.SetAccessTokenLifetime(TimeSpan.FromMinutes(15));
                options.SetRefreshTokenLifetime(TimeSpan.FromDays(7));
                options.EnableDegradedMode();
                options.UseAspNetCore().DisableTransportSecurityRequirement();

                options.AddEventHandler<HandleConfigurationRequestContext>(builder =>
                    builder.UseInlineHandler(context =>
                    {
                        var baseUri = issuer.TrimEnd('/');
                        context.UserInfoEndpoint = new Uri(baseUri + "/connect/userinfo");
                        context.RevocationEndpoint = new Uri(baseUri + "/connect/revocation");
                        return default;
                    }));

                options.RemoveEventHandler(OpenIddict.Server.OpenIddictServerHandlers.Exchange.ValidateTokenRequest.Descriptor);
                options.RemoveEventHandler(OpenIddict.Server.OpenIddictServerHandlers.Exchange.AttachPrincipal.Descriptor);
                options.RemoveEventHandler(OpenIddict.Server.OpenIddictServerHandlers.RestoreInternalClaims.Descriptor);
                options.AddEventHandler<ValidateTokenRequestContext>(builder =>
                    builder.UseInlineHandler(_ => default));

                options.AddEventHandler<HandleTokenRequestContext>(builder =>
                    builder.UseInlineHandler(HandleTokenRequestAsync).SetOrder(-1000));
                options.AddEventHandler<ProcessSignInContext>(builder =>
                    builder.UseInlineHandler(ApplyCustomTokens));
                options.AddEventHandler<ApplyTokenResponseContext>(builder =>
                    builder.UseInlineHandler(AppendCompatibilityFields));
            });

        return services;
    }

    private static HttpContext? GetHttpContext(OpenIddictServerTransaction transaction)
        => OpenIddictServerAspNetCoreHelpers.GetHttpRequest(transaction)?.HttpContext;

    private static string? Parameter(OpenIddictRequest request, string name)
    {
        var value = request.GetParameter(name);
        var text = value?.ToString();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static async ValueTask HandleTokenRequestAsync(HandleTokenRequestContext context)
    {
        var httpContext = GetHttpContext(context.Transaction);
        if (httpContext is null) return;

        PrepareAnonymousAuthContext(httpContext);
        var request = context.Request;
        var grantType = request.GrantType ?? string.Empty;
        var authService = httpContext.RequestServices.GetRequiredService<AuthService>();

        try
        {
            AuthTokens tokens;
            if (string.Equals(grantType, OpenIddictConstants.GrantTypes.Password, StringComparison.OrdinalIgnoreCase))
            {
                var username = request.Username ?? Parameter(request, "email") ?? Parameter(request, "identifier") ?? string.Empty;
                var password = request.Password ?? string.Empty;
                var mfaCode = Parameter(request, "mfa_code") ?? Parameter(request, "mfaCode");
                var tenantRaw = Parameter(request, "tenant_id") ?? Parameter(request, "tenantId");
                Guid? tenantId = Guid.TryParse(tenantRaw, out var parsedTenant) ? parsedTenant : null;
                var rememberRaw = Parameter(request, "remember_me") ?? Parameter(request, "rememberMe");
                var rememberMe = rememberRaw is "true" or "1" or "on" or "yes" or "True";
                tokens = await authService.LoginAsync(username, password, mfaCode, tenantId, rememberMe, context.CancellationToken);
            }
            else if (string.Equals(grantType, OpenIddictConstants.GrantTypes.RefreshToken, StringComparison.OrdinalIgnoreCase))
            {
                var refreshToken = request.RefreshToken ?? Parameter(request, "refreshToken") ?? string.Empty;
                tokens = await authService.RefreshAsync(refreshToken, context.CancellationToken);
            }
            else
            {
                await WriteJsonAsync(httpContext, 400, new
                {
                    error = OpenIddictConstants.Errors.UnsupportedGrantType,
                    error_description = "Unsupported grant type.",
                    code = OpenIddictConstants.Errors.UnsupportedGrantType,
                    message = "Unsupported grant type."
                });
                context.HandleRequest();
                return;
            }

            httpContext.Items[TokensItemKey] = tokens;
            var principal = CreatePrincipal(tokens);
            if (string.Equals(grantType, OpenIddictConstants.GrantTypes.RefreshToken, StringComparison.OrdinalIgnoreCase))
                context.RefreshTokenPrincipal = principal;
            context.SignIn(principal);
        }
        catch (ErpException ex)
        {
            await WriteErpOAuthErrorAsync(httpContext, ex);
            context.HandleRequest();
        }
    }

    private static ValueTask ApplyCustomTokens(ProcessSignInContext context)
    {
        var httpContext = GetHttpContext(context.Transaction);
        if (httpContext?.Items.TryGetValue(TokensItemKey, out var value) == true && value is AuthTokens tokens)
        {
            context.AccessToken = tokens.AccessToken;
            context.RefreshToken = tokens.RefreshToken;
            context.GenerateAccessToken = false;
            context.GenerateRefreshToken = false;
            context.GenerateIdentityToken = false;
            context.IncludeAccessToken = true;
            context.IncludeRefreshToken = true;
        }
        return default;
    }

    private static ValueTask AppendCompatibilityFields(ApplyTokenResponseContext context)
    {
        var httpContext = GetHttpContext(context.Transaction);
        if (context.Response is null || context.Error is not null) return default;
        if (httpContext?.Items.TryGetValue(TokensItemKey, out var value) != true || value is not AuthTokens tokens)
            return default;

        var expiresIn = Math.Max(1, (int)Math.Ceiling((tokens.AccessExpiresAtUtc - DateTime.UtcNow).TotalSeconds));
        context.Response.ExpiresIn = expiresIn;
        context.Response.TokenType = "Bearer";
        context.Response.Scope = "openid profile email";
        context.Response.SetParameter("tenant_id", tokens.TenantId?.ToString());
        context.Response.SetParameter("membership_id", tokens.MembershipId?.ToString());
        context.Response.SetParameter("session_id", tokens.SessionId.ToString());
        context.Response.SetParameter("access_expires_at_utc", tokens.AccessExpiresAtUtc.ToString("O"));
        context.Response.SetParameter("refresh_expires_at_utc", tokens.RefreshExpiresAtUtc.ToString("O"));
        // Compatibility fields retained for the Angular client and API tests.
        context.Response.SetParameter("accessToken", tokens.AccessToken);
        context.Response.SetParameter("refreshToken", tokens.RefreshToken);
        context.Response.SetParameter("accessExpiresAtUtc", tokens.AccessExpiresAtUtc.ToString("O"));
        context.Response.SetParameter("refreshExpiresAtUtc", tokens.RefreshExpiresAtUtc.ToString("O"));
        context.Response.SetParameter("tenantId", tokens.TenantId?.ToString());
        context.Response.SetParameter("membershipId", tokens.MembershipId?.ToString());
        context.Response.SetParameter("sessionId", tokens.SessionId.ToString());
        context.Response.SetParameter("user", JsonSerializer.SerializeToElement(SafeUser(tokens.User), JsonSerializerOptions.Web));
        return default;
    }

    private static void PrepareAnonymousAuthContext(HttpContext httpContext)
    {
        var tc = httpContext.RequestServices.GetRequiredService<ITenantContext>();
        tc.IsGlobalAccess = true;
        if (string.IsNullOrWhiteSpace(tc.CorrelationId))
            tc.CorrelationId = httpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        tc.IpAddress ??= httpContext.Connection.RemoteIpAddress?.ToString();
    }

    private static ClaimsPrincipal CreatePrincipal(AuthTokens tokens)
    {
        var identity = new ClaimsIdentity(OpenIddictConstants.Schemes.Bearer);
        identity.AddClaim(new Claim(OpenIddictConstants.Claims.Subject, tokens.User.Id.ToString()));
        identity.AddClaim(new Claim(OpenIddictConstants.Claims.Email, tokens.User.Email));
        identity.AddClaim(new Claim(OpenIddictConstants.Claims.Name, tokens.User.DisplayName));
        if (tokens.TenantId.HasValue)
            identity.AddClaim(new Claim("tenant_id", tokens.TenantId.Value.ToString()));
        if (tokens.MembershipId.HasValue)
            identity.AddClaim(new Claim("membership_id", tokens.MembershipId.Value.ToString()));
        identity.AddClaim(new Claim("session_id", tokens.SessionId.ToString()));
        identity.AddClaim(new Claim("platform_admin", tokens.User.IsPlatformAdmin ? "true" : "false"));
        identity.AddClaim(new Claim("preferred_language", tokens.User.PreferredLanguage));
        identity.AddClaim(new Claim("security_stamp", tokens.User.SecurityStamp));
        return new ClaimsPrincipal(identity);
    }

    private static async Task WriteErpOAuthErrorAsync(HttpContext httpContext, ErpException ex)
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
                var localization = httpContext.RequestServices.GetService<ILocalizationService>();
                var tc = httpContext.RequestServices.GetService<ITenantContext>();
                if (localization is not null)
                {
                    var resolved = await localization.ResolveLocaleAsync(
                        tc?.TenantId,
                        tc?.UserId,
                        httpContext.Request.Headers["X-Locale"].ToString(),
                        httpContext.Request.Headers["Accept-Language"].ToString(),
                        CancellationToken.None);
                    message = await localization.GetMessageAsync(tc?.TenantId, ex.Code, resolved, null, null, CancellationToken.None);
                }
            }
            catch
            {
                message = ex.Message;
            }
        }

        var status = ex.StatusCode is 423 or 429 ? ex.StatusCode : 400;
        await WriteJsonAsync(httpContext, status, new
        {
            error,
            error_description = message,
            code = ex.Code,
            message
        });
    }

    private static async Task WriteJsonAsync(HttpContext httpContext, int statusCode, object payload)
    {
        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/json; charset=utf-8";
        await httpContext.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonSerializerOptions.Web));
    }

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
}

/// <summary>
/// Normalizes JSON OAuth token/revocation requests into the form-urlencoded
/// shape expected by the OpenIddict server middleware, preserving the ERP
/// client's existing JSON payload aliases (identifier, mfaCode, tenantId,
/// refreshToken and implicit grant_type inference).
/// </summary>
public sealed class OAuthRequestNormalizationMiddleware
{
    private readonly RequestDelegate _next;

    public OAuthRequestNormalizationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLowerInvariant();
        if (HttpMethods.IsPost(context.Request.Method)
            && (path is "/connect/token" or "/connect/revocation")
            && context.Request.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true)
        {
            using var buffer = new MemoryStream();
            await context.Request.Body.CopyToAsync(buffer, context.RequestAborted);
            var raw = buffer.ToArray();
            if (raw.Length > 0)
            {
                try
                {
                    using var document = JsonDocument.Parse(raw);
                    if (document.RootElement.ValueKind == JsonValueKind.Object)
                    {
                        var parameters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var property in document.RootElement.EnumerateObject())
                        {
                            parameters[property.Name] = property.Value.ValueKind switch
                            {
                                JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                                JsonValueKind.Null => string.Empty,
                                _ => property.Value.GetRawText()
                            };
                        }
                        NormalizeAliases(parameters);
                        var form = new FormUrlEncodedContent(parameters.Select(pair => new KeyValuePair<string, string>(pair.Key, pair.Value)));
                        var bytes = await form.ReadAsByteArrayAsync(context.RequestAborted);
                        context.Request.Body = new MemoryStream(bytes);
                        context.Request.ContentType = "application/x-www-form-urlencoded";
                        context.Request.ContentLength = bytes.Length;
                    }
                    else
                    {
                        context.Request.Body = new MemoryStream(raw);
                    }
                }
                catch (JsonException)
                {
                    context.Request.Body = new MemoryStream(raw);
                }
            }
            else
            {
                context.Request.Body = new MemoryStream();
            }
        }

        await _next(context);
    }

    private static void NormalizeAliases(Dictionary<string, string> parameters)
    {
        if (!parameters.ContainsKey("username"))
        {
            if (parameters.TryGetValue("identifier", out var identifier) && !string.IsNullOrWhiteSpace(identifier))
                parameters["username"] = identifier;
            else if (parameters.TryGetValue("email", out var email) && !string.IsNullOrWhiteSpace(email))
                parameters["username"] = email;
        }
        if (!parameters.ContainsKey("mfa_code") && parameters.TryGetValue("mfaCode", out var mfaCode))
            parameters["mfa_code"] = mfaCode;
        if (!parameters.ContainsKey("tenant_id") && parameters.TryGetValue("tenantId", out var tenantId))
            parameters["tenant_id"] = tenantId;
        if (!parameters.ContainsKey("refresh_token") && parameters.TryGetValue("refreshToken", out var refreshToken))
            parameters["refresh_token"] = refreshToken;
        if (!parameters.ContainsKey("remember_me") && parameters.TryGetValue("rememberMe", out var rememberMe))
            parameters["remember_me"] = rememberMe;

        if (!parameters.TryGetValue("grant_type", out var grantType) || string.IsNullOrWhiteSpace(grantType))
        {
            if (!string.IsNullOrWhiteSpace(parameters.GetValueOrDefault("username")) && parameters.ContainsKey("password"))
                parameters["grant_type"] = OpenIddictConstants.GrantTypes.Password;
            else if (!string.IsNullOrWhiteSpace(parameters.GetValueOrDefault("refresh_token")))
                parameters["grant_type"] = OpenIddictConstants.GrantTypes.RefreshToken;
        }
    }
}
