# Epics - CRM Quotations & Deal Management (`crm.quotations`)

**Module:** CRM Quotations & Deal Management
**Program:** ERP_net_23
**Author:** Sofia (Product Owner, BMAD)
**Date:** 2026-12-19
**Status:** Story batch draft ready for `bmad-review` and mandatory `agy` verification (pending Story gate approval)
**Sources:** approved CRM BRD/PRD/SRS/decisions; `docs/CRM_Quotations_Deal_Management_Complete.md` Revision 0.2; execution plan/pipeline.

## Epic Map

| Epic | Title | Primary requirements | Implementation unit | BRD BR-CRM / BR rules | NFRs | Acceptance tests / edge cases | Key acceptance outcomes |
|---|---|---|---|---|---|---|---|
| EP-CRM-01 | CRM module foundation, tenant isolation, reference masters & settings | FR-DEAL-001..003; spec 4.3/16.3; module manifest/entitlement; AMD-01..05 platform context | U-CRM-01 (+ U-CRM-07 for bulk import execution) | BR-CRM-01,02,03,04,17,18,19,20,21,22; BR-01,02,19,22 | NFR-01..08, NFR-10, NFR-15 | AT-SEC-01..07 (shared cross-cutting); reference/settings/module/RLS tests; E-14,E-15,E-24 | Module `crm.quotations` registered/enabled; manifest/permissions/roles; additive schema + strict RLS every CRM table; reference CRUD; settings audit/history; cache-safe metadata; bilingual resources; cross-tenant 404; no deal access for generic admin. |
| EP-CRM-02 | Deals & Draft quotations | FR-DEAL-001..011; FR-QUO-001..015; FR-LIFE-001..005; FR-FIND-001..006 | U-CRM-02 | BR-CRM-02,03,04,05,16,17,20; BR-01..08,16,17,21,22 | NFR-01,02,03,08,09,11,12,13,14,16 | AT-DEAL-01..11; AT-QUO-01..14; AT-LIFE-01..05; AT-SEC-01..07 (including AT-SEC-06 reassign role 403 owned by US-CRM-009); E-01..06,E-18,E-23 | Salesperson creates own deals; filters/paging/ownership; Lost with reason; reassign active owner; Draft lines with integer quantity/server totals/snapshot prices; refresh-prices preview; versions; expected-vs-accepted variance; required reference/UI integration. |
| EP-CRM-03 | Quotation lifecycle, approval and expiry | FR-LIFE-006..012; FR-APP-001..010; FR-EXP-001..009; FR-AUD-001..006 | U-CRM-03 | BR-CRM-05,06,07,08,11,12,13,20; BR-07..13,19,20,22 | NFR-01..08,NFR-12,NFR-13 | AT-LIFE-06..08; AT-APP-01..12; AT-EXP-01..08; AT-AUD-01..03; E-07,E-08,E-09,E-13,E-17,E-19,E-20,E-24 | Named transition guards; sent/final immutability; > BDT 1,00,000 approval bound to content hash with SoD; rejection/resubmission; 15×24h synchronous expiry + idempotent job/notices/expiring list; withdrawal/rejection; audit/history/correlation. |
| EP-CRM-04 | Acceptance, win, Lost race, idempotency and concurrency | FR-ACC-001..010; FR-REJ-001..006; FR-AUD-001..006; FR-FIND-004 | U-CRM-04 | BR-CRM-09,10,11,12,13,20; BR-14..19 | NFR-01,02,05,06,08,12 | AT-ACC-01..12; AT-LOST-01..04; E-10,E-11,E-12,E-15,E-21,E-22,E-25 | Evidence-required acceptance atomically marks quotation Accepted/deal Won/cancels other versions under deal lock; full rollback on failure; concurrent acceptance/Lost race one winner; idempotency replay/conflict 30 days; Lost reason/final; append-only audit correlation. |
| EP-CRM-05 | Director dashboard, PDF and queued notifications | FR-DASH-001..008; FR-PDF-001..004; FR-NOT-001..002; FR-EXP-007..008 | U-CRM-05 | BR-CRM-13,14,15,20; BR-12,13,19,20 | NFR-04,08,09,10,11,12,13,15,16 | AT-DASH-01..06; AT-PDF-01..03; E-16 | Dhaka-month dashboard exact numbers/drill-down; PDF from snapshots with DRAFT watermark/hash/authorization; queued in-app/email templates bn-BD/en via `ICommunicationService` with idempotent dedupe/60s configurable dispatcher and no direct SMTP. |
| EP-CRM-06 | Angular CRM experience and localization | All UI requirements (deal list/detail, quotation editor/detail, approvals queue, dashboard, reference/admin, bulk-import/demo UI); NFR-11..16 | U-CRM-06 | BR-CRM-18,20,21; BR-02,19,20 | NFR-01..16 (UI verification of 11..16 primary) | UI/Playwright acceptance verification across AT-DEAL-01..11, AT-QUO-01..14, AT-LIFE-01..08, AT-APP-01..12, AT-EXP-01..08, AT-ACC-01..12, AT-LOST-01..04, AT-SEC-01..07, AT-AUD-01..03, AT-DASH-01..06, AT-PDF-01..03; E-14,E-15 responsive checks | Complete six-screen CRM console, permission-filtered nav/guards, inline errors/success, responsive/keyboard/accessible, bn-BD/en switch, BDT lakh/Asia-Dhaka, Playwright 9 C.5 scenarios. |
| EP-CRM-07 | Bulk reference import, guarded demo/bulk data, deployment and operations | FR reference import (spec 4.3/FR-DEAL-001..003); guarded demo/bulk data/ops; quality/clean-clone/deployment | U-CRM-07 | BR-CRM-19,21,22; BR-01,19,21 | NFR-15 + delivery/quality gates (clean-clone/coverage/security) | Reference/import tests, demo seed/count tests, clean-clone/deploy smoke, `Quality_*` tests; E-02 seat-capacity precheck; shared AT database seed integrity | Shared CSV/XLSX imports; AcmeScenario DEMO + BulkVolume DEMO2 guarded idempotent seeding; optional migrator CLI; test-server deployment/backup/rollback/health; live black-box report; clean-clone/ops docs. |

