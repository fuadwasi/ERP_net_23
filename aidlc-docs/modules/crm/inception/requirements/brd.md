# Business Requirements Document - CRM Quotations & Deal Management (`crm.quotations`)

**Module:** CRM Quotations & Deal Management
**Program:** ERP_net_23 ERP Core Platform extension
**Author:** Mary (Business Analyst, BMAD)
**Date:** 2026-12-19
**Status:** Draft Requirements batch ready for gate review/verification (pending Product Owner Requirements gate approval; no application code yet)
**Source specification:** `docs/CRM_Quotations_Deal_Management_Complete.md` (Revision 0.2 governs; Appendix Z is traceability only)
**Related artifacts:** `docs/CRM_Quotations_Deal_Management_Execution_Plan.md`, `docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md`, `AGENTS.md`, `.agents/rules/`, `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md`

## 1. Business Context and Problem

Acme Furniture (and analogous ERP tenants) needs a disciplined quotations and deal-management capability inside the ERP rather than in spreadsheets or standalone tools. Salespeople create deals, prepare customer quotations from price lists, issue versions, and seek approvals for high-value offers; Sales Directors approve high-value quotations and monitor monthly performance; CRM Admins maintain reference data and settings without seeing sales deals by default. The business needs reliable enforcement that:

- A deal becomes **Won only when a customer accepts a quotation**, never by a salesperson's judgement or a generic update.
- A **sent quotation cannot be changed** after the customer has seen it; revisions create a new version.
- Quoted prices are **snapshotted exactly** and are never silently recalculated from later price-list changes.
- High-value quotations (**strictly above BDT 100,000**) are approved by a Director before sending, with approval bound to exact content and separation of duties.
- Acceptance after the **15-day validity (15 × 24 hours)** is impossible, even if a scheduled expiry job is late.
- Acceptance, deal Won and cancellation of other versions are **one atomic transaction**, and Lost deals require a reason and are final in v1.
- Every change is **auditable** to a person or system process and time (UTC), with correlation across one transaction.
- The Director's monthly dashboard uses documented **Asia/Dhaka calendar-month** definitions and matches agreed seed figures.

## 2. Stakeholders and Roles

| Stakeholder / role | Business interest |
|---|---|
| Salesperson (e.g. Rahim, Karim) | Create/own deals, prepare Draft quotations from price lists, revise via new versions, send eligible quotations, record customer acceptance/rejection/withdrawal, mark Lost with reason; must never see or modify another salesperson's deals/quotes (API returns 404). |
| Sales Director | See all deals/quotations in the tenant, approve/reject high-value quotations (cannot approve own by default), reassign deal owners with reason, monitor Dhaka-month outcomes and drill down, monitor outstanding pipeline/lost reasons. |
| CRM Admin | Maintain customers, products, price lists/versions, salespeople and CRM settings; bulk import reference data; must **not** see or modify deals/quotations unless also granted a sales role. |
| System / expiry worker | Enforce calculations, validity expiry, notification/email queueing, audit and scheduled processing without a human user actor where applicable (`System` actor). |
| Tenant Owner / Tenant Administrator | Governance: enable/disable the CRM module/entitlement and assign CRM roles; no automatic deal visibility unless assigned a CRM sales role. |
| Platform Administrator | Register platform/module metadata and support module availability/health; no tenant deal access without approved support-access grant. |
| Product Owner / Business Owner | Approve scope, decisions, release and acceptance evidence. |

## 3. Goals and Success Criteria

