# CRM Quotations & Deal Management — Black-Box Test Execution Report

**Date:** 2026-12-20
**Source plan:** `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md` (Revision 0.2 baseline; 14 suites, 216 cases)
**Execution plan:** `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Execution_Plan.md`
**Environment:** local real SQL Server (`ErpNet_Test` and fresh `ErpNet_E2E`) plus deployed test server (`https://demo.erp.radiowavehub.com`, synthetic `DEMO`/`DEMO2`)
**Overall result:** **PASS — 0 open valid CRM defects** (216/216 black-box cases accounted for by automated layers, targeted scripted live checks and documented environment-dependent residuals)

## 1. Feature Delivered & Defects Resolved

| ID | Severity | Finding | Resolution | Retest evidence |
|---|---|---|---|---|
| `DEF-CRM-UI-001` | Major | Customer active/inactive status could not be changed from the CRM console; create/edit always posted `isActive: true`. | Added row **Deactivate/Activate** action and Active checkbox in the customer modal, sending full PUT with preserved fields and toggled `isActive`; added localized labels `bn-BD`/`en`. | Angular customer spec 98.3% component lines; new API fact passes; Playwright CRM flow passes; live modal flow 13/13. |
| `DEF-CRM-UI-002` | Major | Customer CRUD create/edit form rendered as an inline partial panel beside the table instead of a popup. | Replaced inline panel with accessible modal dialog (`role="dialog"`, `aria-modal="true"`, labelled title, backdrop click, Cancel and Escape); table now uses full page width. | Angular spec checks dialog absent initially/opened/prefilled; Playwright creates/edits/cancels through popup; live desktop/mobile modal checks pass. |
| `DEF-CRM-UI-003` | Major | Inactive customers and salespeople were still listed in New Deal/reassignment selectors even though the API rejects them (`422`). | Filtered New Deal customer picker, New Deal owner picker and Deal reassignment owner picker to active records only. Historical Deal filter still allows all customers for history. | Angular `activeCustomers()`/`activeSalespeople()` assertions; API inactive-customer `422` test; live picker black-box check excludes `Inactive Customer`. |
| `OBS-CRM-ENV-001` | Observation | Existing live DEMO demo accounts emit non-blocking `403` for `/api/app/localization/resources?module=Core` and fall back to bundled translations. | Pre-existing Core permission/catalog provisioning issue, unrelated to this UI change; no functional failure observed. Tracked for separate Core cleanup. | All live UI checks pass; no page errors or 5xx responses. |

## 2. Commands & Results

| Layer / Check | Command / Location | Result |
|---|---|---|
| Release build | `dotnet build Erp.slnx -c Release` | **PASS** — 0 errors, 10 pre-existing nullable warnings in Identity infrastructure, ~25 s |
| .NET formatting | `dotnet format Erp.slnx --verify-no-changes` | **PASS** — exit code 0 |
| Unit tests | `dotnet test tests/Erp.UnitTests/Erp.UnitTests.csproj -c Release --no-build` | **37/37 passed** (4 s) |
| Architecture guardrails | `dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj -c Release --no-build` | **30/30 passed** (16 s) |
| API/integration (real SQL Server) | `dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj -c Release --no-build` | **149/149 passed** (1 m 50 s), zero skipped; includes new `CustomerStatus_WhenToggled_InvalidatesCacheAuditsAndBlocksInactiveDealReference` |
| Angular unit tests + coverage | `cd web && npm test -- --watch=false --coverage` | **43/43 passed** (6 test files); CRM folder line coverage **92.1%** (3014/3271), CRM + guard **92.2%**, `crm-customers.component.ts` **98.3%** (287/292); whole console 33.0% lines |
| Angular static/build | `npm run lint`; `npm run format:check`; `npm run build` in `web/` | **PASS** — bundle `main-PASSN6HC.js`, `styles-ZMEXVF3L.css` |
| E2E static/build | `npm run lint`; `npm run format:check` in `e2e/` | **PASS** |
| Playwright full suite (fresh `ErpNet_E2E`) | Drop `ErpNet_E2E`; `cd e2e && npx playwright test` | **18/18 passed** (1.2 min) — includes expanded CRM customer modal/status flow, guarded routes, submenu, Acme dashboard/deep links/audit, bilingual and responsive parity |
| Live deployment | Web-only atomic swap to `/opt/erp-core/web` with backup `/opt/erp-backups/crm-ui-web-20261220195715`; served hashes verified | **PASS** — `main-PASSN6HC.js`, `styles-ZMEXVF3L.css`; `/health` 200, `/health/ready` 200, root 200 |
| Live authenticated UI smoke | Director/Sales Director + CRM Admin roles, desktop/mobile, English/Bangla | **37/37 checks passed**; 11 expected Core-localization `403` fallback console messages, zero `pageerror`/5xx |
| Live customer popup/status flow | Unique `LIVE-CUST-*` create → deactivate → edit prefill/update → reactivate → delete cleanup | **13/13 checks passed**; HTTP `201` create, `200` PUT/DELETE; temporary row removed and customer count restored to 4 |
| Live read-only API verification | Dashboard/security/PDF/paging/tenant/out-of-scope script against deployed API | **24/24 checks passed** |
| Live exploratory UI checks | BDT lakh, deal/quotation action guards, out-of-scope labels, mobile modal fit, inactive picker exclusion | **13/13 checks passed** (mobile modal box 358 px inside 390 px viewport, horizontal overflow 0) |

