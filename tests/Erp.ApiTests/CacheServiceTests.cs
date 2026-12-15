using Erp.Application;
using Erp.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace Erp.ApiTests;

public class CacheServiceTests
{
    private static (MemoryCacheService Cache, CacheVersionTracker Versions) Create(IDictionary<string, string?>? config = null)
    {
        var values = new Dictionary<string, string?> { ["Platform:Cache:DefaultTtlSeconds"] = "300" };
        if (config is not null)
        {
            foreach (var item in config) values[item.Key] = item.Value;
        }
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var versions = new CacheVersionTracker();
        return (new MemoryCacheService(cache, versions, configuration), versions);
    }

    [Fact]
    public async Task Cache_WhenHit_ReturnsCachedValueWithoutCallingLoaderAgain()
    {
        var (cache, _) = Create();
        var calls = 0;
        Task<string> Loader(CancellationToken _) { calls++; return Task.FromResult("tenant-value"); }
        var first = await cache.GetOrCreateAsync("11111111-1111-1111-1111-111111111111", "Localization", "key", Loader);
        var second = await cache.GetOrCreateAsync("11111111-1111-1111-1111-111111111111", "Localization", "key", Loader);
        Assert.Equal("tenant-value", first);
        Assert.Equal("tenant-value", second);
        Assert.Equal(1, calls);
        var metrics = cache.GetMetrics();
        Assert.True(metrics["miss:Localization"] >= 1);
        Assert.True(metrics["hit:Localization"] >= 1);
    }

    [Fact]
    public async Task Cache_WhenDifferentTenantsShareKey_DoesNotLeakValue()
    {
        var (cache, _) = Create();
        var tenantA = Guid.NewGuid().ToString();
        var tenantB = Guid.NewGuid().ToString();
        var a = await cache.GetOrCreateAsync(tenantA, "Configuration", "timezone", _ => Task.FromResult("A"));
        var b = await cache.GetOrCreateAsync(tenantB, "Configuration", "timezone", _ => Task.FromResult("B"));
        var aAgain = await cache.GetOrCreateAsync(tenantA, "Configuration", "timezone", _ => Task.FromResult("wrong"));
        Assert.Equal("A", a);
        Assert.Equal("B", b);
        Assert.Equal("A", aAgain);
    }

