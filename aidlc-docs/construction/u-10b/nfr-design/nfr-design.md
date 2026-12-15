# U-10b NFR Design - API, integrations, entitlements, search, notifications and governance ops

**Unit**: U-10b - API, integrations, entitlements, search, notifications and governance ops
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IApiClientRepository, IWebhookRepository, IEntitlementRepository, INotificationMessageRepository, IIdempotencyRepository, ISearchRepository
Integrations live in Application services; idempotency stored in DB per tenant with request hash; architecture tests enforce dependency direction, repository/UoW, no DbContext in API, no SMTP outside adapter, direct IMemoryCache confinement; OpenAPI is generated from running API and committed.

### Caching
Entitlements, modules and permissions are cached tenant-scoped with invalidation on write; search results are not cached; no API secrets/tokens cached.

### Legal and Localization
Localized error/notification content uses stable codes and bn-BD/en resources; Bangladesh defaults validated; operational metrics/alerts support email queue/cache/jobs; documented agy governance and issue log evidence.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
