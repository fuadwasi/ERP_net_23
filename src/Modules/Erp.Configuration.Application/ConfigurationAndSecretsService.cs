using System.Globalization;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed record ResolvedConfigValue(string Key, string Value, string SourceScope, int Version, bool IsOverridable);

public sealed class ConfigurationService
{
    private readonly IConfigurationRepository _config;
    private readonly ICacheService _cache;
    private readonly ICacheInvalidationService _invalidation;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public ConfigurationService(IConfigurationRepository config, ICacheService cache, ICacheInvalidationService invalidation, IAuditService audit, IUnitOfWork uow, IClock clock)
    {
        _config = config; _cache = cache; _invalidation = invalidation; _audit = audit; _uow = uow; _clock = clock;
    }

    public async Task<ConfigurationDefinition> CreateDefinitionAsync(ConfigurationDefinition definition, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(definition.Key)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Configuration key is required.");
        if (await _config.GetDefinitionAsync(definition.Key, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Configuration key already exists.");
        await _config.AddDefinitionAsync(definition, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "config.definition.create", "ConfigurationDefinition", definition.Id.ToString(), actorUserId: actorUserId, details: new { definition.Key, definition.DataType, definition.IsMandatoryMinimum }, ct: ct);
        return definition;
    }

    public async Task<IReadOnlyList<ConfigurationDefinition>> ListDefinitionsAsync(CancellationToken ct = default) => await _config.ListDefinitionsAsync(ct);

    public async Task<ConfigurationValue> SetValueAsync(Guid? tenantId, string key, string scope, string scopeReference, string value, DateTime? effectiveFromUtc, Guid? actorUserId, CancellationToken ct = default)
    {
        var definition = await _config.GetDefinitionAsync(key, ct) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Unknown configuration key.");
        var allowedScopes = definition.AllowedScopesCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!allowedScopes.Contains(scope, StringComparer.OrdinalIgnoreCase)) throw new ErpException(422, ErrorCodes.ConfigMinimumViolation, $"Scope {scope} is not allowed for key {key}.");
        if (!definition.IsOverridable && scope != "Platform") throw new ErpException(422, ErrorCodes.ConfigMinimumViolation, $"Key {key} is not overridable.");
        if (definition.Sensitivity is "Secret" or "SensitiveSecret") throw new ErpException(422, ErrorCodes.ValidationFailed, "Secret values cannot be stored as configuration; use SecretReference.");
        if (!string.IsNullOrWhiteSpace(definition.ValidationPattern) && !System.Text.RegularExpressions.Regex.IsMatch(value, definition.ValidationPattern))
            throw new ErpException(422, ErrorCodes.ValidationFailed, $"Value for {key} does not match validation pattern.");
        var dataType = (definition.DataType ?? "string").Trim().ToLowerInvariant();
        if (dataType is "int" or "integer" or "long")
        {
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                throw new ErpException(422, ErrorCodes.ValidationFailed, $"Value for {key} must be an integer.");
        }
        else if (dataType is "decimal" or "number" or "float" or "double")
        {
            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
                throw new ErpException(422, ErrorCodes.ValidationFailed, $"Value for {key} must be numeric.");
        }
        else if (dataType is "bool" or "boolean")
        {
            if (!bool.TryParse(value, out _))
                throw new ErpException(422, ErrorCodes.ValidationFailed, $"Value for {key} must be true or false.");
        }
        if (definition.IsMandatoryMinimum && decimal.TryParse(definition.DefaultValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var minimum) && decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var candidate) && candidate < minimum)
            throw new ErpException(422, ErrorCodes.ConfigMinimumViolation, $"Value for {key} cannot be below mandatory minimum {minimum}.");
        var now = _clock.UtcNow;
        var asOf = effectiveFromUtc ?? now;
        var existing = (await _config.ListValuesAsync(tenantId, key, DateTime.MaxValue, ct))
            .Where(v => string.Equals(v.Scope, scope, StringComparison.OrdinalIgnoreCase) && string.Equals(v.ScopeReference, scopeReference, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(v => v.Version).FirstOrDefault();
        var previousValue = existing?.Value;
        var nextVersion = (existing?.Version ?? 0) + 1;
        if (existing is not null)
        {
            existing.EffectiveToUtc = asOf;
            await _config.UpdateValueAsync(existing, ct);
        }
        var newValue = new ConfigurationValue { TenantId = tenantId, Key = key, Scope = scope, ScopeReference = scopeReference, Value = value, EffectiveFromUtc = asOf, Version = nextVersion, CreatedAtUtc = now };
        await _config.AddValueAsync(newValue, ct);
        await _config.AddVersionAsync(new ConfigurationVersion { TenantId = tenantId, Key = key, Scope = scope, ScopeReference = scopeReference, Version = nextVersion, PreviousValue = previousValue, NewValue = value, EffectiveFromUtc = asOf, ChangedByUserId = actorUserId, ChangedAtUtc = now }, ct);
        await _uow.SaveChangesAsync(ct);
        if (tenantId.HasValue) await _invalidation.InvalidateTenantAsync(tenantId.Value, "Configuration", ct); else await _invalidation.InvalidatePlatformAsync("Configuration", ct);
        await _audit.AppendAsync(tenantId, "config.value.set", "ConfigurationValue", newValue.Id.ToString(), actorUserId: actorUserId, details: new { key, scope, version = nextVersion, effectiveFromUtc = asOf }, ct: ct);
        return newValue;
    }

    public async Task<ResolvedConfigValue> ResolveAsync(Guid? tenantId, string key, string? branchReference = null, string? moduleReference = null, Guid? userId = null, CancellationToken ct = default)
    {
        var cacheTenantKey = tenantId?.ToString("D") ?? "platform";
        var cacheKeyHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key))).ToLowerInvariant()[..16];
        return await _cache.GetOrCreateAsync(cacheTenantKey, "Configuration", $"config:{cacheKeyHash}:{branchReference}:{moduleReference}:{userId}", async token =>
        {
            var definition = await _config.GetDefinitionAsync(key, token) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Unknown configuration key.");
            var now = _clock.UtcNow;
            var values = await _config.ListValuesAsync(tenantId, key, now, token);
            var candidates = new List<(ConfigurationValue Value, int Order)>();
            foreach (var v in values.Where(v => v.EffectiveFromUtc <= now && (v.EffectiveToUtc == null || now < v.EffectiveToUtc.Value)))
            {
                if (v.Scope == "Platform") candidates.Add((v, 0));
                else if (v.Scope == "Tenant" && tenantId.HasValue && v.TenantId == tenantId) candidates.Add((v, 1));
                else if (v.Scope == "Branch" && branchReference is not null && string.Equals(v.ScopeReference, branchReference, StringComparison.OrdinalIgnoreCase)) candidates.Add((v, 2));
                else if (v.Scope == "Module" && moduleReference is not null && string.Equals(v.ScopeReference, moduleReference, StringComparison.OrdinalIgnoreCase)) candidates.Add((v, 3));
                else if (v.Scope == "User" && userId.HasValue && string.Equals(v.ScopeReference, userId.Value.ToString(), StringComparison.OrdinalIgnoreCase)) candidates.Add((v, 4));
            }
            if (candidates.Count == 0)
                return new ResolvedConfigValue(key, definition.DefaultValue, "PlatformDefault", 0, definition.IsOverridable);
            var best = candidates.OrderBy(c => c.Order).ThenByDescending(c => c.Value.Version).Last();
            if (!definition.IsOverridable && best.Value.Scope != "Platform")
                return new ResolvedConfigValue(key, definition.DefaultValue, "PlatformDefault", 0, false);
            return new ResolvedConfigValue(key, best.Value.Value, best.Value.Scope, best.Value.Version, definition.IsOverridable);
        }, new CachePolicy(300), ct);
    }

    public async Task<IReadOnlyList<ConfigurationVersion>> GetHistoryAsync(Guid? tenantId, string key, CancellationToken ct = default)
        => await _config.ListVersionsAsync(tenantId, key, ct);
}

