# ERP Core Platform (`ERP_net_23`) — ABP Framework Black-Box Feature Test Plan

> **Architecture Baseline:** Migrated to **ABP Framework 10.7.1** with routed Platform Admin Console (`PlatformLayoutComponent` across `/platform/*`), routed Tenant Admin Console (`AdminLayoutComponent` across `/dashboard` + 19 sections), shared `PagerComponent` server-side paging on primary lists, **6-preset UI Theme system** (`ThemeService` / `UI:Theme`), **OpenIddict Server Middleware Pipeline** (`OpenIddictServerPipeline` honoring `ForwardedHeaders`), `/api/abp/*` compatibility endpoints, and `Erp.DbMigrator`.  
> **Target Environment:** `https://erp.radiowavehub.com` (or local `http://localhost:4200`)  
> **Updated Through Commit:** `c74c57d` (includes `d23bae4` routed platform/paging, `5ffa7c8`/`7b22c42` OpenIddict server pipeline & forwarded proto, `c2430e4` legacy fallback removal, and `d18dff4`/`c74c57d` Platform Admin UI enhancements).  
> **Source Baselines:**
> - [ERP_Core_Platform_Foundation_Knowledge.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md)
> - [ERP_Core_Platform_Requirement_Amendments.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md) (`AMD-01`–`AMD-05`)
> - [ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/architecture/ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md)
> - [prd.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/inception/requirements/prd.md) (`F-01`–`F-26`, `J-01`–`J-09`)
> - [qa-checkpoints.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/inception/requirements/qa-checkpoints.md) (`QA-001`–`QA-054`)
> - Live source (`src/Erp.Api/*`, `src/Modules/*`, `web/src/app/*`, `e2e/tests/*`)

---

## 1. Test Environment, Accounts & Verified Current System State

### 1.1 Environment & Account Matrix

| Item | Value / Placeholder | Notes |
|---|---|---|
| Base URL | `https://erp.radiowavehub.com` (or `http://localhost:4200`) | HTTPS target behind reverse proxy (`X-Forwarded-Proto`) |
| ABP App API Base | `/api/app/*` | Minimal APIs mapped as ABP remote services & proxies |
| ABP Metadata Endpoints | `/api/abp/application-configuration`, `/api/abp/application-localization`, `/api/abp/api-definition` | Consumed by `@abp/ng.core` & proxy generator |
| OpenIddict Server Endpoints | `/.well-known/openid-configuration`, `/connect/token`, `/connect/revocation`, `/connect/userinfo`, `/connect/logout`, `/connect/memberships`, `/connect/session/tenant`, `/connect/mfa/*`, `/connect/recovery/*`, `/connect/sessions` | Powered by `OpenIddict.Server.AspNetCore` + `AuthService` |
| Operational Probes | `/health`, `/health/ready`, `/metrics`, `/openapi/v1.json` | DB, dispatcher heartbeat, cache & API counters |
| Tenant Admin Account | `demo@erp.local` / `<TENANT_ADMIN_PASSWORD>` | Retrieve password from QA vault / test run brief (never commit secrets) |
| Platform Admin Account | `admin@radiowavehub.com` / `<PLATFORM_ADMIN_PASSWORD>` (or `admin@erp.local`) | Retrieve password from QA vault / test run brief (never commit secrets) |
| Supported Locales | `bn-BD` (Bangla), `en` (English) | Default tenant jurisdiction: `BD`, `BDT`, `Asia/Dhaka` |
| UI Theme Presets | `warm` (default), `indigo`, `ocean`, `crimson`, `mustard`, `teal` | Managed in `/platform/configuration`, stored in `UI:Theme` |
| Viewports & Browsers | Chromium, Firefox, Edge (`1440×900`, `1280×800`, `768×1024`, `390×844`) | Desktop left sidebar + mobile slide-out drawer |

### 1.2 Current Implementation Status & Known Defect Hotspots (Through Commit `c74c57d`)

#### What Was Fixed / Added Recently
- **Routed Platform Admin Console (`PlatformLayoutComponent` + `#platform-sidebar`):** Split into 8 dedicated Angular routes (`/platform`, `/platform/tenants`, `/platform/plans`, `/platform/configuration`, `/platform/support`, `/platform/monitoring`, `/platform/audit`, `/platform/modules`), with modal dialogs, color status badges, and mobile drawer support.
- **Platform Admin Enhancements (`d18dff4`):**
  - `/platform/tenants`: `userCount / maxUsers`, Register/Provision/Add Domain modals, **View Users** modal (with usage KPIs, domains, paged tenant users, MFA status).
  - `/platform/plans`: DB-backed **Plans CRUD** (Create, Edit, Activate/Deactivate; no delete; inactive plans block provisioning with `409 Plan is inactive` while existing tenants keep their plan).
  - `/platform/configuration`: `GET /api/app/config/platform-values` editable table with per-row **Save**, **Save all changes**, `.modified-row` highlighting, and **6-preset UI Theme Picker** (`UI:Theme`).
  - `/platform/monitoring`: **7 KPI cards** + **4 live SVG charts** (10s auto-refresh) + collapsible raw JSON diagnostics.
  - `/platform/modules`: Server-side paged table with **Global Enable / Disable** (`global-enable`/`global-disable`), overriding per-tenant enablement.
- **Server-Side Paging (`PagerComponent` + `PagingQuery`):** Added `page` / `pageSize` -> `{ items, page, pageSize, totalCount }` to **7 list views**:
  1. `GET /api/app/platform/tenants` (`+ search`, `status`)
  2. `GET /api/app/platform/tenants/{id}/users` (`+ search`, modal Prev/Next)
  3. `GET /api/app/platform/audit` (`/platform/audit`)
  4. `GET /api/app/modules` (`/platform/modules` only — **not** tenant `/modules`!)
  5. `GET /api/app/users` (`/users`)
  6. `GET /api/app/email-queue` (`/email-queue`)
  7. `GET /api/app/audit` (`/audit`)
- **OpenIddict Pipeline & Security Headers (`5ffa7c8`, `7b22c42`, `29f0284`, `c2430e4`):** Wired `OpenIddict.Server` handlers with forwarded-proto support, `nginx.conf` security headers, and removed legacy fallback config keys.

#### Remaining Gaps & Defect Risks That Must Be Tested
1. **Remaining Unpaged Tables & Pager Limitations (High Priority):**
   - **Backend & Tenant UI STILL Unpaged (~26 endpoints/tables):** `/platform/plans`, `/config/platform-values`, `/org/units`, `/org/positions`, `/roles`, `/roles/assignments`, `/approval-limits`, `/delegations`, `/config/definitions`, `/secrets`, `/email/providers`, `/email-queue/suppressions`, `/communications/templates`, `/localization/resources`, `/legal/rule-sets`, `/legal/calendars`, `/legal/templates`, `/workflow/definitions`, `/workflow/instances`, `/documents`, `/numbering/sequences`, `/jobs`, `/api-clients`, `/webhook-subscriptions`, `/entitlements`, `/support-access/grants`, `/notifications`, tenant `/modules` (calls `getModules()` with no page params), `/connect/sessions`, `/retention-policies`.
   - **Pager UX gaps:** `PagerComponent` hardcodes `pageSize = 20` on Tenant views with **no page-size selector** (`Pagination:DefaultPageSize` not applied to UI pagers), no server-side column sorting, and `PlatformTenantsComponent` modal Users hardcodes `20` and tenant Provision/Add-Domain dropdowns only show the current page of 20 tenants!
