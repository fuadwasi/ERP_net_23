# Product Requirements Document - CRM Quotations & Deal Management (`crm.quotations`)

**Module:** CRM Quotations & Deal Management
**Program:** ERP_net_23
**Author:** John (Product Manager, BMAD)
**Date:** 2026-12-19
**Status:** Draft Requirements batch ready for gate review/verification (pending Product Owner Requirements gate approval)
**Sources:** `aidlc-docs/modules/crm/inception/requirements/brd.md`, `docs/CRM_Quotations_Deal_Management_Complete.md` Revision 0.2, `docs/CRM_Quotations_Deal_Management_Execution_Plan.md`, `docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md`, existing ERP architecture/implemented-features knowledge.

## 1. Product Vision

Give tenants of the ERP a trustworthy quotations and deal-management workflow where salespeople prepare accurate quotations from controlled price lists, Directors approve high-value offers, sent quotations stay immutable and valid for exactly 15 days, acceptance atomically wins the deal and cancels other versions, and management sees reliable Dhaka-month performance without leaving the multi-tenant ERP. The module is delivered as tenant-scoped module `crm.quotations` (D-CRM-01 confirmed), reusing ERP identity, authorization, localization, audit, queued email, PDF, numbering, configuration, caching and bulk import/export.

## 2. Roles and User Journeys

| Role | Primary journeys |
|---|---|
| Salesperson | Sign in/select tenant; view own deals; create deal for active customer; prepare Draft quotation selecting products and integer quantities with server-computed totals/snapshots; preview/apply price refresh when needed; submit high-value quote for approval; send approved/non-high-value quote; create new version from rejected/old quote; record acceptance with evidence, customer rejection, or withdraw Sent quote with reason; mark deal Lost with reason; generate/download quotation PDF; view expiring-soon list/notifications; see only authorized nav/actions and receive localized blocked-action errors. |
| Sales Director | View all tenant deals/quotes; approve or reject high-value approvals with comment (cannot approve own quote by default); reassign deal owner to active salesperson; view Director dashboard for any Dhaka calendar month with raw counts/total/pipeline/lost reasons and drill-down; view/download any tenant CRM PDF/audit; mark Lost/reject when authorized. |
| CRM Admin | Maintain customers, products, price lists/versions/items and salespeople mappings; configure CRM settings (threshold, validity days, currency, stages, cancel reasons, expiring window, idempotency lifetime, timezone, PDF terms); bulk import reference data via CSV/XLSX templates/dry-run/error reports; trigger guarded test-only demo/bulk seeding; no deal/quotation access unless also assigned a CRM sales role. |
| System / background worker | Apply idempotent expiry transitions (`Sent` -> `Expired`), queue expiring-soon/approval/decision/deal-won notifications/emails via outbox, write audit as `System` actor, produce consistent PDFs/hashes. |
| Tenant Owner/Administrator | Enable/disable `crm.quotations` module/entitlement and assign CRM roles; no automatic deal visibility; governance of roles/settings as permitted. |
| Platform Administrator | Register/manage module metadata/plan availability, monitor integration/health; no tenant deal access without audited support grant. |

## 3. Capability Map and Requirements Coverage

