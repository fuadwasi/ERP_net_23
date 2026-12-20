# CRM Quotations & Deal Management — Black-Box Test Execution Plan

**Date:** 2026-12-20
**Source plan:** `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md` (14 suites, 216 cases `TC-CRM-*`)
**Governing specification:** `docs/CRM_Quotations_Deal_Management_Complete.md` (Revision 0.2) and amendments `AMD-01`–`AMD-05`
**Execution target:** local real SQL Server (`ErpNet_Test` / fresh `ErpNet_E2E`) plus deployed test server smoke (`https://demo.erp.radiowavehub.com`)
**Evidence report:** `aidlc-docs/modules/crm/operations/blackbox-test-execution-report.md`

## 1. Objective & Exit Criteria

Validate the CRM Quotations & Deal Management module against all 216 black-box cases across 14 suites, including the new **Customer CRUD popup** and **Customer status change** workflow, while preserving tenant isolation, role boundaries, pricing snapshots, approval controls, expiry/acceptance atomicity, dashboard accuracy, PDF output, queued notifications and audit history.

Execution is complete and green when:

1. `dotnet build Erp.slnx -c Release` and `dotnet format Erp.slnx --verify-no-changes` pass.
2. Unit tests, architecture tests and the full real-SQL API/integration suite pass with zero failed or skipped CRM tests.
3. Angular unit tests pass with coverage above the 65% module floor, and `npm run lint`, `npm run format:check`, `npm run build` pass.
4. Playwright runs on a fresh `ErpNet_E2E` database pass, including the expanded CRM customer modal/status flow, navigation/submenu, bilingual and responsive checks.
5. The deployed test server serves the updated CRM bundle and passes live authenticated UI/API smoke checks without mutating or exposing non-synthetic data.
6. Every black-box suite has a recorded result in the execution report: automated pass, targeted scripted pass, or explicitly documented residual manual check. Any valid defect is fixed and retested before sign-off; no unresolved Blocking/Major defect remains.

## 2. Scope & Test Case Inventory

| Suite | Capability Area | Test IDs | Cases |
|---|---|---|---:|
| 00 | CRM navigation, role visibility, bilingual `bn-BD`/`en`, BDT lakh formatting and accessibility | `TC-CRM-UI-001`–`014` | 14 |
| 01 | Reference data (Customers, Products, Price Lists, Salespeople) and CRM settings | `TC-CRM-REF-001`–`014` | 14 |
| 02 | Deal creation, filter/paging, ownership and reassignment | `TC-CRM-DEAL-001`–`020` | 20 |
| 03 | Draft quotations, quantity/total validation, snapshots and price refresh | `TC-CRM-QUO-001`–`022` | 22 |
| 04 | Lifecycle, sent immutability, versioning, discard, withdraw and rejection | `TC-CRM-LIFE-001`–`018` | 18 |
| 05 | High-value approval threshold, content-hash binding, invalidation and separation of duties | `TC-CRM-APP-001`–`018` | 18 |
| 06 | 15 × 24h validity, synchronous expiry, expiry job and expiring-soon filter | `TC-CRM-EXP-001`–`014` | 14 |
| 07 | Atomic acceptance, evidence, Deal Won, sibling cancellations, locking and idempotency | `TC-CRM-ACC-001`–`018` | 18 |
| 08 | Deal Lost, controlled reasons, finality and concurrent race handling | `TC-CRM-LOST-001`–`012` | 12 |
| 09 | Director monthly dashboard, `Asia/Dhaka` boundaries, Acme seed and drill-downs | `TC-CRM-DASH-001`–`014` | 14 |
| 10 | Printable quotation PDF (`DRAFT` watermark, snapshots, content hash, Bangla/English) | `TC-CRM-PDF-001`–`012` | 12 |
| 11 | In-app notifications and queued CRM email outbox | `TC-CRM-NOTIF-001`–`010` | 10 |
| 12 | Audit history, correlation ID and append-only protection | `TC-CRM-AUD-001`–`012` | 12 |
| 13 | Ownership `404`, role `403`, multi-tenant isolation, security and out-of-scope guards | `TC-CRM-SEC-001`–`018` | 18 |
| **Total** | | | **216** |

## 3. Environment, Roles & Test Data

