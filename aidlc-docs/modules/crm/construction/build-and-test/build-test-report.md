# CRM Build & Test Evidence

**Module:** CRM Quotations & Deal Management (`crm.quotations`)  
**Date:** 2026-12-19  
**Environment:** Windows workspace; .NET SDK 10.0; real local SQL Server `ErpNet_Test` used by `Erp.ApiTests`; Vitest/Angular 22; Playwright Chromium.

## Test Summary

| Suite | Result | Notes |
|---|---:|---|
| Unit (`tests/Erp.UnitTests`) | 37/37 | Baseline 25 + 12 CRM policy tests (pricing/hash/approval/validity/Lost/Dhaka month/lakh formatting/state) |
| Architecture (`tests/Erp.ArchitectureTests`) | 30/30 | Baseline 26 + CRM layering/repository/cache/SMTP/RLS-migration/catalog/Angular-proxy-guard tests |
| API integration (`tests/Erp.ApiTests`) | 148/148 | Baseline 134 + 14 real-SQL Server facts covering all CRM units incl. rollback injection, Lost-vs-Accept race, same-key concurrent idempotency replay, cross-tenant evidence document denial, zero-difference refresh approval retention, cache invalidation, expiry-soon notice dedupe, Draft->Sent PDF regeneration, bn-BD PDF/seed Unicode; clean full run 1m13s |
| Angular Vitest (`web`) | 33/33 | Baseline 25 + 8 CRM formatting/guard/component tests; CRM folder line coverage 73.8% |
| Angular production build | PASS | `npm run build` |
| Repo lint/format | PASS | `dotnet format Erp.slnx --verify-no-changes`; web `npm run lint` + `npm run format:check`; e2e `npm run lint` + `npm run format:check` all pass |
| Fresh DB + CLI seed | PASS | `Erp.DbMigrator --recreate --crm-demo-seed DEMO AcmeScenario` against a fresh database created schema, seeded catalog and exact Acme data |
| Angular lint | PASS | `npm run lint` 0 errors |
| E2E CRM (`e2e/tests/crm-flows.spec.ts`) | 3/3 | Real API + Angular dev server; guarded reference CRUD + en/bn-BD switch, protected dashboard route, Acme seed exact Director dashboard 7/BDT 420,000/7 of 18, deep link `/crm/deals/:id/quotations/:quotationId`, approvals/deals flows |
| E2E lint | PASS | `npm run lint` in `e2e/` |
| Migration/RLS DB assertions | PASS | `20261218204043_CrmQuotationsModule` applied; 28 CRM RLS predicates; WonQuotation FK present |

## Coverage / Coverage Floors

- Backend API/domain coverage includes real SQL tests across CRM reference/admin/deals/quotations/approval/acceptance/expiry/dashboard/PDF/notifications/bulk/import/RLS/ownership.
- Angular CRM-specific coverage: 73.8% lines (above 65% floor for the module's new code).
- No EF InMemory used; unit tests use only pure policies and no database/network/filesystem/SMTP/real clock.

## Evidence Artifacts

- Implementation map and rules verification: `aidlc-docs/modules/crm/construction/crm-implementation-evidence.md`
- Code review: `aidlc-docs/modules/crm/reviews/bmad-code-review-crm.md` and independent fresh-context review `bmad-code-review-crm-independent.md` (initial FAIL on 3 Major findings fixed and re-reviewed PASS)
- `agy` construction verification: `aidlc-docs/modules/crm/reviews/agy/20261219-construction*.md`
- Test plan: `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md`
- Live black-box report (gitignored; when deployment is executed): `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md`
