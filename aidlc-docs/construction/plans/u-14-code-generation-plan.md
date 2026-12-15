# U-14 Code Generation Plan - In-memory caching foundation

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-14 - In-memory caching foundation
**Stories**: US-005, US-006, US-007, US-008, US-050
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Infrastructure/Services/SecurityAndCacheServices.cs; src/Erp.Application/Policies.cs (CacheKeyPolicy); src/Erp.Application/Abstractions.cs; src/Erp.Infrastructure/Persistence/Repositories.cs (CacheVersionRepository)

## Repository Interfaces and Unit of Work Boundaries
ICacheVersionRepository, ICacheService, ICacheInvalidationService
ICacheService lives in Application; MemoryCacheService lives in Infrastructure; direct IMemoryCache usage is confined to MemoryCacheService and DI registration; cache invalidation is persisted in cache version stamps and combined with in-process tracker.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Feature toggles and TTLs: Platform:Cache:Enabled, DefaultTtlSeconds, MaxEntries, Features:{feature}:Enabled/TtlSeconds; metrics count hit, miss, bypass, fail, eviction; multi-instance coherence uses database version stamps added to keys so writes on one instance invalidate stale keys on the next read.

## Legal Rule Handling
Cached legal-rule resolution and localization are keyed by tenant/feature/version; legal approvals and publication bump versions; no legal content is cached across tenants.

## Tests and Acceptance Links
PolicyTests.Cache_WhenDifferentTenantsReadSameKey_UsesTenantIsolatedVersionedKeys; PolicyTests.Cache_WhenSecretKeyAttempted_NeverStoresSecret; PolicyTests.Cache_WhenPlatformGlobalKeyed_UsesPlatformNamespace; PolicyTests.Cache_WhenTtlsConfigured_ResolvesFeatureTtlOverDefault; ApiTests.CacheServiceTests (12 in-process cache tests, no database: hit/miss, tenant isolation, version invalidation, disabled/toggle bypass, loader failure, single-flight, eviction, secret key/value rejection, platform namespace); ArchitectureTests.Architecture_WhenApplicationInspected_NoDbContextOrEfUsage (no IMemoryCache in Application); ArchitectureTests.Architecture_WhenDirectCacheUsageOutsideImplementation_Detected (direct IMemoryCache only in approved implementation)

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
