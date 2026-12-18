# CRM Module Workflow Execution Plan

**Module:** CRM Quotations & Deal Management (`crm.quotations`)
**Author:** John (Product Manager, BMAD)
**Date:** 2026-12-19
**Status:** Workflow Planning batch ready for `bmad-review` and mandatory `agy` verification (pending Workflow Planning gate approval)
**Sources:** CRM spec Revision 0.2, approved CRM BRD/PRD/SRS/decisions/trace matrix, personas/epics/stories/QA/trace, `docs/CRM_Quotations_Deal_Management_Execution_Plan.md`, `docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md`, platform rules/AMD-01..05.

## 1. Phases and Depth

| Phase | Depth | Outputs / gate |
|---|---|---|
| P0 Pre-flight & workspace | Complete | Tool check (`agy AGY_OK`), module state/audit/issue log, baseline test evidence, `.gitignore` CRM reports; no code before P4/P5 gates |
| P1 Requirements | Comprehensive | BRD/PRD/SRS/questions/decisions/trace matrix; `bmad-review` + `agy` PASS `20261219-requirements-final2.md`; Requirements gate approved |
| P2 Stories & QA | Comprehensive | Personas/epics/31 stories/QA/story plan/trace matrix; `agy` content PASS `20261219-stories-final3.md` with PO-accepted issue-log metadata minors; Story gate approved |
| P3 Workflow Planning | Comprehensive | This plan; `bmad-review` + `agy` closure; Workflow Planning gate |
| P4 Application Design | Comprehensive | Architecture, ERD/RLS parity, module contract, API, state/concurrency/idempotency, audit/PDF/email/cache, localization, bulk/demo, security, UI, test architecture, ADRs; `bmad-review` + `agy` closure; Design gate approved (no code before) |
| P5 Units Generation | Comprehensive | Unit plan/ticket tree/trace closure for U-CRM-01..07; `bmad-review` + `agy` closure; Units gate approved |
| P6 Construction | Per unit/story | Functional design/NFR requirements/NFR design/infrastructure design/code-generation plan + implementation + unit/architecture/real-SQL API/Angular/Playwright tests + `bmad-code-review`; unit gates; `agy` on changed design/plan artifacts |
| P7 Build & Test | Comprehensive | Full build/test/coverage/lint/clean-clone/security/dependency/perf evidence; pre-release `agy` sweep; Build and Test gate |
| P8 Test-server deploy/bulk data/live verification | Controlled | App + SQL DB backup, additive migration/seed, module enablement, DEMO AcmeScenario / DEMO2 BulkVolume guarded idempotent seed, live black-box API/Playwright report (gitignored), fix/redeploy loop, PO acceptance gate |
| P9 Production readiness & release | Complete | Operations docs/runbooks/release checklist/release notes/retrospective; merge `--no-ff` to main after approval; optional tag; post-release smoke; handover |

## 2. Units, Sequence and Waves

| Wave | Unit | Scope | Dependencies | Exit tests / evidence |
|---|---|---|---|---|
| 1 | U-CRM-01 | Module foundation/data model/reference data/settings/manifest/RLS/seed/cache-safe metadata | P4/P5 gates | Migration fresh+upgrade, RLS/cross-tenant, reference CRUD/settings, architecture/module tests, AT-SEC-01..05, AT-SEC-07 |
| 2 | U-CRM-02 | Deals + Draft quotations/calculation/snapshots/refresh/versions/discard/Lost/reassign | U-CRM-01 | AT-DEAL-01..11, AT-QUO-01..14, AT-LIFE-01..05, AT-SEC-06, security tests |
| 3 | U-CRM-03 | Lifecycle send/immutability, approval loop/hash/SoD/threshold, expiry sync/job/notices/expiring list, withdrawal/rejection, audit | U-CRM-02 | AT-LIFE-06..08, AT-APP-01..12, AT-EXP-01..08, AT-AUD-01..03, AT-SEC-04..07 |
| 4 | U-CRM-04 | Acceptance/evidence/atomic Won/cancel others, deal lock/rollback/concurrency/Lost race, idempotency keys 30d | U-CRM-03 | AT-ACC-01..12, AT-LOST-01..04, real-SQL rollback/concurrency/idempotency tests |
| 5 | U-CRM-05 | Director dashboard/Dhaka month/drill-down, PDF snapshot/hash/watermark/auth, queued notifications/email | U-CRM-04 | AT-DASH-01..06, AT-PDF-01..03, email-outbox/architecture tests |
| 6 | U-CRM-06 | Angular CRM screens/nav/guards/inline errors/responsive/accessible/bn-BD-en/BDT-lakh/Dhaka | U-CRM-01..05 APIs | Angular tests/lint/build/coverage + Playwright 9 C.5 scenarios bilingual |
| 7 | U-CRM-07 | Bulk CSV/XLSX reference import via shared framework, AcmeScenario/BulkVolume demo seeding + guarded endpoint/CLI, deploy/ops docs, live verification | U-CRM-01..06 | Import/demo counts/idempotency tests, clean-clone, test-server live report |

