# U-06 NFR Design - Communication, email queue and dispatcher

**Unit**: U-06 - Communication, email queue and dispatcher
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IEmailProviderConfigurationRepository, IEmailQueueRepository, IEmailDeliveryAttemptRepository, IEmailSuppressionRepository, INotificationTemplateRepository
CommunicationService persists queue rows and returns; EmailDispatcher is the only component calling IEmailProviderAdapter (CaptureEmailProviderAdapter in this build; SMTP/provider SDK confined to EmailInfrastructure.cs); admin operations use Unit of Work and audit.

### Caching
Email provider non-secret metadata and localized templates cached tenant-scoped; publication/provider changes invalidate respective namespaces; message content and credentials never cached in secret-like keys.

### Legal and Localization
Email locale/template snapshot resolved with Bangla/English fallback at enqueue; statutory notices can use approved statutory templates; dispatcher default 60s documented AMD-03; no direct SMTP outside adapter proven by architecture test.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