    [Fact]
    public async Task Cache_WhenVersionBumped_InvalidatesPreviousEntry()
    {
        var (cache, versions) = Create();
        var tenant = Guid.NewGuid();
        var calls = 0;
        Task<string> Loader(CancellationToken _) { calls++; return Task.FromResult("v" + calls); }
        Assert.Equal("v1", await cache.GetOrCreateAsync(tenant.ToString(), "Rules", "leave-min", Loader));
        versions.Bump(tenant, "Rules", 0);
        Assert.Equal("v2", await cache.GetOrCreateAsync(tenant.ToString(), "Rules", "leave-min", Loader));
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Cache_WhenDisabled_BypassesCacheAndRecordsBypassMetric()
    {
        var (cache, _) = Create(new Dictionary<string, string?>
        {
            ["Platform:Cache:Enabled"] = "false"
        });
        var calls = 0;
        Task<string> Loader(CancellationToken _) { calls++; return Task.FromResult("fresh-" + calls); }
        Assert.Equal("fresh-1", await cache.GetOrCreateAsync("platform", "Modules", "all", Loader));
        Assert.Equal("fresh-2", await cache.GetOrCreateAsync("platform", "Modules", "all", Loader));
        Assert.Equal(2, calls);
        Assert.True(cache.GetMetrics()["bypass:Modules"] >= 1);
    }

    [Fact]
    public async Task Cache_WhenFeatureToggleDisabled_BypassesOnlyThatFeature()
    {
        var (cache, _) = Create(new Dictionary<string, string?>
        {
            ["Platform:Cache:Features:Permissions:Enabled"] = "false"
        });
        var permissionCalls = 0;
        Task<string> PermissionLoader(CancellationToken _) { permissionCalls++; return Task.FromResult("p"); }
        await cache.GetOrCreateAsync("platform", "Permissions", "catalog", PermissionLoader);
        await cache.GetOrCreateAsync("platform", "Permissions", "catalog", PermissionLoader);
        var moduleCalls = 0;
        Task<string> ModuleLoader(CancellationToken _) { moduleCalls++; return Task.FromResult("m"); }
        await cache.GetOrCreateAsync("platform", "Modules", "catalog", ModuleLoader);
        await cache.GetOrCreateAsync("platform", "Modules", "catalog", ModuleLoader);
        Assert.Equal(2, permissionCalls);
        Assert.Equal(1, moduleCalls);
    }

    [Fact]
    public async Task Cache_WhenLoaderFails_DoesNotCacheFailureAndRecordsFail()
    {
        var (cache, _) = Create();
        var calls = 0;
        Task<string> Failing(CancellationToken _)
        {
            calls++;
            if (calls == 1) throw new InvalidOperationException("transient");
            return Task.FromResult("ok");
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => cache.GetOrCreateAsync("platform", "Modules", "flaky", Failing));
        Assert.Equal("ok", await cache.GetOrCreateAsync("platform", "Modules", "flaky", Failing));
        Assert.True(cache.GetMetrics()["fail:Modules"] >= 1);
    }

    [Fact]
    public async Task Cache_WhenConcurrentCallersMiss_FillsSingleFlight()
    {
        var (cache, _) = Create();
        var calls = 0;
        var gate = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<string> Loader(CancellationToken _)
        {
            Interlocked.Increment(ref calls);
            return await gate.Task;
        }
        var first = cache.GetOrCreateAsync("platform", "Modules", "single", Loader);
        var second = cache.GetOrCreateAsync("platform", "Modules", "single", Loader);
        gate.SetResult("shared");
        var results = await Task.WhenAll(first, second);
        Assert.Equal(new[] { "shared", "shared" }, results);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Cache_WhenMaxEntriesReached_EvictsOldEntry()
    {
        var (cache, _) = Create(new Dictionary<string, string?>
        {
            ["Platform:Cache:MaxEntries"] = "1"
        });
        await cache.GetOrCreateAsync("platform", "Modules", "one", _ => Task.FromResult("one"));
        await cache.GetOrCreateAsync("platform", "Modules", "two", _ => Task.FromResult("two"));
        var calls = 0;
        var value = await cache.GetOrCreateAsync("platform", "Modules", "one", _ => { calls++; return Task.FromResult("reloaded"); });
        Assert.Equal("reloaded", value);
        Assert.Equal(1, calls);
        Assert.True(cache.GetMetrics()["eviction:Modules"] >= 1);
    }

    [Fact]
    public async Task Cache_WhenKeyOrFeatureContainsSecretLikeToken_Throws()
    {
        var (cache, _) = Create();
        var ex = await Assert.ThrowsAsync<ErpException>(() => cache.GetOrCreateAsync("platform", "Secrets", "smtp-password", _ => Task.FromResult("x")));
        Assert.Equal(ErrorCodes.ValidationFailed, ex.Code);
        await Assert.ThrowsAsync<ErpException>(() => cache.GetOrCreateAsync("platform", "Tokens", "anything", _ => Task.FromResult("x")));
    }

    [Fact]
    public async Task Cache_WhenTtlExpires_ReloadsValueAfterConfiguredSeconds()
    {
        var (cache, _) = Create(new Dictionary<string, string?>
        {
            ["Platform:Cache:Features:ShortLived:TtlSeconds"] = "1"
        });
        var calls = 0;
        Task<string> Loader(CancellationToken _) { calls++; return Task.FromResult("value-" + calls); }
        Assert.Equal("value-1", await cache.GetOrCreateAsync("platform", "ShortLived", "ttl", Loader));
        Assert.Equal("value-1", await cache.GetOrCreateAsync("platform", "ShortLived", "ttl", Loader));
        await Task.Delay(1300);
        Assert.Equal("value-2", await cache.GetOrCreateAsync("platform", "ShortLived", "ttl", Loader));
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Cache_WhenLoaderReturnsSecretLikeValue_DoesNotStoreIt()
    {
        var (cache, _) = Create();
        var calls = 0;
        Task<string> Loader(CancellationToken _) { calls++; return Task.FromResult("password=hunter" + calls); }
        var first = await cache.GetOrCreateAsync("platform", "Modules", "safe-key", Loader);
        var second = await cache.GetOrCreateAsync("platform", "Modules", "safe-key", Loader);
        Assert.Equal("password=hunter1", first);
        Assert.Equal("password=hunter2", second);
        Assert.Equal(2, calls);
        Assert.DoesNotContain(cache.GetMetrics().Keys, k => k.Contains("hit:Modules") || k.Contains("miss:Modules"));
    }

    [Fact]
    public async Task Cache_WhenPlatformNamespaceUsed_IsSeparateFromTenant()
    {
        var (cache, _) = Create();
        var platform = await cache.GetOrCreateAsync("platform", "Modules", "catalog", _ => Task.FromResult("platform-catalog"));
        var tenant = await cache.GetOrCreateAsync(Guid.NewGuid().ToString(), "Modules", "catalog", _ => Task.FromResult("tenant-catalog"));
        Assert.Equal("platform-catalog", platform);
        Assert.Equal("tenant-catalog", tenant);
    }
}
