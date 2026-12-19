using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace Erp.Api;

public static class JwtKeyProvider
{
    public static SymmetricSecurityKey GetKey(IConfiguration configuration)
    {
        var raw = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException("Jwt:SigningKey must be configured. Legacy signing-key keys are not supported.");
        var bytes = Encoding.UTF8.GetBytes(raw);
        if (bytes.Length < 32) bytes = SHA256.HashData(bytes);
        return new SymmetricSecurityKey(bytes);
    }
}

public sealed class JwtTokenService : ITokenService
{
    private readonly IConfiguration _configuration;
    public JwtTokenService(IConfiguration configuration) { _configuration = configuration; }

    public string GenerateAccessToken(User user, Guid? tenantId, Guid? membershipId, Guid? sessionId, bool isPlatformAdmin, Guid? supportGrantId, DateTime expiresAtUtc)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new("display_name", user.DisplayName),
            new("preferred_language", user.PreferredLanguage),
            new("platform_admin", isPlatformAdmin ? "true" : "false"),
            new("security_stamp", user.SecurityStamp)
        };
        if (tenantId.HasValue) claims.Add(new Claim("tenant_id", tenantId.Value.ToString()));
        if (membershipId.HasValue) claims.Add(new Claim("membership_id", membershipId.Value.ToString()));
        if (sessionId.HasValue) claims.Add(new Claim("session_id", sessionId.Value.ToString()));
        if (supportGrantId.HasValue) claims.Add(new Claim("support_grant_id", supportGrantId.Value.ToString()));
        var creds = new SigningCredentials(JwtKeyProvider.GetKey(_configuration), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(issuer: "ERP_net_23", audience: "ERP_net_23", claims: claims, notBefore: DateTime.UtcNow.AddSeconds(-5), expires: expiresAtUtc, signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateOpaqueToken(int bytes = 32)
    {
        var data = RandomNumberGenerator.GetBytes(bytes);
        return Convert.ToBase64String(data).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    public string Sha256(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value ?? string.Empty));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();
}

public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    public SecurityHeadersMiddleware(RequestDelegate next) { _next = next; }
    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; script-src 'self'";
        context.Response.Headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        await _next(context);
    }
}

public sealed class RequestObservabilityMiddleware
{
    private readonly RequestDelegate _next;
    public RequestObservabilityMiddleware(RequestDelegate next) { _next = next; }
    public async Task InvokeAsync(HttpContext context, ApiMetrics metrics)
    {
        var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId)) correlationId = Guid.NewGuid().ToString("N");
        context.Items["CorrelationId"] = correlationId;
        context.Response.Headers["X-Correlation-Id"] = correlationId;
        if (context.Request.ContentLength is > 0 and < 1_500_000 && context.Request.Method is "POST" or "PUT" or "PATCH")
        {
            context.Request.EnableBuffering();
            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
            context.Items["RawBody"] = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;
        }
        var tc = context.RequestServices.GetRequiredService<ITenantContext>();
        tc.CorrelationId = correlationId;
        tc.IpAddress = context.Connection.RemoteIpAddress?.ToString();
        context.Response.OnStarting(async () =>
        {
            var resolved = "en";
            try
            {
                var localization = context.RequestServices.GetService<ILocalizationService>();
                var tenantContext = context.RequestServices.GetService<ITenantContext>();
                if (localization is not null)
                {
                    resolved = await localization.ResolveLocaleAsync(tenantContext?.TenantId, tenantContext?.UserId,
                        context.Request.Headers["X-Locale"].ToString(), context.Request.Headers["Accept-Language"].ToString(), CancellationToken.None);
                }
            }
            catch { resolved = "en"; }
            context.Response.Headers["X-Resolved-Locale"] = resolved;
        });
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            sw.Stop();
            metrics.Increment("requests.total");
            metrics.Increment($"requests.{context.Request.Method}");
            metrics.Increment($"status.{context.Response.StatusCode}");
            metrics.Increment("duration.ms", sw.ElapsedMilliseconds);
        }
    }
}

