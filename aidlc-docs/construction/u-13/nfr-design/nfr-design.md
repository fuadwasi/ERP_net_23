# U-13 NFR Design - Platform and tenant admin console

**Unit**: U-13 - Platform and tenant admin console
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
No direct data access; all reads/writes through ApiService HTTP wrapper
Standalone Angular components with signals; API base path /api/v1 proxied in dev/nginx; guards enforce authentication/platform role; i18n keys map bn-BD/en resources; no server secrets in client storage.

### Caching
Client keeps only token/user/tenant in localStorage; server remains source of truth for tenant-scoped data; language change updates i18n resources; no secrets stored.

### Legal and Localization
UI labels/errors available in Bangla and English; Asia/Dhaka/BDT/bilingual defaults surfaced; statutory/legal screens show legal rule sets and disclaimer via API; tests cover Bangla/English flows.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
