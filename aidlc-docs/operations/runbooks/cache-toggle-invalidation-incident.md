# Runbook: Cache Toggle, Invalidation and Incident Handling

**Signals**: stale configuration/permissions/legal rules, elevated `fail:*` or bypass metrics, cache miss storm/hit-rate drop, suspected cross-tenant data.
1. Immediate isolation if cross-tenant exposure suspected: disable caching globally via `Platform:Cache:Enabled=false` (or per-feature `Platform:Cache:Features:{Feature}:Enabled=false`) and restart/redeploy config; cache bypasses safely and falls back to database.
2. Invalidate affected namespaces: configuration/role/permission/localization/legal/module writes normally call `ICacheInvalidationService`, which persists a bumped `CacheVersionStamps` row (tenant or platform) and updates `CacheVersionTracker`. Versioned keys ensure other instances observe new version on next read.
3. Clear in-process entries: restart affected API instance(s) or use platform maintenance operation; no need to delete secrets (never cached).
4. Verify no secrets cached: cache key/value policy rejects secret-like keys/values (tests cover `smtp-password`, `token`, `secret` names); review metrics and keys; do not log cached values.
5. Recovery: re-enable cache after fix; monitor hit/miss/fail/eviction metrics and `/health`. Document incident timeline; rotate any credential if exposure suspected.
6. Note: Redis/distributed cache can replace `MemoryCacheService` behind `ICacheService`; database version stamps support coherence across instances even with local memory caches.

BMAD agent: Winston