public sealed class ApiExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiExceptionMiddleware> _logger;
    public ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger) { _next = next; _logger = logger; }

    public async Task InvokeAsync(HttpContext context)
    {
        try { await _next(context); }
        catch (ErpException ex)
        {
            await TryLogEventAsync(context, ex.StatusCode >= 500 ? "Error" : "Warning", "ApiExceptionMiddleware", ex.Code, ex.Message, new { ex.StatusCode, ex.Code, ex.PreserveMessage });
            await WriteErrorAsync(context, ex.StatusCode, ex.Code, ex.Message, ex.Details, ex.PreserveMessage);
        }
        catch (UnauthorizedAccessException)
        {
            await WriteErrorAsync(context, 401, ErrorCodes.Unauthenticated, "Authentication is required.", null);
        }
        catch (BadHttpRequestException ex)
        {
            await WriteErrorAsync(context, ex.StatusCode >= 400 && ex.StatusCode < 600 ? ex.StatusCode : 400, "BAD_REQUEST", "Malformed request payload.", null);
        }
        catch (System.Text.Json.JsonException)
        {
            await WriteErrorAsync(context, 400, "BAD_REQUEST", "Malformed JSON payload.", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled API error. CorrelationId={CorrelationId}", context.Items["CorrelationId"]);
            await TryLogEventAsync(context, "Error", "ApiExceptionMiddleware", "INTERNAL_ERROR", ex.Message, new { ex.GetType().Name, correlationId = context.Items["CorrelationId"] });
            await WriteErrorAsync(context, 500, "INTERNAL_ERROR", "An unexpected error occurred.", null);
        }
    }

    private static async Task TryLogEventAsync(HttpContext context, string severity, string source, string eventType, string message, object? details)
    {
        try
        {
            var tc = context.RequestServices.GetService<ITenantContext>();
            var repo = context.RequestServices.GetService<IEventLogRepository>();
            var uow = context.RequestServices.GetService<IUnitOfWork>();
            if (repo is null || uow is null) return;
            var log = new EventLog
            {
                TenantId = tc?.TenantId,
                Severity = severity,
                Source = source,
                EventType = eventType.Length > 128 ? eventType[..128] : eventType,
                Message = message.Length > 1024 ? message[..1024] : message,
                DetailsJson = JsonSerializer.Serialize(details ?? new { }),
                CorrelationId = context.Items["CorrelationId"]?.ToString(),
                UserId = tc?.UserId,
                IpAddress = tc?.IpAddress,
                OccurredAtUtc = DateTime.UtcNow
            };
            await repo.AddAsync(log);
            await uow.SaveChangesAsync();
        }
        catch { }
    }

    public static async Task WriteErrorAsync(HttpContext context, int statusCode, string code, string fallback, object? details, bool preserveMessage = false)
    {
        if (context.Response.HasStarted) return;
        var correlationId = context.Items["CorrelationId"]?.ToString() ?? context.TraceIdentifier;
        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers["X-Correlation-Id"] = correlationId;
        context.Response.Headers["Content-Security-Policy"] = "default-src 'self'";
        context.Response.Headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        var localized = fallback;
        try
        {
            var loc = context.RequestServices.GetService<ILocalizationService>();
            var tc = context.RequestServices.GetService<ITenantContext>();
            if (loc is not null && !preserveMessage)
            {
                var explicitLocale = context.Request.Headers["X-Locale"].ToString();
                var acceptLanguage = context.Request.Headers["Accept-Language"].ToString();
                var resolvedLocale = await loc.ResolveLocaleAsync(tc?.TenantId, tc?.UserId, explicitLocale, acceptLanguage, CancellationToken.None);
                localized = await loc.GetMessageAsync(tc?.TenantId, code, resolvedLocale, null, null, CancellationToken.None);
            }
        }
        catch { localized = fallback; }
        var payload = new { code, message = localized, details, correlationId };
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}

public sealed class TenantContextMiddleware
{
    private readonly RequestDelegate _next;
    public TenantContextMiddleware(RequestDelegate next) { _next = next; }
    public async Task InvokeAsync(HttpContext context)
    {
        var tc = context.RequestServices.GetRequiredService<ITenantContext>();
        tc.CorrelationId = context.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        var path = (context.Request.Path.Value ?? string.Empty).ToLowerInvariant();
        var isAuthenticated = context.User.Identity?.IsAuthenticated == true;
        var publicAuthPath = path is "/connect/token" or "/connect/revocation" or "/connect/recovery/request" or "/connect/recovery/confirm" or "/api/app/invitations/accept" or "/api/app/api-clients/authenticate";
        if (!isAuthenticated && publicAuthPath)
        {
            // Anonymous credential/token resolution is explicitly bounded to these public flows and
            // still enforces tenant equality in application queries and audit records.
            tc.IsGlobalAccess = true;
        }
        if (isAuthenticated)
        {
            var userIdRaw = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            Guid? userId = Guid.TryParse(userIdRaw, out var u) ? u : null;
            RoleContextParsing(context, tc, userId);
            if (userId.HasValue)
            {
                var userRepo = context.RequestServices.GetRequiredService<IUserRepository>();
                var user = await userRepo.GetByIdAsync(userId.Value);
                if (user is null || user.Status is Statuses.UserSuspended or Statuses.UserDisabled or Statuses.UserTerminated)
                {
                    await ApiExceptionMiddleware.WriteErrorAsync(context, 401, ErrorCodes.Unauthenticated, "Account is not active.", null);
                    return;
                }
                var stamp = context.User.FindFirstValue("security_stamp");
                if (!string.IsNullOrWhiteSpace(stamp) && !string.Equals(stamp, user.SecurityStamp, StringComparison.Ordinal))
                {
                    await ApiExceptionMiddleware.WriteErrorAsync(context, 401, ErrorCodes.Unauthenticated, "Session is no longer valid.", null);
                    return;
                }
                if (tc.SessionId.HasValue)
                {
                    var sessions = context.RequestServices.GetRequiredService<IUserSessionRepository>();
                    var session = await sessions.GetByIdAsync(tc.SessionId.Value);
                    if (session is null || session.RevokedAtUtc.HasValue || session.ExpiresAtUtc <= DateTime.UtcNow || session.UserId != user.Id)
                    {
                        await ApiExceptionMiddleware.WriteErrorAsync(context, 401, ErrorCodes.Unauthenticated, "Session is no longer valid.", null);
                        return;
                    }
                }
                if (tc.TenantId.HasValue && !tc.SupportGrantId.HasValue)
                {
                    var headerTenant = context.Request.Headers["X-Tenant-Id"].FirstOrDefault();
                    if (!string.IsNullOrWhiteSpace(headerTenant) && Guid.TryParse(headerTenant, out var htid) && htid != tc.TenantId.Value)
                    {
                        await ApiExceptionMiddleware.WriteErrorAsync(context, 403, ErrorCodes.TenantMismatch, "Tenant context mismatch.", null);
                        return;
                    }
                }
                if (path is "/connect/memberships" or "/connect/session/tenant" or "/connect/logout" or "/connect/userinfo" or "/api/app/users/me/preferences" || path.StartsWith("/connect/sessions") || path.StartsWith("/connect/mfa"))
                {
                    // Self-service auth/profile endpoints operate on the authenticated user's own
                    // account only, so they must remain user-scoped even when the current token
                    // carries a selected tenant (e.g. listing memberships for the tenant switcher
                    // or switching to another active membership).
                    tc.IsGlobalAccess = true;
                }
            }
        }
        await _next(context);
    }

    private static void RoleContextParsing(HttpContext context, ITenantContext tc, Guid? userId)
    {
        tc.UserId = userId;
        if (Guid.TryParse(context.User.FindFirstValue("tenant_id"), out var tenantId)) tc.TenantId = tenantId;
        if (Guid.TryParse(context.User.FindFirstValue("membership_id"), out var membershipId)) tc.MembershipId = membershipId;
        if (Guid.TryParse(context.User.FindFirstValue("session_id"), out var sessionId)) tc.SessionId = sessionId;
        if (Guid.TryParse(context.User.FindFirstValue("support_grant_id"), out var grantId)) tc.SupportGrantId = grantId;
        tc.IsPlatformAdmin = string.Equals(context.User.FindFirstValue("platform_admin"), "true", StringComparison.OrdinalIgnoreCase);
    }
}

public static class PagingQuery
{
    public static bool WantsPaging(HttpContext context) =>
        context.Request.Query.ContainsKey("page") || context.Request.Query.ContainsKey("pageSize");
}

public sealed class ApiMetrics
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> _counters = new();
    public void Increment(string key, long value = 1) => _counters.AddOrUpdate(key, value, (_, old) => old + value);
    public IDictionary<string, long> Snapshot() => _counters.ToDictionary(k => k.Key, v => v.Value);
}

