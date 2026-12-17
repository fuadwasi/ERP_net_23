using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;

namespace Erp.Modules.Identity.Infrastructure;

/// <summary>
/// In-memory projection of an OpenIddict token over an existing ERP UserSession.
/// It keeps OpenIddict's token lifecycle vocabulary (subject, reference id,
/// status, expiration, revocation) while persisting through UserSessions rather
/// than introducing a duplicate OpenIddict token table.
/// </summary>
public sealed class ErpOpenIddictToken
{
    public string Id { get; set; } = Guid.NewGuid().ToString("D");
    public string? ApplicationId { get; set; } = "erp-spa";
    public string? AuthorizationId { get; set; }
    public string? Subject { get; set; }
    public string? ClientId { get; set; } = "erp-spa";
    public string? ReferenceId { get; set; }
    public string? Status { get; set; } = OpenIddictConstants.Statuses.Valid;
    public string? Type { get; set; } = OpenIddictConstants.TokenTypeHints.RefreshToken;
    public string? Payload { get; set; } = string.Empty;
    public DateTimeOffset? CreationDate { get; set; }
    public DateTimeOffset? ExpirationDate { get; set; }
    public DateTimeOffset? RedemptionDate { get; set; }
    public Guid? TenantId { get; set; }
    public ImmutableDictionary<string, JsonElement> Properties { get; set; } =
        ImmutableDictionary<string, JsonElement>.Empty;
}

/// <summary>
/// In-memory projection of an OpenIddict application/client registration.
/// The ERP SPA client is seeded from configuration; no duplicate OpenIddict
/// application table is required for the current single-client deployment.
/// </summary>
public sealed class ErpOpenIddictApplication
{
    public string Id { get; set; } = Guid.NewGuid().ToString("D");
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? ClientType { get; set; } = OpenIddictConstants.ClientTypes.Public;
    public string? ConsentType { get; set; } = OpenIddictConstants.ConsentTypes.Systematic;
    public string? ApplicationType { get; set; } = OpenIddictConstants.ApplicationTypes.Web;
    public string? DisplayName { get; set; }
    public ImmutableDictionary<CultureInfo, string> DisplayNames { get; set; } =
        ImmutableDictionary<CultureInfo, string>.Empty;
    public ImmutableArray<string> Permissions { get; set; } = ImmutableArray<string>.Empty;
    public ImmutableArray<string> Requirements { get; set; } = ImmutableArray<string>.Empty;
    public ImmutableArray<string> RedirectUris { get; set; } = ImmutableArray<string>.Empty;
    public ImmutableArray<string> PostLogoutRedirectUris { get; set; } = ImmutableArray<string>.Empty;
    public ImmutableDictionary<string, string> Settings { get; set; } =
        ImmutableDictionary<string, string>.Empty;
    public ImmutableDictionary<string, JsonElement> Properties { get; set; } =
        ImmutableDictionary<string, JsonElement>.Empty;
    public JsonWebKeySet? JsonWebKeySet { get; set; }
}

/// <summary>
/// OpenIddict token store adapter backed by the existing ERP UserSessions table.
/// </summary>
public sealed class ErpOpenIddictTokenStore : IOpenIddictTokenStore<ErpOpenIddictToken>
{
    private readonly IUserSessionRepository _sessions;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public ErpOpenIddictTokenStore(IUserSessionRepository sessions, IUnitOfWork uow, IClock clock)
    {
        _sessions = sessions;
        _uow = uow;
        _clock = clock;
    }