## 3. Quality, Test, Deploy and Bulk-Data Workstreams

- **Quality gates:** no code before P4/P5 gates; unit tests pure/fake-only; architecture tests enforce SOLID/layering/repository/UoW/module/RLS/no direct SMTP/no direct cache/no hardcoded strings; real SQL Server 2022 for API/integration/RLS/transactions/jobs/bulk/demo tests (never EF InMemory); Angular/Vitest tests + lint/format/build; Playwright bilingual E2E; coverage floors API/domain >=80% line, Angular >=65%; zero warnings/lint errors; no disabled rules/skipped tests.
- **Security/tenancy:** every route/session/tenant/entitlement/permission/ownership checks; cross-tenant 404; 401/403/422/409 stable codes; audit append-only; secrets via env/`SecretReference`; guarded demo endpoint/test-only flags; no secrets/reports/course material committed. Module ID `crm.quotations` with entitlement `module:crm.quotations`; seeded roles `CrmSalesperson`, `CrmSalesDirector`, `CrmAdmin` (no deal access by default).
- **Test-server:** existing URLs `erp.radiowavehub.com`/`demo.erp.radiowavehub.com`/`demo1.erp.radiowavehub.com`; systemd `/opt/erp-core/api`+`/opt/erp-core/web`; backup `/opt/erp-backups/abp-full-<stamp>` plus verified SQL DB backup before migration; additive migration/seed; `/health/ready` all 3 domains; tracked plan `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md` and gitignored report `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md`; post-acceptance set `Crm__DemoData__Enabled=false` if not needed; rollback app/DB/module-disable switch.
- **Bulk dummy data:** `AcmeScenario` DEMO (exact Dec 2026: 7 Won, BDT 420,000, 7 accepted of 18 sent, boundary/approval/Lost/Open cases); `BulkVolume` DEMO2 (~100-120 customers, 50 products, 4 price-list versions, 500 deals, ~900 quotations, 20-25 salespeople, ~2,500 lines, ~150 approvals, ~100 evidence, ~2,500 audit; prior months Jul-Nov 2026 plus current UI filters; generated via domain/application services in batches, never raw SQL); guarded `POST /api/app/crm/admin/demo-data` + optional `Erp.DbMigrator --crm-demo-seed`, deterministic/idempotent/synthetic only; `Crm:DemoData:Enabled` default false, permission `crm.demo_data.manage`, seat capacity precheck; `ResetEnabled` default false + backup.
- **AMD-01..AMD-05 workstreams and out-of-scope:** AMD-01 BD/BDT/Asia/Dhaka platform defaults apply; labour-law rule packs/HR/payroll are out of CRM business scope. AMD-02 Bangla bn-BD/en + BDT lakh/Asia-Dhaka UI/PDF/notifications/exports. AMD-03 queued-only email via `ICommunicationService` + configurable 60s dispatcher/no direct SMTP. AMD-04 tenant-safe cache for safe metadata only (never deals/quotes/approvals/secrets). AMD-05 mandatory `agy` verification/issue-log/gate closure. Out of scope: invoices, payments, delivery, stock, discounts, taxes, per-line overrides, multi-currency, customer portal, payroll/leads/marketing, Lost reopen, intermediate stages, manual Won.
- **Common-mistake hygiene:** complete docs/Given-When-Then/no placeholders/BMAD lines/state-audit currency; small typed commits/no AI co-author; strict `.gitignore`; clean-clone `make install && make build && make test && make lint` + one-command `docker compose up`; dependency/secret scans; short focused methods/tests; no copy-paste/risky code; hand-in artifact checks (`README.md`, `docs/api/openapi.yaml`, `.env.example`, Dockerfiles, `docker-compose.yml`, `Makefile`, architecture/ERD under `application-design/`, migrations/seed, `SUBMISSION.md` if required).

## 4. Gates and `agy` Evidence

