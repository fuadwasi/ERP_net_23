# CRM Module Unit Plan and Units Generation

**Module:** CRM Quotations & Deal Management (`crm.quotations`)
**Author:** Sofia (Product Owner, BMAD)
**Date:** 2026-12-19
**Status:** Units Generation batch ready for `bmad-review`/`agy` verification (pending Units gate approval)
**Sources:** approved CRM requirements/stories/QA/trace, workflow plan, application design/ADRs, `docs/CRM_Quotations_Deal_Management_Execution_Plan.md` §7, `docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md`.

## Unit Plan

| Unit | Wave / deps | Scope / stories | Inputs | Outputs | Exit criteria / tests |
|---|---|---|---|---|---|
| U-CRM-01 | 1 / P4/P5 gates | Module foundation/data model/reference masters/settings/manifest/entitlement/RLS/seed/module registration; US-CRM-001..004 | Spec/requirements/design/module contract/ERD/test arch | Projects `Erp.Crm*`, entities, migration + RLS, repository interfaces/impl, `CrmService` foundation, `EndpointsCrm` baseline, `DbSeeder` manifest/roles/permissions/settings/localization, reference/admin APIs, Angular service baseline | Fresh+upgrade migration, RLS/cross-tenant tests, reference CRUD/settings, module entitlement, AT-SEC-01..05/07, E-14,E-15,E-24, architecture tests, existing core suites green |
| U-CRM-02 | 2 / U-CRM-01 | Deals + Draft quotations/calculation/snapshots/refresh/versioning basics/Lost/reassign/discard; US-CRM-006..013 | U-CRM-01 + design | Deal endpoints/service/repo, Draft quote/lines APIs, hash/calculation helpers, version create, filters/paging/sorting, repository + API tests | AT-DEAL-01..11, AT-QUO-01..14, AT-LIFE-01..05, AT-SEC-06, E-01..06,E-14,E-18,E-23, unit/arch/real-SQL API tests |
| U-CRM-03 | 3 / U-CRM-02 | Send/immutability, approval loop/hash/SoD/threshold/reject/resubmit, expiry sync/job/notices/expiring list, withdrawal/rejection, audit/history; US-CRM-014..019 | U-CRM-02 + design | Send/approval/expiry/reject/withdraw endpoints + service/repo, mandatory `CrmExpiryJob`, audit projections, notifications/email queue integration, tests | AT-LIFE-06..08, AT-APP-01..12, AT-EXP-01..08, AT-AUD-01..03, AT-SEC-04..07, E-07..09/13/17/19/20/24 |
| U-CRM-04 | 4 / U-CRM-03 | Acceptance evidence/atomic win/cancel/rollback/concurrency/Lost race/idempotency 30d; US-CRM-020..022 | U-CRM-03 + design | Accept/reject/Lost/idempotency repository/service/endpoints, transactional lock/rollback, concurrency/idempotency tests | AT-ACC-01..12, AT-LOST-01..04, E-10..12/15/21/22/25, real-SQL concurrency/rollback/idempotency tests |
| U-CRM-05 | 5 / U-CRM-04 | Director dashboard/Dhaka month/drill-down, PDF snapshot/hash/watermark/auth, queued notifications/email; US-CRM-023..025 | U-CRM-04 + design | Dashboard service/endpoint, `ICrmPdfRenderer`/PDF endpoint/storage hash, notification templates/seed + outbox integration, tests | AT-DASH-01..06, AT-PDF-01..03, E-16/E-02 indicator, email queue/no-SMTP tests |
| U-CRM-06 | 6 / U-CRM-01..05 APIs | Angular CRM UI/screens/nav/guards/localization/bilingual/BDT/Dhaka/responsive; US-CRM-026..028 | APIs + design/ui/localization | CRM proxy service/components/routes/i18n resources/styles, Playwright E2E | Angular specs/lint/format/build + Playwright 9 C.5 scenarios bilingual + responsive/a11y checks |
| U-CRM-07 | 7 / U-CRM-01 (import) and U-CRM-01..06 for Wave-7 demo/deploy/release exit | Bulk CSV/XLSX import types/dry-run/errors, demo/bulk data seeder AcmeScenario/BulkVolume, guarded endpoint/CLI, deploy/ops/docs; US-CRM-005,029..031 | All units + design | Bulk import handlers, `CrmDemoDataSeeder`, demo endpoint/flags, test plan/report/deploy runbook/README/OpenAPI, live verification | Import/demo counts/idempotency/capacity tests, clean-clone, test-server live report accepted |

## Construction Order
U-CRM-01 -> U-CRM-02 -> U-CRM-03 -> U-CRM-04 -> U-CRM-05 -> U-CRM-06 -> U-CRM-07. U-CRM-06 shell can be prepared against early APIs; no unit starts before its dependencies/design approval. Every unit produces functional design, NFR requirements/design, infrastructure design, approved code-generation plan, `bmad-build` implementation, tests, `bmad-code-review`, and trace/state/audit evidence; any material design change re-verified by `agy`.

## Trace Closure
- 31 stories US-CRM-001..031 mapped across U-CRM-01..07 with no orphan stories; 88 ATs, 25 edge cases, 99 FR (73 mandatory + 26 recommended), 22 BR + 22 BR-CRM, 16 NFR, 9 settings (+1 optional sole-director guard), 9 scenarios and AMD-01..05 mapped in `inception/plans/trace-matrix.md` and requirements trace matrix. Detailed ticket tree and closure in `ticket-tree.md`/`unit-trace-closure.md`.
- All units cover mandatory requirements; RECOMMENDED implemented unless explicitly PO-deferred in writing (none deferred at gate). Each unit includes pure unit tests (fakes only), security/tenant/permission/ownership tests, real SQL Server 2022 integration tests (never EF InMemory), architecture tests, and appropriate Angular/Playwright coverage; no unit may bypass gates/hygiene rules.

## Unit Gate Evidence
- Per-unit design/plan/implementation/evidence: `aidlc-docs/modules/crm/construction/{unit}/...`, plans `construction/plans/{unit}-code-generation-plan.md`, reviews `reviews/bmad-code-review-{unit}.md`, verification `reviews/agy/{yyyyMMdd-HHmm}-construction-{unit}.md`.
- Build/test gate: `construction/build-and-test/*.md` + pre-release `agy` sweep; no code before Units gate approval.

BMAD agent: Sofia