2. **ABP Policy Bridge Gap ([EndpointsAbp.cs](file:///c:/00_WorkingDir/LnD/ERP_net_23/src/Erp.Api/EndpointsAbp.cs)):** `/api/abp/application-configuration` still returns empty `auth.grantedPolicies = {}`, `currentUser.roles = []`, and `currentTenant.name = null` — unauthorized Tenant Admin sidebar items still show and trigger `403` banners when clicked.
3. **Remaining Admin UI Functional Gaps (`AdminSectionComponent` & `PlatformSupportComponent`):**
   - **Users (`/users`):** Missing pending Invitations list & Resend button, confirmation modal/custom reason on Suspend/Disable/Reactivate/Terminate, `orgUnitId` picker on Invite.
   - **Organization (`/organization`):** Units table lacks Delete button & renders raw `parentId` GUID; Transfer lacks `positionId`; zero UI to view assignment history (`asOf` date lookup) or Reporting Lines table.
   - **Roles (`/roles`):** Assignments/Limits tables display raw GUIDs; Permissions catalog not selectable (CSV text input); `delegations` array fetched in `load()` but **never rendered in template**; ABAC Data Access Policies have zero UI.
   - **Config & Secrets (`/configuration`):** Missing `/config/resolve` lookup, `/config/history` viewer, Config Definitions create UI, and `LastRotatedAtUtc`/`IsRevoked` columns on Secrets.
   - **Email Queue (`/email-queue`):** Missing status filter dropdown, queue detail preview (`/email-queue/{id}`), Delivery Attempts history (`/attempts`), Email Providers table, and Suppressions table.
   - **Localization (`/localization`):** Resources table **omits the `Text` column**; missing module/locale filters, `/localization/resolve` tester, and `/localization/pdf` UI.
   - **Bangladesh Legal (`/legal`):** Missing UI for Rule Versions (`POST /rule-sets/{id}/versions`), Approve/Retire (`LegalReviewReference`), Approve Calendar, Statutory Templates CRUD/Approve/Render, Tenant Policy Minimum Validation, `asOf` resolution, and Legal Sign-offs.
   - **Workflows, Documents, Jobs, Integrations, Bulk, Audit, Support & Search:** Missing Workflow Resubmit button, transitions viewer & custom reject reason; Document `legalHold` status column, `relatedResourceType`/`Id`, version history & trailing-slash/blob proxy verification; Jobs execution history; Webhooks SecretRef/trigger/delivery history; **Global Search (`/search`) has zero UI**; Bulk Import batch list, polling, error CSV download, cancel & `organization-units` template button missing; Retention cleanup button & Tenant Legal Document Checklist missing; **`/platform/support` lacks a Support Grants table and Assume Grant UI**.

---

## 2. Feature Coverage & Traceability Matrix

| Suite | Feature / Amendment IDs | Area Covered | Test Case IDs | Count |
|---|---|---|---|---|
| 00 | `F-17`, `F-18` | ABP Init, `#erp-sidebar` (20 links) & `#platform-sidebar` (8 routes), Mobile Drawer, Themes, Bilingual UI | `TC-UI-001` – `TC-UI-022` | 22 |
| 01 | `F-03`, `F-17` | OpenIddict Server Pipeline (`/connect/*`, Forwarded Proto), Lockout, 2-Step MFA UI, Recovery, Invites, Sessions | `TC-AUTH-001` – `TC-AUTH-022` | 22 |
| 02 | `F-15`, `F-17`, `F-26` | **Server-Side Table Pagination, Search, Sorting & Pager Gaps (7 Paged Views vs ~26 Remaining Unpaged Views)** | `TC-PAGE-001` – `TC-PAGE-024` | 24 |
| 03 | `F-01`, `F-02`, `F-16` | Routed Platform Console (`/platform/*`), Tenants Modals/Users, Plans CRUD, Global Config Table, Theme, Charts, Global Modules | `TC-PLAT-001` – `TC-PLAT-024` | 24 |
| 04 | `F-01`, `F-02`, `J-02`, `J-09` | Multi-Tenant Isolation, Header Switcher, RLS, Support Access Grants | `TC-ISO-001` – `TC-ISO-012` | 12 |
| 05 | `F-04` | Users Table (Paged), Invitations CRUD/Resend Gap, Employee-ID Invite, User Lifecycle, Preferences | `TC-USR-001` – `TC-USR-016` | 16 |
| 06 | `F-05`, `J-04` | Org Units, Delete Unit, Positions, Effective-Dated Transfers, History & Reporting UI Gaps | `TC-ORG-001` – `TC-ORG-016` | 16 |
| 07 | `F-06` | RBAC, Permissions Catalog Gap, 9 Data Scopes, ABAC, Approval Limits, Delegations, SoD | `TC-AUTHZ-001` – `TC-AUTHZ-016` | 16 |
| 08 | `F-07` | 5-Level Scoped Config, Resolve/History Gaps, Mandatory Min, Secret References & Rotation | `TC-CFG-001` – `TC-CFG-014` | 14 |
| 09 | `F-08`, `F-09`, `F-10`, `AMD-03` | Queued Email Outbox (Paged), ABP 60s Background Worker Dispatcher, Attempts, Retries, Templates | `TC-MAIL-001` – `TC-MAIL-022` | 22 |
| 10 | `F-18`, `AMD-02`, `J-08` | Bangla (`bn-BD`) / English (`en`), ABP Localization Catalog, BST/BDT, Bangla PDF/Export | `TC-LOC-001` – `TC-LOC-016` | 16 |
| 11 | `F-19`, `AMD-01`, `J-06` | Bangladesh Jurisdiction, Labour Law Rule Packs/Versions/Approval, Calendars, Statutory Docs | `TC-LGL-001` – `TC-LGL-018` | 18 |
| 12 | `F-12`, `F-23` | Hash-Chained Audit (`ErpAbpAuditStore`, Paged), Verify, Retention Cleanup, Legal Hold, Exports | `TC-AUD-001` – `TC-AUD-010` | 10 |
| 13 | `F-11` | Workflow Definitions, Simulation, Submit, Approve/Reject/Resubmit/Cancel, Limits | `TC-WF-001` – `TC-WF-012` | 12 |
| 14 | `F-13`, `F-14`, `F-15` | Documents (`FormData`/Blob), Versions, Legal Hold, Number Sequences, Scheduled Jobs | `TC-OPS-001` – `TC-OPS-018` | 18 |
| 15 | `F-15`, `F-16`, `F-26` | API Clients, Webhooks, Entitlements, Global Search, Notifications, Rate Limiting | `TC-INT-001` – `TC-INT-018` | 18 |
| 16 | `F-21`, `F-22`, `J-07` | Bulk Import/Export (`CSV`/`XLSX`), Dry Run, Batch Polling/Cancel/Errors, Module Registry (Tenant vs Global) | `TC-BULK-001` – `TC-BULK-016` | 16 |
| 17 | `F-20`, `F-25`, `AMD-04` | Tenant-Safe Caching, `/health`/`/metrics`, Security Headers, CORS, Performance SLA | `TC-SYS-001` – `TC-SYS-016` | 16 |
| **Total** | **`F-01`–`F-26`, `AMD-01`–`AMD-05`** | **Full ABP Platform, Routed Consoles, Pagination, UI & API Black-Box Coverage** | — | **312** |

> *Note on `F-24` (`AMD-05` — Independent Document Verification Governance):* `F-24` governs pre-gate `agy` verification evidence and `AGY-xxx` issue logs in `aidlc-docs/reviews/agy/` rather than runtime web/API behavior.

---

## 3. Detailed Black-Box Test Cases

### Suite 00: ABP Bootstrap, Left-Side Navigation (`#erp-sidebar` & `#platform-sidebar`), Themes & Bilingual UI (`F-17`, `F-18`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-UI-001` | ABP Angular core bootstrap on initial load | Clean unauthenticated browser, DevTools Network open | 1. Open `/` (`https://erp.radiowavehub.com`).<br>2. Observe `/api/abp/*` requests & redirect. | `GET /api/abp/application-configuration` and `GET /api/abp/application-localization` return `200`; redirects to `/login`; zero console errors. |
| `TC-UI-002` | Login page loads remote UI theme (`GET /api/app/ui/theme`) & auth links | Unauthenticated | 1. Open `/login`.<br>2. Inspect `html[data-theme]` & form links. | Displays Identifier (`type="text"`), Password, Sign-in button, language toggle (`বাংলা`/`English`), `Forgot password` (`/recovery`), `Accept invitation` (`/invitations/accept`), and active theme palette. |
| `TC-UI-003` | Tenant Admin left-side menu renders 20 links & hides Platform | Logged in as `demo@erp.local` at `1440×900` | 1. Inspect `#erp-sidebar .erp-nav a`. | Exactly 20 tenant links visible (`Dashboard` .. `Security & MFA`); `Platform` link absent (`count == 0`); zero horizontal overflow. |
| `TC-UI-004` | Active left-menu state & route transitions across all 20 tenant routes | Logged in as `demo@erp.local` | 1. Click each of the 20 `#erp-sidebar` links sequentially. | Each click routes cleanly (`/dashboard`, `/users` .. `/security`), updates `h1`, marks only clicked link `.active`, and loads data via `/api/app/*`. |
| `TC-UI-005` | Platform Admin lands on `/platform` & tenant routes redirect back | `admin@radiowavehub.com` (no tenant context) | 1. Sign in.<br>2. Attempt direct URL navigation to `/users` and `/dashboard`. | Lands on `/platform`; direct navigation to `/users` or `/dashboard` redirects cleanly back to `/platform` without firing failing tenant calls. |
| `TC-UI-006` | Platform Admin left-side menu (`#platform-sidebar`) renders all 8 routed links | Logged in on `/platform` at `1440×900` | 1. Inspect `#platform-sidebar .erp-nav a`.<br>2. Click each of the 8 links sequentially. | All 8 links visible (`Platform Dashboard`, `Tenants / Onboarding`, `Plans & Entitlements`, `Global Config`, `Support Access Grants`, `Infrastructure Monitoring`, `Platform Audit`, `Modules`); clicking each navigates to `/platform/*` sub-route and marks active link `.active`. (`Back to tenant console` appears only when `api.tenantId()` is set.) |
| `TC-UI-007` | ABP `grantedPolicies` & permission-based UI visibility check | User with limited `Employee` role (`users.read` only) | 1. Sign in as limited user.<br>2. Inspect `/api/abp/application-configuration` (`auth.grantedPolicies`) and sidebar. | Currently `grantedPolicies` is `{}` and all 20 links remain visible (returning `403` errors on restricted pages); verify whether `grantedPolicies` accurately hides unauthorized controls. |
| `TC-UI-008` | Mobile Tenant drawer open, navigate & auto-close (`390×844`) | Mobile viewport, logged in as `demo@erp.local` | 1. Verify `#erp-sidebar` off-canvas (`x < 0`) and `.erp-menu-toggle` visible.<br>2. Click toggle, then click `Users & Invitations`. | Drawer opens (`x >= 0`), navigates to `/users`, auto-closes (`x < 0`), `scrollWidth <= innerWidth + 1`. |
| `TC-UI-009` | Mobile Platform drawer open, navigate & auto-close (`390×844`) | Mobile viewport, logged in on `/platform` | 1. Open `#platform-sidebar` via `.erp-menu-toggle` (`aria-expanded="true"`).<br>2. Click `Tenants / Onboarding`. | Navigates to `/platform/tenants`, auto-closes (`aria-expanded="false"`), zero horizontal overflow. |
| `TC-UI-010` | Mobile backdrop & close (`×`) button close sidebar | Mobile viewport, drawer open | 1. Click `.erp-sidebar-close`.<br>2. Reopen and click `.erp-sidebar-backdrop`. | Both close drawer cleanly without accidental clicks underneath. |
| `TC-UI-011` | Tablet responsive layout (`768×1024`) across Tenant & Platform tables | Tablet viewport on `/users`, `/platform/tenants`, `/platform/plans`, `/platform/configuration` | 1. Inspect `.table-wrap` tables at `768px`. | Tables scroll horizontally inside `.table-wrap` cleanly without overflowing the viewport (`scrollWidth <= innerWidth`). |
| `TC-UI-012` | Bilingual switch persists across reload (`bn-BD` ↔ `en`) on both consoles | Logged in on `/dashboard` & `/platform` | 1. Toggle `বাংলা`, reload page, inspect `/users`, `/legal`, `/platform/tenants`.<br>2. Toggle `English`, reload page. | All sidebar labels, headings, and errors translate and persist across reloads. |
| `TC-UI-013` | Left-side menu Bangla label completeness (zero raw `nav.*` keys) | Switched to `bn-BD` on both consoles | 1. Inspect all 20 `#erp-sidebar` links and 8 `#platform-sidebar` links in Bangla. | Zero raw translation keys (`nav.*`, `common.*`) exposed anywhere in visible text. |
| `TC-UI-014` | Tenant switcher dropdown in header for multi-tenant user | User with memberships in `DEMO` and `DEMO2` | 1. Open `#tenant-switcher` in top bar.<br>2. Switch from `DEMO` to `DEMO2`. | Calls `/connect/session/tenant`, reloads UI showing `DEMO2` context exclusively. |
| `TC-UI-015` | Header `Refresh` & `Sign out` on both Tenant & Platform consoles | Logged in on `/dashboard` & `/platform/tenants` | 1. Click `Refresh` in header.<br>2. Click `Sign out`. | `Refresh` reloads current route/data; `Sign out` calls `/connect/logout`, clears `localStorage`, redirects to `/login`. |
| `TC-UI-016` | Global UI Theme synchronization across sessions & users | Platform Admin changes theme to `indigo` on `/platform/configuration` | 1. Select `Indigo` theme as Platform Admin.<br>2. Sign in on a fresh incognito browser as `demo@erp.local`. | Incognito session fetches `/api/app/ui/theme`, sets `data-theme="indigo"`, and renders Indigo palette. |
| `TC-UI-017` | Direct deep-link to any `/platform/*` sub-route denied for Tenant Admin | Logged in as `demo@erp.local` | 1. Visit `/platform`, `/platform/tenants`, `/platform/plans`, `/platform/configuration`, `/platform/monitoring`. | `platformGuard` blocks every `/platform*` route and redirects to `/dashboard`. |
| `TC-UI-018` | Unauthenticated direct URL access redirects to `/login` | Cleared `localStorage` | 1. Visit `/users`, `/platform/tenants`, `/platform/plans`. | Redirects to `/login`. |
| `TC-UI-019` | `401` interceptor auto-logout on revoked session | Active session | 1. Revoke session in `/security` (or Tab 2).<br>2. Click Refresh / trigger any ABP proxy call. | Intercepts `401`, clears tokens, redirects to `/login`. |
| `TC-UI-020` | Accessible controls & landmark audit (buttons, links, labels) | Desktop, tablet, mobile across pages | 1. Inspect visible buttons, links, form inputs, `<header>`, `<nav>`, `<main>`, `<section role="dialog">`. | Zero unlabeled visible inputs, zero empty buttons/links, proper ARIA landmarks and modal `aria-modal="true"`. |
| `TC-UI-021` | Keyboard navigation & `Escape` / backdrop behavior on Platform modals | `/platform/tenants` & `/platform/plans` | 1. Open Register/Provision/Users/Plan modal.<br>2. Tab inside dialog, click backdrop or Close `×`. | Backdrop & Close `×` dismiss modal cleanly without modifying data. |
| `TC-UI-022` | Admin mutation error recovery & banner reset | Any admin screen | 1. Trigger error alert (`role="alert"`).<br>2. Fix input and resubmit. | Previous error alert clears on submit; success banner (`role="status"`) displays after save. |

---

### Suite 01: OpenIddict Server Pipeline (`/connect/*`), Forwarded Proto, MFA & Sessions (`F-03`, `F-17`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUTH-001` | OpenIddict discovery honors HTTPS `X-Forwarded-Proto` & configured issuer | Deployed behind HTTPS proxy (`https://erp.radiowavehub.com`) | 1. Request `GET /.well-known/openid-configuration`. | Returns `issuer`, `token_endpoint`, `revocation_endpoint`, `userinfo_endpoint` using `https://` scheme (not downgraded `http://`). |
| `TC-AUTH-002` | Password grant through OpenIddict server pipeline (`/connect/token`) | Active `demo@erp.local` | 1. Sign in via UI or `POST /connect/token` (`grant_type=password`, `username`, `password`). | Pipeline issues JWT `access_token`, `refresh_token`, `token_type: Bearer`, `expires_in`, plus compatibility `user` & `tenantId`. |
| `TC-AUTH-003` | Employee ID login via UI & OpenIddict `/connect/token` | User with `employeeId: EMP-100` (no `@`) | 1. Enter `EMP-100` + password into `/login` Identifier field and submit. | Authenticates cleanly (`type="text"` permits non-email identifier). |
| `TC-AUTH-004` | Invalid credentials show localized `bn-BD` / `en` error | `/login` | 1. Submit wrong password in `en`.<br>2. Switch login page to `বাংলা` and submit wrong password. | Returns `400` (`error: invalid_grant`, `code: UNAUTHENTICATED`) with localized `message` (`Authentication is required.` / `প্রমাণীকরণ প্রয়োজন।`). |
| `TC-AUTH-005` | Blank identifier or password validation | `/login` & `/connect/token` | 1. Submit blank fields in UI and empty body to `/connect/token`. | UI prevents submit; API returns `400` (`code: VALIDATION_FAILED`). |
| `TC-AUTH-006` | Account lockout after 5 failed attempts (`423 ACCOUNT_LOCKED`) | Disposable active user | 1. Fail password 5 times.<br>2. Submit **correct** password on 6th attempt. | Attempts 1–4 fail `UNAUTHENTICATED`; 6th attempt returns HTTP `423` (`code: ACCOUNT_LOCKED`); `auth.login.locked` audited. |
| `TC-AUTH-007` | Lockout release after 15 minutes | Locked test user after expiry | 1. Authenticate after `LockoutEndUtc` elapses. | Login succeeds (`200`) and `AccessFailedCount` resets to `0`. |
| `TC-AUTH-008` | Suspended / Disabled / Terminated user login denied | Transitioned user | 1. Attempt login via `/login` or `/connect/token`. | Denied (`invalid_grant` / `FORBIDDEN`); existing JWT immediately fails `401`. |
| `TC-AUTH-009` | Two-step MFA challenge in `LoginComponent` via OpenIddict | Admin user with `MfaEnabled = true` | 1. Enter email & password on `/login`.<br>2. Observe transition to `#mfaCode` step.<br>3. Submit invalid code, then valid TOTP code. | Step 1 returns `mfa_required` / `MFA_REQUIRED`; UI shows MFA prompt; invalid code shows `auth.mfaInvalid`; valid TOTP completes login. |
| `TC-AUTH-010` | MFA `Back` button resets login step | On MFA step of `/login` | 1. Click `Back` (`auth.mfaBack`). | Returns to credential inputs cleanly. |
| `TC-AUTH-011` | Admin MFA enforcement when `MfaEnabled = false` (`403 MFA_REQUIRED`) | `PlatformAdministrator` / `TenantOwner` / `TenantAdministrator` without MFA | 1. Sign in.<br>2. Access `/platform/tenants` or `/users`. | Admin APIs reject with `403 MFA_REQUIRED` until MFA is enrolled & verified on `/security`. |
| `TC-AUTH-012` | MFA enroll & verify UI flow on `/security` | Authenticated user on `/security` | 1. Click `Enroll MFA` (`POST /connect/mfa/enroll`).<br>2. Enter TOTP in `#mfaVerifyCode` and submit (`POST /connect/mfa/verify`). | Displays `secret`, `otpauthUri`, and `recoveryCodes`; verify returns `verified: true` and enables `MfaEnabled`. |
| `TC-AUTH-013` | Login with one-time MFA recovery code & replay refusal | MFA-enabled user | 1. Sign in using recovery code #1.<br>2. Sign out and reuse recovery code #1. | First use succeeds; second use fails (`mfa_required`/`invalid`). |
| `TC-AUTH-014` | OpenIddict `/connect/userinfo` returns authenticated claims | Valid Bearer JWT | 1. `GET /connect/userinfo`. | Returns `sub`, `email`, `name`, `tenant_id`, `membership_id`, `platform_admin`. |
| `TC-AUTH-015` | OpenIddict Refresh Token grant rotation | Valid `refresh_token` | 1. `POST /connect/token` (`grant_type=refresh_token`, `refresh_token`). | Issues rotated `access_token` + new `refresh_token`; invalidates prior refresh token. |
| `TC-AUTH-016` | Refresh token reuse revokes entire session family | Already-rotated `refresh_token` | 1. Replay old `refresh_token` to `/connect/token`.<br>2. Use newer `access_token`. | Reuse rejected; **all** user sessions revoked (`auth.refresh.reuse` audited); active `access_token` returns `401`. |
| `TC-AUTH-017` | OpenIddict revocation (`/connect/revocation`) | Active `refresh_token` | 1. `POST /connect/revocation` (`token=<refreshToken>`).<br>2. Attempt refresh. | Revokes token; subsequent refresh fails. |
| `TC-AUTH-018` | Password recovery (`/recovery`) anti-enumeration | Known & unknown emails | 1. Submit `demo@erp.local`, then `nobody@unknown.test` on `/recovery`. | Identical generic queued message for both; only known user writes `PasswordRecovery` queue row (no inline SMTP). |
| `TC-AUTH-019` | Password recovery confirm UI & password policy validation | Valid recovery token | 1. Test weak password (`12345678`), then strong password (`StrongPass!2026`).<br>2. Replay token. | Weak fails `422`; strong resets password & revokes sessions; replay fails. |
| `TC-AUTH-020` | Invitation Accept UI (`/invitations/accept`) | Pending invitation token | 1. Fill token, displayName, password, `bn-BD`, submit. | Activates membership & redirects to `/login`. |
| `TC-AUTH-021` | Active sessions table & revoke on `/security` | Two concurrent logins | 1. Open `/security` -> revoke other session via `Revoke`. | Other session immediately gets `401` on next request. |
| `TC-AUTH-022` | Unsupported OpenIddict grant type rejected | `POST /connect/token` | 1. Send `grant_type=client_credentials`. | Rejected with HTTP `400` (`unsupported_grant_type`). |

---

### Suite 02: Server-Side Table Pagination, Search, Sorting & Pager Gaps (`F-15`, `F-17`, `F-26`)

> **Updated Baseline:** 7 endpoints/views now implement server-side paging (`page`, `pageSize` -> `items`, `totalCount`); ~26 secondary/tenant tables and endpoints remain unpaged and `PagerComponent` lacks a `pageSize` selector and sorting.

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-PAGE-001` | Platform Tenants (`/platform/tenants`) server-side paging + search | 25+ registered tenants | 1. Open `/platform/tenants` with Network open.<br>2. Verify `GET /api/app/platform/tenants?page=1&pageSize=20`.<br>3. Click `Next` in `<app-pager>`.<br>4. Search by tenant code/name. | Page 1 loads 20 items (`totalCount >= 25`); Page 2 calls `page=2&pageSize=20` loading rows 21–25; search resets to `page=1` and filters server-side. |
| `TC-PAGE-002` | Platform Tenant Users modal server-side paging | Tenant with 25+ users | 1. Click `View users` on `/platform/tenants`.<br>2. Verify `GET /api/app/platform/tenants/{id}/users?page=1&pageSize=20`.<br>3. Click `Next`. | Loads Page 2 of tenant users (`totalCount >= 25`); verify whether `pageSize` can exceed hardcoded `20` in modal Next disable check (`usersPage() * 20 >= usersTotal()`). |
| `TC-PAGE-003` | Platform Tenants Provision/Add-Domain modal dropdown gap with >20 tenants | 25 tenants; target `T25` is on Page 2 | 1. On `/platform/tenants` Page 1, open `Provision tenant` or `Add domain` modal.<br>2. Look for `T25` in the Tenant `<select>`. | `tenants()` only holds current page (20 rows), so `T25` is missing from dropdowns when on Page 1 — verify & log UX defect! |
| `TC-PAGE-004` | Platform Audit (`/platform/audit`) server-side paging past 200 rows | 220+ platform audit events | 1. Open `/platform/audit`.<br>2. Click `Next` through pages.<br>3. Verify `GET /api/app/platform/audit?page=1&pageSize=20`. | Loads 20 rows per page with accurate `totalCount >= 220`; rows beyond 200 are reachable via `page=11+` (old `limit=200` cap fixed). |
| `TC-PAGE-005` | Platform Modules (`/platform/modules`) server-side paging | 21+ registered modules (or `pageSize=5` via API) | 1. Open `/platform/modules`.<br>2. Inspect `GET /api/app/modules/?page=1&pageSize=20`.<br>3. Test `page=2&pageSize=5` via API. | Returns paged `{ items, page, pageSize, totalCount }`; `<app-pager>` navigates cleanly when `totalCount > 20`. |
| `TC-PAGE-006` | Tenant Users (`/users`) server-side paging | 25+ tenant users | 1. Open `/users` -> inspect `GET /api/app/users?page=1&pageSize=20`.<br>2. Click `Next` in `<app-pager>`. | Page 1 shows 20 users, `totalCount >= 25`; Page 2 fetches `page=2&pageSize=20` from server. |
| `TC-PAGE-007` | Tenant Email Queue (`/email-queue`) server-side paging & missing status filter | 25+ queued emails across statuses | 1. Open `/email-queue` -> inspect `GET /api/app/email-queue?page=1&pageSize=20`.<br>2. Click `Next`.<br>3. Look for status filter UI (`Queued`/`Sent`/`DeadLettered`). | Pager moves across pages (`?page=2&pageSize=20`); log UI defect if status filter dropdown (`status` param supported by API) is missing in UI! |
| `TC-PAGE-008` | Tenant Audit (`/audit`) server-side paging past 200 rows | 220+ tenant audit events | 1. Open `/audit` -> inspect `GET /api/app/audit?page=1&pageSize=20`.<br>2. Page past record #200. | `<app-pager>` navigates past 200 (`totalCount >= 220`). |
| `TC-PAGE-009` | **Unpaged Gap Check:** Platform Plans (`/platform/plans`) | 25+ plans | 1. Open `/platform/plans` & inspect `GET /api/app/platform/plans`. | Returns unpaged array with zero `<app-pager>` in UI — confirm & log gap! |
| `TC-PAGE-010` | **Unpaged Gap Check:** Platform Config (`/platform/configuration`) & Tenant Config (`/configuration`) | 25+ config definitions | 1. Open `/platform/configuration` and `/configuration`.<br>2. Inspect `/config/platform-values` and `/config/definitions`. | Both return unpaged arrays with no server-side paging or search. |
| `TC-PAGE-011` | **Unpaged Gap Check:** Tenant Organization Units & Positions (`/organization`) | 25+ org units & positions | 1. Open `/organization` -> inspect `/org/units` & `/org/positions`. | Returns full unpaged arrays without `<app-pager>` or search. |
| `TC-PAGE-012` | **Unpaged Gap Check:** Tenant Roles, Assignments, Approval Limits (`/roles`) | 25+ roles / assignments / limits | 1. Open `/roles` -> inspect `/roles`, `/roles/assignments`, `/approval-limits`. | All return full unpaged arrays without `<app-pager>`. |
| `TC-PAGE-013` | **Unpaged Gap Check:** Email Templates (`/email-queue`) & Localization Resources (`/localization`) | 100+ localization keys & 25+ templates | 1. Open `/email-queue` (templates table) and `/localization`.<br>2. Observe DOM row count on `/localization`. | Dumps all 100+ localization rows into one DOM table without paging or filtering. |
| `TC-PAGE-014` | **Unpaged Gap Check:** Legal Rule Sets, Calendars & Templates (`/legal`) | 25+ rule sets / calendars / templates | 1. Open `/legal` -> inspect Network & tables. | Unpaged arrays without `<app-pager>`. |
| `TC-PAGE-015` | **Unpaged Gap Check:** Workflows (`/workflows`) & Documents (`/documents`) | 25+ workflow instances & documents | 1. Open `/workflows` & `/documents`. | Both definitions/instances and documents return unpaged arrays without `<app-pager>`. |
| `TC-PAGE-016` | **Unpaged Gap Check:** Numbering (`/numbering`) & Scheduled Jobs (`/jobs`) | 25+ sequences & jobs | 1. Open `/numbering` & `/jobs`. | Unpaged arrays without `<app-pager>`. |
| `TC-PAGE-017` | **Unpaged Gap Check:** Integrations (`/integrations`), Entitlements (`/entitlements`), Notifications (`/notifications`), Support (`/support-access`), Sessions (`/security`) | 25+ items each | 1. Open each route and inspect Network payloads & DOM. | All return unpaged arrays without `<app-pager>`. |
| `TC-PAGE-018` | **Unpaged Gap Check:** Tenant Modules (`/modules`) vs Platform Modules (`/platform/modules`) | 21+ modules | 1. Open `/modules` as `demo@erp.local` -> inspect `GET /api/app/modules/`. | Unlike `/platform/modules`, tenant `/modules` calls `getModules()` with **no `page`/`pageSize` params** and renders no `<app-pager>`! |
| `TC-PAGE-019` | `PagerComponent` missing `pageSize` selector & `Pagination:DefaultPageSize` wiring | Tenant `Pagination:DefaultPageSize` set to `10` | 1. Set `Pagination:DefaultPageSize = 10`.<br>2. Open `/users`, `/email-queue`, `/audit`, `/platform/tenants`. | All components hardcode `pageSize = 20` and expose no page-size dropdown (`10/20/50/100`) — verify & log gap! |
| `TC-PAGE-020` | Legacy non-paged callers compatibility (`PagingQuery.WantsPaging`) | Direct API client omitting `page` & `pageSize` | 1. Call `GET /api/app/users` (no query params) vs `GET /api/app/users?page=1&pageSize=10`. | Unparameterized call returns array (compatibility); parameterized call returns `{ items, page, pageSize, totalCount }`. |
| `TC-PAGE-021` | `skipCount` / `maxResultCount` (standard ABP paging query) check | Direct API call with `?skipCount=20&maxResultCount=10` | 1. Send ABP standard `skipCount` & `maxResultCount` to `/api/app/users`, `/platform/tenants`, `/audit`. | Verify whether ABP standard `skipCount`/`maxResultCount` is honored or ignored (currently custom `page`/`pageSize` only!). |
| `TC-PAGE-022` | Boundary page values (`page=0`, `page=-1`, `page=999`, `pageSize=0`, `pageSize=99999`) | Paged endpoints (`/users`, `/platform/tenants`, `/email-queue`, `/audit`, `/modules`) | 1. Send negative, zero, extreme high `pageSize`, and out-of-range `page`. | Clamps safely (`page >= 1`, bounded `pageSize`), never throws `500` or dumps unbounded memory; out-of-range `page` returns empty `items: []` with valid `totalCount`. |
| `TC-PAGE-023` | Server-side column sorting check across pages | Multi-page tenant/user dataset | 1. Inspect table headers for sort controls and test API sorting parameter (`sorting`). | Log gap if no UI/API server-side sorting exists on paged tables. |
| `TC-PAGE-024` | Page state behavior after deleting/filtering sole item on Page 2 | Viewing Page 2 (`1` matching item left on Page 2) | 1. Search/mutate so `totalCount` shrinks below current page start. | UI resets cleanly (no broken empty Page 2 trap with disabled `Next` and blank table). |

---

### Suite 03: Routed Platform Admin Console (`/platform/*`), Plans, Config Table, Themes, Charts & Global Modules (`F-01`, `F-02`, `F-16`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-PLAT-001` | Platform Dashboard (`/platform`) summary KPIs & deep links | Logged in as Platform Admin (MFA active) | 1. Open `/platform`.<br>2. Click `Open` links on Tenants, Modules, Audit, Monitoring cards. | Displays live `tenantCount`, `moduleCount`, `auditCount` (from `page=1, pageSize=1`) and navigates cleanly to each sub-route. |
| `TC-PLAT-002` | Platform Tenants table alignment, badges & user counts (`/platform/tenants`) | Seeded `DEMO` & `DEMO2` | 1. Inspect all columns (`Tenant`, `Status`, `Plan`, `Users / limit`, `Locale / region`, `Created`, `Actions`). | Aligned cells, semantic color badges, `current / maxUsers` counts (`1 / 100`), `BDT` / `Asia/Dhaka` / `bn-BD` displayed accurately. |
| `TC-PLAT-003` | Register tenant modal & dynamic domain suggestion (`/platform/tenants`) | On `/platform/tenants` | 1. Click `Register tenant`.<br>2. Type `Code: ACME`, `Name: Acme BD Ltd.`, optional domain `acme.erp.radiowavehub.com`, submit. | Suggested domain updates dynamically to `acme.erp.radiowavehub.com`; `POST /api/app/tenants` creates `PendingProvisioning` tenant and updates paged table. |
| `TC-PLAT-004` | Reject duplicate tenant code (`409 TENANT_CODE_CONFLICT`) | `ACME` exists | 1. Re-register `ACME`. | Modal/page displays `409 TENANT_CODE_CONFLICT`; no duplicate created. |
| `TC-PLAT-005` | Provision tenant modal blocks inactive plans & enforces BD defaults | `ACME` (`PendingProvisioning`), Inactive plan `LEGACY`, Active plan `Standard` | 1. Open `Provision tenant` modal -> verify `LEGACY` does **not** appear in `activePlans()` dropdown.<br>2. Via API, attempt provisioning `ACME` with `planCode: "LEGACY"`.<br>3. Provision `ACME` with `Standard`, owner email, `Garments`, `bn-BD`. | Inactive plan API attempt fails `409` (`Plan is inactive`); active `Standard` provision succeeds, sets `Active`, `BD`/`BDT`/`Asia/Dhaka`/`bn-BD,en`, and queues owner `Invite` email. |
| `TC-PLAT-006` | Add domain modal & cross-tenant uniqueness (`409 DOMAIN_ALREADY_ASSIGNED`) | `ACME` & `DEMO` | 1. Open `Add domain`, pick `ACME`, add `acme.erp.radiowavehub.com`.<br>2. Attempt adding same domain to `DEMO`. | First succeeds; second returns `409 DOMAIN_ALREADY_ASSIGNED`. |
| `TC-PLAT-007` | View Users modal (`/platform/tenants` -> `View users`) | `DEMO` with users & domain | 1. Click `View users` on `DEMO`. | Displays modal with KPIs (`Plan`, `Current users`, `Max users`, `Status`), Domains text (`demo.erp.local`), user table with `Email`, `Name`, `Employee ID`, `User status`, `Membership`, `MFA` badge, and Previous/Next paging. |
| `TC-PLAT-008` | Tenant Suspend, Reactivate & Retire action buttons + cache/session revocation | `ACME` active with logged-in user | 1. Click `Suspend` -> badge turns `Suspended`, member calls return `403`.<br>2. Click `Reactivate` -> badge turns `Active`.<br>3. Click `Retire` -> badge turns `Retired`. | Action buttons adapt dynamically by status (`Active` shows Suspend/Retire; `Suspended`/`Retired` shows Reactivate); caches invalidated & sessions revoked. |
| `TC-PLAT-009` | Plans CRUD — Create & Edit Plan (`/platform/plans`) | On `/platform/plans` | 1. Click `New plan`, enter `Code: PRO`, `Name: Professional`, `Max users: 500`, `Features JSON`, submit.<br>2. Click `Edit` on `PRO` (`Code` disabled), change `Max users` to `600`, save. | Creates DB-backed plan, lists in table, allows editing `Name`/`MaxUsers`/`FeaturesJson`/`Active`, with **no Delete button**. |
| `TC-PLAT-010` | Deactivate Plan preserves existing tenants & blocks new provisioning | Tenant `ACME` on `PRO` plan | 1. Click `Deactivate` on `PRO`.<br>2. Inspect `ACME` on `/platform/tenants` and `ACME` `/usage`.<br>3. Try provisioning new tenant with `PRO`.<br>4. Click `Activate` on `PRO`. | `PRO` badge turns `Inactive`; `ACME` keeps `PRO` (`MaxUsers` unchanged); new provisioning with `PRO` rejected `409`; Reactivating restores availability. |
| `TC-PLAT-011` | Global Configuration table, `.modified-row` highlight, Save Row & Save All (`/platform/configuration`) | On `/platform/configuration` | 1. Edit `Pagination:DefaultPageSize` -> observe `.modified-row` highlight & `Save` / `Save all changes` enabled.<br>2. Edit a 2nd row -> click `Save all changes`. | Calls `GET /api/app/config/platform-values` & `PUT /api/app/config/values` (`scope: "Platform"`); increments version, clears highlights on save, persists across reload. |
| `TC-PLAT-012` | UI Theme Picker switches & persists across all 6 presets (`/platform/configuration`) | On `/platform/configuration` | 1. Click each swatch (`Warm Amber`, `Indigo`, `Ocean`, `Crimson Slate`, `Mustard Blue`, `Teal Mist`).<br>2. Reload page.<br>3. Verify `GET /api/app/ui/theme` & restore `Warm Amber`. | Immediately updates `documentElement[data-theme]`, persists via `PUT /api/app/platform/ui/theme`, survives reload; invalid theme via API fails `422`. |
| `TC-PLAT-013` | Platform Monitoring KPIs, 4 SVG charts, 10s auto-refresh & collapsible JSON (`/platform/monitoring`) | On `/platform/monitoring` | 1. Inspect 7 KPIs (`Service status: ready`, `Database: Connected`, `Queue depth`, `Dead letters`, `Dispatcher heartbeat`, `API requests`, `Cache hit ratio`).<br>2. Wait >10s and observe sample count increment.<br>3. Expand `Show JSON for diagnostics`. | All 7 KPIs and 4 SVG charts render cleanly; samples increase automatically every 10s; raw JSON expands inside `<details>` without secrets. |
| `TC-PLAT-014` | Platform Modules Global Enable / Disable overrides Tenant Enablement (`/platform/modules` + `/modules`) | Module `core.documents` enabled for `DEMO` | 1. On `/platform/modules`, click `Disable globally` on `core.documents`.<br>2. As `DEMO` admin on `/modules` or `/documents`, check `GET /api/app/modules/core.documents/enabled` & try `/api/app/documents`.<br>3. Re-enable globally on `/platform/modules`. | Global disable immediately sets `enabled: false` for `DEMO` (even though `DEMO` had enabled it) and blocks module operations; re-enabling globally restores. |
| `TC-PLAT-015` | Platform Support page (`/platform/support`) request grant & missing list/assume gap | On `/platform/support` | 1. Submit `Request support grant` with Tenant ID, Engineer ID, Purpose, Scope.<br>2. Look for existing grants list table & `Assume` UI button. | Request succeeds (`200`); log UI gap that `/platform/support` still has no grants list table or Assume action in UI! |
| `TC-PLAT-016` | Platform Audit (`/platform/audit`) displays global/platform audit events paged | On `/platform/audit` | 1. Register/edit a plan or toggle global module.<br>2. Refresh `/platform/audit`. | Shows new `plan.*` / `module.*` / `tenant.*` audit events in order. |
| `TC-PLAT-017` | Tenant Legal Document Requirements (`/tenants/current/legal-document-requirements`) | Tenant Admin | 1. `GET`, `POST`, `PUT`, `DELETE` via API.<br>2. Check Tenant UI for checklist editor. | Configurable per tenant/category in API; log UI gap if no screen exposes this checklist. |
| `TC-PLAT-018` | Platform Admin blocked from Tenant endpoints when no tenant selected | `admin@radiowavehub.com` with `tenantId=null` | 1. Call `GET /api/app/users` or `/api/app/org/units`. | Returns `403 TENANT_CONTEXT_REQUIRED` / `TENANT_MISMATCH`. |
| `TC-PLAT-019` | Tenant Admin blocked from ALL new Platform APIs (`/platform/plans`, `/config/platform-values`, `/platform/ui/theme`, `/modules/*/global-*`, `/platform/tenants/*/users`) | `demo@erp.local` | 1. Attempt GET/POST/PUT on each new platform-only endpoint. | Every request returns `403 PLATFORM_ACCESS_REQUIRED`. |
| `TC-PLAT-020` | Unauthenticated user blocked from `/api/app/ui/theme` vs login fallback | Cleared token | 1. `GET /api/app/ui/theme` without Bearer token. | Returns `401`; UI gracefully falls back to `localStorage['erp.theme']` or `'warm'`. |
| `TC-PLAT-021` | Platform Plans validation errors (`maxUsers <= 0`, blank code, duplicate code, invalid JSON) | On `/platform/plans` | 1. Submit `maxUsers: 0`, duplicate `code`, or malformed `featuresJson`. | Returns `422` / `409` with localized alert; table intact. |
| `TC-PLAT-022` | Platform Configuration mandatory validation (`DispatchIntervalSeconds` invalid non-integer) | On `/platform/configuration` | 1. Enter `abc` into `Communication:EmailQueue:DispatchIntervalSeconds` and click `Save`. | Validation error displayed; previous value preserved. |
| `TC-PLAT-023` | `PlatformComponent` count cards (`tenantCount`, `moduleCount`, `auditCount`) accuracy | Add 1 tenant & 1 audit event | 1. Refresh `/platform` dashboard.<br>2. Compare card counts to `<app-pager>` `totalCount` on sub-pages. | Card totals match sub-page `totalCount` accurately (`page=1, pageSize=1` returns accurate `totalCount`). |
| `TC-PLAT-024` | Platform shared `selectedTenantId` state check across modals | Page with `DEMO` and `ACME` | 1. Open `Provision tenant`, pick `ACME`, cancel.<br>2. Open `Add domain`. | Verify user explicitly sees and picks target tenant without silent stale target errors (`409` when `DEMO` already Active). |

---

### Suite 04: Multi-Tenant Isolation & Support Access Governance (`F-01`, `F-02`, `J-02`, `J-09`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-ISO-001` | Multi-tenant user session switching (`/connect/memberships` & `/connect/session/tenant`) | User in `DEMO` and `DEMO2` | 1. List `/connect/memberships`.<br>2. Switch via `#tenant-switcher` or `/connect/session/tenant`. | Token re-issued scoped solely to selected tenant; zero cross-tenant bleed. |
| `TC-ISO-002` | Spoofed `X-Tenant-Id` header rejected (`403 TENANT_MISMATCH`) | Authenticated in `DEMO` | 1. Send `GET /api/app/users` with `X-Tenant-Id: <DEMO2_Id>`. | Server rejects with `403 TENANT_MISMATCH`. |
| `TC-ISO-003` | Cross-tenant read by foreign GUID returns `404` (no existence leak) | `DEMO` Document, EmailQueue, Workflow, Secret IDs | 1. As `DEMO2`, `GET` `DEMO`'s IDs. | Returns `404 NOT_FOUND` (EF filter + SQL Server RLS). |
| `TC-ISO-004` | Cross-tenant write/delete by foreign GUID fails | `DEMO` IDs | 1. As `DEMO2`, attempt `POST /suspend`, `POST /cancel`, `DELETE`, `POST /approve` on `DEMO` IDs. | Rejected (`404`/`403`); `DEMO` unchanged. |
| `TC-ISO-005` | Support Access Grant UI approve & revoke (`/support-access`) | Pending grant for `DEMO` | 1. Open `/support-access` as `demo@erp.local`.<br>2. Click `Approve` -> then `Revoke`. | Status transitions `Pending -> Active -> Revoked`; audited in `/audit`. |
| `TC-ISO-006` | Assigned Support Engineer assumes grant (`15-min` scoped token) | `Active` grant assigned to Engineer E (`scope: users.read`) | 1. Engineer E calls `POST /api/app/platform/support-access/grants/{id}/assume?tenantId={DEMO}`. | Issues 15-min scoped JWT (`support_grant_id` claim); audit records assumption. |
| `TC-ISO-007` | Non-assigned engineer blocked from assuming grant | `Active` grant for Engineer E | 1. Another Platform Admin attempts `/assume`. | Fails `403 PERMISSION_DENIED`. |
| `TC-ISO-008` | Support grant scope permissions enforced strictly | Assumed token (`users.read` only) | 1. Call `GET /api/app/users` vs `POST /api/app/invitations` & `GET /api/app/secrets`. | `users.read` -> `200`; out-of-scope -> `403 PERMISSION_DENIED`. |
| `TC-ISO-009` | Revoked or expired support grant immediately blocked | Revoked / expired grant token | 1. Call `GET /api/app/users` with assumed token. | Fails `403 SUPPORT_GRANT_EXPIRED_OR_REVOKED`. |
| `TC-ISO-010` | Tenant support-access timeline isolation | Grants in `DEMO` and `DEMO2` | 1. Check `/support-access` as `DEMO` vs `DEMO2`. | Each tenant sees only its own grant timeline. |
| `TC-ISO-011` | `Abp.CurrentTenant` & SQL `SESSION_CONTEXT` concurrency parity | Parallel requests across `DEMO` & `DEMO2` | 1. Fire concurrent reads/writes for both tenants. | Zero cross-tenant contamination. |
| `TC-ISO-012` | Cross-tenant `OrganizationUnitId` rejected in Transfer/Invitation | `DEMO2` unit ID | 1. In `DEMO`, pass `DEMO2` unit ID to `/org/transfers` or `/invitations`. | Rejected (`404`/`422`). |

---

### Suite 05: Users, Invitations & User Lifecycle (`F-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-USR-001` | Users table loads paged tenant users (`/users`) | Logged in as `demo@erp.local` | 1. Open `/users`. | Displays `Email`, `Name`, `Status`, `Membership`, actions (`Suspend`, `Disable`, `Reactivate`, `Terminate`), `<app-pager>`, and Roles dropdown. |
| `TC-USR-002` | Invite user by email with `bn-BD` locale & role | Valid `roleId`, `DataScope: Department` | 1. Fill `Email`, `Role`, `DataScope`, `Locale: bn-BD`, submit `Invite user`. | Queues `Invite` email in `/email-queue` with `bn-BD` snapshot (no inline SMTP); creates `Invited` membership. |
| `TC-USR-003` | Invite user by Employee ID without email | `Email` blank, `Employee ID: EMP-301` | 1. Fill `Employee ID` & `Role`, submit. | Succeeds with `employeeId` metadata. |
| `TC-USR-004` | Invite validation when both Email & Employee ID blank or Role empty | Blank form | 1. Click `Invite user` empty. | Validation error (`422 VALIDATION_FAILED`). |
| `TC-USR-005` | Pending invitations list & Resend Invitation UI gap check | Pending invitation created | 1. Check `/users` UI for pending invitations table & `Resend` button.<br>2. Test `POST /api/app/invitations/{id}/resend` via API. | API rotates token, extends expiry, and re-queues email; log UI defect if pending invitations / Resend UI missing. |
| `TC-USR-006` | Accept invitation (`/invitations/accept`) & sign in | Pending invitation raw token | 1. Accept via `/invitations/accept` with `bn-BD`.<br>2. Sign in on `/login`. | Activates account & loads UI in `bn-BD`. |
| `TC-USR-007` | Reuse accepted or expired invitation token rejected | Accepted / expired token | 1. Resubmit `/invitations/accept`. | Returns `409 INVITATION_ALREADY_USED` or `410/422 INVITATION_EXPIRED`. |
| `TC-USR-008` | Suspend, Disable & Reactivate user buttons (`/users`) | Active non-self test user | 1. Click `Suspend` -> verify `TemporarilySuspended` & login denied.<br>2. Click `Disable` -> `Disabled`.<br>3. Click `Reactivate` -> `Active`. | Transitions execute, sessions revoke on suspend/disable, identity preserved, audited. *(Note UI sends hardcoded reason `'UI action'` with no confirmation dialog.)* |
| `TC-USR-009` | Terminate user & block invalid reactivation | Test user | 1. Click `Terminate` -> verify `Terminated`.<br>2. Click `Reactivate`. | `Terminated` user preserves audit; reactivation fails `409 CONFLICT`. |
| `TC-USR-010` | Prevent accidental self-suspend/self-terminate in UI | Own row (`demo@erp.local`) in `/users` | 1. Inspect/attempt clicking `Suspend`/`Terminate` on self. | Admin should not silently lock themselves out without safeguard/confirmation. |
| `TC-USR-011` | Password policy validation on invitation accept | Pending invitation | 1. Test `<8 chars`, `admin123`, no digit, no letter. | Returns `422` (`PASSWORD_TOO_*`). |
| `TC-USR-012` | `orgUnitId` picker on Invite form check | Org unit `DHK` exists | 1. Inspect `/users` Invite form for `orgUnitId` dropdown.<br>2. Test `POST /api/app/invitations` with `orgUnitId`. | API binds `orgUnitId`; log UI gap if dropdown missing. |
| `TC-USR-013` | Language preference persists via `/api/app/users/me/preferences` | Authenticated user | 1. Toggle `বাংলা` in header.<br>2. Clear `localStorage` and re-login. | Server loads `PreferredLanguage: bn-BD`. |
| `TC-USR-014` | Invalid language code rejected (`422`) | Authenticated user | 1. `PUT /api/app/users/me/preferences` `{ "language": "fr-FR" }`. | Returns `422 VALIDATION_FAILED`. |
| `TC-USR-015` | Non-admin user denied user mutations | `Employee` role | 1. Call `/invitations` or `/users/{id}/suspend`. | Returns `403 PERMISSION_DENIED`. |
| `TC-USR-016` | Tenant `userCount` updates in `/platform/tenants` after inviting/activating users | `DEMO` tenant | 1. Invite/accept user in `DEMO`.<br>2. Check `/platform/tenants` `Users / limit` column. | `userCount` reflects current tenant membership count accurately. |

---

### Suite 06: Organization Structure, Positions, Effective-Dated Transfers & Reporting (`F-05`, `J-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-ORG-001` | Create full org unit hierarchy (`/organization`) | On `/organization` | 1. Create `BusinessUnit`, child `Branch`, child `Department`, child `Team`. | Persists parent links and displays units cleanly (note raw `parentId` GUID display gap). |
| `TC-ORG-002` | Reject duplicate org unit code in tenant | `GZP` exists in `DEMO` | 1. Create another unit `GZP`. | `409 ORG_CODE_CONFLICT`. |
| `TC-ORG-003` | Delete org unit (UI button gap + in-use protection) | Unused unit `TMP-1` vs referenced unit `DHK` | 1. Check `/organization` Units table for `Delete` button.<br>2. Call `DELETE /api/app/org/units/{id}` on `TMP-1` then `DHK`. | `TMP-1` deletes (`200`); `DHK` fails `409 ORG_UNIT_IN_USE`; log UI gap if Delete button absent. |
| `TC-ORG-004` | Create position linked to org unit (`/organization`) | Unit exists | 1. Submit Position `Code`, `Title`, `Grade`, `Unit`. | Added to Positions table. |
| `TC-ORG-005` | Effective-dated employee transfer closes previous & opens new | `DHK`, `HR`, `EMP-500` | 1. Transfer `EMP-500` to `DHK` (`2026-01-01`).<br>2. Transfer `EMP-500` to `HR` (`2026-07-01`, `Reason: Promotion`). | Closes `DHK` on `2026-06-30`; opens `HR` `2026-07-01`+; history intact. |
| `TC-ORG-006` | Historical `asOf` query & Assignment History UI gap check | `EMP-500` transferred `2026-07-01` | 1. Check `/organization` UI for assignment history / `asOf` lookup.<br>2. Query `/api/app/org/employees/EMP-500/assignment?asOf=2026-06-30` & `2026-07-01` and `/assignments`. | API returns `DHK` then `HR`; log UI gap if no history lookup UI exists. |
| `TC-ORG-007` | Reject overlapping assignment date | `EMP-500` active `2026-07-01`+ | 1. Submit Transfer with `2026-05-01`. | Returns `409 ASSIGNMENT_OVERLAP`. |
| `TC-ORG-008` | Transfer `positionId` selector & User-vs-Employee separation | Employee `EMP-EXT-9` with no `User` login | 1. Check Transfer form for `positionId` picker.<br>2. Transfer `EMP-EXT-9` via API. | Works without login `User`; log UI gap if `positionId` missing. |
| `TC-ORG-009` | Create Primary, Secondary & Matrix reporting lines (`/organization`) | `EMP-500`, `MGR-1`, `MGR-2` | 1. Add `Primary` (`2026-01-01`..open) & `Matrix` (`2026-02-01`..`2026-12-31`, `Acting`/`Delegated`). | `asOf=2026-06-01` returns both; `asOf=2027-01-05` returns Primary only. |
| `TC-ORG-010` | Reporting Lines table UI gap & invalid effective range | On `/organization` | 1. Check UI for reporting lines table/lookup.<br>2. Submit `From: 2026-08-01`, `To: 2026-07-01`. | Returns `422 INVALID_EFFECTIVE_RANGE`; log UI gap if reporting table absent. |
| `TC-ORG-011` | Bangla Unicode org & position names | On `/organization` | 1. Create unit `চট্টগ্রাম কারখানা` & position `উৎপাদন কর্মকর্তা`. | Crisp UTF-8 Bangla stored and rendered. |
| `TC-ORG-012` | Org tree cache invalidation after write | Units cached | 1. Create unit `QA-DEPT`.<br>2. Immediately query `/org/units`. | Includes `QA-DEPT` immediately. |
| `TC-ORG-013` | Blank code/name or missing target unit validation | On `/organization` | 1. Submit Transfer with empty Target unit. | `422 VALIDATION_FAILED`. |
| `TC-ORG-014` | Non-privileged user denied org mutations | `Employee` role | 1. Attempt unit/position/transfer creation. | Returns `403 PERMISSION_DENIED`. |
| `TC-ORG-015` | Query unknown employee reference | `EMP-UNKNOWN-999` | 1. `GET /api/app/org/employees/EMP-UNKNOWN-999/assignments`. | Returns empty/`404`, no `500`. |
| `TC-ORG-016` | Prevent circular/self-parent org hierarchy | Unit `U1` | 1. Attempt cycle in parent hierarchy. | Rejected cleanly. |

---

### Suite 07: Layered Authorization, Permissions Catalog, 9 Data Scopes, ABAC, Limits & Delegations (`F-06`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUTHZ-001` | Create role & verify permissions catalog UX (`/roles`) | On `/roles` | 1. Check if Permissions Catalog (`GET /api/app/permissions`) renders as selectable list in UI.<br>2. Create role `FIN_VIEW` with `organization.read,users.read`. | Role saved & listed; log UX gap if admins must type comma-separated codes manually. |
| `TC-AUTHZ-002` | Reject duplicate role code | `FIN_VIEW` exists | 1. Create `FIN_VIEW` again. | `409 CONFLICT`. |
| `TC-AUTHZ-003` | Role assignment form & table readability (`/roles`) | Valid membership & role | 1. Assign role with `DataScope: Branch` & `OrgUnit`.<br>2. Inspect `Assignments` & `Approval Limits` tables. | Assignment saved; log UX defect that forms require raw `membershipId` GUID and tables show raw UUIDs instead of names/emails. |
| `TC-AUTHZ-004` | All 9 Data Scopes (`Own`, `Assigned`, `DirectReports`, `Team`, `Department`, `Branch`, `BusinessUnit`, `AllTenant`, `Explicit`) | Users assigned each scope | 1. Assign each scope & verify scope enforcement.<br>2. Reject unknown scope `GlobalAll`. | Valid scopes persist & restrict visibility; invalid scope returns `422`. |
| `TC-AUTHZ-005` | Approval Limit creation & BDT enforcement (`/roles`) | Manager role | 1. Create limit `50,000 BDT`.<br>2. Approve workflow `<= 50,000` vs `> 50,000`. | Within limit passes; over limit denied `403`. |
| `TC-AUTHZ-006` | Delegations table missing in UI (`AdminSectionComponent`) | Existing delegation in tenant | 1. Open `/roles` -> create delegation (`startsAtUtc`..`endsAtUtc`).<br>2. Inspect DOM for rendered Delegations table. | API creates & `load()` fetches `delegations`, but template has **no Delegations table** — log defect! |
| `TC-AUTHZ-007` | Expired or invalid delegation window denied | Past or reversed delegation dates | 1. Test expired delegation approval & `ends < starts`. | Expired -> `403 DELEGATION_EXPIRED`; invalid range -> `422`. |
| `TC-AUTHZ-008` | ABAC Data Access Policies (`POST /api/app/data-access-policies`) | Tenant Admin | 1. Check `/roles` for ABAC UI.<br>2. Create ABAC rule via API & test denial. | API enforces ABAC (`403`); log missing UI defect. |
| `TC-AUTHZ-009` | Permission cache invalidation on role/permission edit | Signed-in user | 1. Remove role permission.<br>2. Call endpoint immediately. | Denied `403 PERMISSION_DENIED` on next request. |
| `TC-AUTHZ-010` | SoD — No self-approval | Workflow submitter also Manager | 1. Submitter clicks `Approve` on own submission. | Denied `403 SELF_APPROVAL_NOT_ALLOWED`. |
| `TC-AUTHZ-011` | Direct API call without UI still denied by server | User lacking `secrets.manage` | 1. Call `GET /api/app/secrets`. | Returns `403 PERMISSION_DENIED` + audit denial. |
| `TC-AUTHZ-012` | Negative or zero Approval Limit rejected | On `/roles` | 1. Submit `maxAmount: 0` or `-100`. | Rejected `422 VALIDATION_FAILED`. |
| `TC-AUTHZ-013` | Non-admin denied `/roles` access | `Employee` role | 1. Open `/roles`. | `403 PERMISSION_DENIED`. |
| `TC-AUTHZ-014` | Cross-tenant role assignment blocked | `DEMO` role + `DEMO2` membership | 1. Submit mixed-tenant assignment. | Rejected (`404`/`403`). |
| `TC-AUTHZ-015` | `GET /api/app/permissions` returns full catalog | Tenant Admin | 1. Fetch `/api/app/permissions`. | Lists all system/module permissions cleanly. |
| `TC-AUTHZ-016` | Inactive membership denied regardless of role | Suspended membership | 1. Call authorized endpoint. | Denied `403`. |

---

### Suite 08: Scoped Configuration, Versioning & Secret References (`F-07`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CFG-001` | Tenant Config Definitions table (`/configuration`) | On `/configuration` | 1. Open `/configuration`. | Lists seeded definitions (default, allowed scopes, overridable, mandatory minimum); confirm canonical keys (legacy fallbacks removed in `c2430e4`). |
| `TC-CFG-002` | Save Tenant/Branch/Module/User value (`/configuration`) | On `/configuration` | 1. Set `Pagination:DefaultPageSize`, `Scope: Tenant`, `Value: 30`, save. | Persists versioned config via `PUT /api/app/config/values`. |
| `TC-CFG-003` | Mandatory non-overridable minimum enforced | `Security:MinimumPasswordLength` (`8`) | 1. Try setting `Scope: Tenant`, `Value: 4`. | Rejected `422 CONFIG_MINIMUM_VIOLATION` / `VALIDATION_FAILED`. |
| `TC-CFG-004` | Validation regex enforced | `Localization:DefaultLanguage` | 1. Set `Value: es-ES`. | Rejected `422 VALIDATION_FAILED`. |
| `TC-CFG-005` | 5-level scope precedence (`Platform > Tenant > Branch > Module > User` reverse override) & `/config/resolve` | Key configured at all scopes | 1. Check `/configuration` UI for config value resolver.<br>2. Query `GET /api/app/config/resolve?key=...&branch=...&module=...`. | Most specific scope wins; log UI gap if resolver UI missing. |
| `TC-CFG-006` | Effective-dated configuration history (`/config/history`) | Key updated across effective dates | 1. Check `/configuration` UI for history viewer.<br>2. Query `GET /api/app/config/history?key=...`. | Preserves all versions; log UI gap if history viewer missing. |
| `TC-CFG-007` | Create Config Definition (`POST /api/app/config/definitions`) | Tenant Admin | 1. Test via API & check Tenant UI. | Creates typed definition cleanly; log UI gap if absent. |
| `TC-CFG-008` | Tenant Admin blocked from saving `Scope: Platform` | `demo@erp.local` on `/configuration` | 1. Select `Platform` scope and submit. | Rejected `403 PLATFORM_ACCESS_REQUIRED`. |
| `TC-CFG-009` | Save secret & verify masked hint (zero raw leakage) | On `/configuration` Secrets | 1. Save secret `SmtpPass`.<br>2. Inspect UI table, GET response, audit, metrics. | Shows `MaskedHint` only (`****`); zero raw secrets in responses, logs, or cache. |
| `TC-CFG-010` | Rotate secret increments version (`/configuration`) | Saved secret | 1. Select secret in Rotate form, enter new secret, click `Rotate secret`. | `Version` increments, new `MaskedHint` displayed, rotation audited. *(Verify `LastRotatedAtUtc` column visibility.)* |
| `TC-CFG-011` | Empty secret save/rotate rejected | On `/configuration` | 1. Submit blank secret value. | `422 VALIDATION_FAILED`. |
| `TC-CFG-012` | Cross-tenant secret access/rotation blocked | `DEMO` secret ID | 1. `DEMO2` attempts GET/rotate on `DEMO` ID. | `404 NOT_FOUND`. |
| `TC-CFG-013` | Non-admin denied secrets | `Employee` role | 1. Call `/api/app/secrets`. | `403 PERMISSION_DENIED`. |
| `TC-CFG-014` | Config write invalidates tenant config cache | Cached resolved value | 1. Update value -> resolve immediately. | Returns updated value. |

---

### Suite 09: Queued Email Outbox, ABP 60s Dispatcher & Localized Templates (`F-08`, `F-09`, `F-10`, `AMD-03`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-MAIL-001` | Send Test Email enqueues to DB (no direct SMTP) | On `/email-queue` | 1. Enter recipient + `Locale: bn-BD`, click `Send test email`.<br>2. Inspect Queue table. | Returns fast queued confirmation; row appears `Queued` with `bn-BD` snapshot; zero synchronous SMTP send. |
| `TC-MAIL-002` | Configure email provider via `SecretReference` & missing providers list check | Saved secret | 1. Submit provider form.<br>2. Check UI for Providers table & call `GET /api/app/email/providers`. | Saved without plaintext password; log UI gap if saved Providers table absent. |
| `TC-MAIL-003` | Enqueue custom email with priority & locale | On `/email-queue` | 1. Submit custom form with `Priority: 1`, `Locale: bn-BD`. | Persists row with `Queued`, `Priority: 1`, `Locale: bn-BD`. |
| `TC-MAIL-004` | ABP Background Worker scheduled dispatcher defaults to 60s | `DispatchIntervalSeconds=60` | 1. Enqueue email.<br>2. Verify `/metrics` (`intervalSeconds: 60`) & wait ~65s.<br>3. Refresh `/email-queue`. | Dispatched within ~60s cycle; status updated (`Sent` in capture mode) and attempt recorded. |
| `TC-MAIL-005` | Configurable dispatcher interval override | `DispatchIntervalSeconds=15` | 1. Check `/metrics` & dispatch latency. | Dispatches within ~15s without code changes. |
| `TC-MAIL-006` | Inspect email detail & delivery attempt history (UI gap check) | Dispatched / retried email ID | 1. Check `/email-queue` for Inspect/Attempts button.<br>2. Call `GET /api/app/email-queue/{id}` & `/attempts`. | API returns detail & attempts; log UI gap if absent. |
| `TC-MAIL-007` | Admin Cancel queued email from UI (`/email-queue`) | Future / `Queued` row | 1. Click `Cancel` on row.<br>2. Wait across dispatcher cycle. | Status becomes `Cancelled`; never dispatched; audited. |
| `TC-MAIL-008` | Admin Retry Failed/DeadLettered email from UI (`/email-queue`) | `DeadLettered`/`Failed` row | 1. Click `Retry` on row. | Returns to `Queued`; audited. *(Test clicking Cancel/Retry on already `Sent` row returns clean `409`.)* |
| `TC-MAIL-009` | Future `ScheduledForUtc` holds message until due | `scheduledForUtc = now + 5m` | 1. Inspect before & after due time. | Stays `Queued` until due, then dispatches. |
| `TC-MAIL-010` | Priority ordering prevents transactional starvation | 5 low (`10`) + 1 high (`1`) queued | 1. Check attempt timestamps. | Priority `1` sends first. |
| `TC-MAIL-011` | Transient failures retry with exponential backoff+jitter -> `DeadLettered` | Failing provider | 1. Observe attempts until `MaxAttempts`. | Retries with backoff, moves to `DeadLettered`, increments `deadLetterCount` on `/platform/monitoring`. |
| `TC-MAIL-012` | Email Suppression creation & enforcement (`/email-queue`) | On `/email-queue` | 1. Add suppression `bounced@erp.local`.<br>2. Enqueue email to `bounced@erp.local`.<br>3. Check UI for Suppressions table. | Suppressed; log UI gap if Suppressions table absent. |
| `TC-MAIL-013` | Save & Publish localized email template (`bn-BD` / `en`) | On `/email-queue` Templates | 1. Create template `LeaveNotice` (`bn-BD`) with `{{name}}`.<br>2. Click `Publish`. | Transitions `Draft -> Published`; audited. |
| `TC-MAIL-014` | Reject invalid template placeholders (`422 TEMPLATE_PLACEHOLDER_INVALID`) | Templates form | 1. Submit unclosed `{{name`. | Rejected `422 TEMPLATE_PLACEHOLDER_INVALID`. |
| `TC-MAIL-015` | Template locale fallback to `en` when `bn-BD` missing | `en`-only template | 1. Enqueue `bn-BD` email. | Falls back to `en` cleanly. |
| `TC-MAIL-016` | Idempotency key deduplication on enqueue/test | Same `Idempotency-Key` | 1. Repeat exact request.<br>2. Repeat key with modified body. | 1st replays `messageId`; 2nd returns `409 IDEMPOTENCY_CONFLICT`. |
| `TC-MAIL-017` | Multi-tenant provider & credential isolation | `DEMO` & `DEMO2` providers | 1. Dispatch in both tenants. | Zero cross-tenant credential reuse. |
| `TC-MAIL-018` | Multi-instance concurrent lease safety | 2+ running instances | 1. Enqueue 20 emails concurrently. | Zero duplicate sends (`AttemptCount == 1`). |
| `TC-MAIL-019` | Retention cleanup prunes expired queue rows | Expired `Sent`/`DeadLettered` rows | 1. Trigger retention cleanup. | Expired rows removed per `RetentionDays`. |
| `TC-MAIL-020` | Dispatcher health & monitoring integration | Running system | 1. View `/platform/monitoring` charts & `/health/ready`. | Queue depth, dead letters, sent/failed charts, and heartbeat match live state. |
| `TC-MAIL-021` | Invalid recipient email validation | On `/email-queue` | 1. Submit `not-an-email`. | `422 VALIDATION_FAILED`. |
| `TC-MAIL-022` | Non-admin denied email queue APIs | `Employee` role | 1. Access `/email-queue` endpoints. | `403 PERMISSION_DENIED`. |

---

### Suite 10: Multilanguage (`bn-BD`/`en`), Regional Formatting & Bangla PDFs (`F-18`, `AMD-02`, `J-08`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-LOC-001` | Create, publish & retire localization resource (`/localization`) | On `/localization` | 1. Create `Core` / `custom.banner` / `bn-BD` / `স্বাগতম`.<br>2. Publish, inspect table for `Text` column, then Retire. | Transitions cleanly & audits; log UI defect that `Text` column is missing from table! |
| `TC-LOC-002` | Localization completeness check (`/dashboard` + `/localization/check`) | Dashboard | 1. Verify Dashboard card `bn-BD/en complete` & `GET /api/app/localization/check`. | Returns `complete: true` when both baseline locales match. |
| `TC-LOC-003` | ABP `/api/abp/application-localization` serves `bn-BD` & `en` | Unauthenticated/auth | 1. Request `?cultureName=bn-BD` and `?cultureName=en`. | Returns `Erp` texts & matching `currentCulture`. |
| `TC-LOC-004` | Locale resolution precedence (`X-Locale > Accept-Language > User > Tenant > en`) | User=`en`, Tenant=`bn-BD` | 1. Call `/api/app/localization/resolve?key=nav.dashboard` varying headers and unsupported `xx-YY`. | Resolves in exact precedence order & sets `X-Resolved-Locale`. |
| `TC-LOC-005` | Stable error codes + localized Bangla/English error messages | Trigger `401`, `403`, `422` | 1. Test failing calls in `en` and `bn-BD`. | `code` invariant; `message` localized. |
| `TC-LOC-006` | UTC persistence & `Asia/Dhaka` display | `/dashboard` & `/audit` | 1. Compare `#local-time` on `/dashboard` vs UTC timestamps in `/audit`. | Stored UTC; displayed `Asia/Dhaka` (+6h). |
| `TC-LOC-007` | `BDT` currency & Bangla numerals formatting | `/dashboard` & `/workflows` | 1. Toggle `en` vs `bn-BD`. | Formats `৳` / Bangla numerals while stored decimals remain invariant. |
| `TC-LOC-008` | Bangla PDF rendering (`POST /api/app/localization/pdf`) | Authenticated | 1. Send Bangla conjuncts (`বাংলাদেশ শ্রম আইন ২০০৬ — ক্ষ, জ্ঞ, শ্র`) to `/localization/pdf`.<br>2. Check `/localization` UI for PDF preview trigger. | Returns valid PDF with embedded Bangla font; log missing PDF UI test button. |
| `TC-LOC-009` | Bangla Unicode normalization & search collation | Bangla records | 1. Search `/api/app/search?q=বাংলাদেশ`. | Accurate NFC/Bangla match. |
| `TC-LOC-010` | UTF-8 CSV/XLSX round-trip | Bangla name `তানভীর আহমেদ` | 1. Export & dry-run re-import. | Zero encoding corruption. |
| `TC-LOC-011` | Cross-tenant custom localization resource isolation | `DEMO` custom key | 1. Resolve key in `DEMO2`. | `DEMO2` never sees `DEMO` custom text. |
| `TC-LOC-012` | Localization cache hit & publish invalidation | Same key read twice then published | 1. Read twice, publish v2, read again. | Read 2 hits cache; Read 3 gets v2. |
| `TC-LOC-013` | `Publish` on `Retired` resource | Retired resource | 1. Click `Publish`. | Handled cleanly (`409`/`422`), no `500`. |
| `TC-LOC-014` | Blank `Key` or `Text` rejected | On `/localization` | 1. Submit empty key/text. | `422 VALIDATION_FAILED`. |
| `TC-LOC-015` | Non-admin denied localization mutations | `Employee` role | 1. Call `/localization/resources` POST/publish. | `403 PERMISSION_DENIED`. |
| `TC-LOC-016` | UI graceful fallback if remote localization fetch fails | Offline `/localization/resources` | 1. Simulate failure. | Bundled `I18nService` strings remain active. |

---

### Suite 11: Bangladesh Jurisdiction & Labour-Law Compliance (`F-19`, `AMD-01`, `J-06`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-LGL-001` | Seeded Bangladesh legal rules start in `PendingLegalReview` / `Draft` | Seeded tenant | 1. Inspect `/legal` & `/api/app/legal/rule-sets/{id}/versions` + `/legal/templates`. | `BD-LABOUR-ANNUAL-LEAVE` & `BD-LABOUR-OVERTIME` are `PendingLegalReview`; templates are `Draft`. |
| `TC-LGL-002` | Create legal rule set from `/legal` UI | On `/legal` | 1. Submit `BD-LABOUR-MATERNITY`, `BD`, legal source, name. | Rule set added to table. |
| `TC-LGL-003` | Create, Approve & Retire Legal Rule Version (UI gap check + API) | Rule set ID | 1. Check `/legal` UI for Version create & Approve/Retire controls.<br>2. Via API: create Draft v1 -> approve with blank ref -> approve with `BD-LR-2026-01` -> retire. | Blank ref -> `422 LEGAL_REVIEW_REQUIRED`; valid ref -> `Approved`; log UI gap for missing Version/Approve/Retire controls. |
| `TC-LGL-004` | Effective-dated historical resolution (`asOf` date) | Approved v1 (`2026`) & v2 (`2027`) | 1. Query `/api/app/legal/rules/resolve?key=...&asOf=2026-12-31` & `2027-01-02`. | Resolves v1 for 2026 and v2 for 2027 without rewriting history. |
| `TC-LGL-005` | Mandatory Bangladesh legal minimum enforcement (`422 LEGAL_MINIMUM_VIOLATION`) | Approved `annualLeaveDaysMin = 20` | 1. `POST /api/app/legal/tenant-policy/validate` `{ ruleKey: "annualLeaveDaysMin", value: 15 }`. | Rejected `422 LEGAL_MINIMUM_VIOLATION` naming rule & version; log missing UI validator. |
| `TC-LGL-006` | Stricter tenant policy accepted | Minimum `20` | 1. Validate `value: 25`. | Accepted (`200`). |
| `TC-LGL-007` | Missing / unapproved mandatory rule fails closed | Only `Draft` rule exists | 1. Validate tenant policy. | Returns `422 LEGAL_RULE_UNAVAILABLE` / `NOT_FOUND`. |
| `TC-LGL-008` | Create & Approve Statutory Calendar (`bn-BD` / `en`) | On `/legal` | 1. Create 2026 Bangladesh holiday calendar in UI.<br>2. Check UI for Approve action & test `POST /api/app/legal/calendars/{id}/approve`. | Saved; approval requires `legalReviewReference` (`422 LEGAL_REVIEW_REQUIRED`); log UI gap if Approve button missing. |
| `TC-LGL-009` | Resolve calendar `asOf` in `bn-BD` & `en` | Approved 2026 calendar | 1. `GET /api/app/legal/calendars/resolve?asOf=2026-03-26&locale=bn-BD` & `en`. | Localized holiday & rest-day metadata returned. |
| `TC-LGL-010` | Statutory templates CRUD, approval & bilingual render | Templates table on `/legal` | 1. Create `bn-BD`/`en` statutory template -> approve -> render via `/api/app/legal/templates/render`. | Renders Bangla & English placeholders; log UI gap if CRUD/Render controls absent. |
| `TC-LGL-011` | Qualified legal sign-off (`POST/GET /api/app/legal/signoffs`) | Approved version/calendar | 1. Record sign-off via API; check `/legal` UI for sign-offs table/form. | Persists sign-off & audit; log missing UI gap. |
| `TC-LGL-012` | "Not legal advice" disclaimer metadata | Approved rule | 1. Inspect `/legal/rules/resolve` response. | Includes disclaimer & legal review metadata. |
| `TC-LGL-013` | Tenant BD defaults (`BD`, `BDT`, `Asia/Dhaka`, `bn-BD,en`) | Provisioned tenant | 1. Check Dashboard & `/platform/tenants`. | Defaults enforced automatically. |
| `TC-LGL-014` | Cross-tenant legal rule isolation | `DEMO` custom rule | 1. Query from `DEMO2`. | Isolated to `DEMO`. |
| `TC-LGL-015` | Ambiguous overlapping approved versions rejected | Overlapping effective dates | 1. Attempt overlapping approved versions. | Fails `422`/`409 LEGAL_RULE_AMBIGUOUS`. |
| `TC-LGL-016` | Statutory numbering hook | Sequence `NoGaps` + hook | 1. Create & allocate sequence. | Enforces statutory hook & audits. |
| `TC-LGL-017` | Malformed `ParametersJson` rejected | Versions endpoint | 1. Submit `{bad`. | `422 VALIDATION_FAILED`. |
| `TC-LGL-018` | Non-admin denied legal mutations | `Employee` role | 1. Attempt create/approve. | `403 PERMISSION_DENIED`. |

---

### Suite 12: Hash-Chained Audit, Retention, Legal Hold & Exports (`F-12`, `F-23`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUD-001` | Admin actions emit hash-chained audit events (`/audit`) | Actions on `/users`, `/roles`, `/configuration` | 1. Open `/audit` -> inspect paged table. | Lists `SequenceNumber`, `Action`, `ResourceType`, `Outcome`, `OccurredAtUtc`, zero secrets. |
| `TC-AUD-002` | Verify audit hash chain from UI (`/audit`) | On `/audit` | 1. Click `Verify`. | Returns valid intact chain (`valid: true`). |
| `TC-AUD-003` | ABP `ErpAbpAuditLogContributor` / `ErpAbpAuditStore` integration | Actions via `/api/app/*` proxies | 1. Run proxy mutations.<br>2. Inspect `/audit` & `/platform/audit`. | Events recorded with correlation IDs. |
| `TC-AUD-004` | Tenant audit isolation | Events in `DEMO` & `DEMO2` | 1. View `/audit` as `DEMO`. | Only `DEMO` events listed. |
| `TC-AUD-005` | Save retention policy (`/audit`) | On `/audit` | 1. Set `Documents`, `90` days, save. | Appears in Retention Policies table. |
| `TC-AUD-006` | Retention cleanup skips Legal Hold documents | Held vs non-held expired docs | 1. Call `POST /api/app/retention/cleanup-documents`; check UI for cleanup button. | Held doc retained, expired non-held deleted; log missing UI cleanup button. |
| `TC-AUD-007` | Tenant data export request & blob download (`/bulk`) | On `/bulk` | 1. Download `json` then `csv` export. | Valid file downloaded via ABP proxy, excluding secrets/hashes. |
| `TC-AUD-008` | Expired, invalid, or cross-tenant export download denied | `DEMO` export ID | 1. Attempt download with bad token or as `DEMO2`. | `404`/`403` + audit. |
| `TC-AUD-009` | Negative retention days rejected | On `/audit` | 1. Submit `-1` or `0`. | `422 VALIDATION_FAILED`. |
| `TC-AUD-010` | Non-admin denied `/audit` & retention | `Employee` role | 1. Access `/audit`. | `403 PERMISSION_DENIED`. |

---

### Suite 13: Workflow & Approvals Engine (`F-11`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-WF-001` | Create workflow definition (`/workflows`) | On `/workflows` | 1. Submit definition (`EXP_CLAIM`, v1, JSON steps/conditions). | Listed in Definitions table. |
| `TC-WF-002` | Dry-run workflow simulation (`/workflows`) | `EXP_CLAIM` | 1. Click `Simulate` for `75000`. | Shows expected routing without saving instance. |
| `TC-WF-003` | Submit workflow instance (`/workflows`) | Submitter User A | 1. Submit `25000 BDT`. | Instance created & formatted via `formatMoney()`. |
| `TC-WF-004` | Self-approval blocked (`403 SELF_APPROVAL_NOT_ALLOWED`) | User A's instance | 1. User A clicks `Approve`. | Rejected `403 SELF_APPROVAL_NOT_ALLOWED`. |
| `TC-WF-005` | Multi-step approve by User B | User B within limit | 1. User B clicks `Approve`. | Advances/approves & records transition. |
| `TC-WF-006` | Reject & missing Resubmit / Transition History UI check | Pending instance | 1. User B clicks `Reject`.<br>2. Check UI for custom reject reason input, transition history (`/workflow/instances/{id}`), and `Resubmit` button (`/resubmit`). | Transitions to `Rejected`; API resubmit works; log UI gaps if custom reason, transition viewer, and Resubmit button absent. |
| `TC-WF-007` | Cancel workflow instance (`/workflows`) | Pending instance | 1. Click `Cancel`, then try `Approve`. | Status `Cancelled`; approve fails `409`. |
| `TC-WF-008` | Exceeding approver BDT limit denied | User B limit `10,000`, claim `25,000` | 1. Click `Approve`. | Denied `403`. |
| `TC-WF-009` | Delegation-backed approval | Active delegation B -> C | 1. User C approves. | Succeeds with delegation audit. |
| `TC-WF-010` | Terminal instance approve/reject rejected | `Approved` instance | 1. Click `Approve`/`Reject`. | `409 CONFLICT`. |
| `TC-WF-011` | Cross-tenant workflow isolation | `DEMO` instance ID | 1. `DEMO2` queries/approves. | `404 NOT_FOUND`. |
| `TC-WF-012` | Malformed JSON steps rejected | On `/workflows` | 1. Submit `{bad`. | `422 VALIDATION_FAILED`. |

---

### Suite 14: Documents (`FormData`/Blob), Number Sequences & Scheduled Jobs (`F-13`, `F-14`, `F-15`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-OPS-001` | Upload valid PDF via ABP `DocumentsService` (`/api/app/documents/` trailing slash check) | On `/documents` | 1. Select PDF, click `Upload document`.<br>2. Inspect Network (`POST /api/app/documents/`). | `FormData` upload succeeds (`201`) cleanly and appears in table. |
| `TC-OPS-002` | Reject `.exe`/disallowed file type | On `/documents` | 1. Upload `test.exe`. | `415 FILE_TYPE_NOT_ALLOWED`. |
| `TC-OPS-003` | Upload version chain (`previousVersionId`) & inspect versions | Doc `D1` | 1. Pass `D1.id` as `Previous version ID`, upload `D2`.<br>2. Check UI for version history button. | `D2` gets `version: 2`; log UI gap if version history viewer missing. |
| `TC-OPS-004` | Download document via ABP `DocumentsService` (`responseType: 'blob'`) | Bangla PDF `চুক্তি.pdf` | 1. Click `Download` on row. | Browser downloads intact non-corrupt PDF. |
| `TC-OPS-005` | Legal Hold toggle & Delete protection (`/documents`) | Doc `D1` | 1. Click `Hold` -> click `Delete` (expect `409`).<br>2. Click `Hold` again -> click `Delete` (`200`). | Held blocks delete; unheld deletes. *(Log defect: table lacks visible `Legal Hold` status column!)* |
| `TC-OPS-006` | Upload with no file selected | On `/documents` | 1. Submit empty file. | Friendly `FILE_REQUIRED` error. |
| `TC-OPS-007` | Create Number Sequence & Allocate sequentially (`/numbering`) | On `/numbering` | 1. Create `INV-DHK-` (`padding: 4`, `AllowGaps`).<br>2. Click `Allocate` twice. | Allocates `INV-DHK-0001`, `INV-DHK-0002`. |
| `TC-OPS-008` | Concurrent Number Sequence allocation | Sequence `INV-DHK-` | 1. 10 concurrent `/allocate` requests. | 10 unique sequential values. |
| `TC-OPS-009` | `NoGaps` sequence with statutory hook | On `/numbering` | 1. Create `NoGaps` sequence with `BD-REG`. | Persists & enforces gap policy. |
| `TC-OPS-010` | Invalid padding (`<= 0`) rejected | On `/numbering` | 1. Submit `padding: 0`. | `422 VALIDATION_FAILED`. |
| `TC-OPS-011` | Create Scheduled Job in `Asia/Dhaka` (`/jobs`) | On `/jobs` | 1. Create recurring cron job in `Asia/Dhaka`. | Added to Jobs table. |
| `TC-OPS-012` | Execute Scheduled Job & Execution History UI gap | Job row | 1. Click `Execute`.<br>2. Check UI for Execution History (`GET /api/app/jobs/{id}/executions`). | Executes & records history; log missing UI history viewer. |
| `TC-OPS-013` | Job transient failure triggers retry history | Job ID | 1. Call `POST /api/app/jobs/{id}/execute?transientFailure=true`. | Records failed attempt & retry state. |
| `TC-OPS-014` | Cancel Scheduled Job blocks future runs | Job row | 1. Click `Cancel`, then `Execute`. | `Cancelled`; execute returns `409`. |
| `TC-OPS-015` | Job creation idempotency | Same `idempotencyKey` | 1. Submit identical job twice. | Single job created. |
| `TC-OPS-016` | Non-admin denied docs/numbering/jobs | `Employee` role | 1. Attempt upload/allocate/create job. | `403 PERMISSION_DENIED`. |
| `TC-OPS-017` | Download non-existent doc ID | Random GUID | 1. `GET /api/app/documents/{guid}/download`. | `404 NOT_FOUND`. |
| `TC-OPS-018` | Cross-tenant doc/sequence/job access denied | `DEMO` IDs | 1. `DEMO2` requests `DEMO` IDs. | `404 NOT_FOUND`. |

---

### Suite 15: API Clients, Webhooks, Entitlements, Global Search, Notifications & Rate Limits (`F-15`, `F-16`, `F-26`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-INT-001` | Create API client shows one-time secret once (`/integrations`) | On `/integrations` | 1. Create client -> note message.<br>2. Refresh table. | Secret shown once on create; never exposed in table later. |
| `TC-INT-002` | Rotate API client secret (`/integrations`) | Client row | 1. Click `Rotate secret`. | New one-time secret shown; old invalidated. |
| `TC-INT-003` | Webhook subscription & missing delivery/secret UI check (`/integrations`) | On `/integrations` | 1. Create webhook.<br>2. Check UI for `SecretReference` picker, delivery trigger, and delivery history (`POST/GET .../deliveries`). | Subscription saved; test deliveries API directly and log missing UI controls. |
| `TC-INT-004` | Reject unsafe webhook URL (`javascript:` / invalid) | On `/integrations` | 1. Submit invalid URL. | `422 VALIDATION_FAILED`. |
| `TC-INT-005` | Save & list Feature Entitlements (`/entitlements`) | On `/entitlements` | 1. Save `module:hr.employees`, `Limit: 250`. | Updates table & invalidates cache. |
| `TC-INT-006` | Server-side Entitlement Gate (`403 ENTITLEMENT_REQUIRED`) | Disable `module:core.documents` on `/entitlements` | 1. Navigate to `/documents` & call `GET /api/app/documents`. | `403 ENTITLEMENT_REQUIRED`. |
| `TC-INT-007` | Expired entitlement treated as disabled | Past `ExpiresAtUtc` | 1. Verify feature denied. | Treated as disabled. |
| `TC-INT-008` | Global Search (`/api/app/search`) UI absence & permission/tenant filtering | Records matching `Dhaka` in `DEMO` & `DEMO2` | 1. Check UI for Global Search bar.<br>2. Call `/api/app/search?q=Dhaka` across full admin, `organization.read`-only, and 0-perm users. | Filtered strictly by caller's permissions & tenant; log missing Search UI defect. |
| `TC-INT-009` | Bangla Global Search query | Record named `ঢাকা` | 1. `GET /api/app/search?q=ঢাকা`. | Accurate Bangla matches. |
| `TC-INT-010` | Empty Search query rejected | Authenticated | 1. `GET /api/app/search?q=`. | `422 VALIDATION_FAILED`. |
| `TC-INT-011` | Create, Read & Archive in-app notifications (`/notifications`) | On `/notifications` | 1. Create (`bn-BD`), click `Read`, click `Archive`. | Transitions `Unread -> Read -> Archived`. |
| `TC-INT-012` | Cross-user notification isolation | Notification owned by User A | 1. User B calls `.../read`. | `404 NOT_FOUND`. |
| `TC-INT-013` | Rate Limit (`429 RATE_LIMIT_EXCEEDED` + `Retry-After`) | Burst traffic | 1. Exceed `PermitLimit` in window. | `429` JSON + `Retry-After`. |
| `TC-INT-014` | Idempotency conflict (`409 IDEMPOTENCY_CONFLICT`) | Write endpoint | 1. Reuse key with different body. | `409 IDEMPOTENCY_CONFLICT`. |
| `TC-INT-015` | Search never leaks `PasswordHash` / MFA secrets | `/api/app/search?q=demo` | 1. Inspect returned User fields. | Zero sensitive auth fields. |
| `TC-INT-016` | Non-admin denied `/integrations` & `/entitlements` | `Employee` role | 1. Open routes. | `403 PERMISSION_DENIED`. |
| `TC-INT-017` | OpenAPI contract matches live `/api/app/*` routes | Running API | 1. `GET /openapi/v1.json`. | Valid OpenAPI document. |
| `TC-INT-018` | Cross-tenant API client/webhook isolation | `DEMO` IDs | 1. `DEMO2` attempts rotate/deliver. | `404 NOT_FOUND`. |

---

### Suite 16: Bulk Import / Export (`CSV`/`XLSX`) & Module Registry (`F-21`, `F-22`, `J-07`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-BULK-001` | Download localized `users` CSV & XLSX templates (`/bulk`) | On `/bulk` | 1. Switch `বাংলা` -> download CSV & XLSX.<br>2. Repeat in `English`. | Valid localized UTF-8 files downloaded. |
| `TC-BULK-002` | Dry Run bulk import (`dryRun=true`) with Bangla UTF-8 | Valid CSV (`নাসরিন আক্তার`) | 1. Upload with `Dry run` checked -> inspect `#bulk-result` & `/users`. | `committedRows: 0`, users untouched, audited. |
| `TC-BULK-003` | `AllOrNothing` commits 0 rows on 1 invalid row | 2 valid + 1 bad email row | 1. Run `AllOrNothing` -> check `/users` & `/api/app/imports/{id}/errors?locale=bn-BD`. | Batch fails, `committedRows: 0`, localized error CSV identifies row/field. |
| `TC-BULK-004` | `PartialSuccess` commits valid rows & reports error | 2 valid + 1 bad row | 1. Run `PartialSuccess` -> check `/users` & `/errors`. | `PartiallyCompleted`, 2 valid users committed, 1 error reported. |
| `TC-BULK-005` | Bulk import `organization-units` with Bangla UTF-8 | Valid `organization-units` CSV | 1. Upload on `/bulk` -> check `/organization`. | Org units created cleanly. |
| `TC-BULK-006` | Large import (>500 rows) async queue & missing batch UI check | 505-row CSV | 1. Upload on `/bulk`.<br>2. Check UI for Batch History table, polling, Cancel, and Error CSV button. | Queued & processed in background; log UI gap if batch history/cancel/error UI missing. |
| `TC-BULK-007` | File limits (0-byte, `.exe`, >10 MB, >10k rows) | Invalid files | 1. Upload each invalid file. | Rejected (`422` / `415` / `413`). |
| `TC-BULK-008` | Import idempotency replay & conflict | Same `Idempotency-Key` | 1. Re-submit identical, then modified CSV. | 1st replays; 2nd returns `409 IDEMPOTENCY_CONFLICT`. |
| `TC-BULK-009` | Cancel queued import batch (`POST /api/app/imports/{id}/cancel`) | Queued >500-row batch | 1. Cancel immediately via API. | Status `Cancelled`. |
| `TC-BULK-010` | Cross-tenant import batch isolation | `DEMO` `batchId` | 1. `DEMO2` requests status/errors/cancel. | `404 NOT_FOUND`. |
| `TC-BULK-011` | Tenant Module Enable / Disable (`/modules`) & state visibility | On `/modules` | 1. Click `Disable` on `core.documents` -> verify `/enabled` is `false`.<br>2. Click `Enable`. | Toggles for active tenant only; log defect that tenant `/modules` table lacks current `Enabled` status badge (unlike `/platform/modules`!). |
| `TC-BULK-012` | Register Module Manifest (`POST /api/app/modules/register`) | Platform Admin (MFA) | 1. Register valid manifest (`bn-BD` + `en`).<br>2. Register duplicate ID. | 1st `200`; duplicate `409`. |
| `TC-BULK-013` | Reject Module Manifest missing `bn-BD` or `en` | Platform Admin | 1. Register `en`-only manifest. | `422 VALIDATION_FAILED`. |
| `TC-BULK-014` | Missing `organization-units` template download button in `/bulk` UI | On `/bulk` | 1. Compare UI buttons vs `/imports/templates/organization-units`. | API works; log missing UI button. |
| `TC-BULK-015` | Tenant export `json` & `csv` download (`/bulk`) | On `/bulk` | 1. Request `json` then `csv` export. | Both download intact UTF-8 files. |
| `TC-BULK-016` | Non-admin denied `/bulk` & `/modules` mutations | `Employee` role | 1. Attempt upload/export/toggle. | `403 PERMISSION_DENIED`. |

---

### Suite 17: Caching, Operational Readiness, Security Headers & SLA (`F-20`, `F-25`, `AMD-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-SYS-001` | Cache hit/miss & invalidation metrics via `/metrics` | Clean `/metrics` | 1. Read resource twice, publish v2, check `/metrics` & `/platform/monitoring`. | Hit counter increases on read #2; invalidation increments on write. |
| `TC-SYS-002` | Cross-tenant cache isolation (`DEMO` vs `DEMO2`) | Different values in `DEMO` & `DEMO2` | 1. Warm `DEMO`, read `DEMO2`. | Strict tenant-key isolation. |
| `TC-SYS-003` | `/health` & `/health/ready` liveness & readiness | Running stack | 1. Request `/health` & `/health/ready`. | `200 ok` / `200 ready` with DB & dispatcher heartbeat fresh. |
| `TC-SYS-004` | Security headers on HTML (`nginx.conf`), `200` API & error responses | API + SPA | 1. Inspect headers on `/login`, `/api/app/users`, and `401`/`404`. | `CSP`, `HSTS`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `X-Correlation-Id`. |
| `TC-SYS-005` | Disallowed CORS origin rejected | `Origin: https://evil.test` | 1. Send `OPTIONS` & `GET`. | No wildcard or reflected attacker origin. |
| `TC-SYS-006` | XSS & SQL injection neutralization | Admin text fields | 1. Submit `<img src=x onerror=alert(1)>` and `' OR 1=1;--`. | Escaped safely; zero script execution. |
| `TC-SYS-007` | Zero secrets in frontend JS bundle or `localStorage` | Browser DevTools | 1. Inspect JS bundle & storage. | Zero signing keys, DB strings, SMTP or seed passwords. |
| `TC-SYS-008` | Interactive UI/API latency SLA (`95% <= 2s`, `p95 <= 500ms`) | Deployed target | 1. Measure 50 calls; flag slow unpaged endpoints. | Paged endpoints meet SLA cleanly. |
| `TC-SYS-009` | Concurrent cache single-flight resilience | Cold key | 1. Fire 10 simultaneous requests. | All 10 return `200` consistently. |
| `TC-SYS-010` | `X-Correlation-Id` echo & generation | API client | 1. Send custom correlation ID -> verify echo. | Echoed in header & error JSON. |
| `TC-SYS-011` | Malformed JSON body handled cleanly | `POST /api/app/org/units` | 1. Send `{bad`. | Structured JSON `400`/`422`, no stack trace. |
| `TC-SYS-012` | HTTPS enforcement / redirect | `http://` request | 1. Request HTTP URL. | Redirects to `https://`. |
| `TC-SYS-013` | `Cache:Enabled=false` fallback verification | Config toggle | 1. Disable cache & repeat reads. | Falls back to DB cleanly. |
| `TC-SYS-014` | Multi-tab session sign-out synchronization | Two open tabs | 1. Sign out Tab 1 -> refresh Tab 2. | Tab 2 gets `401` and returns to `/login`. |
| `TC-SYS-015` | Browser Back/Forward across Platform & Tenant routes | Navigate multiple routes | 1. Click Back/Forward. | Reloads data & updates active sidebar link. |
| `TC-SYS-016` | Error alerts render readable text (never `[object Object]`) | Trigger `409`, `422`, `500` in UI | 1. Inspect red error banner. | Clean `CODE: localized message`. |

---

## 4. Recommended QA Execution Order (Current Commit `c74c57d`)

1. **Pass 1 — Verify Recent Fixes (`Suite 00`, `Suite 01`, `Suite 03`, `TC-PAGE-001`–`008`):** Confirm Platform Console's 8 routed `#platform-sidebar` pages, Plans CRUD & inactive-plan guard, Config Table + 6-preset Theme Picker, Monitoring 7 KPIs + 4 SVG charts, Global Module toggles, OpenIddict discovery (`https://`), and the 7 newly paged views (`platform/tenants`, `tenant/users`, `platform/audit`, `platform/modules`, `users`, `email-queue`, `audit`).
2. **Pass 2 — Document Remaining Pagination & UI Defects (`TC-PAGE-003`, `TC-PAGE-009`–`024`, `TC-UI-007`):** Verify and log the ~26 remaining unpaged lists/tables, the Provision/Add-Domain modal 20-tenant dropdown truncation (`TC-PAGE-003`), missing `pageSize` selector (`Pagination:DefaultPageSize`), and empty ABP `grantedPolicies`.
3. **Pass 3 — Tenant Admin Functional & Compliance Audit (`Suite 04`–`Suite 17`):** Execute all Tenant Admin flows (`AdminSectionComponent`), logging missing UI controls (Section 1.2) while validating backend compliance (`AMD-01`–`AMD-04`).
4. **Pass 4 — Full Sign-Off Re-Run:** Re-execute all **312** test cases after remediation of remaining pagination and Tenant Admin UI gaps.
