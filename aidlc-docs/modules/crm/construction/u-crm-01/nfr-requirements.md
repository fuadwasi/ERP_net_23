# U-CRM-01 NFR Requirements

**Title:** Module foundation, data model, references, settings, RLS and catalog
**Date:** 2026-12-19

- Security: RBAC/resource permissions, RLS, no secrets in CRM tables/cache.
- Reliability: idempotent additive migration; existing core suites stay green.
- Auditability: every admin mutation appends core hash-chained AuditEvent.
- Performance: reference/settings metadata cached under tenant-scoped `CrmMetadata` feature with explicit invalidation.

BMAD agent: Amelia