| Capability | Screen/API surface | Requirement coverage (spec IDs) |
|---|---|---|
| CRM module foundation & reference data | `/api/app/crm/customers`, `/products`, `/price-lists`, `/salespeople`, admin routes, CRM reference screen | FR-DEAL-001..003; reference data section 4.3; module integration D-CRM-01; settings section 16.3 |
| Deal management | `POST/GET /api/app/crm/deals`, `GET/PATCH /api/app/crm/deals/{id}`, mark-lost, reassign, audit; `/crm/deals`, `/crm/deals/:id` | FR-DEAL-001..011; BR-01,02,16,17,18; AT-DEAL-01..11; E-01,02,18,21,22 |
| Draft quotation creation/calculation | Create draft under deal, lines endpoints, refresh-prices, quote detail/editor screen | FR-QUO-001..015; BR-03..06,21; AT-QUO-01..14; E-03..06 |
| Lifecycle, versions, send, withdraw/reject/discard | Send/reject/withdraw/discard/create-version/history endpoints; quote detail actions | FR-LIFE-001..012; BR-07,08,12,13; AT-LIFE-01..08; E-03,07,08,20 |
| High-value approval & Director queue | submit-for-approval, approve, reject-approval, `/api/app/crm/approvals/pending`; `/crm/approvals` | FR-APP-001..010; BR-09..11; AT-APP-01..12; E-07,08,17,19,20 |
| Validity, expiry & expiring-soon | `GET /api/app/crm/quotations/expiring`, expiry hosted job/notices; list filters | FR-EXP-001..009; BR-12,13,22; AT-EXP-01..08; E-09,13,24 |
| Acceptance, win, cancellation, idempotency, concurrency | accept/reject/withdraw/discard/evidence; deal Won fields; idempotency on send/accept/approve | FR-ACC-001..010; BR-14..16; AT-ACC-01..12; E-10..12,16,25 |
| Rejection, Lost & withdrawal | reject/mark-lost/withdraw endpoints; Lost reason validation | FR-REJ-001..006; BR-13,17,18; AT-LOST-01..04; E-02,21,22 |
| Search, filters, version history, paging | deals/quotations list with stage/customer/expiring/search/sort/page/pageSize; version/history views | FR-FIND-001..006; NFR-09; AT-DEAL-04..06; AT-LIFE-03 |
| Director monthly dashboard | `GET /api/app/crm/dashboard/director?month=YYYY-MM`, drill-down; `/crm/dashboard` | FR-DASH-001..008; BR-20; NFR-12; AT-DASH-01..06; spec section 15 (7/420,000/7 of 18) |
| Printable quotation PDF | `GET /api/app/crm/quotations/{id}/pdf`; PDF button | FR-PDF-001..004; NFR-04; AT-PDF-01..03; E-04/E-05 |
| Notifications & queued email | in-app notifications, `EmailQueueMessages` through `ICommunicationService`; templates bn-BD/en | FR-NOT-001..002; AMD-03; BR-15 |
| Audit & history | core append-only `AuditEvents`; `/deals/{id}/audit`, `/quotations/{id}/audit`, `/history` | FR-AUD-001..006; NFR-08; AT-AUD-01..03 |
| Angular CRM console | `/crm/deals`, `/crm/deals/:id`, quotation editor/detail, `/crm/approvals`, `/crm/dashboard`, `/crm/reference`; permission-filtered nav | all UI requirements; FR/NFR; NFR-13,14,16; localization |
| Bulk import & demo/bulk data | shared `IBulkImportFramework` CRM import types; guarded `POST /api/app/crm/admin/demo-data`; optional `Erp.DbMigrator --crm-demo-seed` | execution plan section 9; FR reference data; AT/test scenarios |
| Module governance | manifest `crm.quotations`, roles/permissions/navigation/config/localization/jobs/events/migrations/entitlement; platform/tenant modules UI | D-CRM-01; module contract; BR-CRM-22 |

Full 99 FRs (73 mandatory + 26 recommended), 22 business rules, 16 NFRs, 88 ATs, 25 edge cases, 9 settings and 9 C.5 scenarios are traced in SRS/trace matrix and must be implemented or explicitly PO-deferred.

## 4. Release Phases and Units