    private ErpOpenIddictToken Map(UserSession session)
    {
        var properties = ImmutableDictionary<string, JsonElement>.Empty;
        if (session.TenantId.HasValue)
            properties = properties.Add("erp:tenant_id", JsonSerializer.SerializeToElement(session.TenantId.Value.ToString("D")));
        return new ErpOpenIddictToken
        {
            Id = session.Id.ToString("D"),
            Subject = session.UserId.ToString("D"),
            ClientId = "erp-spa",
            ApplicationId = "erp-spa",
            ReferenceId = session.RefreshTokenHash,
            Status = session.RevokedAtUtc.HasValue
                ? OpenIddictConstants.Statuses.Revoked
                : session.ExpiresAtUtc <= _clock.UtcNow
                    ? OpenIddictConstants.Statuses.Redeemed
                    : OpenIddictConstants.Statuses.Valid,
            Type = OpenIddictConstants.TokenTypeHints.RefreshToken,
            CreationDate = session.CreatedAtUtc,
            ExpirationDate = session.ExpiresAtUtc,
            Payload = string.Empty,
            TenantId = session.TenantId,
            Properties = properties
        };
    }

    private async Task<List<ErpOpenIddictToken>> AllAsync(CancellationToken ct)
        => (await _sessions.ListAllAsync(ct)).Select(Map).ToList();

    private static bool IsRevoked(string? status)
        => string.Equals(status, OpenIddictConstants.Statuses.Revoked, StringComparison.OrdinalIgnoreCase);

    public ValueTask<long> CountAsync(CancellationToken cancellationToken)
        => new(CountCoreAsync(cancellationToken));

    private async Task<long> CountCoreAsync(CancellationToken ct)
        => (await _sessions.ListAllAsync(ct)).Count;

    public async ValueTask<long> CountAsync<TResult>(Func<IQueryable<ErpOpenIddictToken>, IQueryable<TResult>> query, CancellationToken cancellationToken)
        => query((await AllAsync(cancellationToken)).AsQueryable()).LongCount();

