# Tenant-Safe In-Memory Caching Design

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)
**Requirements**: BR-20, F-20, FR-CCH-01..08, NFR-CCH-01, NFR-PERF-04, D-30, AMD-04

## 1. Abstraction and Confinement

- Application/domain code and modules depend on `ICacheService` and cache-key/policy abstractions, never directly on `IMemoryCache` or `Microsoft.Extensions.Caching.Memory`.
- `MemoryCacheService` in Infrastructure is the only type that references `IMemoryCache`; architecture tests enforce this confinement. The abstraction allows an optional distributed cache adapter later without caller changes.

## 2. Key Scoping

- Tenant-scoped keys MUST include validated TenantId, feature, resource key and version: `tenant:{tenantId}:{feature}:{key}:v{version}` (for example `tenant:{guid}:config:{scope}:{key}:v{3}`, `tenant:{guid}:localization:{module}:{locale}:v{5}`, `tenant:{guid}:permissions:{membershipId}:v{securityStamp}`).
- Platform-global keys use `platform:{feature}:{key}:v{version}` and contain no tenant-private data.
- Cache entries preserve the exact tenant/filter scoping of the database query; no shared cross-tenant objects or filtered-read leakage.

## 3. Cache Candidates and Policies

| Candidate | Namespace/feature | TTL config default | Invalidation trigger |
|---|---|---|---|
| Localization resources/templates | Localization | 3600s | resource/template publish/retire |
| Configuration definitions/resolved tenant/branch/module values | Configuration | 300s | config write/activation/effective date |
| Module manifests/navigation metadata | Modules | 600s | module registration/enablement/upgrade |
| Feature entitlements/plan metadata | Entitlements | 300s | plan/entitlement/trial/module toggle |
| Permission catalog/role definitions/membership auth data | Permissions | 60s | role/permission assignment/security stamp/session revocation |
| Non-secret email provider metadata/templates | EmailTemplates | 600s | provider metadata/template publication |
| Currency/timezone/format/jurisdiction static lookups | Configuration/Localization | 300s | config/jurisdiction change |
| Organization unit/tree lookups | Organization | 300s | org write/transfer/delete |
| Static lookup lists | Modules/Configuration | 600s | version bump |

Never cache: passwords, secret values/tokens/SMTP credentials, OTP/one-time tokens, active session tokens, mutable transactional state whose staleness causes incorrect business decisions. Authorization decisions only with explicit versioning/security-stamp invalidation and short TTL (60s default); stale authorization must not outlive version changes.

## 4. Configuration Keys

Validated canonical keys: `Platform:Cache:Enabled` (default true in production), `Platform:Cache:DefaultTtlSeconds` (default 300), `Platform:Cache:MaxEntries` (default 10000), per-feature `Platform:Cache:Features:{Feature}:Enabled` and `Platform:Cache:Features:{Feature}:TtlSeconds` for features `Localization`, `Configuration`, `Modules`, `Entitlements`, `Permissions`, `EmailTemplates`, `Organization`; `Platform:Jurisdiction:DefaultCountry=BD`, `Platform:Jurisdiction:DefaultCurrency=BDT`, `Platform:Jurisdiction:DefaultTimeZone=Asia/Dhaka`; `Platform:Localization:DefaultLanguage=bn-BD`, `Platform:Localization:FallbackLanguage=en`, `Platform:Localization:SupportedLanguages=bn-BD,en`. `.env.example` documents these keys; invalid values fail startup validation.

## 5. Invalidation and Multi-Instance Coherence

- `ICacheInvalidationService` bumps `CacheVersionStamps` (`TenantId` nullable platform, `Namespace`, `Version`, `UpdatedAtUtc`) and removes affected local keys after commit on: tenant lifecycle change, configuration write/activation, role/permission/role assignment change, membership/security stamp change, localization/template publication, organization write/transfer, entitlement/module toggle.
- `IMemoryCache` is per-process. Multi-instance coherence design: version-stamped keys and cheap version checks against `CacheVersionStamps` (loaded with short TTL/version token) plus outbox/event-driven invalidation contract; optional distributed cache adapter can replace/extend implementation later without caller changes. Documented staleness bound: authorization/config/permission caches short TTL (60-300s) plus immediate local invalidation; cross-node convergence bounded by version-check/outbox interval, with explicit requirement never to serve stale authorization/legal decisions beyond configured bound. Integration tests simulate two instances/version bump.

## 6. Resilience, Sizing and Observability

- `GetOrCreateAsync` uses single-flight per-key locking so concurrent misses trigger one loader; waiters receive same result.
- Bounded size `Platform:Cache:MaxEntries`; when exceeded, evict/deny entries with eviction metric; no unbounded growth.
- Cache misses fall back to tenant-filtered repository/DB with configured timeout/retry policy; transient failures are not cached as valid data; disabled mode/per-feature toggle bypasses cache cleanly; cache failure never causes unhandled error or unbounded DB calls.
- Metrics counters: hits, misses, evictions, invalidations, single-flight waits, load duration, entries count; logs never contain cached secrets/sensitive payloads. Health/runbook documents disable/toggle/invalidation incident handling.

## 7. Tests

- Unit (fakes/time abstraction): hit avoids repository call; miss populates; TTL expiry reloads; per-feature toggle/TTL honored; invalidation on writes/publications/role/security stamp/tenant change; disabled mode; failure fallback; single-flight; size bound/eviction; tenant-separated keys; platform namespace; secret/token keys refused; metrics emitted; multi-instance version bump detected.
- Integration (real SQL Server 2022 + instrumented repository): repeated query after first load avoids repository/DB calls; invalidation updates behavior; tenant A cannot read tenant B cached values; concurrent miss populates once; no secrets cached; benchmark note records ≥90% hit rate / DB-call reduction for configured reference reads.

BMAD agent: Winston
