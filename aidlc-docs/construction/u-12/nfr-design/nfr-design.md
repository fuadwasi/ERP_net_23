# U-12 NFR Design - Bulk import/export framework

**Unit**: U-12 - Bulk import/export framework
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IImportRepository, IExportRepository, IUserRepository, IOrganizationUnitRepository, IAuditRepository
Bulk framework is built once and reused by module import types; request thread parses/validates small files synchronously and enqueues >500 rows via IBackgroundTaskQueue; batch state updates use Unit of Work; no module-specific infrastructure outside shared framework.

### Caching
Templates and localized error labels cached tenant-scoped where appropriate; batch/progress/results not cached; export tokens are hashed/single-use and never cached; imports invalidate user/organization caches after commit.

### Legal and Localization
Bangla/English templates and error reports preserve UTF-8 and locale; users import supports normalized identity rules; legal-hold prevents deletion of held documents; imports/exports audited; no secrets included in templates or error output.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