| Goal | Success measure |
|---|---|
| G1 - Only accepted quotation wins a deal | No route/field/service can set a deal to Won other than acceptance; acceptance sets deal Won and cancels other quotations atomically. |
| G2 - Sent quotations are immutable customer records | Any attempt to modify lines/quantities/prices/totals/content of a Sent/final quotation is rejected (`409 QUOTATION_NOT_EDITABLE`); changes create new versions. |
| G3 - Quoted prices are preserved | Unit price snapshots never change after line creation; price-list updates never alter existing quotations/PDFs; explicit refresh is Draft-only with preview. |
| G4 - High-value quotations require Director approval | Totals strictly above BDT 100,000 require an approval bound to the content hash; pending/rejected/stale approval blocks send; creator cannot approve own quotation by default. |
| G5 - Expiry is enforced correctly | Accepting at or after `ValidUntil` returns `QUOTATION_EXPIRED` synchronously; expiry worker is idempotent; 15 × 24 hours from `SentAt`. |
| G6 - Director dashboard is trustworthy | Dashboard returns exact Dhaka-month definitions; December 2026 seed yields 7 won deals, BDT 420,000, 7 accepted of 18 sent; drill-down matches underlying records. |
| G7 - Full traceability | Every create/update/decision/transition writes append-only core audit with actor/System, UTC time, before/after material fields and correlation ID; application users cannot alter audit rows. |
| G8 - Multi-tenant ERP integration | CRM is module `crm.quotations` inside ERP_net_23; every CRM table has `TenantId` + RLS; cross-tenant access returns 404; existing ERP identity/RBAC/localization/audit/email/PDF/numbering/caching/import-export are reused without duplicate credential stores. |

## 4. Scope

### 4.1 In scope
Deal create/list/detail/update/filter/paging/search-by-owned-scope, owner reassignment and Lost; reference data and settings administration; Draft quotation create/edit/lines/quantity/snapshots/totals/refresh preview/versioning; lifecycle send/immutability/reject/withdraw/discard/reject-approval/resubmit; high-value approval workflow and Director approval queue; 15-day validity/expiry/notices/expiring-soon; acceptance with evidence and atomic win/cancellation; idempotency and concurrency; rejected quotation handling; Director monthly dashboard and drill-down; PDF generation from snapshots with hash/watermark; notifications and queued email; audit and history; ownership/role/tenant authorization with 404/403/422/409 semantics; Angular bilingual (bn-BD/en) screens; module manifest/entitlement/permissions/roles/settings/localization; bulk reference import and guarded idempotent demo/bulk dummy data for test environments; deployment/operations documentation.

### 4.2 Out of scope (business constraint)
Invoices, payments, delivery, stock, discounts, taxes, per-line price overrides, multi-currency, customer self-service portal, payroll, lead generation, marketing, customer service, reopening Lost deals in v1, intermediate deal stages unless OQ-09 is changed, manual Won actions. The module calculates totals from prices and quantities only and must not calculate discounts or taxes.

## 5. Business Requirements

