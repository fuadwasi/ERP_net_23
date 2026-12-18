# U-CRM-03 Infrastructure Design

**Title:** Send, approval loop, validity/expiry, rejection/withdrawal, audit history
**Date:** 2026-12-19

- `CrmService.Approvals.cs`, `CrmService.Audit.cs`, `CrmExpiryJob` BackgroundService + callable `RunOnceAsync`/`RunTenantAsync` with fresh per-tenant DI scope; `CrmNoticeLog` dedupe table.
- Additive audit resource-filter query and composite audit index; queued email through `ICommunicationService` with seeded bilingual templates.

BMAD agent: Amelia
