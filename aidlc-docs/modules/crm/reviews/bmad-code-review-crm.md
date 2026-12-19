# BMAD Code Review — CRM Module Implementation

**Reviewer:** Independent bmad-code-review lens (fresh-context independent subagent review; see `bmad-code-review-crm-independent.md`)  
**Date:** 2026-12-19  
**Scope:** CRM module implementation on `feature/crm-quotations-module` (U-CRM-01..07)

## Review Findings and Resolutions During Verification

1. **Module/DB wiring:** Approved layered modules with no Infrastructure/API references in domain/application, one repository interface per aggregate root, shared `ErpDbContext` and additive migration with SQL RLS filter/block predicates on all 14 CRM tables. `Erp.DbMigrator`/`Erp.Api` reference CRM Infrastructure; `ErpInfrastructureModule` depends only on CRM Domain/Application. Resolved design-time model discovery so EF migration includes all CRM entities/config.
2. **Concurrency/transactions:** Acceptance/Lost lock the deal row before state checks; concurrent acceptance test produced exactly one `200` and one `409 DEAL_ALREADY_CLOSED`; idempotency key reuse conflicts covered. Send/edit/approve use quotation lock and hash checks; approval invalidation covered (including below-threshold invalidation and stale approve).
3. **Security/ownership:** Every service operation checks permission via `IAuthorizationService`; cross-owner/cross-tenant access returns 404 (anti-enumeration); salesperson list/search scoped to own; CrmAdmin has no deal permissions; module disable blocks `/api/app/crm/*` with `ENTITLEMENT_REQUIRED`. No direct SMTP/provider/cache implementation leakage.
4. **Pricing/state invariants:** Server-computed line totals/total/hash; client `unitPrice` ignored; snapshots preserved on price-list changes; refresh preview/apply explicit; warnings for removed price-list products; manual Won refused; Lost requires valid reason/Other text and withdraws Sent/cancels Draft; versions sequential.
5. **Demo/bulk seeding fixes found and corrected:** FK ordering (quotes inserted/committed before deal WonQuotationId updates), missing deal outcome dictionary entries for Open deals, date construction clamp for month days, and open-deal version numbering duplicate key. Final Acme dashboard exact `7 / BDT 420,000 / 7 of 18`, idempotent second seed, PDF DRAFT watermark/snapshot/hash and queued notification evidence pass; BulkVolume exact volume counts/isolation pass.
6. **Tests/hygiene:** Added pure policy tests, architecture tests, real SQL API/integration tests, Angular specs and CRM Playwright flows. Typed commits, no secrets/reports/course material tracked; non-CRM baseline formatting issues noted but not introduced by CRM.
7. **Independent re-review remediation:** A fresh independent review subagent initially returned FAIL for 3 Major issues (cross-tenant evidence document check, concurrent same-idempotency-key reservation/replay, zero-difference refresh-prices approval invalidation) plus valid minors; all Majors and valid minors were fixed with real-SQL regression tests, a localized-status encoding regression was caught and corrected with Unicode assertions, and the final independent re-review returned PASS. See `bmad-code-review-crm-independent.md`.
8. **Final test counts:** Unit 37/37, Architecture 30/30, API 148/148 real SQL Server, Angular 33/33 + production build, CRM Playwright 3/3, fresh-DB CLI seed pass, lint/format clean.

## Residual Risk / Notes

- Repository-wide lint/format checks now pass (`dotnet format --verify-no-changes`, web/e2e lint + format:check). No functional defects open for CRM scope.
- Follow-up construction verification addressed Draft->Sent PDF regeneration, valid OpenAPI paths (including admin CRUD), Angular deep-link/line-edit/refresh-preview/reference-edit-delete/bulk-import UI, rollback/Lost-race/expiry-notice tests, CLI seed option, Playwright install in Makefile, and local-state/commit hygiene.
- Live test-server deployment and production release remain post-Build-and-Test operations steps tracked in `aidlc-state.md`.

**Verdict:** PASS for Build & Test gate (code review complete; no open Blocking/Major CRM findings).

BMAD agent: bmad-code-review
