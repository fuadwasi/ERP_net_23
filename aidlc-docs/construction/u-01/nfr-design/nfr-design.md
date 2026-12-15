# U-01 NFR Design - Tenant and isolation

**Unit**: U-01 - Tenant and isolation
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
ITenantRepository, IPlanRepository, ITenantDomainRepository, ITenantSubscriptionRepository, ITenantLegalDocumentRequirementRepository, ITenantMembershipRepository, IAuditRepository, ICacheVersionRepository
Tenant registration/provisioning/suspension/retirement own a Unit of Work transaction; audit append and cache invalidation occur inside the same unit-use-case boundary; repositories never expose IQueryable.

### Caching
Tenant metadata and configuration entries use tenant-scoped versioned keys; suspension/lifecycle writes bump tenant cache versions; no credentials or tokens cached.

### Legal and Localization
Tenant creation materializes Bangladesh jurisdiction defaults (BD, BDT, Asia/Dhaka, bn-BD/en) and legal-document requirement placeholders; no labour-law constants are hardcoded in tenant logic.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