| ID | Business requirement | Source / trace | Verification |
|---|---|---|---|
| BR-CRM-01 | The CRM capability is delivered as tenant-scoped ERP module `crm.quotations` with data ownership per tenant, module manifest/entitlement and reuse of platform identity/RBAC/localization/audit/queued email/PDF/numbering/config/cache/bulk import-export. | D-CRM-01; spec 4.4; ERP platform rules | Module manifest/entitlement tests, RLS/cross-tenant tests, architecture tests |
| BR-CRM-02 | Every deal has a customer, an active owner and expected amount >= 0; ownership is enforced server-side; salesperson sees/changes only own deals and quotations, cross-owner returns 404 (not 403). | BR-01, BR-02; FR-DEAL-001..006; NFR-02 | AT-DEAL-01..05, AT-SEC-01..07 |
| BR-CRM-03 | Quotations belong to one deal; lines use positive integer quantity >=1; line total = quantity × snapshot price; quotation total = sum of line totals computed on server only (client values ignored/rejected). | BR-03..05; FR-QUO-003..008; NFR-11 | AT-QUO-02..07 |
| BR-CRM-04 | Unit price is snapshotted from the selected price-list version when added and never changes afterwards; price-list edits never alter existing lines/quotations/PDFs; refresh prices is explicit Draft-only preview/apply; removed products keep snapshots and warn while allowing send. | BR-06, BR-21; FR-QUO-005,012..015; E-04/E-05 | AT-QUO-08..10, AT-PDF-02 |
| BR-CRM-05 | Draft quotations are editable; Sent and later-state quotations are immutable; revisions create new versions with server-assigned never-reused sequential numbers; no generic status update route; Draft discard never hard-deletes. | BR-07, BR-08; FR-LIFE-001..012; FR-QUO-010..011 | AT-LIFE-01..05, AT-QUO-11..13 |
| BR-CRM-06 | High-value quotations with total strictly above BDT 100,000 require Director approval of current content before send; exactly BDT 100,000 does not require approval; threshold is a controlled audited setting and does not affect already-sent quotes. | BR-09, BR-10; FR-APP-001..003,009; E-17/E-24 | AT-APP-01..04, AT-APP-09, AT-APP-11..12 |
| BR-CRM-07 | Approval is bound to deterministic content hash; any Draft content change invalidates approval regardless of new total; send checks approved hash equals current hash; rejection requires comment; resubmission creates new approval record while preserving old; creator cannot approve own quotation by default. | BR-11; FR-APP-004..008,010; E-07/E-08/E-19 | AT-APP-05..10 |
| BR-CRM-08 | Sent quotation is valid for 15 × 24 hours from SentAt (`ValidUntil` UTC); acceptance at or after ValidUntil is refused (`QUOTATION_EXPIRED`) synchronously; expiry job is idempotent safety net; expired/withdrawn/rejected/cancelled quotes cannot be accepted; expiring-soon notification/list uses 3-day window. | BR-12, BR-13; FR-EXP-001..009; D-03/OQ-03 | AT-EXP-01..08, AT-QUO-11..12, AT-LIFE-08 |
| BR-CRM-09 | Acceptance requires Sent/unexpired/open-deal state and evidence (type + reference or uploaded signed copy); it atomically marks quotation Accepted and deal Won with WonQuotationId and cancels every other Draft/Sent quotation of the deal with correct reasons; row/update lock serializes concurrent acceptances and Lost; failures roll back entirely; Lost deal cannot be accepted. | BR-14..16; FR-ACC-001..010; FR-REJ-005 | AT-ACC-01..12, AT-LOST-01..04 |
| BR-CRM-10 | Send, accept and approve honour `Idempotency-Key`: same key+same request returns original result without duplicate send/win/audit; same key used for different resource/request returns `409 IDEMPOTENCY_KEY_REUSED`; scope/lifetime 30 days. | FR-ACC-008; NFR-06; E-12; spec 11.4 | AT-ACC-06..07; concurrency/idempotency integration tests |
| BR-CRM-11 | Lost deals require controlled reason code, with text for `Other`; Lost is final (reopen refused `REOPEN_NOT_ALLOWED`); when Lost, Sent quotations become Withdrawn (DealLost) and Drafts become Cancelled (DealLost) in same transaction; manual Won/generic stage update is impossible (`DEAL_WON_BY_ACCEPTANCE_ONLY`). | BR-16..18; FR-DEAL-007..009; FR-REJ-001..006; E-18/E-21/E-22 | AT-DEAL-07..11, AT-LOST-01..04, AT-DEAL-09 |
| BR-CRM-12 | Every material create/update/decision/transition writes core hash-chained append-only `AuditEvents` in the same transaction/UoW with actor user or System, UTC timestamp, action, resource/id, before/after where material and correlation ID; no update/delete of audit by application users. | BR-19; FR-AUD-001..006; NFR-08 | AT-AUD-01..03, audit hash verification |
| BR-CRM-13 | Director dashboard reports Dhaka-month deals won count, sum of won quotation totals, accepted quotation count, sent quotation count (raw `accepted / sent` e.g. 7 of 18), optional labelled same-month ratio, outstanding pipeline (Sent unexpired total as at now) and Lost count grouped by reason; all are indexed and Director-role-only with drill-down. | BR-20; FR-DASH-001..008; NFR-09, NFR-12; spec section 15 | AT-DASH-01..06; dashboard tests |
| BR-CRM-14 | Printable quotation PDF is generated from stored snapshots (never current price list), with company/customer/deal/version/dates/validity/lines/qty/unit prices/totals/terms-from-settings; Draft PDF is watermarked DRAFT and cannot be sent; stored/generated content hash matches later regeneration; only authorized routes serve PDF/evidence (cross-owner 404). | FR-PDF-001..004; NFR-04; OQ-06 | AT-PDF-01..03, AT-SEC-03 |
| BR-CRM-15 | Notifications/in-app messages and emails are generated for approval requested/decided, deal Won and expiry approaching (3 days) through core communication service; email is queued only in `EmailQueueMessages` inside the transaction, dispatched by existing 60s default configurable worker, with locale/template snapshot and idempotent dedupe; no direct SMTP/provider usage in CRM. | FR-NOT-001..002; AMD-03 | Email queue integration tests, architecture no-direct-SMTP test |
| BR-CRM-16 | Search/history/list supports server-side paging default 50/max 200, sorting, filters by stage/customer/ownership scope, all versions with statuses/lines/saved prices/totals/sent/expiry/approval/outcome; ownership applies to search and drill-down too. | FR-FIND-001..006; NFR-09 | AT-DEAL-04..06, AT-LIFE-03, API paging/security tests |
| BR-CRM-17 | Settings (approval threshold, validity days, currency, stages, cancel reasons, expiring window, idempotency lifetime, business timezone, PDF terms) are controlled/audited/versioned by CRM Admin; changes apply only to quotes created/sent after effective change and never rewrite history. | BR-22; spec 16.3; FR-APP-009; FR-EXP-008 | Settings tests, BR-22 tests |
| BR-CRM-18 | CRM module supports multilingual Bangla (`bn-BD`) and English (`en`) UI/errors/notifications/email/PDF/exports with module-owned versioned resources, English/tenant fallback, BDT lakh formatting (`৳1,00,000`), UTC storage with Asia/Dhaka display/business dates, and no hardcoded user-visible strings. | AMD-02, NFR-11, NFR-12, NFR-16; platform rules | Angular i18n specs, Playwright bn/en flows, PDF tests |
| BR-CRM-19 | CRM exposes an admin/operator reference data path (customers, products, price lists/versions/items, salespeople mapped to existing users/memberships) and shared CSV/XLSX bulk import with templates/dry-run/validation/error report/idempotency/UTF-8 Bangla; demo/bulk synthetic seeding is guarded, test-only, permission+flag+audit+idempotent, default disabled in production. | spec 4.3; execution plan 9; platform bulk rules | Reference CRUD/import tests, demo seed counts/idempotency/guard tests |
| BR-CRM-20 | Module data is protected by strict tenant isolation and authorization: TenantId + EF filter + SQL Server RLS on every CRM table; 401 unauthenticated, 403 role/permission denial, 404 ownership/tenant/missing anti-enumeration, 422 validation with fields, 409 business conflict with stable code; audit/queued email/PDF/cache/background jobs preserve isolation. | NFR-01..04; platform rules; D-CRM-01 | Cross-tenant DEMO/DEMO2 tests, RLS tests, auth tests |
| BR-CRM-21 | CRM is delivered with real-SQL-Server integration tests, pure unit tests, architecture tests, Angular tests/lint/build, Playwright bilingual E2E, clean-clone reproducible Makefile/Docker/CI, dependency/secret checks and AI-DLC/BMAD/`agy` evidence; no secrets, reports or course material committed. | Delivery pipeline common-mistake guards | Build/test evidence, clean-clone evidence, `agy` issue log |
| BR-CRM-22 | CRM module can be enabled/disabled per tenant via module manifest/entitlement without deleting data; enabling preserves existing ERP behavior and tenant switcher/localization/security; module uses additive migrations only and compatible contracts. | Module contract; platform rules | Module registration/entitlement/regression tests |

