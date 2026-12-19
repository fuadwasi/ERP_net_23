# ERP Core Platform (`ERP_net_23`) — ABP Framework Black-Box Feature Test Plan

> **Architecture Baseline:** **ABP Framework 10.7.1** with routed Platform Admin Console (`PlatformLayoutComponent` across 10 sidebar items under `/platform/*` plus `/platform/tenants/:id`), routed Tenant Admin Console (`AdminLayoutComponent` across `/dashboard`, `/event-logs`, and 19 sections), shared `PagerComponent` server-side paging on primary lists, **6-preset UI Theme system**, **OpenIddict Server Middleware Pipeline** with `Keep me logged in` (`Auth:RememberMeDays`) and DB-backed **Platform MFA Codes**, **Multi-Domain Tenant Mapping**, **ISO-3166 Countries (249) / States (1,956 incl. 64 BD Districts) & Addresses**, **Localization Language Packs + Resource Matrix + XML Sync**, **Global vs Tenant Event Logs**, and SQL Server RLS (`EnsurePlatformTenantRls`).  
> **Target Environment:** `https://erp.radiowavehub.com`, `https://demo.erp.radiowavehub.com`, `https://demo1.erp.radiowavehub.com` (or local `http://localhost:4200`)  
> **Updated Through Commit:** `34ac257` (includes `42ba6d2` multi-domain/admin/localization XML/addresses/event logs/remember-me/MFA codes, `31d2b65` `EnsurePlatformTenantRls` migration, `34ac257` verification record, and prior `d23bae4`/`5ffa7c8`/`7b22c42`/`d18dff4`).  
> **Source Baselines:**
> - [ERP_Core_Platform_Foundation_Knowledge.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md)
> - [ERP_Core_Platform_Requirement_Amendments.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md) (`AMD-01`–`AMD-05`)
> - [ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/architecture/ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md)
> - [ERP_Core_Platform_Phase_Plan_MultiDomain_Admin_Enhancements.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/architecture/ERP_Core_Platform_Phase_Plan_MultiDomain_Admin_Enhancements.md)
> - [prd.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/inception/requirements/prd.md) (`F-01`–`F-26`, `J-01`–`J-09`)
> - [qa-checkpoints.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/inception/requirements/qa-checkpoints.md) (`QA-001`–`QA-054`)
> - Live source (`src/Erp.Api/*`, `src/Erp.Application/*`, `src/Erp.Infrastructure/*`, `src/Modules/*`, `web/src/app/*`)

---

## 1. Test Environment, Accounts & Verified Current System State

### 1.1 Environment & Account Matrix