| Item | Plan |
|---|---|
| API/unit/architecture host | Windows build workstation with .NET 10 SDK and local SQL Server 2022+; connection from gitignored `.env` (`ERPNET_TEST_CONNECTION`), never embedded in tracked files |
| API integration database | Real SQL Server `ErpNet_Test` (never EF InMemory); fixtures create uniquely named records per run and restore shared settings |
| Browser E2E database | Fresh `ErpNet_E2E`, dropped/recreated before the Playwright run; deterministic local test accounts from `e2e/playwright.config.ts` (test-only values, not production secrets) |
| Live smoke environment | Deployed test server `https://demo.erp.radiowavehub.com` with synthetic `DEMO`/`DEMO2` tenants; credentials read at runtime from gitignored local vault, never printed or stored in reports |
| Primary actors | Salesperson A/B (`CrmSalesperson`), Sales Director/Director 2 (`CrmSalesDirector`), CRM Admin (`CrmAdmin`), DEMO2 secondary tenant user |
| Seed scenarios | `AcmeScenario` (4 customers, 13 products, 32 deals, 33 quotations, exact Dec-2026 dashboard 7 Won / BDT 4,20,000 / 7 of 18) and `BulkVolume` (500 deals / 900 quotations for paging and tenant isolation) |
| Clock/concurrency controls | Unit tests use pure domain policies with fixed clocks; API integration tests use real transactions and concurrent tasks against SQL Server; expiry checks use test fixtures/controlled fields without bypassing production rules |

## 4. Execution Layers & Tooling

| Layer | Tool / Command | Purpose | Primary Black-Box Suites |
|---|---|---|---|
| L0 Build & hygiene | `dotnet build Erp.slnx -c Release`; `dotnet format Erp.slnx --verify-no-changes`; `npm run lint`; `npm run format:check`; `npm run build` | Prove deployable, formatted, warning-free code | Pre-flight for all |
| L1 Domain/unit | `dotnet test tests/Erp.UnitTests/Erp.UnitTests.csproj`; `cd web && npm test -- --watch=false --coverage` | Pricing, hashing, threshold/validity boundaries, Dhaka month logic, currency, formatter, policy state, Angular CRM components and modal/status interactions | 00, 01, 02, 03, 05, 06, 08, 09 |
| L2 Architecture guardrails | `dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj` | Module boundaries, repository-per-aggregate, tenant filters/RLS parity, permission/feature/template/localization registration, Angular proxy/guards | 01, 12, 13 |
| L3 API integration | `dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj` | Real-SQL HTTP black-box contract tests for reference CRUD, deals, quotations, approvals, expiry, acceptance/rollback/races, dashboards, PDFs, audit, notifications and security | 01–13 |
| L4 Browser E2E | Fresh `ErpNet_E2E` then `cd e2e && npx playwright test` | Real browser flows: guarded CRM routes/submenu, customer CRUD modal and status toggle, bilingual UI, Acme dashboard/deep links/audit, responsive/no-overflow accessibility checks | 00, 01, 02, 04, 09 |
| L5 Live deployed smoke | Deploy updated bundle to test server, then authenticated UI/API smoke script and health checks | Verify production-style static bundle, CRM Admin and Director roles, customer modal/status workflow, route guards, localization and synthetic seed results | 00, 01, 09, 10, 13 |
| L6 Exploratory verification | Browser/API inspection checklist recorded in the report | Cover residual UI-only wording, out-of-scope absence, keyboard/focus, file/extension checks and items not asserted directly by automated tests | Residual cases in 00, 03, 07, 11, 12, 13 |

## 5. Execution Sequence

1. **Pre-flight**
   - Confirm branch/worktree state, tool versions, `.env` test connection and test-server `/health` + `/health/ready` status.
   - Record the source plan hash/state and ensure test fixtures use unique suffixes to avoid collisions on shared `ErpNet_Test`.
2. **Build and static gates**
   - Build the solution in Release, verify formatting, Angular lint/format/build and E2E lint/format.
3. **Layer 1–2 local automated suites**
   - Run xUnit unit tests and architecture tests; run Angular unit tests with coverage.
   - Capture pass counts and CRM folder line coverage from `web/coverage`.
4. **Layer 3 real-SQL API/integration suite**
   - Run the full `Erp.ApiTests` project (all CRM classes plus baseline platform suites).
   - Confirm the new customer status test passes: non-admin `403`, deactivate updates cache-visible active flag, inactive customer blocked on Deal create with `422` naming `customerId`, reactivation permits Deal creation.
5. **New feature browser verification**
   - Run Playwright CRM flow on a fresh `ErpNet_E2E` DB: Add Customer opens a modal dialog (no embedded partial form), creates with contact details, Deactivate/Activate updates status badge, Edit reopens modal with prefilled values and unchecked Active status, Cancel/close leaves data intact.
   - Run full Playwright suite including navigation, mobile drawer, bilingual switch and desktop/tablet/mobile overflow parity checks.
6. **Live deployment and smoke**
   - Build web bundle, perform atomic web-only deployment to `/opt/erp-core/web` with backup, verify served bundle hash matches local build and API `/health/ready` remains ready.
   - Run live UI smoke for Director/Sales role and CRM Admin role; exercise customer modal create/deactivate/edit-cancel/reactivate/delete cleanup on a unique synthetic test customer if permitted, and verify no console errors beyond pre-existing CRM Core localization `403` fallback.
