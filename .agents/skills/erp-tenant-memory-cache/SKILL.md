---
name: erp-tenant-memory-cache
description: >-
  Guides design, implementation, and verification of tenant-scoped in-memory
  caching in ERP_net_23 to eliminate redundant database queries while enforcing
  strict multi-tenant isolation and deterministic invalidation. Use when adding
  or reviewing caching for tenants, configurations, roles/permissions,
  localization resources, or feature entitlements.
---

# ERP Tenant-Scoped In-Memory Caching Skill

Use this skill when adding in-memory caching to reduce repetitive database calls without introducing cross-tenant data leaks or stale authorization/configuration bugs. See `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-04) for the binding requirements: cache-aside `ICacheService` over `IMemoryCache`, tenant-scoped versioned keys, explicit TTL/invalidation, single-flight, metrics/toggles, never cache secrets/tokens, direct `IMemoryCache` confined to the cache implementation, and a documented multi-instance coherence design.

## 1. Approved Cache Candidates
Prioritize caching high-read, low-churn metadata:
- Tenant lookup by ID/code/domain and tenant active/suspended status
- Resolved hierarchical configuration (`Platform → Tenant → Branch → Module → User`)
- User `TenantMembership`, role assignments, permissions, and data-access policies
- Localization resource dictionaries (`bn-BD`, `en`, by locale + version)
- Subscription plan entitlements and enabled module manifests
- Tenant email provider non-secret metadata (never the resolved SMTP password/OAuth secret)

## 2. Keying & Isolation Rules
1. **Cache Abstraction:** Access caching through the dedicated application interface `ICacheService` plus a cache-key/policy factory, implemented over `IMemoryCache` in Infrastructure; direct `IMemoryCache` usage is confined to that implementation by architecture tests and never scattered across controllers or repositories.
2. **Mandatory Scope Prefix:**
   - Tenant-scoped entries MUST include the server-validated `TenantId`: `tenant:{tenantId}:{namespace}:{key}:v{version}` (e.g., `tenant:{tenantId}:config:{scope}:{key}:v{version}` or `tenant:{tenantId}:permissions:user:{userId}:v{version}`).
   - Platform-wide entries MUST use `platform:{area}:{key}` and contain no tenant-private data.
3. **Never Cache Raw Secrets:** Never place passwords, SMTP credentials, API client secrets, JWT signing keys, unmasked tokens, one-time tokens or mutable transactional state in memory cache. No secret-caching exception applies (AMD-04).

## 3. Invalidation & Concurrency Rules
1. **Deterministic Invalidation / Version Bump:**
   - Every command/use case that mutates cached state (tenant status change, membership revocation, role/permission update, config version activation, localization edit, entitlement toggle) MUST invalidate the affected key or increment a tenant/area cache version token after commit.
2. **Bounded TTLs & Stampede Guard:**
   - Always set explicit absolute and/or sliding expiration (`MemoryCacheEntryOptions`) and cache size limits so stale entries cannot live indefinitely even if an invalidation event is missed.
   - Use per-key synchronization or `GetOrCreateAsync` patterns to prevent cache stampedes on cold start; avoid caching mutable tracked EF entities (cache immutable DTOs/records only).

- **Multi-instance coherence:** because `IMemoryCache` is process-local, design cross-node coherence (event-driven invalidation through outbox/event bus and/or cheap version-token checks against the database, or an optional distributed cache adapter via the same abstraction) and document the approved staleness bound. Emit hit/miss/eviction/invalidation/duration metrics and per-feature disable/toggle configuration using canonical keys: `Platform:Cache:Enabled`, `Platform:Cache:DefaultTtlSeconds`, `Platform:Cache:MaxEntries`, `Platform:Cache:Features:{Feature}:Enabled`, `Platform:Cache:Features:{Feature}:TtlSeconds` (Localization, Configuration, Modules, Entitlements, Permissions, EmailTemplates, Organization), plus `Platform:Jurisdiction:DefaultCountry=BD`, `Platform:Jurisdiction:DefaultCurrency=BDT`, `Platform:Jurisdiction:DefaultTimeZone=Asia/Dhaka`, `Platform:Localization:DefaultLanguage=bn-BD`, `Platform:Localization:FallbackLanguage=en`, `Platform:Localization:SupportedLanguages=bn-BD,en`. Never cache transient failures as valid data; use bounded cache size and single-flight per key.

## 4. Verification
- **Unit tests (fakes/in-memory):** prove cache hit avoids a second repository call, miss populates, TTL expires, write/update invalidates or bumps version so the next read reflects new state, disabled/failure fallback behavior, no secrets cached, and Tenant A vs. Tenant B lookups never collide or bleed across keys.
- **Integration tests (real SQL Server):** instrument repeated query to show first-load database call then cache hit, invalidation changes result, cross-tenant isolation, single-flight concurrency and metrics evidence.
- **Architecture tests:** direct `IMemoryCache` usage confined to the caching implementation.

## 5. Delivery Hygiene & Common-Mistake Guards
- Follow `.agents/rules/delivery-hygiene-and-common-mistakes.md` and skill `erp-delivery-hygiene`.
- Keep caching requirement, design, QA and build/test evidence documents complete (no `<...>` placeholders; all `[Answer]:` filled; `BMAD agent:` lines; trace named tests; update `aidlc-docs` state/audit and run `agy` after each BMAD batch).
- Run linters, tests and coverage before push; verify fresh-clone `make install && make test && make lint` and one-command Docker startup. Print coverage; never disable a linter rule or skip a failing test.
- Never commit `.env`, secrets/tokens, local AI locks/caches, course material or reports; use small typed commits with no AI co-author line. Keep methods/tests short, focused and free of copy-paste duplication; check dependency vulnerabilities before release.