public sealed class SecretService
{
    private readonly ISecretReferenceRepository _references;
    private readonly ISecretStore _store;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public SecretService(ISecretReferenceRepository references, ISecretStore store, IAuditService audit, IUnitOfWork uow, IClock clock)
    { _references = references; _store = store; _audit = audit; _uow = uow; _clock = clock; }

    public async Task<SecretReference> SaveAsync(Guid tenantId, string name, string providerKey, string value, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(value)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Name and secret value are required.");
        var existing = (await _references.ListByTenantAsync(tenantId, ct)).Where(r => r.Name == name && !r.IsRevoked).OrderByDescending(r => r.Version).FirstOrDefault();
        var version = (existing?.Version ?? 0) + 1;
        var providerKeyStored = string.IsNullOrWhiteSpace(providerKey) ? name : providerKey;
        var reference = new SecretReference
        {
            TenantId = tenantId,
            Name = name.Trim(),
            ProviderKey = providerKeyStored,
            MaskedHint = "****" + (value.Length >= 2 ? value[^2..] : ""),
            Version = version,
            LastRotatedAtUtc = _clock.UtcNow,
            IsRevoked = false,
            CreatedAtUtc = _clock.UtcNow
        };
        await _references.AddAsync(reference, ct);
        await _uow.SaveChangesAsync(ct);
        await _store.SetAsync(tenantId, providerKeyStored, value, ct);
        await _audit.AppendAsync(tenantId, "secret.save", "SecretReference", reference.Id.ToString(), actorUserId: actorUserId, details: new { name, version }, ct: ct);
        return reference;
    }

    public async Task<SecretReference> RotateAsync(Guid tenantId, Guid secretReferenceId, string newValue, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(newValue)) throw new ErpException(422, ErrorCodes.ValidationFailed, "New secret value is required.");
        var reference = await _references.GetByIdAsync(secretReferenceId, ct);
        if (reference is null || reference.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Secret reference not found.");
        reference.Version++; reference.LastRotatedAtUtc = _clock.UtcNow; reference.MaskedHint = "****" + (newValue.Length >= 2 ? newValue[^2..] : "");
        await _references.UpdateAsync(reference, ct);
        await _uow.SaveChangesAsync(ct);
        await _store.RotateAsync(tenantId, reference.ProviderKey, reference.Name, newValue, ct);
        await _audit.AppendAsync(tenantId, "secret.rotate", "SecretReference", reference.Id.ToString(), actorUserId: actorUserId, details: new { reference.Name, reference.Version }, ct: ct);
        return reference;
    }

    public async Task<IReadOnlyList<SecretReference>> ListAsync(Guid tenantId, CancellationToken ct = default) => await _references.ListByTenantAsync(tenantId, ct);
}