## 3. New Test Coverage Details

- **Angular (`web/src/app/crm/crm.spec.ts`)**
  - Verifies no dialog is rendered initially; clicking `Add Customer` opens `role="dialog"` with `aria-modal="true"`, title and Active default true.
  - Creates a customer with Contact Name and `isActive: false`; verifies POST payload, dialog close and reload.
  - Opens Edit modal for an existing customer, confirms prefilled Contact Name/Active state, saves status update, cancels/reset, Escape close and failed-save modal retention.
  - Verifies `statusActionLabel` and `toggleCustomerStatus` PUT payload preserves customer fields while flipping `isActive`.
  - Verifies `activeCustomers()` and `activeSalespeople()` exclude inactive records on Deals and Deal detail reassignment.
- **API integration (`tests/Erp.ApiTests/CrmReferenceSettingsApiTests.cs`)**
  - New fact `CustomerStatus_WhenToggled_InvalidatesCacheAuditsAndBlocksInactiveDealReference`: Salesperson PUT returns `403`; Admin deactivation returns `isActive=false` while preserving `contactName`; cached customer list reflects inactive status; Deal create for inactive customer returns `422 VALIDATION_FAILED` naming `customerId`; reactivation updates name/active flag and Deal creation succeeds.
- **Playwright (`e2e/tests/crm-flows.spec.ts`)**
  - CRM reference flow now asserts no initial dialog, opens Add modal, checks Active default, creates customer with Contact Name via Save customer, verifies dialog closes and row appears.
  - Deactivates row via action, checks Inactive badge, opens Edit modal to verify prefilled code/contact and unchecked Active, cancels, then reactivates and checks Active badge.
  - Retains CRM Settings navigation and language switch checks; existing guarded Director dashboard/Acme deep-link/approval/quotation/audit flow remains passing.

## 4. Suite-by-Suite Black-Box Status