## 6. Business Rules (Canonical Mapping)

The module adopts all 22 specification business rules unchanged: BR-01..BR-22 (see SRS section 4 for the exact rule table from Revision 0.2). BR-CRM-02..BR-CRM-14 and BR-CRM-17 above trace these rules; any conflict resolves in favour of the specification Revision 0.2.

## 7. Assumptions, Constraints and Decisions

- **D-CRM-01 confirmed:** CRM is a tenant-scoped ERP module `crm.quotations` inside `ERP_net_23`; spec D-01 standalone single-company assumption is superseded. Reference masters are local CRM tables because ERP currently has no customer/product/price-list master; salespeople map to existing `User`/`TenantMembership`.
- **Currency/time/language:** BDT `decimal(18,2)`, `Asia/Dhaka` business dates/months, UTC storage, Bangla `bn-BD` + English `en`.
- **Defaults to be confirmed with PO but implemented per plan:** acceptance recorder Salesperson own/Director any with evidence; validity 15×24h; Director sees all tenant deals; integer quantity; PDF terms setting; no self-approval default; Draft discard by owner/Director; stages Open/Won/Lost only; BDT only; paging 50 default/200 max with platform-aligned interactive target.
- **Email/cache/security platform policies:** queued-only email/60s configurable dispatcher; tenant-safe cache only low-churn metadata, never deals/quotes/approvals/secrets; core hash-chained append-only audit; no direct SMTP.
- **Data protection:** synthetic demo/bulk data only; credentials only in gitignored `CREDENTIALS.md`; no real personal data.
- **Dependencies:** existing ERP identity, RBAC/ABAC, configuration, localization, audit, email queue, PDF/documents, numbering, caching, bulk import/export, SQL Server 2022, Angular console, Playwright.

