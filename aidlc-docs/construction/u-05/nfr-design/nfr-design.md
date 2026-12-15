# U-05 NFR Design - Configuration and secrets

**Unit**: U-05 - Configuration and secrets
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
IConfigurationRepository, ISecretReferenceRepository, IEmailProviderConfigurationRepository, IAuditRepository
Configuration resolution returns typed values from definitions; writes create versions within a Unit of Work then invalidate cache; secret store is an abstraction with in-memory implementation for this scope; no secret value enters domain configuration rows or logs.

### Caching
Configuration values cached per tenant with configuration feature TTL; versioned cache invalidation on save/version changes; secret references are not cacheable secret values.

### Legal and Localization
Mandatory minimum checks consult versioned approved Bangladesh legal rules before accepting tenant configuration; violations include rule key/version/required minimum.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
