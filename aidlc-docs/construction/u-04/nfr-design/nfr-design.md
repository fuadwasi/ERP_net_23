# U-04 NFR Design - Authorization and approval authority

**Unit**: U-04 - Authorization and approval authority
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IRoleRepository, IPermissionRepository, IRoleAssignmentRepository, IDataAccessPolicyRepository, IApprovalLimitRepository, IDelegationRepository, IAuditRepository
Authorization checks occur in API support layer for every endpoint using IAuthorizationService; role/policy/limit/delegation writes use Unit of Work; authorization failures raise 403/404 consistently.

### Caching
Permission catalog and role assignments cached with tenant/platform scoped versioned keys; role/assignment/policy writes invalidate permissions namespace.

### Legal and Localization
Approval limits use BDT default currency, threshold evaluation server-side; delegation validity is effective-dated; auth decisions audited where required; no client-supplied tenant/role claims trusted.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
