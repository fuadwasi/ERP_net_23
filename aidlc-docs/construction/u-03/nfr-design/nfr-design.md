# U-03 NFR Design - Organization and effective dating

**Unit**: U-03 - Organization and effective dating
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IOrganizationUnitRepository, IPositionRepository, IEmployeeAssignmentRepository, IReportingRelationshipRepository
Each org mutation runs in a Unit of Work transaction; transfer closes prior assignment and inserts new one atomically; org cache invalidation performed after successful write.

### Caching
Organization tree and unit metadata use tenant-scoped cache keys; org writes bump organization namespace version.

### Legal and Localization
Effective dating supports statutory/HR assignment history; timestamps UTC; transfer/effective date validation uses Bangladesh business timezone for date boundaries; no labour-law constants embedded in org logic.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