## 7.1 Amendment Applicability (AMD-01 to AMD-05)

| Amendment | CRM applicability | Trace/evidence |
|---|---|---|
| AMD-01 Bangladesh jurisdiction/labour-law | Platform BD/BDT/Asia/Dhaka defaults apply; CRM has no HR/payroll/legal-rule-pack scope (labour-law rule packs excluded) | BR-CRM-01, BR-CRM-18; SRS §14; platform rules |
| AMD-02 Bangla/English localization | Binding for UI, errors, notifications, email/PDF/exports; bn-BD/en fallback, BDT lakh, Asia/Dhaka display | BR-CRM-18, SRS §14, localization design/tests |
| AMD-03 queued email/60s dispatcher/no direct SMTP | Binding for CRM notification/email events and approval/deal-won/expiry notices | BR-CRM-15, SRS §14, email queue design/tests |
| AMD-04 tenant-safe cache/no secrets | Binding for safe low-churn CRM metadata only; never deals/quotes/approvals/secrets | BR-CRM-01/BR-CRM-17/BR-CRM-18/BR-CRM-19/BR-CRM-20, SRS §14, cache design/tests |
| AMD-05 mandatory `agy` verification/issue log/gate rule | Binding for every CRM BMAD batch/gate with AGY-CRM log/evidence | BR-CRM-21, module reviews/agy, state/audit |

## 8. Risks and Mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| Standalone spec vs ERP multi-tenant mismatch | wrong architecture/security | D-CRM-01 confirmed; use spec 4.4 multi-tenant requirements; trace deviations in decisions/design. |
| Price/approval/lifecycle integrity defect | commercial/legal exposure | snapshot columns, server totals, content hash, immutable states, DB constraints, named tests incl. rollback/concurrency. |
| Cross-tenant/ownership data leak | critical | TenantId+RLS, server-side authorization, 404 anti-enumeration, tests on every route/job/report/PDF/export. |
| Race conditions in acceptance/Lost/send | inconsistent deals/audit | DB lock on deal/quote rows, filtered unique accepted index, idempotency keys, injected rollback/concurrency tests. |
| Expiry/month boundary errors | wrong status/dashboard | UTC storage, Dhaka conversion helper, synchronous acceptance check, fixed-clock tests incl. exact boundary. |
| Demo/bulk data polluting exact dashboard | wrong acceptance evidence | DEMO AcmeScenario only; DEMO2 BulkVolume; idempotent keys; guarded test-only endpoint/flag; reset disabled. |
| Test/deploy regression to core ERP | platform outage | additive migrations/seed, app+DB backups, full core regression and health checks, module disable switch, rollback runbook. |
| Delivery hygiene failures (course review) | checker/public repo failure | small typed commits/no AI co-author, strict `.gitignore`, no secrets/course material, clean-clone `make install && make test && make lint`, one-command Docker, dependency scans, short cohesive tests/methods. |

## 9. Traceability Summary

| Spec area | Count | BRD coverage |
|---|---|---|
| Functional requirements (section 8) | 99 (73 mandatory + 26 recommended) | BR-CRM-01..BR-CRM-20 |
| Business rules | 22 (BR-01..BR-22) | Section 5/6 mapping |
| Non-functional requirements | 16 (NFR-01..NFR-16) | BR-CRM-15, 18, 20, 21 |
| Acceptance tests | 88 (`AT-*`) | SRS/trace matrix/QA checkpoints |
| Edge cases | 25 (`E-01`..`E-25`) | SRS/stories/QA |
| Settings | 9 | BR-CRM-17 |
| Decisions/open questions | D-01..D-11; OQ-01..OQ-11 | Section 7 + decisions register |

**Approval:** CRM Requirements batch prepared for `bmad-review` and mandatory `agy` verification per pipeline; no CRM application code exists before Requirement, Design and Units gates.

BMAD agent: Mary
