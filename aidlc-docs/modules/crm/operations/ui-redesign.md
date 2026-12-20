# CRM Workspace UI Modularization and Professional Redesign

**Date:** 2026-12-20
**Trigger:** CRM UI congestion: all features were concentrated in single pages (especially Reference and Deal detail), with a flat sidebar lacking CRM submodule navigation.

## Delivered Structure

- **Nested left sidebar CRM submenu:** expandable `CRM` group in `admin-layout.component.ts` with permission-filtered child links and active state.
- **Focused CRM routes/pages:**
  - `/crm/dashboard` - Director Dashboard (KPI cards, acceptance progress, lost-reason bars, drill-down table)
  - `/crm/deals` - Deals pipeline (filters, status chips, metrics, new-deal panel, paged table)
  - `/crm/quotations` - Dedicated Quotations list (search, status, sort, paging, expiry/status badges)
  - `/crm/deals/:id` - Deal Overview (summary metrics, quotation versions, lifecycle actions, audit link)
  - `/crm/deals/:id/quotations/:quotationId` - Quotation Workspace (line items, price-refresh preview/apply, draft/sent workflow sidebar)
  - `/crm/deals/:id/audit` and `/crm/deals/:id/quotations/:quotationId/audit` - Audit Trail timeline
  - `/crm/approvals` - Pending Approvals decision cards with expandable lines
  - `/crm/reference` - Reference Overview cards
  - `/crm/reference/customers`, `/products`, `/price-lists`, `/salespeople`, `/import`, `/settings` - separate CRUD/settings/import pages instead of one long page.
- **Professional CRM visual language:** global `crm-*` CSS workspaces using theme tokens, hero headers/breadcrumbs, metric cards, status badges, table cards, version cards, form panels, segmented controls, responsive grids and mobile layouts; dense tables become horizontally scrollable inside their cards on small screens instead of squeezing columns.
- **Pagination/filtering:** dedicated quotations list uses existing server-paged `/api/app/crm/quotations`; deals list preserves server paging/filtering.
- **Localization:** all new labels, submenu entries, status/approval/channel/reason values and hints added to `web/src/app/i18n.service.ts` in `bn-BD` and `en`.

## Verification Evidence

- `npm test -- --watch=false --coverage` in `web/`: **43/43 tests passed**; CRM folder line coverage **91.9%** (whole console 32.7% lines).
- `npm run lint`, `npm run format:check`, `npm run build` in `web/`: all passed.
- `npm run lint`, `npm run format:check` in `e2e/`: passed.
- Full fresh-`ErpNet_E2E` Playwright run covers CRM routes, guarded submenu navigation, customer creation, Bangla/English switch, Acme Director dashboard exact 7 / BDT 420,000 / 7 of 18, deep links, quotation workspace, deal overview, audit trail, and responsive/accessibility parity for all Reference sub-pages.
- `navigation-ui.spec.ts` updated for the nested CRM submenu and expand/collapse behavior; `ui-parity.spec.ts` expanded to all CRM reference routes across desktop/tablet/mobile.

## Live Deployment & Verification (2026-12-20)

- Deployed the modular CRM web bundle to the test server (atomic web-only swap with backup; API unchanged and healthy: `/health` and `/health/ready` returned 200).
- Live Playwright smoke against `https://demo.erp.radiowavehub.com` passed **37/37** checks: Director/Sales Director role expands the CRM sidebar group and loads Director Dashboard (exact Dec-2026 BDT 4,20,000 / 7 of 18 metrics), Deals, Deal Overview version cards, Quotation Workspace, Audit Trail, Quotations and Pending Approvals; CRM Admin role loads Reference Overview, Customers, Products, Price Lists, Salespeople, Import & Demo Data and CRM Settings; Bangla/English switching works; mobile drawer navigation opens, navigates and closes with zero horizontal overflow.
- Pre-existing live accounts still log a non-blocking 403 for `/api/app/localization/resources?module=Core` (Core permission provisioning issue unrelated to this UI refactor); the console falls back to bundled translations and all live checks passed.

## Customer CRUD Popup & Status Toggle (2026-12-20)

- Replaced the Customers inline partial form with an accessible modal popup (`role="dialog"`, `aria-modal="true"`, labelled heading, Cancel/Close/Escape/backdrop dismissal) supporting Code, Name, Contact Name, Email, Phone, City, Address and Active status; `Add Customer` opens create mode and row `Edit` opens prefilled edit mode.
- Added row `Deactivate`/`Activate` actions and Active checkbox with bilingual labels (`bn-BD`/`en`), preserving customer fields in the PUT body and updating badge/metrics after reload.
- Filtered Deal creation and reassignment pickers to active customers/salespeople, aligned with backend `422` validation for inactive customer/owner references.
- Added Angular modal/status assertions (`crm.spec.ts`, CRM folder line coverage 92.1%, customer component 98.3%), new real-SQL API fact `CustomerStatus_WhenToggled_InvalidatesCacheAuditsAndBlocksInactiveDealReference` (API 149/149), and Playwright modal create/deactivate/edit-cancel/reactivate coverage (fresh-DB E2E 18/18).
- Deployed updated web bundle (`main-PASSN6HC.js`, `styles-ZMEXVF3L.css`) with atomic backup; live checks passed 37/37 general UI, 13/13 customer popup/status flow, 24/24 read-only API and 13/13 exploratory UI; temporary live customer deleted. Full 216-case execution evidence in `aidlc-docs/modules/crm/operations/blackbox-test-execution-report.md`.

BMAD agent: Amelia
