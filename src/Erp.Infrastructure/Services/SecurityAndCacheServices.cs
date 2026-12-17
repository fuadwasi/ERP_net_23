using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp.Infrastructure.Services;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
    public DateOnly TodayBd
    {
        get
        {
            TimeZoneInfo tz;
            try { tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka"); }
            catch { tz = TimeZoneInfo.CreateCustomTimeZone("Asia/Dhaka", TimeSpan.FromHours(6), "Bangladesh Standard Time", "Bangladesh Standard Time"); }
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz));
        }
    }
}

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 210_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"pbkdf2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string hashed, string password)
    {
        try
        {
            var parts = hashed.Split('$');
            if (parts.Length != 4 || parts[0] != "pbkdf2") return false;
            var iterations = int.Parse(parts[1]);
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch { return false; }
    }
}

public sealed class AesSecretProtector : ISecretProtector
{
    private readonly byte[] _key;

    public AesSecretProtector(IConfiguration configuration)
    {
        var raw = configuration["DataProtection:Key"] ?? configuration["Jwt:SigningKey"] ?? configuration["ERPNET_JWT_SIGNING_KEY"] ?? Environment.GetEnvironmentVariable("ERPNET_DATA_PROTECTION_KEY");
        _key = string.IsNullOrWhiteSpace(raw) ? RandomNumberGenerator.GetBytes(32) : SHA256.HashData(Encoding.UTF8.GetBytes(raw));
    }

    public string Protect(string plainText)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var plain = Encoding.UTF8.GetBytes(plainText);
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(_key, 16);
        aes.Encrypt(nonce, plain, cipher, tag);
        var combined = new byte[nonce.Length + tag.Length + cipher.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, nonce.Length);
        Buffer.BlockCopy(tag, 0, combined, nonce.Length, tag.Length);
        Buffer.BlockCopy(cipher, 0, combined, nonce.Length + tag.Length, cipher.Length);
        return Convert.ToBase64String(combined);
    }

    public string Unprotect(string protectedText)
    {
        var combined = Convert.FromBase64String(protectedText);
        var nonce = combined[..12];
        var tag = combined[12..28];
        var cipher = combined[28..];
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(_key, 16);
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }
}

public sealed class InMemorySecretStore : ISecretStore
{
    private readonly ConcurrentDictionary<string, string> _store = new();
    private static string Key(Guid tenantId, string providerKey) => $"{tenantId:D}:{providerKey}";

    public Task<string> SetAsync(Guid tenantId, string name, string secretValue, CancellationToken ct = default)
    {
        _store[Key(tenantId, name)] = secretValue;
        return Task.FromResult(name);
    }

    public Task<string> ResolveAsync(Guid tenantId, string providerKey, string secretName, CancellationToken ct = default)
    {
        if (!_store.TryGetValue(Key(tenantId, providerKey), out var value) && !_store.TryGetValue(Key(tenantId, secretName), out value))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Secret reference value is not available.");
        return Task.FromResult(value);
    }

    public Task RotateAsync(Guid tenantId, string providerKey, string secretName, string newValue, CancellationToken ct = default)
    {
        _store[Key(tenantId, providerKey)] = newValue;
        return Task.CompletedTask;
    }
}

public sealed class MfaTestCodePolicy : IMfaTestCodePolicy
{
    private readonly IConfiguration _configuration;
    public MfaTestCodePolicy(IConfiguration configuration) { _configuration = configuration; }

    public bool IsValidForUser(string email, string code)
    {
        var enabled = _configuration.GetValue("Security:Testing:FixedMfaCodeEnabled", false);
        var configuredCode = _configuration["Security:Testing:FixedMfaCode"];
        var configuredEmails = _configuration["Security:Testing:FixedMfaCodeEmails"];
        return MfaTestCodeGate.Validate(enabled, configuredCode, configuredEmails, email, code);
    }
}