## NFR Coverage Map (NFR-01..NFR-16)

| NFR | Category | Epic coverage |
|---|---|---|
| NFR-01 | Security auth every route | EP-CRM-01..07 all API/UI/background/export paths |
| NFR-02 | Ownership 404 anti-enumeration | EP-CRM-01,02,03,04,06 |
| NFR-03 | HTTPS/input validation/no stack traces | EP-CRM-01,02,06 |
| NFR-04 | PDF/evidence authorized routes | EP-CRM-05,06 + EP-CRM-04 evidence |
| NFR-05 | Atomic acceptance/Lost/send | EP-CRM-03,04 |
| NFR-06 | Idempotent retries | EP-CRM-03,04 |
| NFR-07 | Idempotent expiry processing | EP-CRM-03 |
| NFR-08 | Same-transaction append-only audit | EP-CRM-01,03,04,05 |
| NFR-09 | Paging 50/max200, indexed dashboard | EP-CRM-01,02,05 |
| NFR-10 | Platform-aligned performance baseline | EP-CRM-01,02,05,06,07 |
| NFR-11 | BDT lakh display | EP-CRM-01,02,05,06 |
| NFR-12 | UTC storage / Asia/Dhaka display/report | EP-CRM-01,03,04,05,06 |
| NFR-13 | Blocked actions explain codes; approval queue | EP-CRM-03,04,06 |
| NFR-14 | Keyboard/real labels/phone | EP-CRM-06 |
| NFR-15 | Logging privacy (no excess PII) | EP-CRM-01,02,05,07 |
| NFR-16 | ERP localisation option | EP-CRM-06 |

## BR / BR-CRM Coverage Map