| Item | Value / Placeholder | Notes |
|---|---|---|
| Primary URL | `https://erp.radiowavehub.com` | Platform & primary web entry |
| Mapped Tenant Domains | `https://demo.erp.radiowavehub.com` (`DEMO`), `https://demo1.erp.radiowavehub.com` (`DEMO2`) | HTTPS Let's Encrypt vhosts mapped to `TenantDomains` |
| ABP App API Base | `/api/app/*` | Includes [EndpointsPlatformAdmin.cs](file:///c:/00_WorkingDir/LnD/ERP_net_23/src/Erp.Api/EndpointsPlatformAdmin.cs) routes |
| ABP Metadata Endpoints | `/api/abp/application-configuration`, `/api/abp/application-localization`, `/api/abp/api-definition` | Consumed by `@abp/ng.core` & proxy generator |
| OpenIddict Server Endpoints | `/.well-known/openid-configuration`, `/connect/token`, `/connect/revocation`, `/connect/userinfo`, `/connect/logout`, `/connect/memberships`, `/connect/session/tenant`, `/connect/mfa/*`, `/connect/recovery/*`, `/connect/sessions` | Powered by `OpenIddict.Server.AspNetCore` + `AuthService` (`remember_me`, `mfa_code`) |
| Operational Probes | `/health`, `/health/ready`, `/metrics`, `/openapi/v1.json` | DB, dispatcher heartbeat, cache & API counters |
| Platform Admin Account | `admin@radiowavehub.com` / `<PLATFORM_ADMIN_PASSWORD>` (or `admin@erp.local`) | Uses DB `PlatformMfaCodes` / TOTP; retrieve from gitignored `CREDENTIALS.md` / QA vault |
| Demo Tenant Accounts (`DEMO`) | `demo@erp.local`, `tanvir.ahmed@erp.local` (Owner), `farhana.akter@erp.local` (TenantAdmin), `mahmudul.hasan@erp.local`, `nusrat.jahan@erp.local` | Retrieve passwords from gitignored `CREDENTIALS.md` / QA vault (never commit secrets) |
| Demo2 Tenant Accounts (`DEMO2`) | `sabbir.rahman@erp.local` (TenantAdmin), `tasnim.chowdhury@erp.local` (DemoAdmin), `mehedi.hasan@erp.local`, `sadia.islam@erp.local` | Retrieve passwords from gitignored `CREDENTIALS.md` / QA vault |
| Supported Locales & Lookups | `bn-BD`, `en` + dynamic Language Packs | `249` Countries, `1,956` States (`64` BD Districts) |
| UI Theme Presets | `warm` (default), `indigo`, `ocean`, `crimson`, `mustard`, `teal` | Managed in `/platform/configuration` (`UI:Theme`) |
| Viewports & Browsers | Chromium, Firefox, Edge (`1440×900`, `1280×800`, `768×1024`, `390×844`) | Desktop left sidebar + mobile slide-out drawer |

### 1.2 Current Implementation Status & Known Defect Hotspots (Through Commit `34ac257`)

#### What Was Added / Fixed Since Commit `c74c57d`
- **Multi-Domain Infrastructure & Lookups (`42ba6d2`, `31d2b65`):**
  - Mapped `demo.erp.radiowavehub.com` (`DEMO`) and `demo1.erp.radiowavehub.com` (`DEMO2`); seeded 11 Bangladeshi demo users with phone numbers and addresses, 249 ISO-3166 countries, 1,956 states (64 Bangladesh districts), and 2 default language packs (`en`, `bn-BD`).
  - Added EF migrations `PlatformAdministrationEnhancements` and `EnsurePlatformTenantRls`, enforcing SQL Server `TenantStrictPolicy` FILTER + BLOCK RLS predicates on `Addresses` and `EventLogs`.
- **Platform Admin New Routes & Features:**
  - `#platform-sidebar` expanded to **10 links**: added `Localization` (`/platform/localization`) and `Event Logs` (`/platform/event-logs`), plus `/platform/tenants/:id` (`PlatformTenantDetailComponent`) linked via `Details` button on `/platform/tenants`.
  - `/platform/tenants/:id`: Full tenant KPIs/company info, Domains Add & **Delete**, **Addresses** CRUD with cascading Country -> State/District dropdowns, and Users table with **Edit** (Name/Email/Phone/EmployeeId/Lang), **Reset Password**, and **Enable/Disable MFA**.
  - `/platform/plans`: Replaced raw JSON features textarea with **Module Checkboxes** (`module:<moduleId>`) and human-readable module summaries.
  - `/platform/configuration`: Added **friendly names/descriptions** for all config keys (including `Auth:RememberMeDays`) and a **Platform MFA Login Codes** manager (`Add`, masked `List`, `Remove` blocking deletion of the last active code with `409`).
  - `/platform/localization`: Language Pack creation (`Code`, `Name`, `NativeName`, `RTL`), **Resource Matrix** (`Module`, `Key`, per-locale textareas), single-cell Save publishing to DB + synchronizing `App_Data/Localization/{locale}.xml`.
  - `/platform/event-logs` & Tenant `/event-logs`: Global (`TenantId == null`, Platform-only) vs Tenant-scoped Event Logs captured automatically by `ApiExceptionMiddleware` on 4xx (`Warning`) / 5xx (`Error`) exceptions and explicit writes.
- **Tenant Admin & Auth Enhancements:**
  - `/users` (`AdminSectionComponent`): Added per-user **Edit** (Name/Email/Phone mandatory/EmployeeId/Lang), **Reset Password**, and **Enable/Disable MFA** toggle; `/audit` adds an `Event logs` button linking to `/event-logs`.
  - `/login` & `/invitations/accept`: Added **`Keep me logged in`** checkbox (`rememberMe` extending session lifetime from `7` days to `Auth:RememberMeDays` default `30` days, preserved on refresh) and required `Phone number` input on Invitation Accept.

#### Remaining Gaps, Bugs & Subtle Risks That Must Be Tested
1. **Unresolved Host-to-Tenant Domain Resolution Risk (`TC-ISO-013`):**  
   Although `demo.erp.radiowavehub.com` and `demo1.erp.radiowavehub.com` exist in `TenantDomains` and nginx, inspection of `TenantContextMiddleware`, `OpenIddictServerPipeline`, and `AuthService` shows **no incoming `Request.Host` tenant resolution**. A multi-tenant user visiting `https://demo1.erp.radiowavehub.com` without an explicit `tenantId` may still get `memberships[0]` (`DEMO`) instead of `DEMO2`!
2. **Remaining Unpaged Tables & New Paging Regressions (`Suite 02`):**
   - **Still Unpaged (~29 views/endpoints):** Newly added `/platform/tenants/:id` Users (`pageSize=100`, no `<app-pager>`), `/platform/localization` matrix (renders all 71+ keys unpaged without search), `/platform/event-logs` & `/event-logs` (`limit=500`, no `<app-pager>` or severity/date filters), `/platform/plans`, `/config/platform-values`, `/countries`, `/languages`, `/org/units`, `/org/positions`, `/roles`, `/roles/assignments`, `/approval-limits`, `/delegations`, `/config/definitions`, `/secrets`, `/email/providers`, `/email-queue/suppressions`, `/communications/templates`, `/localization/resources`, `/legal/rule-sets`, `/legal/calendars`, `/legal/templates`, `/workflow/definitions`, `/workflow/instances`, `/documents`, `/numbering/sequences`, `/jobs`, `/api-clients`, `/webhook-subscriptions`, `/entitlements`, `/support-access/grants`, `/notifications`, tenant `/modules` (unpaged call), `/connect/sessions`, `/retention-policies`.
   - **Existing Pager Gaps:** Only 7 lists use server-side `page`/`pageSize` (`platform/tenants`, `platform/tenants/{id}/users` modal, `platform/audit`, `platform/modules`, `users`, `email-queue`, `audit`). `PagerComponent` still lacks a `pageSize` selector (`Pagination:DefaultPageSize` ignored), server-side sorting, and `PlatformTenantsComponent` Provision/Add-Domain dropdowns still only list the current page of 20 tenants!
3. **Tenant Admin UI Functional Gaps & Discrepancies:**
   - **Sidebar:** `/event-logs` is NOT in `#erp-sidebar` (only reachable via `/audit` button); Tenant Company Profile & **Addresses CRUD** (`POST/DELETE /api/app/addresses`) have **zero UI** in Tenant Console; Tenant `/localization` still renders the **old flat resource table missing the `Text` column** instead of using `/api/app/localization/admin/matrix`!
   - **Phone Mandatory Discrepancy:** `InvitationAcceptComponent` makes `#invitePhone` required and `AdminUpdateUserAsync` throws `422` if blank, **yet `AcceptInvitationAsync` API silently defaults missing `phoneNumber` to `"+8801700000000"`**, and the `/users` Invite form has no phone field.
   - **User Edit `Status` Gap:** `PlatformAdministrationService.AdminUpdateUserAsync` accepts `status`, yet the Edit User UI form in `/platform/tenants/:id` and `/users` has no `Status` field.
   - **ABP Auth Config:** `/api/abp/application-configuration` still returns `auth.grantedPolicies = {}` and `currentUser.roles = []`.
   - **Pre-existing Tenant UI Gaps Still Open:** Pending invitations/Resend UI; Org Delete button, `positionId` on Transfer, `asOf` Assignment History & Reporting tables; Roles Permissions Catalog checkboxes, human-readable names instead of raw GUIDs, unrendered `delegations`, missing ABAC policies UI; Config `/resolve` & `/history` & definition creation UI; Email Queue status filter/Inspect/Attempts/Providers/Suppressions UI; Legal Rule Versions, Approve/Retire, Statutory Templates CRUD/Render, Tenant Policy Minimum Validator & Sign-offs UI; Workflow Resubmit/Transitions/Custom Reject comment; Document `legalHold` badge & Versions UI; Jobs execution history; Webhooks SecretRef/Deliveries; Global Search UI; Bulk batch history/errors/cancel; Retention cleanup button; Tenant Legal Document Checklist UI; `/platform/support` Grants list & Assume UI.

---

## 2. Feature Coverage & Traceability Matrix

| Suite | Feature / Amendment IDs | Area Covered | Test Case IDs | Count |
|---|---|---|---|---|
| 00 | `F-17`, `F-18` | ABP Init, `#erp-sidebar` (20) & `#platform-sidebar` (10) Navigation, Mobile Drawer, Themes, Bilingual UI | `TC-UI-001` – `TC-UI-024` | 24 |
| 01 | `F-03`, `F-17` | OpenIddict Server Pipeline (`/connect/*`), Keep-Me-Logged-In (`Auth:RememberMeDays`), DB MFA Codes & 2-Step MFA UI, Recovery, Invite Phone | `TC-AUTH-001` – `TC-AUTH-026` | 26 |
| 02 | `F-15`, `F-17`, `F-26` | **Server-Side Table Pagination, Search, Sorting & Pager Gaps (7 Paged Views vs ~29 Unpaged Views incl. Matrix/EventLogs/Detail Users)** | `TC-PAGE-001` – `TC-PAGE-026` | 26 |
| 03 | `F-01`, `F-02`, `F-16` | Routed Platform Console (`/platform/*`), Tenant Detail (`/platform/tenants/:id`), Domains/Addresses, Countries/64 BD States, Plans Checkboxes, Friendly Config, MFA Codes, Charts, Global Modules | `TC-PLAT-001` – `TC-PLAT-030` | 30 |
| 04 | `F-01`, `F-02`, `J-02`, `J-09` | Multi-Tenant Isolation, Multi-Domain Host Resolution (`demo.*`/`demo1.*`), `Addresses`/`EventLogs` RLS, Support Access Grants | `TC-ISO-001` – `TC-ISO-016` | 16 |
| 05 | `F-04` | Users Table (Paged), Edit User/Phone/Reset Password/MFA Toggle, Invitations CRUD/Resend Gap, User Lifecycle, Preferences | `TC-USR-001` – `TC-USR-020` | 20 |
| 06 | `F-05`, `J-04` | Org Units, Delete Unit, Positions, Effective-Dated Transfers, History & Reporting UI Gaps | `TC-ORG-001` – `TC-ORG-016` | 16 |
| 07 | `F-06` | RBAC, Permissions Catalog Gap, 9 Data Scopes, ABAC, Approval Limits, Delegations, SoD | `TC-AUTHZ-001` – `TC-AUTHZ-016` | 16 |
| 08 | `F-07` | 5-Level Scoped Config, `Auth:RememberMeDays`, Resolve/History Gaps, Mandatory Min, Secret References & Rotation | `TC-CFG-001` – `TC-CFG-014` | 14 |
| 09 | `F-08`, `F-09`, `F-10`, `AMD-03` | Queued Email Outbox (Paged), ABP 60s Background Worker Dispatcher, Attempts, Retries, Templates | `TC-MAIL-001` – `TC-MAIL-022` | 22 |
| 10 | `F-18`, `AMD-02`, `J-08` | Bangla (`bn-BD`)/English (`en`), Language Packs, Matrix + XML Sync (`App_Data/Localization/*.xml`), BST/BDT, Bangla PDF/Export | `TC-LOC-001` – `TC-LOC-022` | 22 |
| 11 | `F-19`, `AMD-01`, `J-06` | Bangladesh Jurisdiction, 64 BD Districts, Labour Law Rule Packs/Versions/Approval, Calendars, Statutory Docs | `TC-LGL-001` – `TC-LGL-018` | 18 |
| 12 | `F-12`, `F-23` | Hash-Chained Audit (`ErpAbpAuditStore`, Paged), Global vs Tenant Event Logs (`/event-logs`), Verify, Retention, Legal Hold, Exports | `TC-AUD-001` – `TC-AUD-014` | 14 |
| 13 | `F-11` | Workflow Definitions, Simulation, Submit, Approve/Reject/Resubmit/Cancel, Limits | `TC-WF-001` – `TC-WF-012` | 12 |
| 14 | `F-13`, `F-14`, `F-15` | Documents (`FormData`/Blob), Versions, Legal Hold, Number Sequences, Scheduled Jobs | `TC-OPS-001` – `TC-OPS-018` | 18 |
| 15 | `F-15`, `F-16`, `F-26` | API Clients, Webhooks, Entitlements, Global Search, Notifications, Rate Limiting | `TC-INT-001` – `TC-INT-018` | 18 |
| 16 | `F-21`, `F-22`, `J-07` | Bulk Import/Export (`CSV`/`XLSX`), Dry Run, Batch Polling/Cancel/Errors, Module Registry (Tenant vs Global) | `TC-BULK-001` – `TC-BULK-016` | 16 |
| 17 | `F-20`, `F-25`, `AMD-04` | Tenant-Safe Caching, `/health`/`/metrics`, Security Headers, CORS, Performance SLA | `TC-SYS-001` – `TC-SYS-016` | 16 |
| **Total** | **`F-01`–`F-26`, `AMD-01`–`AMD-05`** | **Full ABP Platform, Multi-Domain, Routed Consoles, Pagination, UI & API Coverage** | — | **344** |

> *Note on `F-24` (`AMD-05` — Independent Document Verification Governance):* `F-24` governs pre-gate `agy` verification evidence and `AGY-xxx` issue logs in `aidlc-docs/reviews/agy/` rather than runtime web/API behavior.

---

## 3. Detailed Black-Box Test Cases

### Suite 00: ABP Bootstrap, Left-Side Navigation, Multi-Domain Access, Themes & Bilingual UI (`F-17`, `F-18`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-UI-001` | ABP Angular core bootstrap on all live domains | Clean browser on `erp.radiowavehub.com`, `demo.erp.radiowavehub.com`, `demo1.erp.radiowavehub.com` | 1. Open `/` on each domain.<br>2. Observe `/api/abp/*` requests & TLS/HTTPS. | All 3 domains serve HTTPS 200, load `/api/abp/application-configuration` & `/api/abp/application-localization` with 200, redirect to `/login`, zero app console errors. |
| `TC-UI-002` | Login page UI, `Keep me logged in` & theme initialization | Unauthenticated | 1. Open `/login`.<br>2. Inspect form controls, `data-theme`, and links. | Displays Identifier (`type="text"`), Password, `Keep me logged in` (`#rememberMe`) checkbox, Sign-in button, language toggle, `Forgot password`, `Accept invitation`, active theme. |
| `TC-UI-003` | Tenant Admin left-side menu renders 20 links & hides Platform | Logged in as `demo@erp.local` at `1440×900` | 1. Inspect `#erp-sidebar .erp-nav a`. | Exactly 20 tenant links visible (`Dashboard` .. `Security & MFA`); `Platform` link absent (`count == 0`); zero horizontal overflow. *(Log gap if Tenant Event Logs `/event-logs` or Company/Addresses route is absent from `#erp-sidebar`.)* |
| `TC-UI-004` | Active left-menu state & route transitions across all 20 tenant routes | Logged in as `demo@erp.local` | 1. Click all 20 `#erp-sidebar` links sequentially. | Each navigates cleanly, updates `h1`, marks clicked link `.active`, and loads `/api/app/*`. |
| `TC-UI-005` | Tenant Event Logs navigation via `/audit` button | Logged in on `/audit` | 1. Click `Event logs` button on `/audit`.<br>2. Verify `/event-logs` renders inside `AdminLayoutComponent`. | Navigates to `/event-logs`, keeps `#erp-sidebar` visible on left, shows strictly tenant-scoped event logs. |
| `TC-UI-006` | Platform Admin lands on `/platform` & tenant routes redirect back | `admin@radiowavehub.com` (no tenant context) | 1. Sign in.<br>2. Visit `/users`, `/dashboard`, `/event-logs`. | Lands on `/platform`; direct visits to tenant routes redirect to `/platform`. |
| `TC-UI-007` | Platform Admin left-side menu (`#platform-sidebar`) renders all **10** routed links | Logged in on `/platform` at `1440×900` | 1. Inspect `#platform-sidebar .erp-nav a`.<br>2. Click all 10 links sequentially. | All 10 links visible (`Platform Dashboard`, `Tenants / Onboarding`, `Plans & Entitlements`, `Global Config`, `Support Access Grants`, `Infrastructure Monitoring`, `Platform Audit`, `Modules`, `Localization`, `Event Logs`); clicking each navigates cleanly and marks `.active`. |
| `TC-UI-008` | Deep-link to Tenant Details `/platform/tenants/:id` keeps `#platform-sidebar` active | Logged in on `/platform/tenants` | 1. Click `Details` button on `DEMO` row.<br>2. Inspect URL, left sidebar, and `Back to tenants` button. | Navigates to `/platform/tenants/{id}`, keeps `#platform-sidebar` visible with `Tenants / Onboarding` highlighted, renders full details. |
| `TC-UI-009` | ABP `grantedPolicies` & permission-based UI visibility check | `Employee` role (`users.read` only) | 1. Sign in & inspect `/api/abp/application-configuration` and sidebar. | `grantedPolicies` currently returns `{}` so restricted links still render (`403` on load) — verify & log gap. |
| `TC-UI-010` | Mobile Tenant drawer open, navigate & auto-close (`390×844`) | Mobile viewport, `demo@erp.local` | 1. Verify off-canvas sidebar (`x < 0`).<br>2. Open `.erp-menu-toggle`, click `Users & Invitations`. | Drawer opens, navigates, auto-closes (`x < 0`), `scrollWidth <= innerWidth + 1`. |
| `TC-UI-011` | Mobile Platform drawer open, navigate & auto-close (`390×844`) | Mobile viewport, on `/platform` | 1. Open `.erp-menu-toggle`, click `Localization`, then `Event Logs`. | Navigates across new platform routes, auto-closes drawer, zero horizontal overflow. |
| `TC-UI-012` | Mobile backdrop & close (`×`) button dismiss drawer | Mobile viewport, drawer open | 1. Click `.erp-sidebar-close`, reopen and click `.erp-sidebar-backdrop`. | Closes cleanly both times. |
| `TC-UI-013` | Tablet responsive layout (`768×1024`) across new tables | Tablet viewport on `/platform/tenants/:id`, `/platform/localization`, `/platform/event-logs`, `/platform/plans` | 1. Inspect `.table-wrap` wrappers. | Horizontal table scroll stays inside card wrappers (`scrollWidth <= innerWidth`). |
| `TC-UI-014` | Bilingual switch persists (`bn-BD` ↔ `en`) & checks untranslated Platform links | Logged in on `/dashboard` & `/platform` | 1. Switch to `বাংলা`, reload, inspect both `#erp-sidebar` & `#platform-sidebar` (`Localization`, `Event Logs`). | Tenant links & most platform labels translate; verify whether hardcoded `'Localization'` / `'Event Logs'` in `PLATFORM_NAV_ITEMS` translate or stay English (`defect`)! |
| `TC-UI-015` | Tenant switcher dropdown in top bar | Multi-tenant user in `DEMO` and `DEMO2` | 1. Switch from `DEMO` to `DEMO2` via `#tenant-switcher`. | Re-issues token for `DEMO2` and reloads data strictly for `DEMO2`. |
| `TC-UI-016` | Header `Refresh` & `Sign out` on Tenant & Platform consoles | Logged in | 1. Click `Refresh`, then `Sign out`. | `Refresh` reloads view; `Sign out` revokes server session and redirects to `/login`. |
| `TC-UI-017` | Global UI Theme synchronization across sessions & domains | Platform Admin sets `Indigo` theme | 1. Select `Indigo` on `/platform/configuration`.<br>2. Open fresh session on `demo.erp.radiowavehub.com`. | Fetches `/api/app/ui/theme`, applies `data-theme="indigo"`. |
| `TC-UI-018` | Direct deep-link to `/platform/*` (incl. `/platform/tenants/:id`, `/platform/localization`, `/platform/event-logs`) blocked for Tenant Admin | Logged in as `demo@erp.local` | 1. Navigate manually to `/platform/localization`, `/platform/event-logs`, `/platform/tenants/{id}`. | `platformGuard` redirects to `/dashboard`; zero platform data leaked. |
| `TC-UI-019` | Unauthenticated direct URL access redirects to `/login` | Cleared `localStorage` | 1. Visit `/event-logs`, `/platform/localization`, `/platform/tenants/{id}`. | Redirects cleanly to `/login`. |
| `TC-UI-020` | `401` interceptor auto-logout on revoked session | Active session | 1. Revoke session externally.<br>2. Trigger API proxy action. | Clears tokens and redirects to `/login`. |
| `TC-UI-021` | Accessibility & landmark audit across new pages | Desktop, tablet, mobile | 1. Inspect headings, labels, `role="dialog"`, buttons, links on `/platform/tenants/:id`, `/platform/localization`, `/platform/event-logs`. | Zero unlabeled inputs, zero empty buttons/links, valid landmarks. |
| `TC-UI-022` | Keyboard navigation & backdrop close on Platform modals | `/platform/tenants` & `/platform/plans` | 1. Open modal -> click backdrop or `×`. | Dismisses cleanly without mutating records. |
| `TC-UI-023` | Admin mutation error recovery & banner reset | Any admin screen | 1. Trigger `role="alert"` error, fix input, resubmit. | Previous error clears; `role="status"` success shown. |
| `TC-UI-024` | CSP header allows first-party scripts without app errors | Deployed HTTPS domains | 1. Inspect browser console across routes. | Zero first-party JS/CSS/API errors. |

---

### Suite 01: OpenIddict Server Pipeline (`/connect/*`), Keep-Me-Logged-In, MFA Codes & Invitations (`F-03`, `F-17`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUTH-001` | OpenIddict discovery honors `X-Forwarded-Proto` (`https://`) across domains | `erp.radiowavehub.com`, `demo.erp.radiowavehub.com`, `demo1.erp.radiowavehub.com` | 1. `GET /.well-known/openid-configuration`. | Returns `https://` `issuer`, `token_endpoint`, `revocation_endpoint`, `userinfo_endpoint`. |
| `TC-AUTH-002` | Normal login vs `Keep me logged in` (`remember_me=true`) session duration | Configured `Auth:RememberMeDays = 30`, default normal `7` days | 1. Sign in via `/login` with `#rememberMe` **unchecked** -> inspect `refresh_expires_at_utc` (`+7d`).<br>2. Sign in with `#rememberMe` **checked** -> inspect `refresh_expires_at_utc` (`+30d`). | Remember-me session lasts `Auth:RememberMeDays` (30d); normal lasts 7d; `auth.login` audit records `{ rememberMe: true }`. |
| `TC-AUTH-003` | Custom `Auth:RememberMeDays` override respected immediately | Platform Admin sets `Auth:RememberMeDays = 14` on `/platform/configuration` | 1. Log in with `#rememberMe` checked.<br>2. Inspect `refresh_expires_at_utc`. | Expires in `~14 days` instead of 30 without code/server restart. |
| `TC-AUTH-004` | Refresh token rotation preserves remember-me duration | Active remember-me session (`30d`) | 1. Call `POST /connect/token` (`grant_type=refresh_token`).<br>2. Check new session's `refresh_expires_at_utc`. | `wasRemembered` preserved; new refresh expiry uses `Auth:RememberMeDays` rather than collapsing to `7d`. |
| `TC-AUTH-005` | Platform Admin authenticates with DB `PlatformMfaCode` via 2-step MFA UI | Platform Admin (`MfaEnabled = true`), active code in `PlatformMfaCodes` | 1. Enter email & password on `/login` -> submit.<br>2. Verify MFA step opens.<br>3. Submit valid DB MFA code. | Accepts DB-hashed 6-digit MFA code & signs in to `/platform`; invalid code shows localized `auth.mfaInvalid`. |
| `TC-AUTH-006` | Platform Admin MFA code does NOT unlock Tenant Admin accounts | Active `PlatformMfaCode` exists | 1. Attempt to use Platform Admin's DB code for a `TenantAdministrator` (`MfaEnabled = true`, non-platform-admin) account. | Denied! `usePlatformCodes` applies strictly when `user.IsPlatformAdmin == true`. |
| `TC-AUTH-007` | Employee ID login (`tanvir.ahmed` / `DEMO-EMP-*`) via UI & `/connect/token` | User with `employeeId` | 1. Enter `employeeId` + password into `/login` Identifier box. | Authenticates cleanly. |
| `TC-AUTH-008` | Invalid credentials show localized `bn-BD` / `en` error | `/login` | 1. Submit wrong password in `en`, toggle `বাংলা`, submit again. | Shows `Authentication is required.` / `প্রমাণীকরণ প্রয়োজন।`. |
| `TC-AUTH-009` | Account lockout after 5 failures (`423 ACCOUNT_LOCKED`) | Disposable test user | 1. Fail password 5 times.<br>2. Submit valid password on 6th attempt. | Returns `423 ACCOUNT_LOCKED` for 15 minutes; `auth.login.locked` audited. |
| `TC-AUTH-010` | Lockout recovery after 15 minutes | Locked user after expiry | 1. Authenticate after `LockoutEndUtc`. | Login succeeds (`200`), `AccessFailedCount` resets. |
| `TC-AUTH-011` | Suspended / Disabled / Terminated user login denied | Transitioned user | 1. Attempt login & existing JWT API call. | Login fails; existing JWT returns `401`. |
| `TC-AUTH-012` | Admin MFA enforcement (`403 MFA_REQUIRED`) when `MfaEnabled = false` | Admin with `MfaEnabled = false` | 1. Sign in -> call privileged admin endpoint. | Returns `403 MFA_REQUIRED` until enrolled & verified on `/security`. |
| `TC-AUTH-013` | User MFA toggle & TOTP enroll/verify on `/security` | Authenticated user on `/security` | 1. `Enroll MFA`, inspect secret/QR/recovery codes, verify TOTP. | Enables `MfaEnabled` and issues one-time recovery codes. |
| `TC-AUTH-014` | One-time recovery code works once & fails replay | MFA user | 1. Login with recovery code #1.<br>2. Sign out and replay code #1. | 1st succeeds; 2nd rejected. |
| `TC-AUTH-015` | OpenIddict `/connect/userinfo` returns `phoneNumber` / identity claims | Valid JWT | 1. `GET /connect/userinfo`. | Returns `sub`, `email`, `name`, `tenant_id`, `membership_id`, `platform_admin`. |
| `TC-AUTH-016` | Refresh token reuse revokes entire session family | Rotated `refresh_token` | 1. Replay old `refresh_token` to `/connect/token`.<br>2. Call API with active `access_token`. | Reuse fails; all sessions revoked (`auth.refresh.reuse`); active JWT gets `401`. |
| `TC-AUTH-017` | OpenIddict revocation (`/connect/revocation`) | Active `refresh_token` | 1. `POST /connect/revocation` -> retry refresh. | Token revoked; refresh fails. |
| `TC-AUTH-018` | Password recovery (`/recovery`) anti-enumeration | Known & unknown emails | 1. Request recovery for both emails on `/recovery`. | Identical generic response; only known email queues `PasswordRecovery` email. |
| `TC-AUTH-019` | Password recovery confirmation & policy rules | Recovery token | 1. Submit weak password (`12345678`), then strong password.<br>2. Replay token. | Weak fails `422`; strong resets & revokes sessions; replay fails. |
| `TC-AUTH-020` | Invitation Accept UI enforces `#invitePhone` vs API default discrepancy | Pending invitation | 1. On `/invitations/accept`, submit without phone -> verify UI blocks submit.<br>2. Call `POST /api/app/invitations/accept` without `phoneNumber`. | UI enforces required phone; verify API behavior (currently silently defaults missing phone to `+8801700000000` instead of `422` — log API discrepancy if strict validation required). |
| `TC-AUTH-021` | Active sessions table & revoke on `/security` | Two sessions | 1. Revoke other session on `/security`. | Revoked session gets `401` immediately. |
| `TC-AUTH-022` | Blank identifier or password validation | `/login` & `/connect/token` | 1. Submit empty fields. | UI blocks; API returns `400 VALIDATION_FAILED`. |
| `TC-AUTH-023` | Unsupported grant type rejected (`unsupported_grant_type`) | `/connect/token` | 1. Send `grant_type=client_credentials`. | HTTP `400 unsupported_grant_type`. |
| `TC-AUTH-024` | MFA `Back` button clears MFA state | On MFA step | 1. Click `Back`. | Returns cleanly to credential form. |
| `TC-AUTH-025` | All seeded Bangladeshi demo users (`tanvir.ahmed@erp.local`, `farhana.akter@erp.local`, `mahmudul.hasan@erp.local`, `sabbir.rahman@erp.local`, etc.) authenticate | Seeded DB | 1. Sign in with demo Owner, TenantAdmin, and Employee credentials. | Valid credentials succeed; Owner/TenantAdmin enforce MFA if enabled; Employee receives scoped access. |
| `TC-AUTH-026` | Password reset by Admin invalidates user's existing JWTs (`SecurityStamp` rotation) | Logged-in employee session | 1. Admin resets user's password via `/users` or `/platform/tenants/:id`.<br>2. Employee uses old JWT. | `SecurityStamp` rotated -> old JWT immediately fails `401 UNAUTHENTICATED`. |

---

### Suite 02: Server-Side Table Pagination, Search, Sorting & Pager Gaps (`F-15`, `F-17`, `F-26`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-PAGE-001` | Platform Tenants (`/platform/tenants`) server-side paging + search | 25+ tenants | 1. Open `/platform/tenants` -> inspect `GET /api/app/platform/tenants?page=1&pageSize=20`.<br>2. Click `Next`.<br>3. Search by code/name. | Returns 20 rows (`totalCount >= 25`), Page 2 loads next slice from server, search resets `page=1` and filters server-side. |
| `TC-PAGE-002` | Platform Tenant Users modal server-side paging | Tenant with 25+ users | 1. Click `View users` -> check `GET /api/app/platform/tenants/{id}/users?page=1&pageSize=20`.<br>2. Click `Next`. | Page 2 loads distinct rows (`totalCount >= 25`). |
| `TC-PAGE-003` | Platform Tenant Details (`/platform/tenants/:id`) Users table truncation >100 | Tenant with 105+ users | 1. Open `/platform/tenants/{id}`.<br>2. Check Network (`getPlatformTenantsByIdUsers(id, 1, 100)`) & look for `<app-pager>`. | Currently hardcodes `page=1, pageSize=100` with **no `<app-pager>`** — users 101+ are invisible (`defect`). |
| `TC-PAGE-004` | Platform Tenants Provision/Add-Domain modal dropdown missing Page 2+ tenants | 25 tenants; `T25` on Page 2 | 1. Open Provision/Add Domain modal while on Page 1.<br>2. Search dropdown for `T25`. | Dropdown shows only Page 1's 20 tenants — confirm & log defect. |
| `TC-PAGE-005` | Platform Audit (`/platform/audit`) server-side paging past 200 | 220+ audit rows | 1. Open `/platform/audit`, page via `<app-pager>`. | Requests `?page=N&pageSize=20`; rows >200 reachable. |
| `TC-PAGE-006` | Platform Modules (`/platform/modules`) server-side paging | 21+ modules (or `pageSize=5` API) | 1. Open `/platform/modules` -> check `?page=1&pageSize=20`. | Server returns paged `{ items, totalCount }` with `<app-pager>`. |
| `TC-PAGE-007` | Tenant Users (`/users`) server-side paging | 25+ tenant users | 1. Open `/users` -> inspect `?page=1&pageSize=20` & click `Next`. | Loads Page 2 from server (`totalCount >= 25`). |
| `TC-PAGE-008` | Tenant Email Queue (`/email-queue`) server-side paging & missing status filter | 25+ emails | 1. Open `/email-queue` -> click `Next`.<br>2. Look for status filter UI. | Paging works; log missing status filter UI (`status` query param unsupported in UI). |
| `TC-PAGE-009` | Tenant Audit (`/audit`) server-side paging past 200 | 220+ tenant audit rows | 1. Open `/audit` -> page via `<app-pager>`. | Reaches rows >200 (`?page=N&pageSize=20`). |
| `TC-PAGE-010` | **Unpaged Gap:** Platform & Tenant Event Logs (`/platform/event-logs`, `/event-logs`) | 600+ event logs | 1. Open `/platform/event-logs` & `/event-logs`.<br>2. Inspect `/api/app/platform/event-logs?limit=500`. | Hardcodes `limit=500` with **no `<app-pager>`, no severity/tenant/date filters**, truncating logs >500 — log defect! |
| `TC-PAGE-011` | **Unpaged Gap:** Platform Localization Matrix (`/platform/localization`) | 71+ keys | 1. Open `/platform/localization` -> inspect Network & DOM. | Loads entire matrix in one unpaged request (`no page/pageSize`, no key search/module filter, no `<app-pager>`). |
| `TC-PAGE-012` | **Unpaged Gap:** Platform Plans (`/platform/plans`) & Global Config (`/platform/configuration`) | 25+ plans / keys | 1. Open both pages. | Return unpaged arrays with no `<app-pager>`. |
| `TC-PAGE-013` | **Unpaged Gap:** Organization Units & Positions (`/organization`) | 25+ units & positions | 1. Open `/organization`. | Unpaged arrays, no `<app-pager>`. |
| `TC-PAGE-014` | **Unpaged Gap:** Roles, Assignments, Approval Limits (`/roles`) | 25+ records | 1. Open `/roles`. | Unpaged arrays, no `<app-pager>`. |
| `TC-PAGE-015` | **Unpaged Gap:** Config Definitions, Secrets, Templates, Tenant Localization (`/configuration`, `/email-queue`, `/localization`) | 100+ localization rows | 1. Open each route. | Unpaged arrays without `<app-pager>`. |
| `TC-PAGE-016` | **Unpaged Gap:** Legal Rule Sets, Calendars & Templates (`/legal`) | 25+ items | 1. Open `/legal`. | Unpaged arrays without `<app-pager>`. |
| `TC-PAGE-017` | **Unpaged Gap:** Workflows, Documents, Numbering, Jobs | 25+ items | 1. Open `/workflows`, `/documents`, `/numbering`, `/jobs`. | Unpaged arrays without `<app-pager>`. |
| `TC-PAGE-018` | **Unpaged Gap:** Integrations, Entitlements, Notifications, Support Access, Sessions | 25+ items | 1. Open each route. | Unpaged arrays without `<app-pager>`. |
| `TC-PAGE-019` | **Unpaged Gap:** Tenant `/modules` calls `getModules()` without paging params | 21+ modules | 1. Compare `/modules` Network call vs `/platform/modules`. | `/platform/modules` sends `?page=1&pageSize=20`; `/modules` omits paging params & `<app-pager>`! |
| `TC-PAGE-020` | **Unpaged Gap:** Tenant Addresses (`/platform/tenants/:id` & `/addresses`) & Countries/States | Tenant with 25+ addresses; 249 countries | 1. Check `/api/app/platform/tenants/{id}/addresses` & `/countries`. | Unpaged arrays. |
| `TC-PAGE-021` | `PagerComponent` missing `pageSize` selector & `Pagination:DefaultPageSize` binding | `Pagination:DefaultPageSize = 10` | 1. Set `Pagination:DefaultPageSize = 10`.<br>2. Open `/users`, `/email-queue`, `/audit`, `/platform/tenants`. | UI components hardcode `pageSize = 20` and expose no page-size selector (`10/20/50/100`) — verify & log gap! |
| `TC-PAGE-022` | Standard ABP `skipCount` / `maxResultCount` vs `page` / `pageSize` | Direct API call | 1. Call `/api/app/users?skipCount=20&maxResultCount=10`. | Verify whether ABP standard paging query is supported (currently custom `page`/`pageSize` only). |
| `TC-PAGE-023` | Boundary paging values (`page=0`, `page=-1`, `page=999`, `pageSize=99999`) | Paged endpoints | 1. Send invalid/extreme values. | Safely clamps `page >= 1` & bounded `pageSize`; out-of-range page returns `items: []` with valid `totalCount`. |
| `TC-PAGE-024` | Server-side column sorting check across pages | Multi-page list | 1. Check UI headers & API `sorting` param. | Log missing server-side sorting across pages. |
| `TC-PAGE-025` | `PagingQuery.WantsPaging` backwards-compatibility check | API without paging params | 1. Call `GET /api/app/users` (no params) vs `?page=1&pageSize=10`. | Unparameterized returns array; parameterized returns `PagedResult`. |
| `TC-PAGE-026` | Page state when mutating/filtering sole item on Page 2 | Viewing Page 2 (`1` row left) | 1. Filter or mutate so item disappears from Page 2. | UI does not trap user on blank Page 2. |

---

### Suite 03: Routed Platform Admin Console (`/platform/*`), Tenant Details, Lookups, Plans, Config, MFA Codes & Modules (`F-01`, `F-02`, `F-16`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-PLAT-001` | Platform Dashboard (`/platform`) KPIs & quick navigation | Platform Admin (MFA active) | 1. Open `/platform` -> click card `Open` links. | Accurate `tenantCount`, `moduleCount`, `auditCount`; deep links navigate cleanly. |
| `TC-PLAT-002` | Platform Tenants table columns, badges & `userCount / maxUsers` | Seeded `DEMO` (5 users) & `DEMO2` (5 users) | 1. Open `/platform/tenants`. | Shows accurate `userCount / maxUsers` (`5 / 100`), color status badges, locale/currency/timezone, `Details` + `View users` + lifecycle buttons. |
| `TC-PLAT-003` | Register Tenant modal & dynamic subdomain suggestion (`/platform/tenants`) | On `/platform/tenants` | 1. Open `Register tenant`, enter `Code: ACME`, `Name: Acme BD`. | Suggests `acme.erp.radiowavehub.com`; registers `PendingProvisioning`. |
| `TC-PLAT-004` | Reject duplicate tenant code (`409 TENANT_CODE_CONFLICT`) | `ACME` exists | 1. Re-register `ACME`. | `409 TENANT_CODE_CONFLICT`. |
| `TC-PLAT-005` | Provision Tenant blocks inactive plans (`409`) & sets BD defaults | `ACME` pending; inactive plan `OLDPLAN` | 1. Open `Provision tenant` -> verify `OLDPLAN` excluded from dropdown.<br>2. Test `OLDPLAN` via API -> fails `409`.<br>3. Provision with active `Standard`. | Active plan provisions `Active` tenant with `BD`/`BDT`/`Asia/Dhaka`/`bn-BD,en` and queues owner `Invite`. |
| `TC-PLAT-006` | Add & **Delete** Tenant Domains on `/platform/tenants/:id` | Open `DEMO` Details (`/platform/tenants/{id}`) | 1. Add domain `qa-extra.erp.radiowavehub.com`.<br>2. Verify added to table & check uniqueness on `DEMO2` (`409 DOMAIN_ALREADY_ASSIGNED`).<br>3. Click `Remove` (`DELETE /api/app/platform/tenants/{id}/domains/{domainId}`). | Adds cleanly, rejects cross-tenant duplicates (`409`), and deletes domain cleanly with `tenant.domain.remove` audit. |
| `TC-PLAT-007` | View Users modal (`/platform/tenants` -> `View users`) | `DEMO` | 1. Click `View users`. | Shows Usage KPIs, `Domains: demo.erp.radiowavehub.com, demo.erp.local`, paged user rows with Employee ID, Status, Membership, MFA status. |
| `TC-PLAT-008` | Tenant Detail Page (`/platform/tenants/:id`) company info & KPIs | On `/platform/tenants/{demoId}` | 1. Inspect KPIs (`Code`, `Status`, `Plan`, `Users`, `Currency/Timezone`, `Default language`) & Company info card (`Legal name`, `Country`, `Registration details`). | Matches DB tenant metadata accurately. |
| `TC-PLAT-009` | Cascading Country (`249`) & State/District (`64 BD Districts`) lookups | Authenticated user | 1. On `/platform/tenants/:id`, inspect Country `<select>` (Bangladesh `BD` preselected, 249 options).<br>2. Inspect State/District `<select>` -> verify 64 Bangladesh districts (Dhaka, Chattogram, Gazipur, Sylhet, etc.).<br>3. Switch country to `US` -> states reload dynamically. | `GET /api/app/countries` returns 249 ISO-3166 entries; `/countries/{id}/states` dynamically reloads matching states (`64` for `BD`). |
| `TC-PLAT-010` | Platform Tenant **Addresses CRUD** on `/platform/tenants/:id` | On `/platform/tenants/{demoId}` | 1. Fill `Label: Branch Office`, `Recipient`, `Phone: +8801711000222`, `Line1`, `City: Chattogram`, Country `BD`, State `Chattogram`, `Postal`, submit `Save address`.<br>2. Click `Delete` on new address. | `POST /api/app/platform/addresses` saves tenant-scoped address & renders in Addresses table; `DELETE` removes and audits (`address.delete`). |
| `TC-PLAT-011` | Address mandatory field validation | On `/platform/tenants/{id}` | 1. Submit address missing recipient/phone/line1/city (via API). | Returns `422 VALIDATION_FAILED`. |
| `TC-PLAT-012` | Platform Admin **Edit User**, **Reset Password** & **Toggle MFA** on `/platform/tenants/:id` | Tenant user `mahmudul.hasan@erp.local` | 1. Click `Edit` -> update `Display name`, `Phone` (`+8801711000999`), `Employee ID`, save (`PUT /api/app/platform/users/{id}`).<br>2. Enter new strong password -> click `Reset password`.<br>3. Click `Enable MFA` then `Disable MFA`. | All 3 operations update DB immediately, audit (`user.admin.*`), enforce required phone (`422` if blank) & duplicate email/employeeId (`409`); new password works on `/login`. *(Verify missing `Status` input in Edit UI.)* |
| `TC-PLAT-013` | Tenant Suspend, Reactivate & Retire actions | `ACME` | 1. Click `Suspend` -> `Reactivate` -> `Retire`. | Updates status, revokes sessions, invalidates caches, audits. |
| `TC-PLAT-014` | Plans CRUD with **Module Checkboxes** (`/platform/plans`) | On `/platform/plans` | 1. Click `New plan`, check `module:core.identity` & `module:core.legal`, save.<br>2. Click `Edit`, toggle another module checkbox, save.<br>3. Verify table shows friendly `DisplayName (moduleId)` list & **no Delete button**. | Persists `FeaturesJson` array from checkboxes cleanly without manual JSON typing. |
| `TC-PLAT-015` | Plan Deactivate preserves existing tenants & blocks provisioning | Tenant `ACME` on `PRO` | 1. Click `Deactivate` on `PRO`.<br>2. Check `ACME` keeps `PRO`.<br>3. Try provisioning new tenant with `PRO` (`409`).<br>4. Click `Activate`. | Deactivated plans cannot provision new tenants; existing tenants unaffected. |
| `TC-PLAT-016` | Global Config table with **Friendly Names**, `Auth:RememberMeDays`, `.modified-row` & Save All (`/platform/configuration`) | On `/platform/configuration` | 1. Verify human-readable labels/descriptions (incl. `Remember-me session days`).<br>2. Edit 2 rows -> verify `.modified-row` highlight -> click `Save` (single row) or `Save all changes`. | Calls `PUT /api/app/config/values` (`scope: "Platform"`), bumps version, persists across reload. |
| `TC-PLAT-017` | UI Theme Picker switches & persists across all 6 presets (`/platform/configuration`) | On `/platform/configuration` | 1. Click each of the 6 swatches (`warm`, `indigo`, `ocean`, `crimson`, `mustard`, `teal`).<br>2. Reload & restore `warm`. | Updates `data-theme`, persists via `PUT /api/app/platform/ui/theme`, survives reload; invalid theme fails `422`. |
| `TC-PLAT-018` | Platform MFA Codes — List (masked), Add (6-digit validation) & Duplicate rejection (`/platform/configuration`) | On `/platform/configuration` | 1. Verify MFA codes table shows **only Label & Created** (never plaintext code!).<br>2. Try adding invalid `12345` or `abcdef` -> `422`.<br>3. Add valid `246810` (`Label: QA Code`) -> repeat `246810` (`409`). | Valid 6-digit code hashed & saved; non-6-digit returns `422`; duplicate returns `409`; plaintext never exposed in GET response. |
| `TC-PLAT-019` | Platform MFA Codes **Minimum-One Active Enforcement** (`409 Conflict`) | Ensure only 1 active MFA code exists (remove extra QA codes first) | 1. Click `Remove` on the sole remaining MFA code (`DELETE /api/app/platform/mfa-codes/{id}`). | Returns `409 Conflict` (`At least one MFA login code must remain active`); UI displays error and keeps the last active code intact. |
| `TC-PLAT-020` | Platform Monitoring 7 KPIs, 4 SVG charts, 10s auto-refresh & diagnostics (`/platform/monitoring`) | On `/platform/monitoring` | 1. Inspect 7 KPIs & 4 SVG polylines.<br>2. Wait 10s for sample increment.<br>3. Expand `<details>`. | KPIs, charts, 10s refresh, and raw JSON work cleanly with zero secrets. |
| `TC-PLAT-021` | Platform Modules Global Enable / Disable overrides Tenant Enablement (`/platform/modules`) | `core.documents` | 1. Click `Disable globally` -> verify `DEMO` `/enabled` is `false` and `/api/app/documents` denied.<br>2. Click `Enable globally`. | Global disable overrides all tenants; re-enable restores. |
| `TC-PLAT-022` | Platform Event Logs (`/platform/event-logs`) shows Global + Tenant logs | Global 403/500 & tenant errors triggered | 1. Open `/platform/event-logs`.<br>2. Verify `Global` (`TenantId == null`) and `Tenant` badges, `Severity`, `Source`, `Event`, `Message`, `Correlation`, `DetailsJson`. | Platform Admin sees both `Global` and `Tenant` entries. |
| `TC-PLAT-023` | Platform Support page (`/platform/support`) & missing Grants list/Assume UI | On `/platform/support` | 1. Submit support grant request.<br>2. Check for existing grants table & `Assume` UI. | Request succeeds; log UI gap that grants list & Assume UI are absent from `/platform/support`. |
| `TC-PLAT-024` | Platform Audit (`/platform/audit`) records new enhancements | Perform address/MFA code/language/domain actions | 1. Open `/platform/audit`. | Shows `platform.mfa_code.*`, `localization.language.add`, `tenant.domain.remove`, `plan.*` events. |
| `TC-PLAT-025` | Tenant Admin blocked from ALL new Platform APIs | `demo@erp.local` | 1. Call `/platform/mfa-codes`, `/platform/users/{id}`, `/platform/addresses`, `/platform/event-logs`, `/platform/localization/*`, `/platform/tenants/{id}/detail`, `/domains/{domainId}`, `/platform/plans`, `/config/platform-values`, `/platform/ui/theme`, `/modules/*/global-*`. | Every call returns `403 PLATFORM_ACCESS_REQUIRED`. |
| `TC-PLAT-026` | Platform Admin blocked from Tenant endpoints when no tenant selected | `admin@radiowavehub.com` (`tenantId=null`) | 1. Call `GET /api/app/users` or `/api/app/event-logs`. | Returns `403 TENANT_CONTEXT_REQUIRED` / `TENANT_MISMATCH`. |
| `TC-PLAT-027` | Non-privileged user can read `/countries`, `/countries/{id}/states`, `/languages` | `Employee` role | 1. Call lookup endpoints as Employee. | Returns `200` public/reference geography & language lists. |
| `TC-PLAT-028` | Platform Plans invalid inputs (`maxUsers <= 0`, blank code, duplicate code) | `/platform/plans` | 1. Submit invalid values. | `422` / `409`. |
| `TC-PLAT-029` | Platform User Update across wrong `tenantId` rejected (`404`) | User belongs to `DEMO`, pass `tenantId = DEMO2` | 1. Call `PUT /api/app/platform/users/{demoUserId}` with `tenantId = DEMO2`. | Returns `404` (`User is not a member of this tenant`). |
| `TC-PLAT-030` | Platform Audit / Tenant Detail cross-link integrity | Delete a domain or address in `/platform/tenants/:id` | 1. Reload `/platform/tenants/:id` & `/platform/tenants`. | Deleted domain/address stays removed; user count & KPIs stay consistent. |

---

### Suite 04: Multi-Tenant Isolation, Multi-Domain Resolution, RLS & Support Access (`F-01`, `F-02`, `J-02`, `J-09`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-ISO-001` | Multi-tenant session switching (`/connect/memberships` & `/connect/session/tenant`) | User in `DEMO` and `DEMO2` | 1. Switch tenant via `#tenant-switcher` or `/connect/session/tenant`. | Token & data strictly switch to target tenant. |
| `TC-ISO-002` | Spoofed `X-Tenant-Id` header rejected (`403 TENANT_MISMATCH`) | Authenticated in `DEMO` | 1. Send `X-Tenant-Id: <DEMO2_Id>`. | `403 TENANT_MISMATCH`. |
| `TC-ISO-003` | Cross-tenant read by foreign GUID returns `404` (no existence leak) | `DEMO` IDs (Doc, Queue, Workflow, Secret, Address) | 1. Request `DEMO` IDs from `DEMO2`. | Returns `404 NOT_FOUND`. |
| `TC-ISO-004` | Cross-tenant delete/mutate on `Addresses` (`DELETE /api/app/addresses/{id}`) | Address `A1` in `DEMO` | 1. As `DEMO2` admin, call `DELETE /api/app/addresses/{A1}`. | Returns `404` (via EF/RLS) or `403`; `A1` untouched. |
| `TC-ISO-005` | `Addresses` & `EventLogs` SQL Server RLS (`TenantStrictPolicy`) isolation | Records in `DEMO`, `DEMO2`, and Global (`TenantId=null`) | 1. Query `/api/app/event-logs` as `DEMO` admin (`tanvir.ahmed@erp.local`).<br>2. Query as `DEMO2` admin (`sabbir.rahman@erp.local`). | `DEMO` sees ONLY `DEMO` rows (never `Global` `TenantId=null` and never `DEMO2`); `DEMO2` sees ONLY `DEMO2` rows. |
| `TC-ISO-006` | `EventLogs` unhandled/handled API error attribution | Trigger `403`/`422` while authenticated in `DEMO` vs unauthenticated `/connect/token` | 1. Inspect `/platform/event-logs` and `DEMO` `/event-logs`. | `DEMO` error logs `TenantId = DEMO` (visible to `DEMO`); unauthenticated error logs `TenantId = null` (`Global`, visible ONLY to Platform Admin). |
| `TC-ISO-007` | Multi-domain host-based tenant resolution (`demo.erp.radiowavehub.com` vs `demo1.erp.radiowavehub.com`) | Multi-tenant user in `DEMO` and `DEMO2`, visiting `https://demo1.erp.radiowavehub.com` | 1. Open `https://demo1.erp.radiowavehub.com/login` & sign in without specifying `tenantId`.<br>2. Check active tenant context in header/dashboard. | **Expected requirement:** Incoming host `demo1.erp.radiowavehub.com` resolves `DEMO2` tenant context.<br>**Defect Risk in Code:** Backend does not query `GetByDomainAsync(Request.Host.Host)` during login — verify if `DEMO` is wrongly selected and log defect! |
| `TC-ISO-008` | Support Access Grant UI approve & revoke (`/support-access`) | Pending grant for `DEMO` | 1. Approve & revoke in `/support-access`. | `Pending -> Active -> Revoked`; audited. |
| `TC-ISO-009` | Assigned Support Engineer assumes grant (`15-min` scoped token) | Active grant assigned to Engineer E | 1. Call `POST /api/app/platform/support-access/grants/{id}/assume?tenantId={DEMO}`. | Issues 15m JWT (`support_grant_id`). |
| `TC-ISO-010` | Non-assigned engineer blocked from assuming grant | Grant for Engineer E | 1. Different Platform Admin attempts `/assume`. | `403 PERMISSION_DENIED`. |
| `TC-ISO-011` | Support grant scope permissions enforced strictly | Token with `users.read` only | 1. Call `/users` vs `/invitations` or `/secrets`. | `/users` -> `200`; out-of-scope -> `403`. |
| `TC-ISO-012` | Revoked or expired support grant immediately blocked | Revoked / expired token | 1. Call `/users`. | `403 SUPPORT_GRANT_EXPIRED_OR_REVOKED`. |
| `TC-ISO-013` | Tenant support-access timeline isolation | Grants in `DEMO` & `DEMO2` | 1. Inspect `/support-access` in each tenant. | Strict tenant isolation. |
| `TC-ISO-014` | Non-manager Tenant User cannot delete another user's Address (`OwnerType=User`) | Standard user U1 tries creating/editing address for `OwnerId = U2` | 1. `POST /api/app/addresses` (`OwnerType: "User"`, `OwnerId: U2`) by U1 lacking `users.manage`. | Rejected `403 PERMISSION_DENIED`. |
| `TC-ISO-015` | `Abp.CurrentTenant` & SQL `SESSION_CONTEXT` concurrency parity | Parallel `DEMO`/`DEMO2` traffic | 1. Fire concurrent requests across both tenants. | Zero leakage. |
| `TC-ISO-016` | Cross-tenant `OrganizationUnitId` rejected in Transfer/Invitation | `DEMO2` unit ID | 1. Pass `DEMO2` unit ID in `DEMO`. | `404`/`422`. |

---

### Suite 05: Users, Invitations, Admin Edit/Reset/MFA & Tenant Addresses Gap (`F-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-USR-001` | Users table loads paged tenant users with new `Edit` & `Enable/Disable MFA` actions | Logged in as `demo@erp.local` | 1. Open `/users`. | Renders users table, `<app-pager>`, and row actions: `Edit`, `Enable/Disable MFA`, `Suspend`, `Disable`, `Reactivate`, `Terminate`. |
| `TC-USR-002` | Tenant Admin **Edit User** inline form (`/users` -> `Edit`) | User `mahmudul.hasan@erp.local` | 1. Click `Edit` on row.<br>2. Update `Display name`, `Phone` (`+8801711000888`), `Employee ID`, `Preferred language: bn-BD`.<br>3. Submit `Save user`. | `PUT /api/app/users/{id}` succeeds, updates row, records `user.admin.update` audit. |
| `TC-USR-003` | Tenant Admin Edit User validation (required Phone, duplicate Email/EmployeeId) | On `/users` Edit form | 1. Try saving blank Phone (`422`), duplicate Email (`409`), or duplicate Employee ID (`409`). | Returns clean validation/conflict error (`422`/`409`). |
| `TC-USR-004` | Tenant Admin **Reset Password** (`/users` -> `Edit` -> `Reset password`) | Weak (`1234`) & strong (`ResetPass!2026`) | 1. Submit weak password -> `422`.<br>2. Submit strong password -> verify login with new password works & old password/JWT fail. | Updates password, rotates `SecurityStamp`, audits `user.admin.reset_password`. |
| `TC-USR-005` | Tenant Admin **Toggle MFA** (`/users` -> `Enable MFA` / `Disable MFA`) | Tenant user | 1. Click `Enable MFA` -> verify `mfaEnabled` becomes `true`.<br>2. Click `Disable MFA` -> verify `mfaEnabled` becomes `false` and clears secret. | Updates `MfaEnabled`, rotates `SecurityStamp`, audits `user.admin.mfa_*`. |
| `TC-USR-006` | Invite user by email with `bn-BD` locale & role (`/users`) | Valid `roleId` | 1. Fill Email, Role, DataScope, Locale `bn-BD`, click `Invite user`. | Queues `Invite` email in `/email-queue` (no inline SMTP) with `bn-BD` snapshot. |
| `TC-USR-007` | Invite user by Employee ID without email | `Employee ID: EMP-301` | 1. Submit without Email. | Succeeds with `employeeId`. |
| `TC-USR-008` | Invite validation when both Email & Employee ID blank or Role missing | Blank form | 1. Submit blank Invite. | `422 VALIDATION_FAILED`. |
| `TC-USR-009` | Pending Invitations table & Resend UI gap check | Pending invitation | 1. Check `/users` for Pending Invitations table & `Resend` button.<br>2. Test `POST /api/app/invitations/{id}/resend` via API. | API works; log missing UI table/button. |
| `TC-USR-010` | Accept invitation (`/invitations/accept`) with Phone & sign in | Pending token | 1. Fill token, displayName, **Phone (`+8801712345678`)**, password, `bn-BD`, submit. | Activates user & membership with saved phone; login loads `bn-BD`. |
| `TC-USR-011` | Reuse accepted or expired invitation token rejected | Used/expired token | 1. Re-submit `/invitations/accept`. | `409 INVITATION_ALREADY_USED` / `INVITATION_EXPIRED`. |
| `TC-USR-012` | Suspend, Disable & Reactivate user buttons (`/users`) | Non-self test user | 1. Click `Suspend`, `Disable`, `Reactivate`. | Transitions state, revokes sessions on suspend/disable, audits. |
| `TC-USR-013` | Terminate user & block invalid reactivation | Test user | 1. Click `Terminate`, then click `Reactivate`. | Terminate preserves history; post-termination reactivate returns `409 CONFLICT`. |
| `TC-USR-014` | Prevent accidental self-suspend/self-terminate in UI | Own row in `/users` | 1. Inspect own row action buttons. | Verify safeguard/confirmation against locking oneself out. |
| `TC-USR-015` | Tenant Admin cannot edit/reset password/toggle MFA for user in ANOTHER tenant | User ID belonging only to `DEMO2` | 1. As `DEMO` admin, call `PUT /api/app/users/{demo2UserId}` or `/reset-password` or `/mfa`. | Returns `404 NOT_FOUND` (`User is not a member of this tenant`). |
| `TC-USR-016` | Tenant Admin **Addresses** API (`POST/DELETE /api/app/addresses`) & missing Tenant UI gap | `DEMO` admin | 1. Check Tenant Console (`/users`, `/organization`, `/dashboard`) for Company/User Address CRUD UI.<br>2. Test `POST/DELETE /api/app/addresses` via API with `BD` & `Dhaka` state. | API saves & deletes tenant addresses cleanly; log UI gap that Tenant Admin Console has no Address management screen! |
| `TC-USR-017` | `orgUnitId` & `PhoneNumber` picker gap on Invite User form | `/users` | 1. Inspect Invite form fields. | Log UI gap that Invite form lacks `orgUnitId` and optional `Phone` fields. |
| `TC-USR-018` | Language preference persists via `/api/app/users/me/preferences` | Authenticated user | 1. Switch language -> clear storage -> re-login. | Loads saved `PreferredLanguage`. |
| `TC-USR-019` | Non-admin (`Employee`) denied user edit/reset/MFA/invite mutations | `Employee` role | 1. Call `PUT /api/app/users/{id}`, `/reset-password`, `/mfa`, `/invitations`. | Returns `403 PERMISSION_DENIED`. |
| `TC-USR-020` | Password policy validation on Admin Reset Password & Accept Invite | Weak passwords | 1. Submit `<8 chars`, `admin123`, no digit, no letter. | `422 VALIDATION_FAILED`. |

---

### Suite 06: Organization Structure, Positions, Effective-Dated Transfers & Reporting (`F-05`, `J-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-ORG-001` | Create full org unit hierarchy (`/organization`) | On `/organization` | 1. Create `BusinessUnit`, child `Branch`, child `Department`, child `Team`. | Persists parent links and displays units (note raw `parentId` GUID display gap). |
| `TC-ORG-002` | Reject duplicate org unit code in tenant | `GZP` exists in `DEMO` | 1. Create another unit `GZP`. | `409 ORG_CODE_CONFLICT`. |
| `TC-ORG-003` | Delete org unit (UI button gap + in-use protection) | Unused `TMP-1` vs referenced `DHK` | 1. Check UI for Delete button.<br>2. Call `DELETE /api/app/org/units/{id}` on `TMP-1` then `DHK`. | `TMP-1` deletes (`200`); `DHK` fails `409 ORG_UNIT_IN_USE`; log missing UI button. |
| `TC-ORG-004` | Create position linked to org unit (`/organization`) | Unit exists | 1. Submit Position `Code`, `Title`, `Grade`, `Unit`. | Added to Positions table. |
| `TC-ORG-005` | Effective-dated transfer closes prior assignment & opens new | `DHK`, `HR`, `EMP-500` | 1. Transfer `EMP-500` to `DHK` (`2026-01-01`), then to `HR` (`2026-07-01`). | `DHK` closes `2026-06-30`; `HR` opens `2026-07-01`+; history intact. |
| `TC-ORG-006` | Historical `asOf` query & Assignment History UI gap check | `EMP-500` transferred `2026-07-01` | 1. Check UI for assignment history lookup.<br>2. Query `/api/app/org/employees/EMP-500/assignment?asOf=2026-06-30` & `2026-07-01` + `/assignments`. | API returns `DHK` then `HR`; log missing history UI. |
| `TC-ORG-007` | Reject overlapping assignment date | Active from `2026-07-01` | 1. Submit Transfer with `2026-05-01`. | `409 ASSIGNMENT_OVERLAP`. |
| `TC-ORG-008` | Transfer `positionId` selector & User-vs-Employee boundary | `EMP-EXT-9` (no login `User`) | 1. Transfer via API with `positionId`.<br>2. Check UI for `positionId` selector. | Works without `User`; log missing UI selector. |
| `TC-ORG-009` | Create Primary, Secondary & Matrix reporting lines | `EMP-500`, `MGR-1`, `MGR-2` | 1. Add `Primary` & `Matrix` (`Acting`/`Delegated`). | `asOf=2026-06-01` returns both; `2027-01-05` returns Primary only. |
| `TC-ORG-010` | Reporting Lines table UI gap & invalid effective range | On `/organization` | 1. Check UI for reporting table.<br>2. Submit `To < From`. | `422 INVALID_EFFECTIVE_RANGE`; log missing table. |
| `TC-ORG-011` | Bangla Unicode org & position names | On `/organization` | 1. Create unit `চট্টগ্রাম কারখানা` & position `উৎপাদন কর্মকর্তা`. | Intact UTF-8 Bangla. |
| `TC-ORG-012` | Org tree cache invalidation after write | Units cached | 1. Create unit -> query `/org/units`. | New unit included immediately. |
| `TC-ORG-013` | Blank code/name or missing target unit rejected | On `/organization` | 1. Submit empty Target unit. | `422 VALIDATION_FAILED`. |
| `TC-ORG-014` | Non-privileged user denied org mutations | `Employee` role | 1. Attempt unit/position/transfer creation. | `403 PERMISSION_DENIED`. |
| `TC-ORG-015` | Query unknown employee reference | `EMP-UNKNOWN-999` | 1. `GET /api/app/org/employees/EMP-UNKNOWN-999/assignments`. | Empty/`404`, no `500`. |
| `TC-ORG-016` | Prevent circular parent org hierarchy | Unit `U1` | 1. Attempt cycle. | Rejected cleanly. |

---

### Suite 07: Layered Authorization, Permissions Catalog, 9 Data Scopes, ABAC, Limits & Delegations (`F-06`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUTHZ-001` | Create role & verify permissions catalog UX (`/roles`) | On `/roles` | 1. Check if Permissions Catalog (`GET /api/app/permissions`) renders as checkboxes.<br>2. Create `FIN_VIEW` with `organization.read,users.read`. | Role saved; log UX gap if blind CSV typing required. |
| `TC-AUTHZ-002` | Reject duplicate role code | `FIN_VIEW` exists | 1. Re-create `FIN_VIEW`. | `409 CONFLICT`. |
| `TC-AUTHZ-003` | Role assignment form & table readability (`/roles`) | Membership & role | 1. Assign role with `Branch` scope.<br>2. Inspect tables for raw UUIDs vs names. | Saved cleanly; log raw GUID UX defect. |
| `TC-AUTHZ-004` | All 9 Data Scopes (`Own`, `Assigned`, `DirectReports`, `Team`, `Department`, `Branch`, `BusinessUnit`, `AllTenant`, `Explicit`) | Users per scope | 1. Assign each scope & verify filtering; reject `GlobalAll`. | Valid scopes persist & filter; invalid fails `422`. |
| `TC-AUTHZ-005` | Approval Limit creation & BDT enforcement (`/roles`) | Limit `50,000 BDT` | 1. Approve `<= 50,000` vs `> 50,000`. | Over-limit denied `403`. |
| `TC-AUTHZ-006` | Delegations table missing in UI (`AdminSectionComponent`) | Delegation exists | 1. Create delegation on `/roles`; inspect DOM. | API & `load()` work, but **no Delegations table in template** (`defect`). |
| `TC-AUTHZ-007` | Expired or invalid delegation window denied | Past / reversed dates | 1. Test expired approval & `ends < starts`. | `403 DELEGATION_EXPIRED` / `422`. |
| `TC-AUTHZ-008` | ABAC Data Access Policies (`POST /api/app/data-access-policies`) | Tenant Admin | 1. Check UI for ABAC; create rule via API. | API enforces ABAC (`403`); log missing UI. |
| `TC-AUTHZ-009` | Permission cache invalidation on role/permission edit | Signed-in user | 1. Remove permission -> call endpoint immediately. | Denied `403` immediately. |
| `TC-AUTHZ-010` | SoD — No self-approval | Submitter also Manager | 1. Submitter clicks `Approve`. | `403 SELF_APPROVAL_NOT_ALLOWED`. |
| `TC-AUTHZ-011` | Direct API call without UI denied by server | User lacking `secrets.manage` | 1. Call `GET /api/app/secrets`. | `403 PERMISSION_DENIED` + audit. |
| `TC-AUTHZ-012` | Negative or zero Approval Limit rejected | On `/roles` | 1. Submit `0` or `-100`. | `422 VALIDATION_FAILED`. |
| `TC-AUTHZ-013` | Non-admin denied `/roles` access | `Employee` role | 1. Open `/roles`. | `403 PERMISSION_DENIED`. |
| `TC-AUTHZ-014` | Cross-tenant role assignment blocked | `DEMO` role + `DEMO2` membership | 1. Mix tenants in `/roles/assignments`. | Rejected (`404`/`403`). |
| `TC-AUTHZ-015` | `GET /api/app/permissions` lists full catalog | Tenant Admin | 1. Call `/api/app/permissions`. | Full catalog returned. |
| `TC-AUTHZ-016` | Inactive membership denied regardless of role | Suspended membership | 1. Call endpoint. | `403`. |

---

### Suite 08: Scoped Configuration, `Auth:RememberMeDays`, Versioning & Secret References (`F-07`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CFG-001` | Tenant Config Definitions table (`/configuration`) | On `/configuration` | 1. Open `/configuration`. | Lists seeded definitions (`Auth:RememberMeDays`, `UI:Theme`, `Security:MinimumPasswordLength`, BD defaults, `DispatchIntervalSeconds`, `Pagination:DefaultPageSize`). |
| `TC-CFG-002` | Save Tenant/Branch/Module/User value (`/configuration`) | On `/configuration` | 1. Save `Pagination:DefaultPageSize = 30` at `Tenant` scope. | Persists versioned config. |
| `TC-CFG-003` | Mandatory non-overridable minimum enforced | `Security:MinimumPasswordLength` (`8`) | 1. Try setting `Tenant` value `4`. | `422 CONFIG_MINIMUM_VIOLATION` / `VALIDATION_FAILED`. |
| `TC-CFG-004` | Validation regex enforced | `Localization:DefaultLanguage` | 1. Set `es-ES`. | `422 VALIDATION_FAILED`. |
| `TC-CFG-005` | 5-level scope precedence & `/config/resolve` UI gap | Key set across scopes | 1. Call `/api/app/config/resolve?key=...&branch=...&module=...`.<br>2. Check `/configuration` UI. | Most specific scope wins; log missing UI resolver. |
| `TC-CFG-006` | Effective-dated configuration history (`/config/history`) UI gap | Multi-version key | 1. Call `/api/app/config/history?key=...`; check UI. | History intact; log missing UI history viewer. |
| `TC-CFG-007` | Create Config Definition (`POST /api/app/config/definitions`) | Tenant Admin | 1. Create via API; check Tenant UI. | Created cleanly; log missing UI form. |
| `TC-CFG-008` | Tenant Admin blocked from saving `Scope: Platform` | `demo@erp.local` on `/configuration` | 1. Submit `Scope: Platform`. | `403 PLATFORM_ACCESS_REQUIRED`. |
| `TC-CFG-009` | Save secret & verify masked hint (zero raw leakage) | `/configuration` Secrets | 1. Save secret -> check table, API, audit, metrics. | Shows `MaskedHint` only; zero raw secrets anywhere. |
| `TC-CFG-010` | Rotate secret increments version (`/configuration`) | Saved secret | 1. Rotate secret. | Version increments, new hint shown, audited. |
| `TC-CFG-011` | Empty secret save/rotate rejected | Secrets form | 1. Submit blank value. | `422 VALIDATION_FAILED`. |
| `TC-CFG-012` | Cross-tenant secret access/rotation blocked | `DEMO` secret ID | 1. `DEMO2` attempts GET/rotate. | `404 NOT_FOUND`. |
| `TC-CFG-013` | Non-admin denied secrets | `Employee` role | 1. Call `/api/app/secrets`. | `403 PERMISSION_DENIED`. |
| `TC-CFG-014` | Config write invalidates tenant config cache | Cached value | 1. Update -> resolve immediately. | Returns new value. |

---

### Suite 09: Queued Email Outbox, ABP 60s Dispatcher & Localized Templates (`F-08`, `F-09`, `F-10`, `AMD-03`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-MAIL-001` | Send Test Email enqueues to DB (no inline SMTP) | On `/email-queue` | 1. Send test email (`bn-BD`).<br>2. Check queue table immediately. | Fast queued response; row `Queued` with `bn-BD` snapshot; no inline SMTP. |
| `TC-MAIL-002` | Configure email provider via `SecretReference` & missing table check | Saved secret | 1. Save provider.<br>2. Check UI for Providers table vs `GET /api/app/email/providers`. | Saved without plaintext password; log missing Providers table in UI. |
| `TC-MAIL-003` | Enqueue custom email with priority & locale | On `/email-queue` | 1. Enqueue with `Priority: 1`, `Locale: bn-BD`. | Persists `Queued`, `Priority: 1`, `Locale: bn-BD`. |
| `TC-MAIL-004` | ABP Background Worker scheduled dispatcher defaults to 60s | `DispatchIntervalSeconds=60` | 1. Enqueue email.<br>2. Verify `/metrics` (`intervalSeconds: 60`) & wait ~65s. | Dispatched within ~60s cycle; status updated & attempt recorded. |
| `TC-MAIL-005` | Configurable dispatcher interval override | `DispatchIntervalSeconds=15` | 1. Check `/metrics` & latency. | Dispatches within ~15s. |
| `TC-MAIL-006` | Inspect email detail & delivery attempt history (UI gap check) | Dispatched ID | 1. Call `GET /api/app/email-queue/{id}` & `/attempts`; check UI. | API returns detail & attempts; log missing UI modal. |
| `TC-MAIL-007` | Admin Cancel queued email from UI (`/email-queue`) | `Queued` row | 1. Click `Cancel` -> wait across cycle. | `Cancelled`; never sent; audited. |
| `TC-MAIL-008` | Admin Retry Failed/DeadLettered email from UI | `DeadLettered`/`Failed` row | 1. Click `Retry`. | Returns to `Queued`; audited. |
| `TC-MAIL-009` | Future `ScheduledForUtc` holds message until due | `scheduledForUtc = now + 5m` | 1. Inspect before & after due time. | Stays `Queued` until due. |
| `TC-MAIL-010` | Priority ordering prevents transactional starvation | 5 low (`10`) + 1 high (`1`) | 1. Check attempt timestamps. | Priority `1` sends first. |
| `TC-MAIL-011` | Transient failures retry with backoff+jitter -> `DeadLettered` | Failing provider | 1. Observe attempts -> `MaxAttempts`. | Moves to `DeadLettered`, increments `/platform/monitoring` `deadLetterCount`. |
| `TC-MAIL-012` | Email Suppression creation & enforcement | On `/email-queue` | 1. Add suppression `bounced@erp.local`.<br>2. Enqueue to it; check UI for Suppressions table. | Suppressed; log missing Suppressions table in UI. |
| `TC-MAIL-013` | Save & Publish localized email template (`bn-BD` / `en`) | Templates form | 1. Create `LeaveNotice` (`bn-BD`), click `Publish`. | `Draft -> Published`; audited. |
| `TC-MAIL-014` | Reject invalid template placeholders (`422 TEMPLATE_PLACEHOLDER_INVALID`) | Templates form | 1. Submit `{{name`. | `422 TEMPLATE_PLACEHOLDER_INVALID`. |
| `TC-MAIL-015` | Template locale fallback to `en` when `bn-BD` missing | `en`-only template | 1. Enqueue `bn-BD`. | Falls back cleanly to `en`. |
| `TC-MAIL-016` | Idempotency key deduplication on enqueue/test | Same `Idempotency-Key` | 1. Repeat identical, then modified body. | 1st replays; 2nd `409 IDEMPOTENCY_CONFLICT`. |
| `TC-MAIL-017` | Multi-tenant provider & credential isolation | `DEMO` & `DEMO2` providers | 1. Dispatch in both tenants. | Zero cross-tenant credential reuse. |
| `TC-MAIL-018` | Multi-instance concurrent lease safety | 2+ instances | 1. Enqueue 20 emails concurrently. | Zero duplicate sends. |
| `TC-MAIL-019` | Retention cleanup prunes expired queue rows | Expired rows | 1. Run cleanup. | Expired rows removed per policy. |
| `TC-MAIL-020` | Dispatcher health & monitoring charts | Running system | 1. Inspect `/platform/monitoring` & `/health/ready`. | Live charts & heartbeat match queue. |
| `TC-MAIL-021` | Invalid recipient email validation | `/email-queue` | 1. Submit `not-an-email`. | `422 VALIDATION_FAILED`. |
| `TC-MAIL-022` | Non-admin denied email queue APIs | `Employee` role | 1. Access endpoints. | `403 PERMISSION_DENIED`. |

---

### Suite 10: Multilanguage (`bn-BD`/`en`), Language Packs, Matrix XML Sync & Bangla PDFs (`F-18`, `AMD-02`, `J-08`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-LOC-001` | Platform Language Packs list & Add Language Pack (`/platform/localization`) | On `/platform/localization` | 1. Verify seeded `en` & `bn-BD` chips.<br>2. Add `Code: ar-SA`, `Name: Arabic`, `NativeName: العربية`, check `RTL`, submit.<br>3. Verify duplicate `ar-SA` (`409`) & invalid code `123` (`422`). | `POST /api/app/platform/localization/languages` persists `LanguagePack`, invalid code fails `422`, duplicate fails `409`, RTL flag saved. |
| `TC-LOC-002` | Platform Localization Matrix edit & **XML Synchronization** (`/platform/localization`) | On `/platform/localization` | 1. Edit cell `Core:app.title` for `bn-BD` or `en` (or test key) and click `Save`.<br>2. Verify DB persistence, cache invalidation, and XML file `App_Data/Localization/{locale}.xml` contains `<string key="Core:...">...</string>`. | `PUT /api/app/platform/localization/resources` publishes immediately, syncs XML file cleanly, emits `localization.resource.update` audit, invalidates cache. |
| `TC-LOC-003` | Save cell for non-existent language pack rejected (`422`) | `PUT /api/app/platform/localization/resources` | 1. Submit `locale: "zz-ZZ"`. | Rejected `422` (`Language pack does not exist`). |
| `TC-LOC-004` | Tenant Localization Admin Matrix API (`/api/app/localization/admin/matrix`, `/admin/resources`) vs Tenant UI parity | Tenant Admin (`demo@erp.local`) | 1. Open `/localization` in Tenant Console.<br>2. Inspect table columns & edit UX vs `/api/app/localization/admin/matrix`. | **Tenant UI gap:** Tenant `/localization` still renders the old flat table **omitting the `Text` column** instead of using the admin matrix endpoints (`PUT /api/app/localization/admin/resources`)! |
| `TC-LOC-005` | Tenant flat Localization CRUD (`/localization`): Create, Publish & Retire | On Tenant `/localization` | 1. Create `Core` / `custom.banner` / `bn-BD` / `স্বাগতম`.<br>2. Publish -> Retire. | Transitions `Draft -> Published -> Retired` and audits. |
| `TC-LOC-006` | Localization completeness check (`/dashboard` + `/localization/check`) | Dashboard | 1. Verify `bn-BD/en complete` card & `/api/app/localization/check`. | `complete: true` when baseline keys exist in both `bn-BD` and `en`. |
| `TC-LOC-007` | ABP `/api/abp/application-localization` serves `bn-BD` & `en` | Unauthenticated/auth | 1. Request `?cultureName=bn-BD` & `en`. | Returns `Erp` texts & matching `currentCulture`. |
| `TC-LOC-008` | Locale resolution precedence (`X-Locale > Accept-Language > User > Tenant > en`) | User=`en`, Tenant=`bn-BD` | 1. Call `/localization/resolve` varying headers & `xx-YY`. | Exact precedence + `X-Resolved-Locale` header. |
| `TC-LOC-009` | Stable error codes + localized Bangla/English messages | Trigger `401`, `403`, `422` | 1. Repeat in `en` and `bn-BD`. | `code` invariant; `message` localized. |
| `TC-LOC-010` | UTC persistence & `Asia/Dhaka` display | `/dashboard` & `/audit` | 1. Compare `#local-time` vs UTC timestamps. | Stored UTC; displayed `Asia/Dhaka` (+6h). |
| `TC-LOC-011` | `BDT` currency & Bangla numerals formatting | `/dashboard` & `/workflows` | 1. Toggle `en` vs `bn-BD`. | Formats display while stored numeric values remain invariant. |
| `TC-LOC-012` | Bangla PDF rendering (`POST /api/app/localization/pdf`) | Authenticated | 1. Send Bangla conjuncts (`বাংলাদেশ শ্রম আইন ২০০৬ — ক্ষ, জ্ঞ, শ্র`) to `/localization/pdf`. | Valid PDF with embedded Bangla font; log missing PDF test button in UI. |
| `TC-LOC-013` | Bangla Unicode normalization & search collation | Bangla records | 1. Search `/api/app/search?q=বাংলাদেশ`. | Accurate NFC match. |
| `TC-LOC-014` | UTF-8 CSV/XLSX round-trip | Bangla `তানভীর আহমেদ` | 1. Export & dry-run re-import. | Zero corruption. |
| `TC-LOC-015` | Cross-tenant custom localization resource & matrix isolation | `DEMO` tenant override | 1. Save cell via `/api/app/localization/admin/resources` in `DEMO`.<br>2. Read matrix in `DEMO2`. | `DEMO2` never receives `DEMO` tenant-scoped override. |
| `TC-LOC-016` | Localization cache hit & publish invalidation | Same key read twice then saved | 1. Read twice -> save cell -> read again. | Read #2 hits cache; Read #3 gets new text immediately. |
| `TC-LOC-017` | `Publish` on `Retired` resource | Retired resource | 1. Click `Publish`. | Clean `409`/`422`, no `500`. |
| `TC-LOC-018` | Blank `Key` rejected on matrix/flat save | Localization APIs | 1. Submit empty `key`. | `422 VALIDATION_FAILED`. |
| `TC-LOC-019` | Non-admin denied localization admin endpoints | `Employee` role | 1. Call `/api/app/localization/admin/*` or `/platform/localization/*`. | `403 PERMISSION_DENIED`. |
| `TC-LOC-020` | Remote localization fetch failure fallback | Blocked fetch | 1. Simulate failed fetch. | Bundled `I18nService` remains active. |
| `TC-LOC-021` | Balanced `bn-BD` / `en` completeness after adding new XML-synced key in `en` only | Add `en` key via matrix without `bn-BD` | 1. Save `en` only -> check `/localization/check`.<br>2. Save matching `bn-BD` -> re-check. | Unbalanced key flips completeness `false`; adding `bn-BD` restores `true`! |
| `TC-LOC-022` | Hardcoded Platform nav label check (`Localization`, `Event Logs`) | Platform Console in `bn-BD` | 1. Switch Platform Console to `বাংলা`. | Verify whether `Localization` & `Event Logs` sidebar items render translated Bangla or untranslated English! |

---

### Suite 11: Bangladesh Jurisdiction, 64 Districts & Labour-Law Compliance (`F-19`, `AMD-01`, `J-06`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-LGL-001` | Seeded Bangladesh legal rules start in `PendingLegalReview` / `Draft` | Seeded tenant | 1. Inspect `/legal` & versions/templates. | `BD-LABOUR-*` in `PendingLegalReview`, templates in `Draft`. |
| `TC-LGL-002` | Create legal rule set from `/legal` UI | On `/legal` | 1. Create `BD-LABOUR-MATERNITY`. | Added to table. |
| `TC-LGL-003` | Create, Approve & Retire Legal Rule Version (UI gap + API) | Rule set ID | 1. Create Draft v1 -> approve blank ref (`422 LEGAL_REVIEW_REQUIRED`) -> approve `BD-LR-2026-01` -> retire; check UI. | Enforces review ref & lifecycle; log missing UI Version/Approve/Retire controls. |
| `TC-LGL-004` | Effective-dated historical resolution (`asOf`) | Approved v1 (`2026`) & v2 (`2027`) | 1. Resolve `2026-12-31` & `2027-01-02`. | Resolves v1 and v2 respectively. |
| `TC-LGL-005` | Mandatory Bangladesh legal minimum enforcement (`422 LEGAL_MINIMUM_VIOLATION`) | Approved `annualLeaveDaysMin = 20` | 1. Validate tenant value `15`. | Rejects `422 LEGAL_MINIMUM_VIOLATION` naming rule & version; log missing UI validator. |
| `TC-LGL-006` | Stricter tenant policy accepted | Min `20` | 1. Validate `25`. | Accepted (`200`). |
| `TC-LGL-007` | Missing / unapproved rule fails closed | `Draft`-only rule | 1. Validate tenant policy. | `422 LEGAL_RULE_UNAVAILABLE` / `NOT_FOUND`. |
| `TC-LGL-008` | Create & Approve Statutory Calendar (`bn-BD` / `en`) | On `/legal` | 1. Create 2026 holiday calendar; test approve API & check UI. | Approval requires review ref; log missing Approve UI button. |
| `TC-LGL-009` | Resolve calendar `asOf` in `bn-BD` & `en` | Approved calendar | 1. `GET /api/app/legal/calendars/resolve?asOf=2026-03-26&locale=bn-BD` & `en`. | Returns localized holiday & rest-day info. |
| `TC-LGL-010` | Statutory templates CRUD, approval & bilingual render | `/legal` | 1. Create/approve/render `bn-BD` & `en` templates via API; check UI. | Renders Bangla/English cleanly; log missing UI controls. |
| `TC-LGL-011` | Qualified legal sign-off (`POST/GET /api/app/legal/signoffs`) | Approved version | 1. Record sign-off via API; check UI. | Persists sign-off; log missing UI. |
| `TC-LGL-012` | "Not legal advice" disclaimer metadata | Approved rule | 1. Inspect `/legal/rules/resolve`. | Includes disclaimer & signoff metadata. |
| `TC-LGL-013` | Tenant BD defaults (`BD`, `BDT`, `Asia/Dhaka`, `bn-BD,en`) | Provisioned tenant | 1. Check `/platform/tenants/:id` & Dashboard. | Defaults enforced. |
| `TC-LGL-014` | Bangladesh 64 Districts lookup accuracy | `BD` Country ID | 1. Query `/api/app/countries/{bdId}/states`. | Returns all 64 Bangladesh districts with `NameEn`/`NameBn`. |
| `TC-LGL-015` | Ambiguous overlapping approved versions rejected | Overlapping dates | 1. Attempt overlapping approval. | `422`/`409 LEGAL_RULE_AMBIGUOUS`. |
| `TC-LGL-016` | Statutory numbering hook | Sequence `NoGaps` + hook | 1. Create & allocate. | Enforces hook & audits. |
| `TC-LGL-017` | Malformed `ParametersJson` rejected | Versions endpoint | 1. Submit `{bad`. | `422 VALIDATION_FAILED`. |
| `TC-LGL-018` | Non-admin denied legal mutations | `Employee` role | 1. Attempt create/approve. | `403 PERMISSION_DENIED`. |

---

### Suite 12: Hash-Chained Audit, Global vs Tenant Event Logs, Retention, Legal Hold & Exports (`F-12`, `F-23`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUD-001` | Admin actions emit hash-chained audit events (`/audit`) | Actions on `/users`, `/roles`, `/configuration` | 1. Open `/audit` -> inspect paged table. | Lists `SequenceNumber`, `Action`, `ResourceType`, `Outcome`, `OccurredAtUtc`, zero secrets. |
| `TC-AUD-002` | Verify audit hash chain from UI (`/audit`) | On `/audit` | 1. Click `Verify`. | Intact hash chain confirmed (`valid: true`). |
| `TC-AUD-003` | ABP `ErpAbpAuditLogContributor` / `ErpAbpAuditStore` integration | `/api/app/*` proxy actions | 1. Run proxy mutations -> inspect `/audit` & `/platform/audit`. | Logged with correlation IDs. |
| `TC-AUD-004` | Tenant Event Logs (`/event-logs` via `/audit` button) | Trigger tenant `403`/`422` error in `DEMO` | 1. Click `Event logs` on `/audit`.<br>2. Inspect columns (`Time`, `Scope`, `Severity`, `Source`, `Event`, `Message`, `Correlation`, `Details`). | Displays `Tenant` badge events (`Warning`/`Error`) strictly for `DEMO`; zero `Global` or `DEMO2` rows. |
| `TC-AUD-005` | Platform Event Logs (`/platform/event-logs`) shows Global + Tenant errors | Platform Admin | 1. Open `/platform/event-logs`.<br>2. Post test event via `POST /api/app/platform/event-logs` (`TenantId: null` vs `DEMO`). | Shows both `Global` and `Tenant` scoped event logs cleanly. |
| `TC-AUD-006` | `ApiExceptionMiddleware` logs 500 unhandled errors as `Error` severity | Simulated server error or 5xx | 1. Inspect `EventLogs` after 500. | Logged with `Severity: Error`, `EventType: INTERNAL_ERROR`, `CorrelationId` (no secrets). |
| `TC-AUD-007` | Non-admin user denied/scoped on Event Logs (`GET /api/app/event-logs`) | `Employee` role | 1. Call `GET /api/app/event-logs` as `Employee`. | Verify whether `Employee` should be restricted from viewing tenant error logs (currently `RequireAuthAsync()` + `RequireTenant()` allows any authenticated tenant member to read `/api/app/event-logs` — log security check!). |
| `TC-AUD-008` | Tenant audit isolation | Events in `DEMO` & `DEMO2` | 1. View `/audit` in `DEMO`. | Only `DEMO` events listed. |
| `TC-AUD-009` | Save retention policy (`/audit`) | On `/audit` | 1. Set `Documents`, `90` days, save. | Listed in Retention Policies table. |
| `TC-AUD-010` | Retention cleanup skips Legal Hold documents | Held vs unheld expired docs | 1. Call `POST /api/app/retention/cleanup-documents`; check UI. | Held doc retained, unheld deleted; log missing UI cleanup button. |
| `TC-AUD-011` | Tenant data export request & blob download (`/bulk`) | On `/bulk` | 1. Download `json` then `csv` export. | Valid file downloaded, zero secrets/hashes. |
| `TC-AUD-012` | Expired, invalid, or cross-tenant export download denied | `DEMO` export ID | 1. Attempt bad token or as `DEMO2`. | `404`/`403` + audit. |
| `TC-AUD-013` | Negative retention days rejected | On `/audit` | 1. Submit `-1` or `0`. | `422 VALIDATION_FAILED`. |
| `TC-AUD-014` | Non-admin denied `/audit` & retention | `Employee` role | 1. Open `/audit`. | `403 PERMISSION_DENIED`. |

---

### Suite 13: Workflow & Approvals Engine (`F-11`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-WF-001` | Create workflow definition (`/workflows`) | On `/workflows` | 1. Submit `EXP_CLAIM`, v1, JSON steps/conditions. | Listed in Definitions table. |
| `TC-WF-002` | Dry-run simulation (`/workflows`) | `EXP_CLAIM` | 1. Click `Simulate` for `75000`. | Routing preview without persisting instance. |
| `TC-WF-003` | Submit workflow instance (`/workflows`) | User A | 1. Submit `25000 BDT`. | Created & formatted via `formatMoney()`. |
| `TC-WF-004` | Self-approval blocked (`403 SELF_APPROVAL_NOT_ALLOWED`) | User A's instance | 1. User A clicks `Approve`. | `403 SELF_APPROVAL_NOT_ALLOWED`. |
| `TC-WF-005` | Multi-step approve by User B | User B within limit | 1. User B clicks `Approve`. | Advances/approves & records transition. |
| `TC-WF-006` | Reject & missing Resubmit / Transition History UI check | Pending instance | 1. Reject -> check UI for custom reject comment, transition history, and `Resubmit`. | API resubmit works; log missing UI controls. |
| `TC-WF-007` | Cancel workflow instance (`/workflows`) | Pending instance | 1. Cancel, then click `Approve`. | `Cancelled`; approve fails `409`. |
| `TC-WF-008` | Exceeding approver BDT limit denied | Limit `10,000`, claim `25,000` | 1. Click `Approve`. | Denied `403`. |
| `TC-WF-009` | Delegation-backed approval | Active delegation B -> C | 1. User C approves. | Succeeds with delegation audit. |
| `TC-WF-010` | Terminal instance approve/reject rejected | `Approved` instance | 1. Click `Approve`/`Reject`. | `409 CONFLICT`. |
| `TC-WF-011` | Cross-tenant workflow isolation | `DEMO` instance ID | 1. `DEMO2` queries/approves. | `404 NOT_FOUND`. |
| `TC-WF-012` | Malformed JSON steps rejected | `/workflows` | 1. Submit `{bad`. | `422 VALIDATION_FAILED`. |

---

### Suite 14: Documents (`FormData`/Blob), Number Sequences & Scheduled Jobs (`F-13`, `F-14`, `F-15`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-OPS-001` | Upload valid PDF via ABP `DocumentsService` (`/api/app/documents/`) | On `/documents` | 1. Upload `.pdf`. | `201 Created`, appears in table. |
| `TC-OPS-002` | Reject `.exe`/disallowed file type | On `/documents` | 1. Upload `test.exe`. | `415 FILE_TYPE_NOT_ALLOWED`. |
| `TC-OPS-003` | Version chain (`previousVersionId`) & missing versions viewer check | Doc `D1` | 1. Upload `D2` with `previousVersionId = D1.id`.<br>2. Check UI for version history. | `D2` gets `version: 2`; log missing UI history viewer. |
| `TC-OPS-004` | Download document via ABP `DocumentsService` (`responseType: 'blob'`) | Bangla PDF `চুক্তি.pdf` | 1. Click `Download`. | Intact non-corrupt PDF downloaded. |
| `TC-OPS-005` | Legal Hold toggle & Delete protection (`/documents`) | Doc `D1` | 1. Toggle `Hold` -> `Delete` (`409`) -> unhold -> `Delete` (`200`). | Held blocks delete; log missing `Legal Hold` badge column. |
| `TC-OPS-006` | Upload with no file selected | `/documents` | 1. Submit empty. | Friendly `FILE_REQUIRED` alert. |
| `TC-OPS-007` | Create Number Sequence & Allocate sequentially (`/numbering`) | `/numbering` | 1. Create `INV-DHK-`, allocate twice. | `INV-DHK-0001`, `INV-DHK-0002`. |
| `TC-OPS-008` | Concurrent Number Sequence allocation | `INV-DHK-` | 1. 10 parallel `/allocate` calls. | 10 unique sequential values. |
| `TC-OPS-009` | `NoGaps` sequence with statutory hook | `/numbering` | 1. Create `NoGaps` + `BD-REG`. | Persists & enforces gap policy. |
| `TC-OPS-010` | Invalid padding (`<= 0`) rejected | `/numbering` | 1. Submit `0`. | `422 VALIDATION_FAILED`. |
| `TC-OPS-011` | Create Scheduled Job in `Asia/Dhaka` (`/jobs`) | `/jobs` | 1. Create recurring cron job. | Added to table. |
| `TC-OPS-012` | Execute Scheduled Job & missing Execution History UI check | Job row | 1. Click `Execute`; check UI for execution history. | Executes; log missing UI history viewer. |
| `TC-OPS-013` | Job transient failure triggers retry history | Job ID | 1. `POST .../execute?transientFailure=true`. | Records failed attempt & retry. |
| `TC-OPS-014` | Cancel Scheduled Job blocks future runs | Job row | 1. Cancel -> Execute. | `Cancelled`; `409`. |
| `TC-OPS-015` | Job creation idempotency | Same `idempotencyKey` | 1. Submit twice. | Single job created. |
| `TC-OPS-016` | Non-admin denied docs/numbering/jobs | `Employee` role | 1. Attempt mutations. | `403 PERMISSION_DENIED`. |
| `TC-OPS-017` | Download non-existent doc ID | Random GUID | 1. `GET /api/app/documents/{guid}/download`. | `404 NOT_FOUND`. |
| `TC-OPS-018` | Cross-tenant doc/sequence/job isolation | `DEMO` IDs | 1. `DEMO2` requests `DEMO` IDs. | `404 NOT_FOUND`. |

---

### Suite 15: API Clients, Webhooks, Entitlements, Global Search, Notifications & Rate Limits (`F-15`, `F-16`, `F-26`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-INT-001` | Create API client shows one-time secret once (`/integrations`) | `/integrations` | 1. Create client -> note secret -> refresh. | Shown once on create; never later. |
| `TC-INT-002` | Rotate API client secret (`/integrations`) | Client row | 1. Click `Rotate secret`. | New one-time secret shown; old invalidated. |
| `TC-INT-003` | Webhook subscription & missing delivery/secret UI check | `/integrations` | 1. Create webhook -> test `/deliveries` API -> check UI. | Subscription saved; log missing delivery/secret UI. |
| `TC-INT-004` | Reject unsafe webhook URL (`javascript:` / invalid) | `/integrations` | 1. Submit bad URL. | `422 VALIDATION_FAILED`. |
| `TC-INT-005` | Save & list Feature Entitlements (`/entitlements`) | `/entitlements` | 1. Save `module:hr.employees`, `Limit: 250`. | Updates table & invalidates cache. |
| `TC-INT-006` | Server-side Entitlement Gate (`403 ENTITLEMENT_REQUIRED`) | Disable `module:core.documents` | 1. Open `/documents` & `GET /api/app/documents`. | `403 ENTITLEMENT_REQUIRED`. |
| `TC-INT-007` | Expired entitlement treated as disabled | Past `ExpiresAtUtc` | 1. Verify denied. | Treated disabled. |
| `TC-INT-008` | Global Search (`/api/app/search`) UI absence & permission/tenant filtering | `DEMO` & `DEMO2` records | 1. Check UI for Search bar; test API across permissions. | Filtered by perms & tenant; log missing Search UI. |
| `TC-INT-009` | Bangla Global Search query | `ঢাকা` record | 1. `GET /api/app/search?q=ঢাকা`. | Accurate Bangla matches. |
| `TC-INT-010` | Empty Search query rejected | Authenticated | 1. `GET /api/app/search?q=`. | `422 VALIDATION_FAILED`. |
| `TC-INT-011` | Create, Read & Archive in-app notifications (`/notifications`) | `/notifications` | 1. Create (`bn-BD`), `Read`, `Archive`. | `Unread -> Read -> Archived`. |
| `TC-INT-012` | Cross-user notification isolation | User A notification | 1. User B calls `.../read`. | `404 NOT_FOUND`. |
| `TC-INT-013` | Rate Limit (`429 RATE_LIMIT_EXCEEDED` + `Retry-After`) | Burst traffic | 1. Exceed `PermitLimit`. | `429` + `Retry-After`. |
| `TC-INT-014` | Idempotency conflict (`409 IDEMPOTENCY_CONFLICT`) | Write endpoint | 1. Reuse key with different body. | `409 IDEMPOTENCY_CONFLICT`. |
| `TC-INT-015` | Search never leaks `PasswordHash` / MFA secrets | `/api/app/search?q=demo` | 1. Inspect JSON. | Zero sensitive auth fields. |
| `TC-INT-016` | Non-admin denied `/integrations` & `/entitlements` | `Employee` role | 1. Open routes. | `403 PERMISSION_DENIED`. |
| `TC-INT-017` | OpenAPI contract matches live `/api/app/*` routes | Running API | 1. `GET /openapi/v1.json`. | Valid OpenAPI listing new PlatformAdmin endpoints. |
| `TC-INT-018` | Cross-tenant API client/webhook isolation | `DEMO` IDs | 1. `DEMO2` attempts rotate/deliver. | `404 NOT_FOUND`. |

---

### Suite 16: Bulk Import / Export (`CSV`/`XLSX`) & Module Registry (`F-21`, `F-22`, `J-07`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-BULK-001` | Download localized `users` CSV & XLSX templates (`/bulk`) | `/bulk` | 1. Download in `বাংলা` and `English`. | Valid localized UTF-8 files. |
| `TC-BULK-002` | Dry Run bulk import (`dryRun=true`) with Bangla UTF-8 | Valid CSV (`নাসরিন আক্তার`) | 1. Run dry run -> check `/users`. | `committedRows: 0`, users untouched, audited. |
| `TC-BULK-003` | `AllOrNothing` commits 0 rows on 1 invalid row | 2 valid + 1 bad email | 1. Run `AllOrNothing` -> check `/errors?locale=bn-BD`. | Batch fails, `committedRows: 0`, localized error CSV. |
| `TC-BULK-004` | `PartialSuccess` commits valid rows & reports failure | 2 valid + 1 bad row | 1. Run `PartialSuccess`. | `PartiallyCompleted`, 2 committed, 1 error. |
| `TC-BULK-005` | Bulk import `organization-units` with Bangla UTF-8 | Valid `organization-units` CSV | 1. Import on `/bulk` -> check `/organization`. | Org units created cleanly. |
| `TC-BULK-006` | Large import (>500 rows) async queue & missing batch UI check | 505-row CSV | 1. Upload -> check UI for Batch History/Cancel/Errors. | Processed in background; log missing batch UI. |
| `TC-BULK-007` | File limits (0-byte, `.exe`, >10 MB, >10k rows) | Invalid files | 1. Upload each invalid file. | Rejected (`422` / `415` / `413`). |
| `TC-BULK-008` | Import idempotency replay & conflict | Same `Idempotency-Key` | 1. Re-submit identical, then modified CSV. | 1st replays; 2nd `409`. |
| `TC-BULK-009` | Cancel queued import batch (`POST /api/app/imports/{id}/cancel`) | Queued batch | 1. Cancel via API. | Status `Cancelled`. |
| `TC-BULK-010` | Cross-tenant import batch isolation | `DEMO` `batchId` | 1. `DEMO2` requests status/errors/cancel. | `404 NOT_FOUND`. |
| `TC-BULK-011` | Tenant Module Enable/Disable (`/modules`) & missing status badge check | On `/modules` | 1. Click `Disable` -> check `/enabled` (`false`) -> click `Enable`. | Toggles per tenant; log defect that tenant `/modules` lacks `Enabled`/`Global` badges (unlike `/platform/modules`). |
| `TC-BULK-012` | Register Module Manifest (`POST /api/app/modules/register`) | Platform Admin (MFA) | 1. Register valid (`bn-BD` + `en`), then duplicate ID. | 1st `200`; duplicate `409`. |
| `TC-BULK-013` | Reject Module Manifest missing `bn-BD` or `en` | Platform Admin | 1. Register `en`-only manifest. | `422 VALIDATION_FAILED`. |
| `TC-BULK-014` | Missing `organization-units` template button in `/bulk` UI | `/bulk` | 1. Compare UI vs `/imports/templates/organization-units`. | API works; log missing UI button. |
| `TC-BULK-015` | Tenant export `json` & `csv` download (`/bulk`) | `/bulk` | 1. Download `json` and `csv`. | Intact UTF-8 downloads. |
| `TC-BULK-016` | Non-admin denied `/bulk` & `/modules` mutations | `Employee` role | 1. Attempt mutations. | `403 PERMISSION_DENIED`. |

---

### Suite 17: Caching, Operational Readiness, Security Headers & SLA (`F-20`, `F-25`, `AMD-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-SYS-001` | Cache hit/miss & invalidation metrics via `/metrics` | Clean `/metrics` | 1. Read resource twice, publish v2, check `/metrics` & `/platform/monitoring`. | Hits & invalidations increment accurately. |
| `TC-SYS-002` | Cross-tenant cache isolation (`DEMO` vs `DEMO2`) | Different values in `DEMO` & `DEMO2` | 1. Warm `DEMO`, read `DEMO2`. | Strict isolation. |
| `TC-SYS-003` | `/health` & `/health/ready` liveness & readiness across domains | Running stack | 1. Request `/health` & `/health/ready`. | `200 ok` / `200 ready`, DB & dispatcher fresh. |
| `TC-SYS-004` | Security headers on HTML (`nginx.conf`), `200` API & error responses | API + SPA across all 3 domains | 1. Inspect headers on `/login`, `/api/app/users`, `401`/`404`. | `CSP`, `HSTS`, `nosniff`, `DENY`, `Referrer-Policy`, `X-Correlation-Id`. |
| `TC-SYS-005` | Disallowed CORS origin rejected | `Origin: https://evil.test` | 1. Send `OPTIONS` & `GET`. | No wildcard or reflected attacker origin. |
| `TC-SYS-006` | XSS & SQL injection neutralization | Admin/Address/Localization inputs | 1. Submit `<img src=x onerror=alert(1)>` and `' OR 1=1;--`. | Escaped safely; zero script execution. |
| `TC-SYS-007` | Zero secrets in frontend JS bundle, `localStorage` or git history | DevTools | 1. Inspect JS bundle & storage. | Zero signing keys, DB strings, SMTP or MFA seed passwords exposed. |
| `TC-SYS-008` | Interactive UI/API latency SLA (`95% <= 2s`, `p95 <= 500ms`) | Deployed domains | 1. Measure 50 calls; flag unpaged endpoints. | Paged endpoints meet SLA. |
| `TC-SYS-009` | Concurrent cache single-flight resilience | Cold key | 1. Fire 10 parallel requests. | Consistent `200` responses. |
| `TC-SYS-010` | `X-Correlation-Id` echo & generation | API client | 1. Send custom ID -> verify echo in response & `EventLogs`. | Echoed & recorded in `EventLogs.CorrelationId`. |
| `TC-SYS-011` | Malformed JSON body handled cleanly | `POST /api/app/addresses` | 1. Send `{bad`. | Structured JSON `400`/`422`, no stack trace. |
| `TC-SYS-012` | HTTPS enforcement / redirect across all 3 domains | `http://` requests | 1. Access `http://demo.erp.radiowavehub.com`. | Redirects to `https://`. |
| `TC-SYS-013` | `Cache:Enabled=false` fallback verification | Config toggle | 1. Disable cache & repeat reads. | Falls back to DB cleanly. |
| `TC-SYS-014` | Multi-tab session sign-out synchronization | Two tabs | 1. Sign out Tab 1 -> refresh Tab 2. | Tab 2 gets `401` and redirects to `/login`. |
| `TC-SYS-015` | Browser Back/Forward across `/platform/tenants/:id`, `/platform/localization`, `/platform/event-logs`, `/event-logs` | Multiple navigations | 1. Click Back/Forward. | Reloads data & highlights active sidebar link. |
| `TC-SYS-016` | Error alerts render readable text (never `[object Object]`) | Trigger `409`, `422`, `500` in UI | 1. Inspect alert text. | Clean `CODE: localized message`. |

---

## 4. Recommended QA Execution Order (Current Commit `34ac257`)

1. **Pass 1 — Verify Multi-Domain & New Platform Features (`Suite 00`, `Suite 01`, `Suite 03`, `Suite 04`, `Suite 10`):** Test `erp.radiowavehub.com`, `demo.erp.radiowavehub.com`, `demo1.erp.radiowavehub.com` (including `TC-ISO-007` host-resolution risk!), `Keep me logged in` (`Auth:RememberMeDays`), DB `PlatformMfaCodes` min-1 enforcement, `/platform/tenants/:id` (domains delete, BD 64-district addresses, user edit/reset/MFA), `/platform/plans` module checkboxes, `/platform/localization` matrix + `App_Data/Localization/*.xml` sync, and `/platform/event-logs` + `/event-logs` SQL RLS.
2. **Pass 2 — Server-Side Pagination Audit (`Suite 02`):** Verify the 7 paged lists (`TC-PAGE-001`, `002`, `005`–`009`) and log the ~29 remaining unpaged endpoints/tables (incl. `/platform/tenants/:id` Users `[100]`, `/platform/localization` matrix, `/platform/event-logs` `[500]`, Provision dropdown 20-tenant truncation `TC-PAGE-004`, missing `pageSize` selector `TC-PAGE-021`).
3. **Pass 3 — Tenant Admin Functional Parity & Defect Triage (`Suite 05`–`Suite 17`):** Verify new Tenant `/users` Edit/Reset Password/MFA actions, document the missing Tenant Company/Addresses UI (`TC-USR-016`), flat `/localization` table vs matrix API (`TC-LOC-004`), `Employee` `/event-logs` scoping (`TC-AUD-007`), and pre-existing `AdminSectionComponent` UI gaps.
4. **Pass 4 — Full Sign-Off Re-Run:** Re-execute all **344** test cases after remediation of host-to-tenant domain routing, remaining pagination, and Tenant Admin UI parity gaps.
