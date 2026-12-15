# Caching Test Evidence (AMD-04)

**Date**: 2026-12-15
**Suites**: `PolicyTests` (pure), `ApiTests.CacheServiceTests` (in-process `MemoryCacheService`), API integration (config/lifecycle invalidation), architecture tests

## Controls verified
- **Hit avoids loader/DB call**: `CacheServiceTests.Cache_WhenHit_ReturnsCachedValueWithoutCallingLoaderAgain` asserts loader call count == 1 and hit/miss metrics; `SecurityAndCacheIsolationTests.Cache_WhenRealDbValueChanges_ReturnsCachedValueUntilVersionInvalidated` modifies the DB row directly and verifies cached response remains until version invalidation, proving the hit path made no DB read.
- **Miss populates**: same test plus `Cache_WhenPlatformNamespaceUsed_IsSeparateFromTenant`.
- **Tenant-scoped keys/cross-tenant isolation**: `PolicyTests.Cache_WhenDifferentTenantsReadSameKey_UsesTenantIsolatedVersionedKeys`; `CacheServiceTests.Cache_WhenDifferentTenantsShareKey_DoesNotLeakValue`; `Cache_WhenPlatformNamespaceUsed_IsSeparateFromTenant`.
- **Versioned invalidation**: `CacheServiceTests.Cache_WhenVersionBumped_InvalidatesPreviousEntry`; API `TenantAuthApiTests.Config_WhenVersioned_CreatesHistoryAndEffectiveResolutionAndInvalidatesCache`; tenant suspension/retirement invalidates cache versions and revokes sessions (`TenantLifecycle_WhenSuspended_InvalidatesCachesRevokesSessionsAndAudits`); platform/tenant cache version records persisted by `CacheInvalidationService`.
- **TTL resolution/expiry**: `PolicyTests.Cache_WhenTtlsConfigured_ResolvesFeatureTtlOverDefault`; `MemoryCacheService` applies `AbsoluteExpirationRelativeToNow` using feature TTL/default feature TTL map/override/default with minimum 1 second; `CacheServiceTests.Cache_WhenTtlExpires_ReloadsValueAfterConfiguredSeconds` waits for 1-second feature TTL and verifies reload; TTL configurable via `Platform:Cache:DefaultTtlSeconds` and `Platform:Cache:Features:{feature}:TtlSeconds`.
- **Disabled/toggle mode**: `CacheServiceTests.Cache_WhenDisabled_BypassesCacheAndRecordsBypassMetric`, `Cache_WhenFeatureToggleDisabled_BypassesOnlyThatFeature`.
- **Failure fallback**: `Cache_WhenLoaderFails_DoesNotCacheFailureAndRecordsFail` (failure not cached; loader retried; fail metric recorded).
- **No secrets/tokens cached**: `PolicyTests.Cache_WhenSecretKeyAttempted_NeverStoresSecret`; `CacheServiceTests.Cache_WhenKeyOrFeatureContainsSecretLikeToken_Throws` (422 `ValidationFailed`), `Cache_WhenLoaderReturnsSecretLikeValue_DoesNotStoreIt` (secret-like value returned but never stored; loader invoked again on next read).
- **Single-flight fill**: `CacheServiceTests.Cache_WhenConcurrentCallersMiss_FillsSingleFlight` (2 concurrent misses => 1 loader call, shared result).
- **Bounded size/eviction**: `Cache_WhenMaxEntriesReached_EvictsOldEntry` (MaxEntries=1 evicts oldest and records eviction metric).
- **Metrics**: `CacheServiceTests` assert hit/miss/bypass/fail/eviction metrics; `/metrics` exposes `cache` dictionary; health includes cache state.
- **Multi-instance coherence design/test**: `CacheVersionTracker` + persisted `CacheVersionStamps` versioned keys; `MemoryCacheService.SyncPersistedVersionsAsync` re-reads persisted tenant/platform stamps per configured `Platform:Cache:VersionCheckSeconds` interval (and includes platform version in tenant keys so platform invalidations propagate to tenant caches). `SecurityAndCacheIsolationTests.Cache_WhenTwoInstancesSharePersistedVersionStamp_InvalidatesThroughDatabase` uses two independent `MemoryCacheService`/`CacheVersionTracker` instances over the real DB stamp repository and verifies tenant invalidation and platform invalidation update cache keys; `Platform:Cache:VersionCheckSeconds=0` forces immediate DB check in tests. Multi-process staging soak remains recommended.
- **Confinement**: `ArchitectureTests.Architecture_WhenApplicationInspected_NoDbContextOrEfUsage` (no `IMemoryCache` in Application), `Architecture_WhenDirectCacheUsageOutsideImplementation_Detected`, `Architecture_WhenDirectCacheOrHardcodedStringUsed_Detected` (direct IMemoryCache only in approved implementation).
- **What is not cached**: secrets, tokens, credentials, queue message bodies, export tokens, audit log. Cache configuration reviewed in design; secret-like key/value guards enforce at runtime.

- **Consumer services using ICacheService**: `AuthorizationService` (permission catalog/role permissions, feature Permissions), `TenantService` (tenant metadata, feature Tenants), `ModuleRegistry` (module list/tenant enablement, feature Modules), `IntegrationService` (entitlements, feature Entitlements), `CommunicationService` (published email templates, feature EmailTemplates), plus Localization/Configuration/Organization consumers; platform version bump propagates to tenant keys.

## Configuration
`Platform__Cache__Enabled`, `Platform__Cache__DefaultTtlSeconds`, `Platform__Cache__MaxEntries`, `Platform__Cache__Features__{Feature}__Enabled`, `Platform__Cache__Features__{Feature}__TtlSeconds` (Localization, Configuration, Modules, Entitlements, Permissions, EmailTemplates, Organization). Defaults to enabled with 300s default TTL when unset.

BMAD agent: Amelia