- **Spec BR-01..BR-22:** BR-01/02 -> EP-CRM-01/02; BR-03..08 -> EP-CRM-02; BR-09..13 -> EP-CRM-03; BR-14..19 -> EP-CRM-04 (+ audit EP-CRM-03/05); BR-20 -> EP-CRM-05 (+ Director UI EP-CRM-06); BR-21 -> EP-CRM-02/05; BR-22 -> EP-CRM-01/03.
- **BRD BR-CRM-01..BR-CRM-22:** BR-CRM-01/02/03/04/17/18/19/20/21/22 -> EP-CRM-01 (+ EP-CRM-07 imports/ops); BR-CRM-02/03/04/05/16/17/20 -> EP-CRM-02; BR-CRM-05/06/07/08/11/12/13/20 -> EP-CRM-03; BR-CRM-09/10/11/12/13/20 -> EP-CRM-04; BR-CRM-13/14/15/20 -> EP-CRM-05; BR-CRM-18/20/21 -> EP-CRM-06; BR-CRM-19/21/22 -> EP-CRM-07.
- Detailed mappings to stories/QA/units are in `inception/plans/trace-matrix.md` §5-§7.

## AT-* / E-* Coverage Map

- **Acceptance test families:** AT-DEAL-01..11 & AT-QUO-01..14 & AT-LIFE-01..05 -> EP-CRM-02 (U-CRM-02); AT-LIFE-06..08 & AT-APP-01..12 & AT-EXP-01..08 & AT-AUD-01..03 -> EP-CRM-03 (U-CRM-03); AT-ACC-01..12 & AT-LOST-01..04 -> EP-CRM-04 (U-CRM-04); AT-DASH-01..06 & AT-PDF-01..03 -> EP-CRM-05 (U-CRM-05); AT-SEC-01..07 -> EP-CRM-01 security baseline + all epics; UI verification (Playwright) across all families -> EP-CRM-06; demo/import/deploy/quality checks -> EP-CRM-07.
- **Edge cases E-01..E-25:** E-01..E-06,E-18,E-23 -> EP-CRM-02; E-07..E-09,E-13,E-17,E-19,E-20 -> EP-CRM-03; E-10..E-12,E-21,E-22,E-25 -> EP-CRM-04; E-14,E-15,E-24 -> EP-CRM-01; E-16 -> EP-CRM-05; dashboard/owner reassignment indicator E-02 also EP-CRM-05/EP-CRM-02; UI responsive/keyboard checks EP-CRM-06; seat-capacity/clean-clone/deploy checks EP-CRM-07. Full one-to-one rows are in `inception/plans/trace-matrix.md` §4.

## Dependencies and Sequencing

- EP-CRM-01/U-CRM-01 -> EP-CRM-02/U-CRM-02 -> EP-CRM-03/U-CRM-03 -> EP-CRM-04/U-CRM-04 -> EP-CRM-05/U-CRM-05 -> EP-CRM-06/U-CRM-06; EP-CRM-07/U-CRM-07 consumes foundation/APIs/UI and is delivered alongside/after U-CRM-01..06. U-CRM-06 may build UI shells against U-CRM-01/02 APIs and complete as 03-05 land.
- Platform dependency: ERP Core Platform main baseline at `91d4b9c` + current feature branch docs; no modification of core module internals beyond additive registration/seed/endpoint wiring and approved contracts.
- Every epic traces to requirement IDs in `srs.md` and named tests/QA checkpoints; no epic may defer a MANDATORY requirement without Product Owner approval.

## Out of Scope (all epics)
Invoices, payments, delivery, stock, discounts, taxes, per-line price overrides, multi-currency, customer self-service portal, payroll, lead generation, marketing, customer service, reopening Lost deals v1, intermediate deal stages unless OQ-09 changes, manual Won.

## Risks / Notes
- RLS/migration parity and ownership checks are cross-cutting across every epic; security tests cover every route.
- Exact dashboard seed `7 won / BDT 420,000 / 7 of 18` depends on deterministic AcmeScenario timestamps/statuses; DEMO2 BulkVolume must remain tenant-isolated.
- `agy` finding closure, common-mistake hygiene (typed commits/no AI co-author, clean-clone, lint/tests, no secrets/course material) gate every epic delivery.

BMAD agent: Sofia