| Phase | Unit | Scope | Exit evidence |
|---|---|---|---|
| Foundation | U-CRM-01 | Module projects/wiring, manifest/roles/permissions/settings/localization seed, entities/migration/RLS, reference masters/admin APIs/import-ready, numbering, cache invalidation, ownership baseline | Migration/RLS/reference/module tests + architecture tests |
| Core selling | U-CRM-02 | Deals and Draft quotations, calculation/snapshots/refresh/version basics, Lost/reassign, paging/filters | AT-DEAL, AT-QUO, AT-LIFE-01..05, security tests |
| Flow & approval | U-CRM-03 | Lifecycle send/immutability, approval loop/hash/SOD/threshold, expiry sync/job/notices/expiring list, settings history | AT-LIFE-06..08, AT-APP, AT-EXP, AT-AUD, security |
| Acceptance integrity | U-CRM-04 | Atomic acceptance/Won/cancel others/deal lock/rollback, evidence, idempotency keys, Lost race/transitions, audit endpoints | AT-ACC, AT-LOST, concurrency/idempotency/rollback tests |
| Insight & artefact | U-CRM-05 | Director dashboard definitions/drill-down, PDF snapshots/watermark/hash/authorization, queued notifications/email/templates | AT-DASH, AT-PDF, email queue/audit tests |
| Experience | U-CRM-06 | Angular CRM screens, permission nav, inline errors, responsive/keyboard/accessibility, bn-BD/en resources/switch, BDT lakh/Dhaka formatting, E2E | Angular tests/lint/build + Playwright bilingual flows |
| Delivery/ops | U-CRM-07 | Bulk reference import, AcmeScenario/BulkVolume demo seeder, guarded endpoint/CLI, deploy/ops docs, full regression | Import/demo tests, test-server-live black-box report |

## 5. Product Experience Requirements

- Six primary screens: Deal list (deal ref, customer, salesperson, expected BDT, stage, updated; stage/customer filters; create deal), Deal detail (customer/owner/expected/stage/Won/Lost info; quotation versions statuses; create quote/version; Lost with reason; Director reassign; history/audit; no manual Won), Quotation editor/detail (Draft editable product/quantity/unit-price snapshot/line total/quotation total/add-remove/submit/send/discard; Sent/final read-only with status/sent/valid-until/approval/outcome; Director approve/reject; accept with evidence; reject/withdraw; create version; PDF), Director approval queue (pending high-value quotes with deal/customer/salesperson/version/total/submission/lines; approve/reject with comment; permission-gated), Director dashboard (month selector, KPI cards, raw accepted/sent, optional labelled same-month ratio, pipeline, lost by reason, drill-down), CRM reference/settings (customers/products/price lists/items/salespeople tabs, CRUD, CSV/XLSX template/import/error report, settings editor; no deal access).
- Error/success messages use stable codes + localized text; blocked actions explain why using section 10.5 codes; validation 422 field-specific; inline banners (no blocking ABP overlay); responsive 390px mobile/tablet/desktop, keyboard usable, real labels, no horizontal page overflow.
- Bilingual `bn-BD`/`en`: all labels/errors/PDF/templates localized, language switch persists and restores labels, BDT lakh grouping (`৳1,00,000`), Asia/Dhaka display, optional Bangla numerals; no hardcoded user-visible strings.

## 6. Success Measures / Acceptance

- All 88 `AT-*` acceptance tests and 25 edge cases mapped to named tests pass; all 22 BRs and 16 NFRs verified; 99 FRs traced (73 mandatory implemented; 26 recommended implemented or documented PO deferral).
- Live test-server black-box verification passes on DEMO (Acme scenario exact December figures: 7 Won, BDT 420,000, 7 accepted of 18 sent) and DEMO2 (BulkVolume) with cross-tenant isolation and mediated role/ownership checks.
- Test-server deployed with backups, additive migration/RLS, module enabled, guarded seed idempotency, health checks on all 3 domains, rollback/ops docs ready.
- Local/CI suites (unit, architecture, real SQL API, Angular tests/lint/build, Playwright, security/dependency, clean-clone `make install && make test && make lint` + Docker start) pass; AI-DLC/BMAD gates and `agy` issue log closed; no secrets/reports/course material committed.

## 7. Out of Scope / Constraints

Invoices, payments, delivery, stock, discounts, taxes, per-line overrides, multi-currency, customer self-service, payroll/leads/marketing/customer service, Lost reopen, intermediate stages without OQ-09 change, and manual Won are excluded. CRM must remain tenant-scoped module `crm.quotations`; do not duplicate identity/credentials; no direct SMTP; never cache deals/quotes/approvals/secrets; audit via core append-only hash chain.

**Next document:** `srs.md` (this batch), `requirement-verification-questions.md`, `decisions.md`, `trace-matrix.md`.

BMAD agent: John
