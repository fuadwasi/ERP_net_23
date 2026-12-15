# U-10a NFR Design - Localization and Bangladesh legal-rule foundation

**Unit**: U-10a - Localization and Bangladesh legal-rule foundation
**Date**: 2026-12-15

## Implementation Tactics

### Repository Interfaces and Unit of Work
ILocalizationResourceRepository, INotificationTemplateRepository, ILegalRepository
Localization and legal services live in Application and depend on repository interfaces and Unit of Work; PDF/file infrastructure stays in Infrastructure; seeded baseline resources include Bangla/English keys; legal-rule hooks are exposed via ILegalRuleProvider contract for future HR/Payroll modules.

### Caching
Published localization resources and templates cached per tenant with versioned keys; publication/retirement invalidates localization/template versions; legal-rule resolution cached under legal feature and invalidated on approval/retirement.

### Legal and Localization
Bangladesh Labour Act, 2006 / Bangladesh Labour Rules, 2015 rule metadata is effective-dated and requires legal review reference for approval; seeded rule packs remain Draft/PendingLegalReview; tenant cannot undercut mandatory minimums; legal signoff records reviewer/reference/scope; disclaimer displayed in resolved rules/templates.

### Resilience, Observability and Multi-Instance Coherence
- Health/readiness and metrics endpoints expose database connectivity and queue/cache counters; failures are logged without secrets/PII.
- Database-backed version stamps (`CacheVersionStamps`) + in-process `CacheVersionTracker` make cache keys versioned so an invalidation on one instance is observed by other instances on the next read.
- Background processing (email dispatcher, import worker) uses safe claiming/lease and retry semantics; request paths remain non-blocking for bulk work above threshold.
- Errors use `ErrorCodes` stable codes plus localized messages; correlation IDs are attached to requests/audit events.

BMAD agent: Amelia
