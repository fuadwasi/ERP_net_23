# U-07 NFR Design - Audit, governance and support access

**Unit**: U-07 - Audit, governance and support access
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IAuditRepository, IRetentionPolicyRepository, IExportRepository, ISupportAccessGrantRepository
Audit appends serialize per process to preserve chain ordering within a request; audit events are stored in the same context/transaction where applicable; exports/deletion/governance operations use Unit of Work and audit.

### Caching
Audit and governance queries are not cached; tenant suspension/retirement and role/permission changes trigger cache invalidation through the cache version stores; no export tokens cached.

### Legal and Localization
Legal hold blocks deletion of held documents; retention policies are configurable versioned governance controls; audit chain provides tamper evidence for legal-rule approvals and support access; support access never bypasses RLS/tenant validation.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
