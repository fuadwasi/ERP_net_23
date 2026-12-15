# U-08 NFR Design - Workflow and approval engine

**Unit**: U-08 - Workflow and approval engine
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IWorkflowRepository
WorkflowService enforces transitions and self-approval using current membership identity; transition history and audit append inside a Unit of Work; approval limits/authorization remain in U-04.

### Caching
Workflow definitions can be cached per tenant/version; workflow instances/transitions are not cached; definition writes invalidate workflow namespace.

### Legal and Localization
Approval routing uses BDT amounts and effective-dated delegation from U-04; audit records approval decisions; no workflow rule bypasses legal minimum or segregation-of-duties controls.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