    public async ValueTask CreateAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(token.Id, out var id)) id = Guid.NewGuid();
        if (!Guid.TryParse(token.Subject, out var userId))
            throw new InvalidOperationException("OpenIddict token subject must be a user id.");
        var session = new UserSession
        {
            Id = id,
            UserId = userId,
            TenantId = token.TenantId,
            RefreshTokenHash = token.ReferenceId ?? string.Empty,
            CreatedAtUtc = token.CreationDate?.UtcDateTime ?? _clock.UtcNow,
            ExpiresAtUtc = token.ExpirationDate?.UtcDateTime ?? _clock.UtcNow.AddDays(7),
            RevokedAtUtc = IsRevoked(token.Status) ? _clock.UtcNow : null
        };
        await _sessions.AddAsync(session, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        token.Id = session.Id.ToString("D");
    }

    public async ValueTask DeleteAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(token.Id, out var id)) return;
        var session = await _sessions.GetByIdAsync(id, cancellationToken);
        if (session is null) return;
        await _sessions.DeleteAsync(session, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async ValueTask<ErpOpenIddictToken?> FindByIdAsync(string identifier, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(identifier, out var id)) return null;
        var session = await _sessions.GetByIdAsync(id, cancellationToken);
        return session is null ? null : Map(session);
    }

    public async ValueTask<ErpOpenIddictToken?> FindByReferenceIdAsync(string identifier, CancellationToken cancellationToken)
    {
        var session = await _sessions.GetByRefreshHashAsync(identifier, cancellationToken);
        return session is null ? null : Map(session);
    }

    public async IAsyncEnumerable<ErpOpenIddictToken> FindAsync(string subject, string client, string status, string type, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var token in await FilterAsync(subject, status, type, cancellationToken))
        {
            if (!string.IsNullOrEmpty(client) && !string.Equals(token.ClientId, client, StringComparison.Ordinal)) continue;
            yield return token;
        }
    }

    public async IAsyncEnumerable<ErpOpenIddictToken> FindByApplicationIdAsync(string identifier, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var token in await AllAsync(cancellationToken))
            if (string.Equals(token.ApplicationId, identifier, StringComparison.Ordinal)) yield return token;
    }

    public async IAsyncEnumerable<ErpOpenIddictToken> FindByAuthorizationIdAsync(string identifier, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var token in await AllAsync(cancellationToken))
            if (string.Equals(token.AuthorizationId, identifier, StringComparison.Ordinal)) yield return token;
    }

    public async IAsyncEnumerable<ErpOpenIddictToken> FindBySubjectAsync(string subject, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var token in await FilterAsync(subject, null, null, cancellationToken)) yield return token;
    }

    private async Task<List<ErpOpenIddictToken>> FilterAsync(string? subject, string? status, string? type, CancellationToken ct)
    {
        var tokens = await AllAsync(ct);
        if (!string.IsNullOrEmpty(subject)) tokens = tokens.Where(t => string.Equals(t.Subject, subject, StringComparison.Ordinal)).ToList();
        if (!string.IsNullOrEmpty(status)) tokens = tokens.Where(t => string.Equals(t.Status, status, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrEmpty(type)) tokens = tokens.Where(t => string.Equals(t.Type, type, StringComparison.OrdinalIgnoreCase)).ToList();
        return tokens;
    }

    public ValueTask<string?> GetApplicationIdAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.ApplicationId);

    public async ValueTask<TResult?> GetAsync<TState, TResult>(Func<IQueryable<ErpOpenIddictToken>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken)
        => query((await AllAsync(cancellationToken)).AsQueryable(), state).FirstOrDefault();

    public ValueTask<string?> GetAuthorizationIdAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.AuthorizationId);

    public ValueTask<DateTimeOffset?> GetCreationDateAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.CreationDate);

    public ValueTask<DateTimeOffset?> GetExpirationDateAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.ExpirationDate);

    public ValueTask<string?> GetIdAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.Id);

    public ValueTask<string?> GetPayloadAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.Payload);

    public ValueTask<ImmutableDictionary<string, JsonElement>> GetPropertiesAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.Properties);

    public ValueTask<DateTimeOffset?> GetRedemptionDateAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.RedemptionDate);

    public ValueTask<string?> GetReferenceIdAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.ReferenceId);

    public ValueTask<string?> GetStatusAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.Status);

    public ValueTask<string?> GetSubjectAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.Subject);

    public ValueTask<string?> GetTypeAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
        => new(token.Type);

    public ValueTask<ErpOpenIddictToken> InstantiateAsync(CancellationToken cancellationToken)
        => new(new ErpOpenIddictToken());

    public async IAsyncEnumerable<ErpOpenIddictToken> ListAsync(int? count, int? offset, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var tokens = await AllAsync(cancellationToken);
        foreach (var token in tokens.Skip(offset ?? 0).Take(count ?? int.MaxValue)) yield return token;
    }

    public async IAsyncEnumerable<TResult> ListAsync<TState, TResult>(Func<IQueryable<ErpOpenIddictToken>, TState, IQueryable<TResult>> query, TState state, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var item in query((await AllAsync(cancellationToken)).AsQueryable(), state)) yield return item;
    }

    public async ValueTask<long> PruneAsync(DateTimeOffset threshold, CancellationToken cancellationToken)
    {
        var expired = (await _sessions.ListAllAsync(cancellationToken)).Where(s => s.ExpiresAtUtc < threshold.UtcDateTime).ToList();
        foreach (var session in expired) await _sessions.DeleteAsync(session, cancellationToken);
        if (expired.Count > 0) await _uow.SaveChangesAsync(cancellationToken);
        return expired.Count;
    }

    public async ValueTask<long> RevokeAsync(string subject, string client, string status, string type, CancellationToken cancellationToken)
    {
        var tokens = await FilterAsync(subject, status, type, cancellationToken);
        long count = 0;
        foreach (var token in tokens.Where(t => string.Equals(t.ClientId, client, StringComparison.Ordinal)))
        {
            await SetStatusAsync(token, OpenIddictConstants.Statuses.Revoked, cancellationToken);
            await UpdateAsync(token, cancellationToken);
            count++;
        }
        return count;
    }

    public ValueTask<long> RevokeByApplicationIdAsync(string identifier, CancellationToken cancellationToken = default)
        => new(0);

    public ValueTask<long> RevokeByAuthorizationIdAsync(string identifier, CancellationToken cancellationToken)
        => new(0);

    public async ValueTask<long> RevokeBySubjectAsync(string subject, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(subject, out var userId)) return 0;
        var sessions = (await _sessions.ListByUserAsync(userId, cancellationToken)).Where(s => !s.RevokedAtUtc.HasValue).ToList();
        await _sessions.RevokeAllForUserAsync(userId, cancellationToken);
        if (sessions.Count > 0) await _uow.SaveChangesAsync(cancellationToken);
        return sessions.Count;
    }

    public ValueTask SetApplicationIdAsync(ErpOpenIddictToken token, string? identifier, CancellationToken cancellationToken)
    {
        token.ApplicationId = identifier;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetAuthorizationIdAsync(ErpOpenIddictToken token, string? identifier, CancellationToken cancellationToken)
    {
        token.AuthorizationId = identifier;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetCreationDateAsync(ErpOpenIddictToken token, DateTimeOffset? date, CancellationToken cancellationToken)
    {
        token.CreationDate = date;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetExpirationDateAsync(ErpOpenIddictToken token, DateTimeOffset? date, CancellationToken cancellationToken)
    {
        token.ExpirationDate = date;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetPayloadAsync(ErpOpenIddictToken token, string? payload, CancellationToken cancellationToken)
    {
        token.Payload = payload;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetPropertiesAsync(ErpOpenIddictToken token, ImmutableDictionary<string, JsonElement> properties, CancellationToken cancellationToken)
    {
        token.Properties = properties;
        if (properties.TryGetValue("erp:tenant_id", out var tenant) && tenant.ValueKind == JsonValueKind.String
            && Guid.TryParse(tenant.GetString(), out var tenantId))
            token.TenantId = tenantId;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetRedemptionDateAsync(ErpOpenIddictToken token, DateTimeOffset? date, CancellationToken cancellationToken)
    {
        token.RedemptionDate = date;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetReferenceIdAsync(ErpOpenIddictToken token, string? identifier, CancellationToken cancellationToken)
    {
        token.ReferenceId = identifier;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetStatusAsync(ErpOpenIddictToken token, string? status, CancellationToken cancellationToken)
    {
        token.Status = status;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetSubjectAsync(ErpOpenIddictToken token, string? subject, CancellationToken cancellationToken)
    {
        token.Subject = subject;
        return ValueTask.CompletedTask;
    }

    public ValueTask SetTypeAsync(ErpOpenIddictToken token, string? type, CancellationToken cancellationToken)
    {
        token.Type = type;
        return ValueTask.CompletedTask;
    }

    public async ValueTask UpdateAsync(ErpOpenIddictToken token, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(token.Id, out var id)) return;
        var session = await _sessions.GetByIdAsync(id, cancellationToken);
        if (session is null) return;
        if (token.ExpirationDate.HasValue) session.ExpiresAtUtc = token.ExpirationDate.Value.UtcDateTime;
        if (IsRevoked(token.Status)) session.RevokedAtUtc ??= _clock.UtcNow;
        if (token.TenantId.HasValue) session.TenantId = token.TenantId;
        await _sessions.UpdateAsync(session, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// OpenIddict application store seeded from configuration for the ERP SPA
/// public client. The store remains in-memory because the current deployment
/// has a single first-party client and no separate OpenIddict application table.
/// </summary>
public sealed class ErpOpenIddictApplicationStore : IOpenIddictApplicationStore<ErpOpenIddictApplication>
{
    private readonly Dictionary<string, ErpOpenIddictApplication> _applications = new(StringComparer.Ordinal);

    public ErpOpenIddictApplicationStore(IConfiguration configuration)
    {
        var clientId = configuration["OpenIddict:ClientId"] ?? "erp-spa";
        var displayName = configuration["OpenIddict:DisplayName"] ?? "ERP Core Platform";
        var redirectUris = (configuration["OpenIddict:RedirectUris"] ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToImmutableArray();
        var app = new ErpOpenIddictApplication
        {
            Id = clientId,
            ClientId = clientId,
            DisplayName = displayName,
            ApplicationType = OpenIddictConstants.ApplicationTypes.Web,
            ClientType = OpenIddictConstants.ClientTypes.Public,
            ConsentType = OpenIddictConstants.ConsentTypes.Systematic,
            RedirectUris = redirectUris,
            Permissions = ImmutableArray.Create(
                OpenIddictConstants.Permissions.Endpoints.Token,
                OpenIddictConstants.Permissions.GrantTypes.Password,
                OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
                OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictConstants.Scopes.OpenId,
                OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictConstants.Scopes.Profile,
                OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictConstants.Scopes.Email)
        };
        _applications[app.Id] = app;
    }

    private List<ErpOpenIddictApplication> All() => _applications.Values.ToList();

    public ValueTask<long> CountAsync(CancellationToken cancellationToken) => new(_applications.Count);

    public ValueTask<long> CountAsync<TResult>(Func<IQueryable<ErpOpenIddictApplication>, IQueryable<TResult>> query, CancellationToken cancellationToken)
        => new(query(All().AsQueryable()).LongCount());

    public ValueTask CreateAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken)
    {
        application.Id = string.IsNullOrWhiteSpace(application.Id) ? Guid.NewGuid().ToString("D") : application.Id;
        _applications[application.Id] = application;
        return ValueTask.CompletedTask;
    }

    public ValueTask DeleteAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken)
    {
        _applications.Remove(application.Id);
        return ValueTask.CompletedTask;
    }

    public ValueTask<ErpOpenIddictApplication?> FindByIdAsync(string identifier, CancellationToken cancellationToken)
        => new(_applications.TryGetValue(identifier, out var app) ? app : null);

    public ValueTask<ErpOpenIddictApplication?> FindByClientIdAsync(string identifier, CancellationToken cancellationToken)
        => new(All().FirstOrDefault(a => string.Equals(a.ClientId, identifier, StringComparison.Ordinal)));

    public async IAsyncEnumerable<ErpOpenIddictApplication> FindByPostLogoutRedirectUriAsync(string uri, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var app in All().Where(a => a.PostLogoutRedirectUris.Contains(uri))) yield return app;
        await Task.CompletedTask;
    }

    public async IAsyncEnumerable<ErpOpenIddictApplication> FindByRedirectUriAsync(string uri, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var app in All().Where(a => a.RedirectUris.Contains(uri))) yield return app;
        await Task.CompletedTask;
    }

    public ValueTask<string?> GetApplicationTypeAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.ApplicationType);
    public async ValueTask<TResult?> GetAsync<TState, TResult>(Func<IQueryable<ErpOpenIddictApplication>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken)
        => query(All().AsQueryable(), state).FirstOrDefault();
    public ValueTask<string?> GetClientIdAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.ClientId);
    public ValueTask<string?> GetClientSecretAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.ClientSecret);
    public ValueTask<string?> GetClientTypeAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.ClientType);
    public ValueTask<string?> GetConsentTypeAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.ConsentType);
    public ValueTask<string?> GetDisplayNameAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.DisplayName);
    public ValueTask<ImmutableDictionary<CultureInfo, string>> GetDisplayNamesAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.DisplayNames);
    public ValueTask<string?> GetIdAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.Id);
    public ValueTask<JsonWebKeySet?> GetJsonWebKeySetAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.JsonWebKeySet);
    public ValueTask<ImmutableArray<string>> GetPermissionsAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.Permissions);
    public ValueTask<ImmutableArray<string>> GetPostLogoutRedirectUrisAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.PostLogoutRedirectUris);
    public ValueTask<ImmutableDictionary<string, JsonElement>> GetPropertiesAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.Properties);
    public ValueTask<ImmutableArray<string>> GetRedirectUrisAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.RedirectUris);
    public ValueTask<ImmutableArray<string>> GetRequirementsAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.Requirements);
    public ValueTask<ImmutableDictionary<string, string>> GetSettingsAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken) => new(application.Settings);
    public ValueTask<ErpOpenIddictApplication> InstantiateAsync(CancellationToken cancellationToken) => new(new ErpOpenIddictApplication());
    public async IAsyncEnumerable<ErpOpenIddictApplication> ListAsync(int? count, int? offset, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var app in All().Skip(offset ?? 0).Take(count ?? int.MaxValue)) yield return app;
        await Task.CompletedTask;
    }
    public async IAsyncEnumerable<TResult> ListAsync<TState, TResult>(Func<IQueryable<ErpOpenIddictApplication>, TState, IQueryable<TResult>> query, TState state, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var item in query(All().AsQueryable(), state)) yield return item;
        await Task.CompletedTask;
    }
    public ValueTask SetApplicationTypeAsync(ErpOpenIddictApplication application, string? type, CancellationToken cancellationToken) { application.ApplicationType = type; return ValueTask.CompletedTask; }
    public ValueTask SetClientIdAsync(ErpOpenIddictApplication application, string? identifier, CancellationToken cancellationToken) { application.ClientId = identifier; return ValueTask.CompletedTask; }
    public ValueTask SetClientSecretAsync(ErpOpenIddictApplication application, string? secret, CancellationToken cancellationToken) { application.ClientSecret = secret; return ValueTask.CompletedTask; }
    public ValueTask SetClientTypeAsync(ErpOpenIddictApplication application, string? type, CancellationToken cancellationToken) { application.ClientType = type; return ValueTask.CompletedTask; }
    public ValueTask SetConsentTypeAsync(ErpOpenIddictApplication application, string? type, CancellationToken cancellationToken) { application.ConsentType = type; return ValueTask.CompletedTask; }
    public ValueTask SetDisplayNameAsync(ErpOpenIddictApplication application, string? name, CancellationToken cancellationToken) { application.DisplayName = name; return ValueTask.CompletedTask; }
    public ValueTask SetDisplayNamesAsync(ErpOpenIddictApplication application, ImmutableDictionary<CultureInfo, string> names, CancellationToken cancellationToken) { application.DisplayNames = names; return ValueTask.CompletedTask; }
    public ValueTask SetJsonWebKeySetAsync(ErpOpenIddictApplication application, JsonWebKeySet? set, CancellationToken cancellationToken) { application.JsonWebKeySet = set; return ValueTask.CompletedTask; }
    public ValueTask SetPermissionsAsync(ErpOpenIddictApplication application, ImmutableArray<string> permissions, CancellationToken cancellationToken) { application.Permissions = permissions; return ValueTask.CompletedTask; }
    public ValueTask SetPostLogoutRedirectUrisAsync(ErpOpenIddictApplication application, ImmutableArray<string> uris, CancellationToken cancellationToken) { application.PostLogoutRedirectUris = uris; return ValueTask.CompletedTask; }
    public ValueTask SetPropertiesAsync(ErpOpenIddictApplication application, ImmutableDictionary<string, JsonElement> properties, CancellationToken cancellationToken) { application.Properties = properties; return ValueTask.CompletedTask; }
    public ValueTask SetRedirectUrisAsync(ErpOpenIddictApplication application, ImmutableArray<string> uris, CancellationToken cancellationToken) { application.RedirectUris = uris; return ValueTask.CompletedTask; }
    public ValueTask SetRequirementsAsync(ErpOpenIddictApplication application, ImmutableArray<string> requirements, CancellationToken cancellationToken) { application.Requirements = requirements; return ValueTask.CompletedTask; }
    public ValueTask SetSettingsAsync(ErpOpenIddictApplication application, ImmutableDictionary<string, string> settings, CancellationToken cancellationToken) { application.Settings = settings; return ValueTask.CompletedTask; }
    public ValueTask UpdateAsync(ErpOpenIddictApplication application, CancellationToken cancellationToken)
    {
        _applications[application.Id] = application;
        return ValueTask.CompletedTask;
    }
}
