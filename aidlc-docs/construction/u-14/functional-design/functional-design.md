# U-14 Functional Design - In-memory caching foundation

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-14 - In-memory caching foundation
**Stories**: US-005, US-006, US-007, US-008, US-050
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
CacheVersionStamp (persisted version per tenant/platform namespace), CacheVersionTracker (in-process version cache), ICacheService abstraction over IMemoryCache

## Business Rules and Validation
Tenant-scoped versioned keys (tenant:{id}:{feature}:{key}:v{version} and platform:{feature}:{key}:v{version}); per-feature enable toggle and TTL; default TTL 300s; max entries with oldest-entry eviction; single-flight fill per key; loader failures are not cached; secret-like keys rejected and secret-like values not stored; writes invalidate via version bump; disabled mode bypasses cache.

## API Surface
Cache behavior is consumed by configuration, permissions, localization, legal rules, modules, entitlements, templates and organization; GET /health and /metrics expose health and cache counters; no direct cache administration route exposes secrets.

## Acceptance Mapping
PolicyTests.Cache_WhenDifferentTenantsReadSameKey_UsesTenantIsolatedVersionedKeys; PolicyTests.Cache_WhenSecretKeyAttempted_NeverStoresSecret; PolicyTests.Cache_WhenPlatformGlobalKeyed_UsesPlatformNamespace; PolicyTests.Cache_WhenTtlsConfigured_ResolvesFeatureTtlOverDefault; ApiTests.CacheServiceTests (12 in-process cache tests, no database: hit/miss, tenant isolation, version invalidation, disabled/toggle bypass, loader failure, single-flight, eviction, secret key/value rejection, platform namespace); ArchitectureTests.Architecture_WhenApplicationInspected_NoDbContextOrEfUsage (no IMemoryCache in Application); ArchitectureTests.Architecture_WhenDirectCacheUsageOutsideImplementation_Detected (direct IMemoryCache only in approved implementation)

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
