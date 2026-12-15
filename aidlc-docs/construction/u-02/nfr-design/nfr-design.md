# U-02 NFR Design - Identity, authentication and memberships

**Unit**: U-02 - Identity, authentication and memberships
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IUserRepository, IUserSessionRepository, IPasswordRecoveryTokenRepository, IInvitationRepository, ITenantMembershipRepository, IAuditRepository
Auth/account services own Unit of Work transactions for identity, sessions and invitations; email sending is never inline—invitation/recovery emails are persisted to the queue via ICommunicationService; authentication middleware resolves membership server-side.

### Caching
Resolved user/membership context is not cached with secrets; permissions/module caches invalidated on membership/role changes; tokens are never cached in the tenant cache.

### Legal and Localization
Invitation/recovery templates rendered in user/tenant locale with Bangla/English resources; no sensitive token values written to logs or audit; audit records capture auth events without credentials.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