- Requirements gate: PASS `aidlc-docs/modules/crm/reviews/agy/20261219-requirements-final2.md`; issue log `aidlc-docs/modules/crm/reviews/agy/issue-log.md` AGY-CRM-001..016 resolved.
- Story/QA gate: content PASS `aidlc-docs/modules/crm/reviews/agy/20261219-stories-final3.md`; AGY-CRM-017..034 resolved; issue-log metadata minors AGY-CRM-035/036 explicitly PO-accepted Minor with rationale in `aidlc-docs/modules/crm/reviews/agy/issue-log.md` (all 7 Story/QA artifacts passed content verification; log metadata/citation only); Story gate approved under standing directive.
- Workflow Planning: this doc + `aidlc-docs/modules/crm/reviews/bmad-review-execution-plan.md` + `agy` evidence `aidlc-docs/modules/crm/reviews/agy/{yyyyMMdd-HHmm}-workflow-planning.md` (initial `20261219-workflow-planning.md` findings fixed and re-verified before gate).
- Design: `aidlc-docs/modules/crm/reviews/agy/{yyyyMMdd-HHmm}-design.md`; Units: `aidlc-docs/modules/crm/reviews/agy/{yyyyMMdd-HHmm}-units.md`; Construction changed-artifact re-verification: `aidlc-docs/modules/crm/reviews/agy/{yyyyMMdd-HHmm}-construction-{unit}.md`; Pre-release sweep: `aidlc-docs/modules/crm/reviews/agy/{yyyyMMdd-HHmm}-prerelease.md`; all findings logged in `aidlc-docs/modules/crm/reviews/agy/issue-log.md`.
- Every batch runs `bmad-review` + `agy` print mode with command/prompt/output saved and AGY-CRM issue log updated before gate approval. No gate with unresolved valid findings except documented PO-accepted Minor/waiver per AMD-05.

## 5. Open Decisions / Assumptions / Owners

- D-CRM-01 confirmed ERP tenant-scoped module; remaining decisions `D-CRM-02..D-CRM-20` plus spec `D-01..D-11` and `OQ-01..OQ-11` are recorded with defaults/status in `aidlc-docs/modules/crm/inception/requirements/decisions.md` (all resolved under Product Owner standing directive to execute approved plan; formal gate confirmations recorded in module audit/state).
- Decision/phase owners: Mary/John for BRD/PRD/SRS/questions/decisions/workflow plan; Sally for personas; Sofia for epics/stories/QA/trace/units/retrospective; Winston for architecture/ERD/module contract/API/security/ADRs/production readiness; Amelia (`bmad-build`) + `bmad-code-review` for construction; Delivery Lead + Product Owner for deployment, gate confirmations/waivers and release approval.
- All 9 settings modeled; optional `Crm:Approval:AllowSelfApprovalForSoleDirector` default false audited guard. Test server existing DEMO/DEMO2 accounts/credentials only gitignored `CREDENTIALS.md`; no production deployment.

## 6. Mermaid Workflow With Text Fallback

```mermaid
flowchart TD
  A[P0 Pre-flight/workspace] --> B[P1 Requirements + agy PASS]
  B --> C[P2 Stories/QA + agy PASS]
  C --> D[P3 Workflow Planning + agy]
  D --> E[P4 Application Design + agy]
  E --> F[P5 Units Generation + agy]
  F --> G[P6 Construction U-CRM-01..07 + unit reviews/agy]
  G --> H[P7 Build & Test + pre-release agy sweep]
  H --> I[P8 Test-server deploy/backup/migration/seed/bulk data/live verification]
  I --> J{Valid defects?}
  J -- Yes --> G
  J -- No --> K[P9 Production readiness/release merge to main]
  K --> L[Post-release smoke/retrospective/handover]
```

**Text fallback:** P0 pre-flight and workspace -> P1 Requirements (agy PASS) -> P2 Stories/QA (agy PASS) -> P3 Workflow Planning (agy) -> P4 Application Design (agy) -> P5 Units Generation (agy) -> P6 per-unit construction U-CRM-01..07 with unit reviews/agy -> P7 Build and Test with pre-release agy sweep -> P8 test-server deploy/backups/migration/seed/bulk data/live black-box verification -> if defects loop back to construction/fix/redeploy, else P9 production readiness/release merge to main -> post-release smoke/retrospective/handover.

## 7. Risks and Success Criteria

- Risks: schema/RLS mismatch, concurrency/idempotency bugs, expiry/timezone boundaries, seeded dashboard mismatch, bulk data polluting DEMO, test-server migration/data loss, delivery-hygiene/clean-clone failures. Mitigations: ERD/migration parity tests, real SQL concurrency/rollback/idempotency tests, fixed-clock boundary tests, smoke/health/backup/rollback runbooks, clean-clone/dependency/secret checks, small typed commits.
- Success: all 99 FR (73 mandatory+26 recommended), 22 BR + 22 BRD BR-CRM, 16 NFR, 88 AT, 25 edge cases, 9 settings, 9 scenarios and AMD-01..05 implemented/traced/tested per `aidlc-docs/modules/crm/inception/plans/trace-matrix.md` and `inception/requirements/trace-matrix.md`; live test-server accepted with evidence; all AI-DLC/BMAD gates approved and `agy` issue log closed or PO-accepted Minor/waived; clean-clone reproducible and no secrets/course material committed.

BMAD agent: John