7. **Residual black-box checks and documentation**
   - Execute targeted API/UI checks for residual cases (out-of-scope screens absent, currency/timestamp formatting, validation messages, file extension evidence rejection if exposed, audit append-only routes).
   - Record per-suite results, defects, retests and final verdict in `aidlc-docs/modules/crm/operations/blackbox-test-execution-report.md`.
   - Update `aidlc-docs/aidlc-state.md`, `aidlc-docs/audit.md`, `aidlc-docs/modules/crm/audit.md` and `implementation-log.md`; do not modify the gitignored local credentials or the user-supplied source plan.

## 6. Suite Execution Matrix

| Suite | Automated coverage plan | Targeted / exploratory checks | Exit evidence |
|---|---|---|---|
| 00 UI & formatting | Angular `crm.spec.ts` (status helpers, lakh/Dhaka, modal labels), `navigation-ui.spec.ts`, `ui-parity.spec.ts`; Playwright `crm-flows.spec.ts` bilingual + modal + status | Confirm no manual `Won`/generic status dropdown, ID labels, error alert rendering; inspect live bundle headings | Web unit count/coverage, E2E pass, screenshots/live output |
| 01 Reference & settings | `CrmReferenceSettingsApiTests` including new `CustomerStatus_WhenToggled...`; Angular customers/products/price-lists/salespeople/settings tests; Playwright customer modal flow | Verify inactive customer is excluded from New Deal picker (Angular `activeCustomers()` assertion + code/API), inactive salesperson excluded from reassignment, Bangla customer/product names | API 3/3 class tests, Angular pass, E2E pass |
| 02 Deals | `CrmQuotationLifecycleApiTests` deal creation/ownership/reassign, `CrmAcceptanceExpiryApiTests`, Angular deals/detail tests, Playwright deals list/detail | Verify zero manual Won action; confirm stage/customer filters and pagination in UI | API + Angular + E2E pass |
| 03 Quotations | Lifecycle + PDF API tests (snapshots, totals, refresh), Angular quotation workspace tests, Playwright deep-link workspace | Confirm no editable price field in UI, no client-total trust, removed-product warning path via API test assertions | API + Angular + E2E pass |
| 04 Lifecycle | Lifecycle API test (sent immutability, versioning, discard/withdraw/reject), Angular workspace tests, Playwright deal overview version cards/audit | Confirm UI hides editing on Sent and shows version status/action buttons | API + Angular + E2E pass |
| 05 Approvals | Lifecycle API test (threshold boundary, hash binding, invalidation, SoD, reject comment, idempotent approval), Angular approvals/workspace tests, Playwright approvals queue | Confirm self-approval refusal and stale-hash tests in API assertions | API + Angular + E2E pass |
| 06 Expiry | `CrmAcceptanceExpiryApiTests` (synchronous expiry, boundary, job idempotency, expiring-soon ownership), Angular expiry/status tests | Confirm job doesn’t alter non-Sent states and tenant isolation via API assertions | API + Angular pass |
| 07 Acceptance | `CrmAcceptanceExpiryApiTests` (atomic win, sibling cancellation, rollback injection, concurrent race, idempotent replay, evidence tenant/file), PDF/Demo API tests | Confirm disallowed evidence extension and unauthorized evidence download where endpoint exists; document residual | API pass + report evidence |
| 08 Lost | `CrmQuotationLifecycleApiTests` lost flow/reassign, unit lost-reason validation, Angular deal-detail tests | Confirm all five reason options localized in UI and no reopen on Lost deal | API + Angular pass |
| 09 Dashboard | `CrmDemoPdfApiTests` exact Acme seed/dashboard, unit Dhaka month boundary, Angular dashboard tests, Playwright exact metrics/drill-down | Confirm empty-month zero handling and future/invalid month API validation | API + Angular + E2E pass |
| 10 PDF | `CrmDemoPdfApiTests` (DRAFT watermark, regeneration, snapshots, hash, queued notice), Angular PDF download mock, live/API PDF checks | Verify Bangla PDF font/content and unauthorized/cross-tenant 404 via API/live checks | API pass + live check |
| 11 Notifications | `CrmDemoPdfApiTests`, `CrmAcceptanceExpiryApiTests` and bulk tests verify queued email/notice dedupe; platform email queue suites verify dispatcher/retry | Confirm no inline SMTP architecture violation and no cross-owner/tenant notifications | API pass + architecture pass |
| 12 Audit | Lifecycle/acceptance API assertions (actor/time/before-after/correlation ID/append-only access), architecture audit tests, Angular audit component test, Playwright Audit Trail | Read route rejection and append-only protection recorded from API test assertions | API + Angular + architecture pass |
| 13 Security & isolation | Lifecycle/acceptance/reference API tests (`404` ownership, `403` roles, `401` anonymous, cross-tenant IDs/evidence, tenant header), architecture RLS test; E2E guarded route/mobile checks | Confirm no invoice/payment/stock/discount/tax routes or payload acceptance; XSS/SQL strings handled safely by framework/API validation | API + architecture + E2E pass |