public sealed class CacheVersionTracker
{
    private readonly ConcurrentDictionary<string, long> _versions = new();
    private static string Key(Guid? tenantId, string ns) => $"{tenantId?.ToString("D") ?? "platform"}:{ns}";
    public long Get(Guid? tenantId, string ns) => _versions.GetOrAdd(Key(tenantId, ns), 1);
    public long GetFor(string tenantOrPlatform, string ns)
    {
        Guid? tenantId = null;
        if (!string.Equals(tenantOrPlatform, "platform", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(tenantOrPlatform, out var g)) tenantId = g;
        return Get(tenantId, ns);
    }
    public long Set(Guid? tenantId, string ns, long version) => _versions.AddOrUpdate(Key(tenantId, ns), version, (_, _) => version);
    public long Bump(Guid? tenantId, string ns, long persistedVersion) => Set(tenantId, ns, Math.Max(persistedVersion, Get(tenantId, ns)) + 1);
    public void Reset() => _versions.Clear();
    public IReadOnlyDictionary<string, long> Snapshot() => _versions;
}

public sealed class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly CacheVersionTracker _versions;
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory? _scopeFactory;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
    private readonly ConcurrentDictionary<string, DateTime> _tracked = new();
    private readonly ConcurrentDictionary<string, long> _metrics = new();
    private readonly ConcurrentDictionary<string, DateTime> _lastVersionSync = new();

    public MemoryCacheService(IMemoryCache cache, CacheVersionTracker versions, IConfiguration configuration, IServiceScopeFactory? scopeFactory = null)
    { _cache = cache; _versions = versions; _configuration = configuration; _scopeFactory = scopeFactory; }

    private async Task SyncPersistedVersionsAsync(Guid? tenantId, string feature, CancellationToken ct)
    {
        if (_scopeFactory is null) return;
        var syncKey = $"{tenantId?.ToString("D") ?? "platform"}:{feature}";
        var intervalSeconds = _configuration.GetValue("Platform:Cache:VersionCheckSeconds", 5);
        var now = DateTime.UtcNow;
        if (intervalSeconds > 0 && _lastVersionSync.TryGetValue(syncKey, out var last) && (now - last).TotalSeconds < intervalSeconds) return;
        _lastVersionSync[syncKey] = now;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var tenantContext = scope.ServiceProvider.GetService<ITenantContext>();
            if (tenantContext is not null) tenantContext.IsGlobalAccess = true;
            var repository = scope.ServiceProvider.GetService<ICacheVersionRepository>();
            if (repository is null) return;
            var stamp = await repository.GetAsync(tenantId, feature, ct);
            if (stamp is not null) _versions.Set(tenantId, feature, Math.Max(stamp.Version, _versions.Get(tenantId, feature)));
            if (tenantId.HasValue)
            {
                var platformStamp = await repository.GetAsync(null, feature, ct);
                if (platformStamp is not null) _versions.Set(null, feature, Math.Max(platformStamp.Version, _versions.Get(null, feature)));
            }
        }
        catch
        {
            // Version-stamp lookup failure falls back to the in-process version tracker; loader path remains available.
        }
    }

    public async Task<T> GetOrCreateAsync<T>(string tenantOrPlatformKey, string feature, string key, Func<CancellationToken, Task<T>> loader, CachePolicy? policy = null, CancellationToken ct = default)
    {
        if (CacheKeyPolicy.IsSecretLike(key) || CacheKeyPolicy.IsSecretLike(feature))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Secrets/tokens cannot be cached.");
        var enabled = _configuration.GetValue("Platform:Cache:Enabled", true);
        var featureEnabled = _configuration.GetValue($"Platform:Cache:Features:{feature}:Enabled", true);
        if (!enabled || !featureEnabled)
        {
            await CacheMetricsAsync("bypass", feature);
            return await loader(ct);
        }
        var isPlatform = string.Equals(tenantOrPlatformKey, "platform", StringComparison.OrdinalIgnoreCase);
        Guid? tenantId = isPlatform ? null : (Guid.TryParse(tenantOrPlatformKey, out var parsed) ? parsed : null);
        await SyncPersistedVersionsAsync(tenantId, feature, ct);
        var version = _versions.Get(tenantId, feature);
        var platformVersion = isPlatform ? 1 : _versions.Get(null, feature);
        var fullKey = isPlatform ? CacheKeyPolicy.PlatformKey(feature, key, version) : CacheKeyPolicy.TenantKey(tenantId ?? Guid.Empty, feature, key, version, platformVersion);
        if (_cache.TryGetValue(fullKey, out T? cached) && cached is not null)
        {
            await CacheMetricsAsync("hit", feature);
            return cached;
        }
        var gate = _locks.GetOrAdd(fullKey, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(fullKey, out cached) && cached is not null)
            {
                await CacheMetricsAsync("hit", feature);
                return cached;
            }
            T value;
            try { value = await loader(ct); }
            catch (Exception)
            {
                await CacheMetricsAsync("fail", feature);
                throw;
            }
            if (value is not null && !CacheKeyPolicy.IsSecretLikeValue(value))
            {
                var maxEntries = _configuration.GetValue("Platform:Cache:MaxEntries", 10000);
                if (_tracked.Count >= maxEntries)
                {
                    var oldest = _tracked.OrderBy(kv => kv.Value).FirstOrDefault();
                    if (!string.IsNullOrEmpty(oldest.Key))
                    {
                        _cache.Remove(oldest.Key);
                        _tracked.TryRemove(oldest.Key, out _);
                        await CacheMetricsAsync("eviction", feature);
                    }
                }
                var defaultTtl = _configuration.GetValue("Platform:Cache:DefaultTtlSeconds", 300);
                var featureTtl = _configuration.GetValue($"Platform:Cache:Features:{feature}:TtlSeconds", 0);
                var policyTtl = policy?.TtlSeconds ?? (CacheKeyPolicy.DefaultFeatureTtls.TryGetValue(feature, out var defaultFeatureTtl) ? defaultFeatureTtl : defaultTtl);
                var ttl = CacheKeyPolicy.ResolveTtlSeconds(feature, featureTtl, policyTtl);
                var options = new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(Math.Max(1, ttl)) };
                _cache.Set(fullKey, value, options);
                _tracked[fullKey] = DateTime.UtcNow;
                await CacheMetricsAsync("miss", feature);
            }
            return value;
        }
        finally { gate.Release(); }
    }

    public Task RemoveAsync(string fullKey)
    {
        _cache.Remove(fullKey);
        _tracked.TryRemove(fullKey, out _);
        return Task.CompletedTask;
    }

    public Task CacheMetricsAsync(string outcome, string feature)
    {
        _metrics.AddOrUpdate($"{outcome}:{feature}", 1, (_, v) => v + 1);
        return Task.CompletedTask;
    }

    public IDictionary<string, long> GetMetrics() => _metrics.ToDictionary(k => k.Key, v => v.Value);
}

