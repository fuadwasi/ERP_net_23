# CRM Build & Test Evidence

**Module:** CRM Quotations & Deal Management (`crm.quotations`)  
**Date:** 2026-12-19  
**Environment:** Windows workspace; .NET SDK 10.0; real local SQL Server `ErpNet_Test` used by `Erp.ApiTests`; Vitest/Angular 22; Playwright Chromium.

## Test Summary

| Suite | Result | Notes |
|---|---:|---|
| Unit (`tests/Erp.UnitTests`) | 37/37 | Baseline 25 + 12 CRM policy tests (pricing/hash/approval/validity/Lost/Dhaka month/lakh formatting/state) |
| Architecture (`tests/Erp.ArchitectureTests`) | 30/30 | Baseline 26 + CRM layering/repository/cache/SMTP/RLS-migration/catalog/Angular-proxy-guard tests |
| API integration (`tests/Erp.ApiTests`) | 148/148 | Baseline 134 + 14 real-SQL Server facts covering all CRM units incl. rollback injection, Lost-vs-Accept race, same-key concurrent idempotency replay, cross-tenant evidence document denial, zero-difference refresh approval retention, cache invalidation, expiry-soon notice dedupe, Draft->Sent PDF regeneration, bn-BD PDF/seed Unicode; clean runs 1m09s-1m21s |
| Angular Vitest (`web`) | 33/33 | Baseline 25 + 8 CRM formatting/guard/component tests; CRM folder line coverage 73.2% (68.7% incl. guard + proxy) |
| Angular production build | PASS | `npm run build` |
| Repo lint/format | PASS | `dotnet format Erp.slnx --verify-no-changes`; web `npm run lint` + `npm run format:check`; e2e `npm run lint` + `npm run format:check` all pass |
| Fresh DB + CLI seed | PASS | `Erp.DbMigrator --recreate --crm-demo-seed DEMO AcmeScenario` against a fresh database created schema, seeded catalog and exact Acme data |
| Angular lint | PASS | `npm run lint` 0 errors |
| E2E CRM (`e2e/tests/crm-flows.spec.ts`) | 3/3 | Real API + Angular dev server; guarded reference CRUD + en/bn-BD switch, protected dashboard route, Acme seed exact Director dashboard 7/BDT 420,000/7 of 18, deep link `/crm/deals/:id/quotations/:quotationId`, approvals/deals flows |
| Full Playwright (`e2e/tests`) | 18/18 | Clean-clone fresh `ErpNet_E2E` database; all admin/CRM/navigation/platform/ui-parity flows passed in 52.6s with deterministic test MFA config |
| E2E lint | PASS | `npm run lint` in `e2e/` |
| Migration/RLS DB assertions | PASS | `20261218204043_CrmQuotationsModule` applied; 28 CRM RLS predicates; WonQuotation FK present |
| Clean-clone verification | PASS | Fresh local clone at `5b26ea0`: restore/build/format, Unit 37/37, Architecture 30/30, API 148/148 real SQL (1m19s), web `npm ci`/lint/format/Vitest 33/33/build, e2e `npm ci`/Chromium install/lint/format, fresh-DB Playwright 18/18 (52.6s). GNU make absent on workstation; README equivalents executed. `web/.npmrc` and `e2e/.prettierrc` make Windows clones deterministic. |
| Docker compose | PARTIAL (environment) | `erpcrmtest-api` and `erpcrmtest-web` images built successfully from current Dockerfiles; `docker compose config` valid with `.env.example`; container runtime `up` could not start on this workstation because Docker Desktop Linux containers remain stuck in `Created` (known baseline limitation). Verify compose startup on healthy Docker/CI host before release. |

## Coverage / Coverage Floors

- Backend API/domain coverage includes real SQL tests across CRM reference/admin/deals/quotations/approval/acceptance/expiry/dashboard/PDF/notifications/bulk/import/RLS/ownership.
- Angular CRM-specific coverage: 73.2% lines in `web/src/app/crm` (68.7% including guard + proxy), above the 65% module floor. Whole legacy console coverage remains ~17.5% because pre-existing admin-section/platform screens are large and thinly tested; tracked as core backlog without lowering config.
- Dependency scan note: NuGet clean; e2e npm audit 0; web npm audit reports 4 high advisories in dev-only @abp/ng.schematics transitive tooling (tar, zod, MCP SDK), accepted for this release with no shipped runtime exposure and dependency refresh backlog item.
- No EF InMemory used; unit tests use only pure policies and no database/network/filesystem/SMTP/real clock.

## Evidence Artifacts

- Implementation map and rules verification: `aidlc-docs/modules/crm/construction/crm-implementation-evidence.md`
- Code review: `aidlc-docs/modules/crm/reviews/bmad-code-review-crm.md` and independent fresh-context review `bmad-code-review-crm-independent.md` (initial FAIL on 3 Major findings fixed and re-reviewed PASS)
- `agy` construction verification: `aidlc-docs/modules/crm/reviews/agy/20261219-construction*.md`
- Test plan: `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md`
- Live black-box report (gitignored; when deployment is executed): `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md`