## 7. New Feature Acceptance Checklist (Customer Popup & Status Change)

| Check | Expected Result | Evidence |
|---|---|---|
| Customers page loads without an inline create/edit partial panel | Table spans full content area; form not visible until user opens popup | Angular spec: dialog absent initially; Playwright: `dialog` count 0 |
| `Add Customer` opens accessible popup | `role="dialog"`, `aria-modal="true"`, labelled title, code/name/contact/email/phone/city/address/Active fields, Save/Cancel/Close controls | Angular component test + Playwright dialog assertions |
| Create customer defaults Active and saves all fields | POST payload includes `isActive: true` by default and selected status; success closes popup, reloads list, shows message | Angular spec + API test + Playwright |
| Edit customer opens prefilled popup | Fields prefilled including contact name and current status; updating preserves status toggle | Angular spec + Playwright edit/cancel assertions |
| Status toggle works from row and from popup | `Deactivate` sends PUT with `isActive: false` keeping same code/name/contact fields; badge switches to Inactive; `Activate` restores Active; counts update | Angular spec, API status test, Playwright, live smoke |
| Inactive customer cannot be used on new Deals | API returns `422` naming `customerId`; New Deal customer picker filters to active customers; reactivation allows deal creation | API status test + Angular `activeCustomers()` assertion |
| Non-admin cannot change customer status | `PUT /api/app/crm/admin/customers/{id}` returns `403` for Salesperson | API status test |
| Popup closes cleanly | Cancel, close button, backdrop click and `Escape` close without saving; failed save keeps popup open with error alert | Angular spec + Playwright cancel |
| Bilingual/mobile behavior | New labels exist in `en` and `bn-BD`; modal fits 390×844 without page overflow | Web unit/i18n + Playwright responsive checks + live check |
| Cache and audit | Customer metadata cache invalidated after status change; `crm.customer.update` audit emitted with before/after snapshot | API list read after update test + service audit path |

## 8. Defect Management & Retest Rules

- **Blocking:** tenant leak, auth/role bypass, atomic state corruption, wrong financial total, failed core flow. Stop related tests, fix, rerun full affected layer and live smoke before sign-off.
- **Major:** missing required UI action/screen, wrong business status, validation not enforced, broken bilingual label or inaccessible/mobile-overflowing workflow. Fix and retest with a targeted test added to the automated suite.
- **Minor:** cosmetic/copy/grammar issue without workflow impact. Record with evidence and fix when low risk; if deferred, document acceptance rationale.
- Every automated failure must include command, test name, assertion/stack excerpt (no secrets), reproduction data suffix and retest result. Test-only artifacts such as Playwright traces/screenshots remain ignored local outputs.
- A defect is only closed after the reproducing test passes in the same environment and the report is updated.

## 9. Risks, Assumptions & Constraints

- **Shared local SQL Server:** existing `ErpNet_Test` data is shared across API tests; tests use unique record suffixes and restore mutable CRM settings (`expiringSoonDays = 3`, empty `pdfTermsText`). If cross-test interference is suspected, drop/recreate `ErpNet_Test` before running the full API suite.
- **Live test server capacity:** historical BulkVolume seeding was slow under host memory pressure; live smoke will avoid unnecessary reseeding and use idempotent read checks, with health monitoring before and after.
- **External email transport:** CRM queueing is verified through database outbox/capture provider and platform queue tests; real external SMTP delivery is out of scope for automated CRM testing.
- **Time-based and fault-injection cases:** clock-controlled boundary and mid-transaction rollback assertions live in unit/API tests using deterministic test doubles/real SQL transactions; no production backdoors are introduced.
- **Residual exploratory checks:** if a case requires human visual/a11y judgment or a production-only integration (for example real SMTP), it is marked “Manual/Out-of-scope for automation” with rationale in the execution report rather than claimed as automated pass.

## 10. Deliverables

1. Customer CRUD modal popup and Customer Activate/Deactivate workflow in the Angular CRM Reference → Customers page.
2. Active-only customer/salesperson selectors on Deal creation/reassignment, aligned with backend validation.
3. Automated coverage added at unit, API integration and Playwright layers for the new behavior.
4. This execution plan (tracked in `docs/testing/`).
5. Execution report `aidlc-docs/modules/crm/operations/blackbox-test-execution-report.md` containing commands, pass counts, per-suite coverage/results, live smoke output and residual items.
6. Updated AI-DLC state/audit/implementation log entries.

BMAD agent: Winston