public sealed class EntitlementGateMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly (string Prefix, string FeatureKey)[] GateMap =
    {
        ("/api/app/documents", "module:core.documents"),
        ("/api/app/legal", "module:core.legal"),
        ("/api/app/org", "module:core.organization"),
        ("/api/app/audit", "module:core.audit"),
        ("/api/app/communications", "module:core.communication"),
        ("/api/app/email-queue", "module:core.communication"),
        ("/api/app/email", "module:core.communication"),
        ("/api/app/localization", "module:core.localization"),
        ("/api/app/workflow", "module:core.workflow"),
        ("/api/app/users", "module:core.identity"),
        ("/api/app/invitations", "module:core.identity"),
        ("/api/app/crm", "module:crm.quotations")
    };
    public EntitlementGateMiddleware(RequestDelegate next) { _next = next; }

    public async Task InvokeAsync(HttpContext context, IEntitlementRepository entitlements)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var tc = context.RequestServices.GetRequiredService<ITenantContext>();
            if (tc.TenantId.HasValue && !tc.SupportGrantId.HasValue)
            {
                var path = context.Request.Path.Value ?? string.Empty;
                var match = GateMap.FirstOrDefault(x => path.StartsWith(x.Prefix, StringComparison.OrdinalIgnoreCase));
                if (match.FeatureKey is not null)
                {
                    var entitlement = await entitlements.GetAsync(tc.TenantId.Value, match.FeatureKey, context.RequestAborted);
                    var allowed = entitlement is null || (entitlement.IsEnabled && (!entitlement.ExpiresAtUtc.HasValue || entitlement.ExpiresAtUtc.Value > DateTime.UtcNow));
                    if (allowed && match.FeatureKey == "module:crm.quotations")
                    {
                        try
                        {
                            var registry = context.RequestServices.GetService<IModuleRegistry>();
                            if (registry is not null) allowed = await registry.IsModuleEnabledAsync(tc.TenantId.Value, "crm.quotations", context.RequestAborted);
                        }
                        catch (ErpException) { allowed = false; }
                    }
                    if (!allowed)
                    {
                        await ApiExceptionMiddleware.WriteErrorAsync(context, 403, ErrorCodes.EntitlementRequired, "This feature is not enabled for this tenant.", null);
                        return;
                    }
                }
            }
        }
        await _next(context);
    }
}

