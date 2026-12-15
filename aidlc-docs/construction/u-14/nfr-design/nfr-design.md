# U-14 NFR Design - In-memory caching foundation

**Unit**: U-14 - In-memory caching foundation
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
ICacheVersionRepository, ICacheService, ICacheInvalidationService
ICacheService lives in Application; MemoryCacheService lives in Infrastructure; direct IMemoryCache usage is confined to MemoryCacheService and DI registration; cache invalidation is persisted in cache version stamps and combined with in-process tracker.

### Caching
Feature toggles and TTLs: Platform:Cache:Enabled, DefaultTtlSeconds, MaxEntries, Features:{feature}:Enabled/TtlSeconds; metrics count hit, miss, bypass, fail, eviction; multi-instance coherence uses database version stamps added to keys so writes on one instance invalidate stale keys on the next read.

### Legal and Localization
Cached legal-rule resolution and localization are keyed by tenant/feature/version; legal approvals and publication bump versions; no legal content is cached across tenants.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
