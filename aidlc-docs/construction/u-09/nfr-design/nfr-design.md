# U-09 NFR Design - Documents, numbering and scheduled jobs

**Unit**: U-09 - Documents, numbering and scheduled jobs
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IDocumentRepository, INumberSequenceRepository, IJobRepository, IAuditRepository
File bytes stored via IDocumentStorage abstraction (local storage path in config); metadata and allocations in DB through Unit of Work; sequence allocation uses serializable/transactional read-modify-write; job executions persist history.

### Caching
Sequences and documents are not cached; numbering statutory hook resolution may use cached legal rules with invalidation on legal publication; no document bytes cached.

### Legal and Localization
Statutory numbering hook key connects numbering to legal rule sets; gap policy configurable (AllowGaps/NoGaps); document retention/legal hold supports legal evidence; audit on document upload/delete/hold.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
