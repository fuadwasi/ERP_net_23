# BMAD Review - CRM Application Design Batch

**Date:** 2026-12-19  **Reviewer lenses:** architecture/layering, data integrity/RLS, API/contracts, concurrency/idempotency, security, audit/email/PDF/cache, localization, demo/bulk data, testability, common-mistake hygiene.
**Artifacts:** all 14 files under `inception/application-design/` including ADR-0001..0003.

## Findings and disposition
1. Fixed wiring/repository design: repository interface per aggregate, no circular module dependency (`ErpInfrastructureModule` depends on CRM Domain/Application only; API/DbMigrator reference CRM Infrastructure), DbMigrator wiring and additive core contracts for audit resource query, PDF renderer, bulk import handlers, cache feature keys, entitlement gate/features/permission catalog.
2. Fixed API/state semantics: explicit 50 default/max 200 paging returning PagedResult; approve expected hash/stale check; prior-approval invalidation on content edit; refresh-price invalidation; create-version Open/NotRequired; warnings for removed product; Lost vs Accept 409 mapping; DTO schemas incl variance `FR-DEAL-011` and dashboard `needsReassignment` E-02; role-permission matrix.
3. Fixed ERD/constraints/indexes/columns: core Users/TenantMemberships mapping, CrmNoticeLog, price-list effective dates/currency check, optional deal fields/FKs/stage checks, quotation/line/approval/evidence checks and SentAt index, audit composite index, DealLost withdrawal reason semantics, idempotency expired upsert; removed Payment label.
4. Fixed operational details: mandatory CrmExpiryJob with per-tenant scope/RLS session context, seed timestamps/inactive-owner/expiring records/internal capacity check, notification repository in UoW, E-19 sole-director check, test baseline counts + health/metrics, localization ADR/pending-decision record.
5. `AGY-CRM-049..060` recorded/fixed in issue log; fixes submitted for post-fix `agy` verification. Application Design gate approval will be recorded in state/audit after verification PASS.

**Verdict:** Pending post-fix `agy` verification PASS for Application Design gate.

BMAD agent: Winston