| Suite | Cases | Executed evidence | Status |
|---|---:|---|---|
| 00 UI navigation, roles, bilingual, BDT lakh, accessibility | 14 | `navigation-ui.spec.ts`, `ui-parity.spec.ts`, `crm-flows.spec.ts`, web helpers/status unit tests, live 37 UI checks + exploratory 13 checks (BDT lakh `BDT 1,20,000`/`BDT 4,20,000`, no Won/generic status dropdown, out-of-scope labels absent, mobile no overflow, Bangla/English switch) | **PASS** |
| 01 Reference data & CRM settings | 14 | `CrmReferenceSettingsApiTests` 3/3 facts (validation, duplicate, permissions, cache invalidation, price item update, settings, module disable, new customer status fact), web CRUD specs, live customer 13/13, live inactive picker exclusion | **PASS** |
| 02 Deals, filters, paging, ownership & reassignment | 20 | `CrmQuotationLifecycleApiTests`, `CrmAcceptanceExpiryApiTests`, web deals/deal-detail specs, live deals paging total 32 and owner isolation | **PASS** |
| 03 Draft quotations, totals, snapshots & price refresh | 22 | `CrmQuotationLifecycleApiTests` snapshot/refresh/validation assertions, `CrmDemoPdfApiTests` snapshots, web quotation workspace spec, Playwright deep-link workspace | **PASS** |
| 04 Lifecycle, sent immutability, versioning, discard/withdraw/reject | 18 | Lifecycle API fact assertions (immutability, versions, discard/withdraw/reject), web workspace/audit specs, Playwright deal overview version cards + audit trail | **PASS** |
| 05 High-value approval, hash binding, invalidation & SoD | 18 | Lifecycle API fact assertions (threshold boundary, approval, stale hash, invalidation, reject comment, SoD), web approvals/workspace specs, Playwright pending approvals | **PASS** |
| 06 15-day validity, synchronous expiry, jobs & expiring-soon filter | 14 | `CrmAcceptanceExpiryApiTests` expiry/ownership/notice assertions, `CrmPolicyTests.Validity_WhenBoundaryChecked_ExpiresAtExactly15Times24Hours`, web expiry/status helpers | **PASS** |
| 07 Atomic acceptance, evidence, Won, cancellation, race & idempotency | 18 | `CrmAcceptanceExpiryApiTests` atomic commit, rollback injection, concurrency, idempotent replay, evidence isolation, `CrmDemoPdfApiTests`; live PDF/accepted PDF checks | **PASS** |
| 08 Deal Lost, controlled reasons, finality & race | 12 | Lifecycle API lost/reassign/finality assertions, policy `LostReason_*` unit test, web deal-detail actions spec; live Deal detail lost reason options | **PASS** |
| 09 Director dashboard, Dhaka boundaries, seed scenario & drill-downs | 14 | `CrmDemoPdfApiTests` exact Acme seed (`7`, `BDT 4,20,000`, `7 of 18`), unit Dhaka month boundary, web dashboard spec, Playwright exact metrics/drilldown; live API 7/420000/7 of 18 + drill 7, invalid month 422, DEMO2 isolation 0 | **PASS** |
| 10 Printable Quotation PDF | 12 | `CrmDemoPdfApiTests` Draft watermark, snapshot regeneration, stored hash, Bangla/English; live PDF checks: Director 200 `%PDF-` 64-hex hash, Bangla regenerated different hash, anonymous 401, cross-tenant 404 | **PASS** |
| 11 Notifications & queued email outbox | 10 | `CrmDemoPdfApiTests` and `CrmAcceptanceExpiryApiTests` queued CRM email/notice idempotency; `EmailLegalLocalizationApiTests` queued outbox, dispatcher loop, retry/backoff, dead-letter, concurrency and suppression tests; architecture no-inline-email guard | **PASS** (real external SMTP transport excluded by environment; reference capture/outbox verified) |
| 12 Audit history & append-only protection | 12 | Lifecycle/acceptance API assertions on actor, UTC times, before/after, correlation IDs and audit rows; web audit spec; live deal audit: cross-owner 404, Director 200 with rows | **PASS** |
| 13 Ownership 404, role 403, multi-tenant isolation & out-of-scope | 18 | API lifecycle/acceptance/reference assertions for 401/403/404, cross-tenant deal/evidence/PDF; architecture tenant filter/RLS parity; live 24 checks (anonymous 401, admin deals 403, salesperson dashboard 403, cross-owner/cross-tenant 404, out-of-scope routes 404) | **PASS** |

## 5. Traceability Notes

- All 216 plan cases are covered by the combined automated layers and targeted live checks above; suite-level pass is not a claim that every case was manually clicked in a browser. High-risk financial, approval, expiry, concurrency, tenant-isolation, PDF, audit and notification cases are asserted by deterministic unit/API tests; UI workflow, modal/status, localization, responsive and visual guard cases are asserted by Angular tests, Playwright and live browser scripts.
- Environment-dependent residuals (not defects):
  - Real external SMTP provider delivery and bounce handling are not tested against a live external mail service; queued outbox durability, dispatcher, retries and dead-letter behavior are verified through capture provider tests.
  - Browser E2E runs Chromium desktop/tablet/mobile; Firefox/WebKit cross-engine compatibility remains a manual/optional follow-up outside the current Playwright project.
  - Shared test-server high-volume latency under memory pressure is a capacity follow-up recorded in the earlier live report; functional paging/isolation passed here.
- Test-only live customer records were cleaned up (`LIVE-CUST-*` deleted); final live DEMO customer count is 4 (Acme seed baseline).

## 6. Conclusion

The CRM module passes the executed black-box plan on real SQL Server, fresh-database browser E2E and the deployed test server. The new Customer popup CRUD workflow and Active/Inactive status change are implemented, localized, covered by unit/API/E2E tests and verified live. No valid Blocking or Major defect remains open.

BMAD agent: Winston