public sealed class CacheInvalidationService : ICacheInvalidationService
{
    private readonly ICacheVersionRepository _versions;
    private readonly IUnitOfWork _uow;
    private readonly CacheVersionTracker _tracker;
    private readonly ICacheService _cache;

    public CacheInvalidationService(ICacheVersionRepository versions, IUnitOfWork uow, CacheVersionTracker tracker, ICacheService cache)
    { _versions = versions; _uow = uow; _tracker = tracker; _cache = cache; }

    public async Task<long> InvalidateTenantAsync(Guid tenantId, string ns, CancellationToken ct = default)
    {
        var record = await _versions.GetAsync(tenantId, ns, ct);
        if (record is null)
        {
            record = new CacheVersionStamp { TenantId = tenantId, Namespace = ns, Version = 2, UpdatedAtUtc = DateTime.UtcNow };
            await _versions.AddAsync(record, ct);
        }
        else
        {
            record.Version++; record.UpdatedAtUtc = DateTime.UtcNow;
            await _versions.UpdateAsync(record, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _cache.CacheMetricsAsync("invalidation", ns);
        return _tracker.Bump(tenantId, ns, record.Version - 1);
    }

    public async Task InvalidatePlatformAsync(string ns, CancellationToken ct = default)
    {
        var record = await _versions.GetAsync(null, ns, ct);
        if (record is null)
        {
            record = new CacheVersionStamp { TenantId = null, Namespace = ns, Version = 2, UpdatedAtUtc = DateTime.UtcNow };
            await _versions.AddAsync(record, ct);
        }
        else
        {
            record.Version++; record.UpdatedAtUtc = DateTime.UtcNow;
            await _versions.UpdateAsync(record, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _cache.CacheMetricsAsync("invalidation", ns);
        _tracker.Bump(null, ns, record.Version - 1);
    }
}