public static class ApiHelpers
{
    public static Guid RequireTenant(this HttpContext context)
    {
        var tc = context.RequestServices.GetRequiredService<ITenantContext>();
        if (!tc.TenantId.HasValue) throw new ErpException(403, ErrorCodes.TenantContextRequired, "Tenant context is required. Select a tenant first.");
        return tc.TenantId.Value;
    }

    public static Guid RequireUser(this HttpContext context)
    {
        var tc = context.RequestServices.GetRequiredService<ITenantContext>();
        return tc.UserId ?? throw new ErpException(401, ErrorCodes.Unauthenticated, "Authentication is required.");
    }

    public static async Task RequireAuthAsync(this HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated != true) throw new ErpException(401, ErrorCodes.Unauthenticated, "Authentication is required.");
        var tc = context.RequestServices.GetRequiredService<ITenantContext>();
        if (!tc.UserId.HasValue) throw new ErpException(401, ErrorCodes.Unauthenticated, "Authentication is required.");
        await Task.CompletedTask;
    }

    public static async Task RequirePlatformAdminAsync(this HttpContext context)
    {
        await context.RequireAuthAsync();
        var tc = context.RequestServices.GetRequiredService<ITenantContext>();
        var users = context.RequestServices.GetRequiredService<IUserRepository>();
        var user = await users.GetByIdAsync(tc.UserId!.Value);
        if (user is null || !user.IsPlatformAdmin) throw new ErpException(403, ErrorCodes.PlatformAccessRequired, "Platform administrator access is required.");
        if (!user.MfaEnabled) throw new ErpException(403, ErrorCodes.MfaRequired, "MFA enrollment and verification is required for administrator accounts.");
    }

    public static async Task RequirePermissionAsync(this HttpContext context, string permission, decimal? amount = null, string? resourceType = null, string? resourceId = null)
    {
        await context.RequireAuthAsync();
        var tc = context.RequestServices.GetRequiredService<ITenantContext>();
        if (permission.StartsWith("platform.", StringComparison.OrdinalIgnoreCase))
        {
            var users = context.RequestServices.GetRequiredService<IUserRepository>();
            var user = await users.GetByIdAsync(tc.UserId!.Value);
            if (user is null || !user.IsPlatformAdmin) throw new ErpException(403, ErrorCodes.PlatformAccessRequired, "Platform administrator access is required.");
            if (!user.MfaEnabled) throw new ErpException(403, ErrorCodes.MfaRequired, "MFA enrollment and verification is required for administrator accounts.");
            return;
        }
        var tenantId = tc.TenantId ?? throw new ErpException(403, ErrorCodes.TenantContextRequired, "Tenant context is required.");
        var authz = context.RequestServices.GetRequiredService<IAuthorizationService>();
        var decision = await authz.AuthorizeAsync(tenantId, tc.UserId!.Value, tc.MembershipId, permission, resourceType: resourceType, resourceId: resourceId, amount: amount);
        if (!decision.Allowed)
        {
            var status = decision.Code == ErrorCodes.Unauthenticated ? 401 : 403;
            throw new ErpException(status, decision.Code, decision.Reason);
        }
    }

    public static async Task<string> ResolveLocaleAsync(this HttpContext context, Guid? tenantId, Guid? userId, CancellationToken ct = default)
    {
        var localization = context.RequestServices.GetService<ILocalizationService>();
        if (localization is null) return LocaleFormatter.ResolveRequestLocale(context.Request.Headers["X-Locale"].ToString(), context.Request.Headers["Accept-Language"].ToString()) ?? "en";
        return await localization.ResolveLocaleAsync(tenantId, userId,
            context.Request.Headers["X-Locale"].ToString(), context.Request.Headers["Accept-Language"].ToString(), ct);
    }

    public static T Body<T>(this HttpContext context, T? value) where T : class
    {
        return value ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Request body is required.");
    }

    public static async Task<IResult> WithIdempotencyAsync(this HttpContext context, Func<Task<(int StatusCode, object Response)>> action)
    {
        var key = context.Request.Headers["Idempotency-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
        {
            var direct = await action();
            return Results.Json(direct.Response, statusCode: direct.StatusCode);
        }
        var rawBody = context.Items.TryGetValue("RawBody", out var rb) ? rb?.ToString() ?? string.Empty : string.Empty;
        var hashProvider = context.RequestServices.GetRequiredService<ITokenService>();
        var requestHash = hashProvider.Sha256(key + "|" + context.Request.Method + "|" + context.Request.Path + "|" + rawBody);
        var tc = context.RequestServices.GetRequiredService<ITenantContext>();
        var idem = context.RequestServices.GetRequiredService<IIdempotencyService>();
        var replay = await idem.TryGetReplayAsync(tc.TenantId, key, requestHash);
        if (replay.Replayed) return Results.Content(replay.ResponseJson, "application/json", Encoding.UTF8, replay.StatusCode);
        var (status, response) = await action();
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await idem.SaveAsync(tc.TenantId, key, requestHash, status, json);
        return Results.Content(json, "application/json", Encoding.UTF8, status);
    }
}

public static class ApiCorsConfig
{
    public static string[] AllowedOrigins(IConfiguration config)
    {
        var raw = config["Cors:AllowedOrigins"] ?? "http://localhost:4200,https://localhost:4200,http://localhost:4300";
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
