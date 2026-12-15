# U-11 NFR Design - Module extension framework and manifest

**Unit**: U-11 - Module extension framework and manifest
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IModuleRepository, IEntitlementRepository, IAuditRepository
Modules register via manifest/IModuleRegistry without modifying core switch statements; module data ownership declared in manifest; module contract interfaces live in Application; enable/disable uses Unit of Work and audit.

### Caching
Registered modules and tenant module enablement cached; module registration/enablement bump modules namespace; localized module resources invalidated separately.

### Legal and Localization
Manifest requires module IDs and localization locales including bn-BD/en; statutory/legal-policy hook keys allow future HR/Payroll modules to consume platform legal-rule contracts; no module bypasses platform legal minimums.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
