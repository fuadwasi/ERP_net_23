# ERP Core Platform (`ERP_net_23`) — ABP Framework Black-Box Feature Test Plan

> **Architecture Baseline:** Migrated to **ABP Framework 10.7.1** (`@abp/ng.core` + `@abp/ng.theme.shared` + `@abp/ng.theme.basic` Angular console + generated ABP proxies under `/api/app/*`, OpenIddict `/connect/*` adapter, `/api/abp/*` compatibility endpoints, and `Erp.DbMigrator`).  
> **Target Environment:** Deployed web & API (`https://erp.radiowavehub.com` or active staging URL)  
> **Scope:** Exhaustive Black-Box QA Test Plan covering **ABP/OpenIddict Auth & Config**, **Left-Side Navigation**, **Server-Side Table Pagination/Sorting/Filtering**, **Admin Console CRUD & Defect Hotspots**, **F-01 through F-26**, **J-01 through J-09**, and **AMD-01 through AMD-05**.  
> **Source Baselines:**
> - [ERP_Core_Platform_Foundation_Knowledge.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md)
> - [ERP_Core_Platform_Requirement_Amendments.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md) (`AMD-01`–`AMD-05`)
> - [prd.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/inception/requirements/prd.md) (`F-01`–`F-26`, `J-01`–`J-09`)
> - [qa-checkpoints.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/inception/requirements/qa-checkpoints.md) (`QA-001`–`QA-054`)
> - Current ABP implementation (`src/Erp.Api/Endpoints*.cs`, `web/src/app/*.ts`, `web/src/app/proxy/api/*.ts`)

---

## 1. Test Environment, Accounts & Verified System Defect Hotspots

### 1.1 Environment & Account Matrix

| Item | Value / Placeholder | Notes |
|---|---|---|
| Base URL | `https://erp.radiowavehub.com` (or local `http://localhost:4200`) | HTTPS deployment target |
| ABP App API Base | `/api/app/*` | Minimal API endpoints mapped as ABP remote controllers |
| ABP Metadata Endpoints | `/api/abp/application-configuration`, `/api/abp/application-localization`, `/api/abp/api-definition` | Consumed by `@abp/ng.core` & proxy generator |
| OpenIddict Endpoints | `/.well-known/openid-configuration`, `/connect/token`, `/connect/revocation`, `/connect/userinfo`, `/connect/logout`, `/connect/memberships`, `/connect/session/tenant`, `/connect/mfa/*`, `/connect/recovery/*`, `/connect/sessions` | Active auth endpoints used by `ApiService` |
| Operational Probes | `/health`, `/health/ready`, `/metrics`, `/openapi/v1.json` | DB, dispatcher heartbeat, cache & API counters |
| Tenant Admin Account | `demo@erp.local` / `<TENANT_ADMIN_PASSWORD>` | Retrieve password from QA vault / test run brief (never commit secrets) |
| Platform Admin Account | `admin@radiowavehub.com` / `<PLATFORM_ADMIN_PASSWORD>` (or `admin@erp.local`) | Retrieve password from QA vault / test run brief (never commit secrets) |
| Supported Locales | `bn-BD` (Bangla), `en` (English) | Default tenant jurisdiction: `BD`, `BDT`, `Asia/Dhaka` |
| Viewports & Browsers | Chromium, Firefox, Edge (`1440×900`, `1280×800`, `768×1024`, `390×844`) | Desktop left sidebar + mobile slide-out drawer |

### 1.2 Critical System Findings to Validate During Testing (Observed in Current ABP Codebase)

Inspection of the ABP-converted backend (`src/Erp.Api/Endpoints*.cs`) and Angular frontend (`web/src/app/`) identified **high-severity gaps** directly matching reported admin and table-pagination failures. QA must test these explicitly and log confirmed failures:

1. **Missing Server-Side Pagination Across Nearly All Tables & Endpoints (Critical):**
   - **Backend:** Out of ~35 list `GET` endpoints under `/api/app/*`, **only `GET /api/app/email-queue`** accepts `page` and `pageSize` and returns `{ items, page, pageSize, totalCount }`. Three endpoints (`/api/app/audit`, `/api/app/platform/audit`, `/api/app/search`) accept only a single top-`limit` parameter without `skipCount`/`page`/`totalCount`. **All other ~31 list endpoints** (`platform/tenants`, `users`, `org/units`, `org/positions`, `roles`, `roles/assignments`, `approval-limits`, `delegations`, `config/definitions`, `secrets`, `email/providers`, `email-queue/suppressions`, `communications/templates`, `localization/resources`, `legal/rule-sets`, `legal/calendars`, `legal/templates`, `workflow/definitions`, `workflow/instances`, `documents`, `numbering/sequences`, `jobs`, `api-clients`, `webhook-subscriptions`, `entitlements`, `support-access/grants`, `notifications`, `modules`, `retention-policies`, `auth/sessions`) return **unpaged flat arrays**, ignoring ABP `PagedAndSortedResultRequestDto` (`SkipCount`, `MaxResultCount`, `Sorting`) and omitting `totalCount`.
   - **Frontend ([admin-section.component.ts](file:///c:/00_WorkingDir/LnD/ERP_net_23/web/src/app/admin-section.component.ts), [platform.component.ts](file:///c:/00_WorkingDir/LnD/ERP_net_23/web/src/app/platform.component.ts)):** **Zero tables** have pagination controls (page numbers, Prev/Next, `pageSize` selector honoring `Pagination:DefaultPageSize`, total count, or server-side sorting/filtering). `email-queue` hardcodes `getEmailQueue(undefined, 1, 50)` so records past row 50 are unreachable in UI; `audit` truncates at 200 and `platform/audit` at 100.
2. **Broken / Incomplete Admin UI Functionalities Across Modules:**
   - **ABP Auth Policy Bridge Gap ([EndpointsAbp.cs](file:///c:/00_WorkingDir/LnD/ERP_net_23/src/Erp.Api/EndpointsAbp.cs)):** `/api/abp/application-configuration` returns an empty `auth.grantedPolicies = {}`, empty `currentUser.roles = []`, and `currentTenant.name = null` — preventing ABP permission directives/services from governing UI visibility dynamically.
   - **Users & Invitations (`/users`):** No pending Invitations table or Resend Invitation button; no confirmation modal or custom reason input for Suspend/Disable/Reactivate/Terminate (hardcoded `'UI action'`); missing `orgUnitId` selector on Invite form.
   - **Organization (`/organization`):** Units table has no Delete button (backend supports `DELETE /api/app/org/units/{id}`) and renders raw `parentId` GUID; Transfer form lacks `positionId`; zero UI to view employee Assignment History (`asOf` date lookup) or Reporting Lines table.
   - **Roles, Permissions & Policies (`/roles`):** Assignments & Limits tables display raw UUIDs (`membershipId`, `roleId`); seeded Permissions catalog is never listed (forcing blind CSV typing); Delegations are loaded in `load()` but never rendered in a table; ABAC Data Access Policies (`POST /data-access-policies`) have zero UI.
   - **Configuration & Secrets (`/configuration`):** Missing UI to inspect resolved config (`/config/resolve`), view effective-dated config history (`/config/history`), or create Config Definitions; Secrets table omits `LastRotatedAtUtc` and `IsRevoked`.
   - **Email Queue & Templates (`/email-queue`):** Missing queue status filter, queue detail preview (`/email-queue/{id}`), Delivery Attempts history (`/email-queue/{id}/attempts`), Email Providers table, and Suppressions table.
   - **Localization (`/localization`):** Resource table **omits the `Text` column** (shows only Module/Key/Locale/Version/Status); missing search/filter, `/localization/resolve` tester, `/localization/pdf` Bangla PDF test UI, and `/localization/check` missing-key view.
   - **Bangladesh Legal Rules (`/legal`):** Missing UI for Rule Versions (`POST /rule-sets/{id}/versions`), Approve/Retire with `LegalReviewReference`, Approve Calendar, Statutory Templates CRUD/Approve/Render, Tenant Policy Minimum Validation, `asOf` resolution, and Legal Sign-offs.
   - **Workflows, Documents, Jobs, Integrations, Bulk, Audit, Support & Global Search:** Missing Workflow Resubmit button, transition history view, and custom rejection comment; Document `relatedResourceType`/`Id`, `legalHold` status badge, version history view, plus trailing-slash proxy risk on `DocumentsService` (`/api/app/documents/`) and `responseType: 'blob' as any` config forwarding via ABP `RestService`; missing Jobs execution history; missing Webhook `SecretReferenceId`, delivery trigger, and delivery history; **Global Search (`/search`) has zero UI anywhere**; Bulk Import batch list, polling, error CSV download, and cancel are missing from `/bulk`; Retention cleanup button & Tenant Legal Document Checklist have zero UI; Platform `/platform` lacks a Support Grants table and Assume Grant UI and uses `#fragment` anchors instead of separate ABP `RoutesService` child routes.

---

## 2. Feature Coverage & Traceability Matrix

| Suite | Feature / Amendment IDs | Area Covered | Test Case IDs | Count |
|---|---|---|---|---|
| 00 | `F-17`, `F-18` | ABP App Init, Left-Side Navigation (`#erp-sidebar` & `/platform`), Responsive Drawer, Bilingual UI | `TC-UI-001` – `TC-UI-020` | 20 |
| 01 | `F-03`, `F-17` | OpenIddict `/connect/*` Auth, Lockout, 2-Step MFA UI, Recovery, Accept Invite, Sessions | `TC-AUTH-001` – `TC-AUTH-022` | 22 |
| 02 | `F-15`, `F-17`, `F-26` | **Server-Side Table Pagination, Sorting, Filtering & Total Count (All UI Tables + `/api/app/*`)** | `TC-PAGE-001` – `TC-PAGE-024` | 24 |
| 03 | `F-01`, `F-02` | Platform Console (`/platform`), Tenant Onboarding, Lifecycle, Boundaries | `TC-PLAT-001` – `TC-PLAT-018` | 18 |
| 04 | `F-01`, `F-02`, `J-02`, `J-09` | Multi-Tenant Isolation, Header Switcher, RLS, Support Access Grants | `TC-ISO-001` – `TC-ISO-012` | 12 |
| 05 | `F-04` | Users Table, Invitations CRUD/Resend, Employee-ID Invite, User Lifecycle, Preferences | `TC-USR-001` – `TC-USR-016` | 16 |
| 06 | `F-05`, `J-04` | Org Units, Delete Unit, Positions, Effective-Dated Transfers, History & Reporting UI | `TC-ORG-001` – `TC-ORG-016` | 16 |
| 07 | `F-06` | RBAC, Permissions Catalog, 9 Data Scopes, ABAC, Approval Limits, Delegations, SoD | `TC-AUTHZ-001` – `TC-AUTHZ-016` | 16 |
| 08 | `F-07` | 5-Level Scoped Config, Resolve/History, Mandatory Min, Secret References & Rotation | `TC-CFG-001` – `TC-CFG-014` | 14 |
| 09 | `F-08`, `F-09`, `F-10`, `AMD-03` | Queued Email Outbox, ABP 60s Background Worker Dispatcher, Attempts, Retries, Templates | `TC-MAIL-001` – `TC-MAIL-022` | 22 |
| 10 | `F-18`, `AMD-02`, `J-08` | Bangla (`bn-BD`) / English (`en`), ABP Localization Catalog, BST/BDT, Bangla PDF/Export | `TC-LOC-001` – `TC-LOC-016` | 16 |
| 11 | `F-19`, `AMD-01`, `J-06` | Bangladesh Jurisdiction, Labour Law Rule Packs/Versions/Approval, Calendars, Statutory Docs | `TC-LGL-001` – `TC-LGL-018` | 18 |
| 12 | `F-12`, `F-23` | Hash-Chained Audit (`ErpAbpAuditStore`), Verify, Retention Cleanup, Legal Hold, Exports | `TC-AUD-001` – `TC-AUD-010` | 10 |
| 13 | `F-11` | Workflow Definitions, Simulation, Submit, Approve/Reject/Resubmit/Cancel, Limits | `TC-WF-001` – `TC-WF-012` | 12 |
| 14 | `F-13`, `F-14`, `F-15` | Documents (`FormData`/Blob), Versions, Legal Hold, Number Sequences, Scheduled Jobs | `TC-OPS-001` – `TC-OPS-018` | 18 |
| 15 | `F-15`, `F-16`, `F-26` | API Clients, Webhooks, Entitlements, Global Search, Notifications, Rate Limiting | `TC-INT-001` – `TC-INT-018` | 18 |
| 16 | `F-21`, `F-22`, `J-07` | Bulk Import/Export (`CSV`/`XLSX`), Dry Run, Batch Polling/Cancel/Errors, Module Registry | `TC-BULK-001` – `TC-BULK-016` | 16 |
| 17 | `F-20`, `F-25`, `AMD-04` | Tenant-Safe Caching, `/health`/`/metrics`, Security Headers, CORS, Performance SLA | `TC-SYS-001` – `TC-SYS-016` | 16 |
| **Total** | **`F-01`–`F-26`, `AMD-01`–`AMD-05`** | **Full ABP Platform, Pagination, UI & API Black-Box Coverage** | — | **304** |

> *Note on `F-24` (`AMD-05` — Independent Document Verification Governance):* `F-24` governs pre-gate `agy` verification evidence and `AGY-xxx` issue logs in `aidlc-docs/reviews/agy/` rather than runtime web/API behavior.

---

## 3. Detailed Black-Box Test Cases

### Suite 00: ABP Initialization, Left-Side Navigation, Responsive Drawer & Bilingual UI (`F-17`, `F-18`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-UI-001` | ABP Angular core bootstrap on initial load | Clean unauthenticated browser, DevTools Network open | 1. Open target URL (`/`).<br>2. Observe `/api/abp/*` requests & redirect. | `GET /api/abp/application-configuration` and `GET /api/abp/application-localization` both return `200`; redirects to `/login`; zero console errors. |
| `TC-UI-002` | Login page UI & self-service auth links | Unauthenticated | 1. Inspect `/login` elements. | Displays Identifier (`type="text"` accepting email or employee ID), Password, Sign-in button, language toggle (`বাংলা`/`English`), `Forgot password` (`/recovery`), and `Accept invitation` (`/invitations/accept`). |
| `TC-UI-003` | Tenant Admin left-side menu renders all 20 links & hides Platform | Logged in as `demo@erp.local` at `1440×900` | 1. Inspect `#erp-sidebar .erp-nav a`. | Exactly 20 tenant navigation links visible (`Dashboard`, `Users & Invitations`, `Organization`, `Roles & Permissions`, `Configuration`, `Email Queue & Templates`, `Localization`, `Bangladesh Legal Rules`, `Workflows`, `Documents`, `Numbering`, `Jobs`, `Integrations`, `Entitlements`, `Bulk Import/Export`, `Audit & Governance`, `Support Access`, `Notifications`, `Modules`, `Security & MFA`). `Platform` link is absent (`count == 0`). |
| `TC-UI-004` | Active left-menu state & route transitions across all 20 tenant routes | Logged in as `demo@erp.local` | 1. Click each of the 20 `#erp-sidebar` links sequentially. | Each click navigates cleanly to its dedicated route (`/dashboard`, `/users` ... `/security`), updates `h1` heading, marks only the clicked link `.active`, and triggers `/api/app/*` proxy loads with HTTP `200`. |
| `TC-UI-005` | Platform Admin login routing & tenant route guard behavior | `admin@radiowavehub.com` (no tenant membership selected) | 1. Sign in.<br>2. Attempt direct navigation to `/users` and `/dashboard`. | Automatically lands on `/platform`; direct URL visits to tenant routes (`/users`, `/dashboard`) redirect cleanly to `/platform` without firing failing tenant API calls. |
| `TC-UI-006` | Platform Admin left-side navigation consistency | Logged in on `/platform` | 1. Inspect left sidebar on `/platform`.<br>2. Click each sidebar link (`Dashboard`, `Tenants`, `Plans`, `Global Config`, `Support Access`, `Monitoring`, `Platform Audit`, `Modules`). | Left sidebar is visible on `/platform`; clicking links highlights active item and navigates/scrolls cleanly; verify whether Platform console uses unified `AdminLayoutComponent` or isolated shell without missing top-bar controls. |
| `TC-UI-007` | ABP `grantedPolicies` & permission-based UI visibility check | User with limited `Employee` role (`users.read` only) | 1. Sign in as limited user.<br>2. Inspect `/api/abp/application-configuration` (`auth.grantedPolicies`) and left sidebar. | `grantedPolicies` should reflect actual granted permissions rather than empty `{}`; unauthorized admin links/mutation buttons should not falsely appear or silently crash with `403` on load. *(Verify current behavior where all 20 links show and throw `403` banners on load!)* |
| `TC-UI-008` | Mobile navigation drawer open, navigate & auto-close (`390×844`) | Mobile viewport `390×844`, logged in as `demo@erp.local` | 1. Verify `#erp-sidebar` is off-canvas (`x < 0`) and `.erp-menu-toggle` visible.<br>2. Click `.erp-menu-toggle`.<br>3. Click `Users & Invitations` link. | Drawer slides in (`x >= 0`); clicking route navigates to `/users`, closes drawer (`x < 0`), and `scrollWidth <= innerWidth + 1` (zero horizontal overflow). |
| `TC-UI-009` | Mobile backdrop & close (`×`) button close drawer | Mobile viewport, drawer open | 1. Open drawer, tap `.erp-sidebar-close`.<br>2. Reopen drawer, tap `.erp-sidebar-backdrop`. | Both close `#erp-sidebar` cleanly without triggering underlying form clicks. |
| `TC-UI-010` | Tablet responsive layout (`768×1024`) | Tablet viewport on `/users`, `/email-queue`, `/platform` | 1. Resize to `768×1024`.<br>2. Inspect wide tables (`email-queue`, `tenants`, `users`). | Tables scroll inside responsive wrappers rather than breaking page width (`scrollWidth <= innerWidth`). |
| `TC-UI-011` | Bilingual language switch persists across reload (`bn-BD` ↔ `en`) | Logged in on `/dashboard` | 1. Click `বাংলা`, reload page.<br>2. Navigate to `/users` and `/legal`.<br>3. Click `English`, reload page. | All sidebar labels, headings, header controls, and localized API errors update to Bangla and persist across reloads (`erp.locale` + `/api/app/users/me/preferences`). |
| `TC-UI-012` | Left-side menu Bangla label completeness & overflow check | UI switched to `bn-BD` | 1. Inspect all 20 sidebar links & `/platform` sidebar links in Bangla. | Zero raw untranslated keys (e.g., `nav.usersInvites` or English fallback leaks where `bn-BD` expected) and no clipped text. |
| `TC-UI-013` | Tenant switcher dropdown in header for multi-tenant user | User with active memberships in `DEMO` and `DEMO2` | 1. Log in.<br>2. Inspect `#tenant-switcher` in top header.<br>3. Switch from `DEMO` to `DEMO2`. | Dropdown shows `DEMO` & `DEMO2`; switching calls `/connect/session/tenant`, updates token/tenantId, reloads view showing `DEMO2` data exclusively. |
| `TC-UI-014` | Header `Refresh` & `Sign out` on both Tenant & Platform consoles | Logged in | 1. Click `Refresh`.<br>2. Click `Sign out`. | `Refresh` triggers fresh data fetch (not dead button); `Sign out` calls `/connect/logout`, clears `localStorage` (`erp.token`, `erp.user`, `erp.tenantId`), redirects to `/login`. |
| `TC-UI-015` | Direct deep-link to `/platform` denied for Tenant Admin | Logged in as `demo@erp.local` | 1. Navigate manually to `/platform`. | `platformGuard` redirects immediately to `/dashboard`; zero platform data exposed. |
| `TC-UI-016` | Unauthenticated direct URL access redirects to `/login` | Cleared `localStorage` | 1. Visit `/users`, `/roles`, `/platform`, `/audit`. | Every protected route redirects to `/login`. |
| `TC-UI-017` | Unknown route wildcard redirect | Logged in vs logged out | 1. Visit `/non-existent-page`. | Logged out -> `/login`; Tenant admin -> `/dashboard`; Platform admin -> `/platform`. |
| `TC-UI-018` | `401` interceptor auto-logout on expired/revoked session | Active session | 1. Revoke active session from `/security` (or another tab).<br>2. Trigger any ABP proxy action. | `ErpAuthInterceptor` / `ApiService` intercepts `401`, clears session, and redirects to `/login`. |
| `TC-UI-019` | Keyboard navigation & ARIA semantics | `/login` and `/users` | 1. Tab through sidebar, forms, action buttons.<br>2. Trigger error alert & success banner. | `role="alert"` on errors, `role="status"` on success, visible `:focus-visible` outlines on sidebar links & buttons. |
| `TC-UI-020` | Admin mutation feedback & error recovery | Any `/api/app/*` admin screen | 1. Submit invalid form (e.g., duplicate unit code).<br>2. Fix input and resubmit. | Error banner clears on next submit (`run()`), shows localized error, recovers cleanly without page reload. |

---

### Suite 01: OpenIddict `/connect/*` Auth, MFA UI, Recovery & Sessions (`F-03`, `F-17`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUTH-001` | Password grant login via `/connect/token` (form-urlencoded & JSON) | Active `demo@erp.local` | 1. Sign in via UI.<br>2. Inspect `/connect/token` request & response. | Sends `grant_type=password`, `username`, `password`; returns `access_token`, `refresh_token`, `token_type: Bearer`, `expires_in`, `user`, `tenantId`. |
| `TC-AUTH-002` | Employee ID login via UI & API | User with `employeeId: EMP-100` (no `@`) | 1. Enter `EMP-100` + password into `/login` Identifier field and submit. | Authenticates cleanly (`type="text"` permits non-email identifier) and logs in. |
| `TC-AUTH-003` | Invalid credentials show localized `bn-BD` / `en` error | `/login` | 1. Submit wrong password in `en`.<br>2. Switch to `বাংলা` and submit wrong password. | `/connect/token` returns `400` (`error: invalid_grant`, `code: UNAUTHENTICATED`) with localized `message` (`Authentication is required.` / `প্রমাণীকরণ প্রয়োজন।`). |
| `TC-AUTH-004` | Blank identifier or password validation | `/login` & `/connect/token` | 1. Submit blank fields in UI and empty payload to `/connect/token`. | UI prevents submit; API returns `400` (`code: VALIDATION_FAILED`). |
| `TC-AUTH-005` | Account lockout after 5 failed attempts (`423 ACCOUNT_LOCKED`) | Disposable active user | 1. Fail password 5 times.<br>2. Submit **correct** password on 6th attempt. | Attempts 1–4 fail `UNAUTHENTICATED`; 6th attempt returns HTTP `423` with `code: ACCOUNT_LOCKED`; UI shows locked error; `auth.login.locked` audited. |
| `TC-AUTH-006` | Lockout release after 15 minutes | Locked test user after expiry | 1. Authenticate after `LockoutEndUtc` elapses. | Login succeeds (`200`) and `AccessFailedCount` resets to `0`. |
| `TC-AUTH-007` | Suspended / Disabled / Terminated user login denied | Transitioned user | 1. Attempt login via `/login` or `/connect/token`. | Denied (`invalid_grant` / `FORBIDDEN`); existing JWT immediately returns `401` on protected calls. |
| `TC-AUTH-008` | Two-step MFA challenge in `LoginComponent` | Admin user with `MfaEnabled = true` | 1. Enter email & password on `/login`.<br>2. Observe transition to MFA step.<br>3. Submit invalid code, then valid TOTP code. | Step 1 returns `MFA_REQUIRED` (`mfa_required`); UI switches to `#mfaCode` step; wrong code displays `auth.mfaInvalid`; valid TOTP completes sign-in and navigates to dashboard/platform. |
| `TC-AUTH-009` | MFA `Back` button resets login step | On MFA step of `/login` | 1. Click `Back` (`auth.mfaBack`). | Returns to credential form cleanly with cleared `mfaCode` and error state. |
| `TC-AUTH-010` | Admin MFA enforcement when `MfaEnabled = false` (`403 MFA_REQUIRED`) | `TenantAdministrator` / `TenantOwner` / `PlatformAdministrator` without MFA enrolled | 1. Log in (gets session JWT).<br>2. Open `/users` or `/platform/tenants` or `/security`. | Admin APIs reject with `403 MFA_REQUIRED` until user enrolls and verifies MFA on `/security`. |
| `TC-AUTH-011` | MFA enroll & verify UI flow on `/security` | Authenticated user on `/security` | 1. Click `Enroll MFA` (`POST /connect/mfa/enroll`).<br>2. Verify returned `secret`, `otpauthUri`, `recoveryCodes`.<br>3. Enter valid 6-digit TOTP in `#mfaVerifyCode` and submit (`POST /connect/mfa/verify`). | Enrollment payload displays secret & one-time recovery codes; verification succeeds (`verified: true`), enables `MfaEnabled`, and unlocks admin operations. |
| `TC-AUTH-012` | Login with one-time MFA recovery code & replay refusal | MFA-enabled user with recovery codes | 1. Sign in using recovery code #1.<br>2. Sign out and reuse same recovery code #1. | First use succeeds; second use fails (`401`/`400` invalid MFA). |
| `TC-AUTH-013` | OpenIddict discovery & userinfo endpoints | Running API + valid JWT | 1. `GET /.well-known/openid-configuration`.<br>2. `GET /connect/userinfo` with Bearer token. | Discovery returns valid `issuer`, `token_endpoint`, `revocation_endpoint`, `userinfo_endpoint`, `grant_types_supported`; `userinfo` returns `sub`, `email`, `name`, `tenant_id`, `membership_id`, `platform_admin`. |
| `TC-AUTH-014` | Refresh token grant rotation (`/connect/token` `grant_type=refresh_token`) | Valid `refresh_token` | 1. `POST /connect/token` with `grant_type=refresh_token` & `refresh_token`. | Returns new `access_token` + new `refresh_token`; prior refresh token revoked. |
| `TC-AUTH-015` | Refresh token reuse revokes entire user session family | Already-rotated `refresh_token` | 1. Replay old `refresh_token` to `/connect/token`.<br>2. Use newer `access_token`. | Reuse rejected; **all** user sessions revoked (`auth.refresh.reuse` audited); active `access_token` fails `401`. |
| `TC-AUTH-016` | OpenIddict token revocation (`/connect/revocation`) | Active `refresh_token` | 1. `POST /connect/revocation` with `token=<refreshToken>`.<br>2. Try refreshing with it. | Returns `{ revoked: true }`; refresh fails. |
| `TC-AUTH-017` | Password recovery UI (`/recovery`) anti-enumeration | Known & unknown emails | 1. On `/recovery`, submit `demo@erp.local` -> note message.<br>2. Submit `nonexistent@example.test`. | UI displays identical generic queued message for both (`RECOVERY_QUEUED`); only known email creates `PasswordRecovery` queue row (no direct SMTP). |
| `TC-AUTH-018` | Password recovery confirm UI & password policy errors | Recovery token from DB/mail capture | 1. Enter weak password (`12345678`) on `/recovery`.<br>2. Enter strong password (`StrongPass!2026`).<br>3. Replay token. | Weak password fails `422` (`PASSWORD_TOO_COMMON`); strong password resets password & revokes sessions; token replay fails. |
| `TC-AUTH-019` | Invitation Accept UI (`/invitations/accept`) | Pending invitation token | 1. Open `/invitations/accept` via link on `/login`.<br>2. Fill token, displayName, password, locale `bn-BD`, submit. | Activates account & redirects to `/login`; user can immediately sign in in Bangla. |
| `TC-AUTH-020` | Active sessions table & revoke button on `/security` | Two concurrent logins for same user | 1. Open `/security`.<br>2. Verify Sessions table (`GET /connect/sessions`).<br>3. Click `Revoke` on the other session. | Other session disappears from table and its next API call returns `401`. |
| `TC-AUTH-021` | `/connect/logout` revokes server session | Active JWT | 1. Click `Sign out` -> `POST /connect/logout`.<br>2. Replay old JWT against `GET /api/app/users`. | `logout` succeeds; replaying old JWT returns `401 UNAUTHENTICATED`. |
| `TC-AUTH-022` | OpenIddict unsupported grant type error | `POST /connect/token` | 1. Send `grant_type=client_credentials` or invalid grant. | Returns HTTP `400` `unsupported_grant_type`. |

---

### Suite 02: Server-Side Table Pagination, Sorting & Filtering — UI & API (`F-15`, `F-17`, `F-26`)

> **Purpose:** Directly validates the user's finding that **tables are not paged server-side** and detects silent row truncation (e.g., 50/100/200 caps) or unpaged full-table dumps across every admin screen.

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-PAGE-001` | Email Queue UI server-side pagination beyond 50 rows | 65+ queued emails in tenant (`DEMO`) | 1. Open `/email-queue` with Network tab open.<br>2. Inspect API request (`GET /api/app/email-queue?page=1&pageSize=...`).<br>3. Attempt to navigate to **Page 2** / view rows 51–65. | **PASS requirement:** UI renders page controls (`totalCount >= 65`, Next/Prev, page numbers, page-size selector), clicking Page 2 issues `GET /api/app/email-queue?page=2&pageSize=...` and updates table rows.<br>**Known Defect to Log if Missing:** UI hardcodes `page=1, pageSize=50` with zero pagination controls, making rows >50 unreachable. |
| `TC-PAGE-002` | Email Queue API server-side pagination boundary validation | 25+ queued emails | 1. Request `GET /api/app/email-queue?page=1&pageSize=10`.<br>2. Request `page=2&pageSize=10`.<br>3. Request `page=999&pageSize=10` and `page=0&pageSize=0`. | Page 1 & Page 2 return non-overlapping 10-row slices with accurate `totalCount`; out-of-range page returns empty `items: []` with intact `totalCount`; invalid `page<=0`/`pageSize<=0` safely clamps or returns `422`. |
| `TC-PAGE-003` | Email Queue server-side status filtering combined with pagination | Queued emails in `Queued`, `Sent`, `Cancelled`, `DeadLettered` | 1. Filter by `status=Cancelled` in UI / API (`?status=Cancelled&page=1&pageSize=10`). | `totalCount` reflects ONLY matching `Cancelled` rows, and page 2 paginates within filtered subset. |
| `TC-PAGE-004` | Users table (`/users`) server-side pagination | >25 users in tenant | 1. Open `/users` with Network tab open.<br>2. Inspect `GET /api/app/users` query params & response shape.<br>3. Change page & page size. | API should accept paging params (`page`/`pageSize` or `skipCount`/`maxResultCount`) and return `{ items, totalCount }`; UI should render paginator and fetch only requested page. *(Log defect if full unpaged array is returned and rendered in one DOM table.)* |
| `TC-PAGE-005` | Roles, Assignments, Limits & Delegations tables (`/roles`) pagination | >25 roles / assignments / limits / delegations | 1. Open `/roles`.<br>2. Check Network requests for `/roles`, `/roles/assignments`, `/approval-limits`, `/delegations`. | Each table requests paged server data, renders paginator, and also renders the `delegations` table (currently fetched but missing from UI!). |
| `TC-PAGE-006` | Organization Units & Positions tables (`/organization`) pagination | >25 org units and >25 positions | 1. Open `/organization`.<br>2. Inspect `/org/units` and `/org/positions` paging params & UI paginators. | Server-side paging enforced with `totalCount`; dropdowns (parent unit, target unit) do not break when list exceeds 1 page. |
| `TC-PAGE-007` | Configuration Definitions & Secrets tables (`/configuration`) pagination | >25 config definitions & >25 secrets | 1. Open `/configuration`.<br>2. Check `/config/definitions` & `/secrets` paging params & UI paginators. | Paginates server-side without dumping unbounded records. |
| `TC-PAGE-008` | Email Templates, Providers & Suppressions tables (`/email-queue`) pagination | >25 templates, providers, suppressions | 1. Open `/email-queue`.<br>2. Check `/communications/templates`, `/email/providers`, `/email-queue/suppressions` UI & API paging. | All secondary tables paginate server-side; Providers & Suppressions tables are visible in UI. |
| `TC-PAGE-009` | Localization Resources table (`/localization`) server-side paging & filtering | 100+ seeded `bn-BD` + `en` resources | 1. Open `/localization`.<br>2. Observe row count rendered on initial load.<br>3. Filter by `module`, `locale`, or search key & switch pages. | Does NOT dump 100+ resources into an unpaged table; server paginates and filters cleanly (`?module=...&locale=...&page=...`). |
| `TC-PAGE-010` | Legal Rule Sets, Calendars & Statutory Templates (`/legal`) pagination | >25 rule sets / calendars / templates | 1. Open `/legal`.<br>2. Inspect `/legal/rule-sets`, `/legal/calendars`, `/legal/templates` paging. | Server-side pagination supported on all three tables. |
| `TC-PAGE-011` | Workflow Definitions & Workflow Instances (`/workflows`) pagination | >25 workflow definitions & instances | 1. Open `/workflows`.<br>2. Inspect `/workflow/definitions` & `/workflow/instances` paging. | Server-side pagination and status filtering supported; Page 2 loads next slice from server. |
| `TC-PAGE-012` | Documents table (`/documents`) server-side pagination | >25 uploaded documents | 1. Open `/documents`.<br>2. Inspect `GET /api/app/documents` paging. | Server-side pagination supported; sorting by newest upload works across pages. |
| `TC-PAGE-013` | Number Sequences (`/numbering`) & Scheduled Jobs (`/jobs`) pagination | >25 sequences & >25 jobs | 1. Open `/numbering` & `/jobs`.<br>2. Inspect `/numbering/sequences` & `/jobs` paging. | Both tables paginate server-side with `totalCount`. |
| `TC-PAGE-014` | API Clients, Webhooks & Entitlements (`/integrations`, `/entitlements`) pagination | >25 clients / webhooks / entitlements | 1. Open `/integrations` & `/entitlements`.<br>2. Inspect API requests & UI tables. | Server-side pagination supported on all three tables. |
| `TC-PAGE-015` | Audit Logs table (`/audit`) server-side pagination beyond 200 rows | 250+ audit events generated in tenant | 1. Open `/audit`.<br>2. Verify whether records #201–250 are reachable via UI pagination.<br>3. Check `GET /api/app/audit`. | UI & API must allow paging through records beyond 200 (`totalCount >= 250`, next page / offset), rather than silently capping at `limit=200`. |
| `TC-PAGE-016` | Retention Policies, Support Access Grants, Notifications & Modules pagination | >25 grants / notifications / modules | 1. Open `/audit` (retention), `/support-access`, `/notifications`, `/modules`. | Tables support server-side pagination (`skipCount`/`maxResultCount` or `page`/`pageSize`). |
| `TC-PAGE-017` | Active Sessions table (`/security`) pagination | User with multiple historical/active sessions | 1. Open `/security`.<br>2. Inspect `GET /connect/sessions`. | Paginates cleanly and distinguishes active vs revoked sessions. |
| `TC-PAGE-018` | Platform Tenants & Plans tables (`/platform`) server-side pagination | 25+ registered tenants | 1. Open `/platform` as Platform Admin.<br>2. Inspect `GET /api/app/platform/tenants` & UI table. | Supports server-side pagination, search by code/name, and filter by status (`Active`/`Suspended`/`PendingProvisioning`). |
| `TC-PAGE-019` | Platform Audit table (`/platform#audit`) pagination beyond 100 rows | 150+ platform audit events | 1. Open `/platform` audit section.<br>2. Check whether rows >100 are reachable (UI calls `getPlatformAudit(100)`). | Server-side pagination lets Platform Admin page past row 100 instead of silently dropping older audit records. |
| `TC-PAGE-020` | Platform Support Grants table on `/platform` | Multiple support access grants across tenants | 1. Open `/platform#support`. | Displays paged table of support grants across tenants (currently missing entirely from `/platform`). |
| `TC-PAGE-021` | `Pagination:DefaultPageSize` configuration drives UI/API default page size | Config `Pagination:DefaultPageSize` changed from `20` to `10` | 1. Set `Pagination:DefaultPageSize=10` at Tenant scope.<br>2. Reload paged admin screens (`/email-queue`, `/users`, etc.). | Tables default to `10` rows per page matching configured setting. |
| `TC-PAGE-022` | Server-side column sorting consistency across pages | Multi-page dataset (`pageSize=10`, 25 rows) | 1. Sort descending by timestamp/name.<br>2. Navigate Page 1 -> Page 2 -> Page 3. | Sort order is global across the full server dataset (last item on Page 1 >= first item on Page 2), not client-only sorting of current page. |
| `TC-PAGE-023` | Max page-size abuse guard (prevent DoS via `pageSize=999999`) | Large dataset | 1. Send `pageSize=999999` or `maxResultCount=999999` to list endpoints. | Server clamps page size to safe ceiling (e.g., `<= 100` or `<= 200`) or returns `422 VALIDATION_FAILED`; never crashes or OOMs. |
| `TC-PAGE-024` | Page state behavior after row mutation / delete | Currently viewing Page 2 (`1` remaining item on Page 2) | 1. Delete/cancel/filter out the sole item on Page 2 so Page 2 becomes empty.<br>2. Observe UI refresh. | UI either moves safely back to Page 1 or shows clean empty-page state with working Previous button—never stuck on an unreachable blank Page 2. |

---

### Suite 03: Platform Console (`/platform`), Tenant Onboarding & Lifecycle (`F-01`, `F-02`, `J-01`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-PLAT-001` | Platform console loads tenants, audit, modules, health & metrics | Logged in on `/platform` as Platform Admin (MFA active) | 1. Open `/platform`.<br>2. Inspect all 8 sections (`#dashboard`..`#modules`). | Lists tenants (`DEMO`, `DEMO2`, etc.), platform audit, modules, and `/health/ready` + `/metrics` JSON cleanly. |
| `TC-PLAT-002` | Register new Bangladesh tenant via `/platform` UI | On `/platform#tenants` | 1. Enter `Code: BENGAL`, `Name: Bengal Apparel`, `Legal name`, `Domain: bengal.erp.local`.<br>2. Submit `Register tenant`. | `POST /api/app/tenants` returns `201`; tenant appears in table with status `PendingProvisioning`; success message shown. |
| `TC-PLAT-003` | Reject duplicate tenant code | `BENGAL` exists | 1. Register `BENGAL` again. | `409 TENANT_CODE_CONFLICT`; UI error banner displays localized message. |
| `TC-PLAT-004` | Provision tenant applies Bangladesh defaults (`BD`/`BDT`/`Asia/Dhaka`/`bn-BD`) | `BENGAL` in `PendingProvisioning` | 1. Select `BENGAL` in Provision form (`Plan: Standard`, `Owner email`, `Legal category: Garments`).<br>2. Submit `Provision tenant`. | Tenant moves to `Active`; table displays `BD`, `BDT`, `Asia/Dhaka`, `bn-BD`, `Standard`, `MaxUsers: 100`; owner `Invite` email is queued in DB (no inline SMTP). |
| `TC-PLAT-005` | Provisioning an already-Active tenant rejected (`409`) | Active `DEMO` selected by default in dropdown | 1. Attempt to submit Provision form with Active tenant selected. | Returns `409 INVALID_TENANT_TRANSITION` (and UI should prevent/clearly distinguish pending vs active tenants in dropdown!). |
| `TC-PLAT-006` | Add tenant domain & reject duplicate domain across tenants | Active tenants `BENGAL` & `DEMO` | 1. Add `app.bengal.test` to `BENGAL`.<br>2. Attempt adding `app.bengal.test` to `DEMO`. | First returns `200`; second fails `409 DOMAIN_ALREADY_ASSIGNED`. |
| `TC-PLAT-007` | View tenant usage from `/platform` table `Usage` button | On `/platform#tenants` | 1. Click `Usage` button on `DEMO` row. | Calls `/api/app/platform/tenants/{id}/usage` and displays live plan, user count, currency, timezone, languages. |
| `TC-PLAT-008` | Suspend, Reactivate & Retire tenant lifecycle buttons | Test tenant `BENGAL` | 1. Click `Suspend` -> verify `Suspended` & member API calls return `403`.<br>2. Click `Reactivate` -> verify `Active`.<br>3. Click `Retire` -> verify `Retired`. | Each lifecycle action updates status, invalidates tenant caches, revokes active sessions on suspend/retire, and records platform audit events. |
| `TC-PLAT-009` | Invalid tenant state transition rejected | `Retired` tenant | 1. Attempt `Suspend` or improper transition on `Retired` tenant. | Returns `409 INVALID_TENANT_TRANSITION`. |
| `TC-PLAT-010` | Global Platform configuration save from `/platform#config` | Platform Admin (MFA active) | 1. Set `Pagination:DefaultPageSize` = `25` with `Save global config`. | Calls `PUT /api/app/config/values` with `scope: "Platform"`, persists versioned platform config, and invalidates config cache. |
| `TC-PLAT-011` | Request Support Access Grant from `/platform#support` | Platform Admin on `/platform#support` | 1. Enter `Tenant ID`, `Support engineer user ID`, `Purpose`, `Scope permissions: users.read`.<br>2. Submit. | Calls `POST /api/app/platform/support-access/grants`; creates `Pending` grant; visible to target tenant on `/support-access`. |
| `TC-PLAT-012` | Platform Monitoring (`#monitoring`) refresh button | On `/platform#monitoring` | 1. Click `Refresh health & metrics`. | Updates `/health/ready` & `/metrics` display without secrets or credentials. |
| `TC-PLAT-013` | Tenant legal document requirements CRUD (`/tenants/current/legal-document-requirements`) | Tenant Admin | 1. `GET`, `POST` (`Garments`, `Factory License`, `isRequired: true`), `PUT`, `DELETE` via API (and verify if UI exposes checklist). | Configurable per tenant/category; check missing UI defect if absent from console. |
| `TC-PLAT-014` | Platform Admin cannot access tenant endpoints without tenant context | `admin@radiowavehub.com` without tenant/grant | 1. Call `GET /api/app/users` or `/api/app/org/units`. | Returns `403 TENANT_MISMATCH` / `TENANT_CONTEXT_REQUIRED`. |
| `TC-PLAT-015` | Tenant Admin blocked from all `/api/app/platform/*` & tenant lifecycle APIs | `demo@erp.local` | 1. Call `GET /api/app/platform/tenants`, `POST /api/app/tenants`, `POST /api/app/tenants/{id}/suspend`, `GET /api/app/platform/audit`. | Returns `403 PLATFORM_ACCESS_REQUIRED`. |
| `TC-PLAT-016` | Platform Plans management verification | `/platform#plans` | 1. Inspect Plans tab & test creating/editing a plan or entitlement limits. | Verify read-only plan table accuracy vs missing Plan CRUD functionality. |
| `TC-PLAT-017` | Platform Modules view & registration (`POST /api/app/modules/register`) | `/platform#modules` | 1. Inspect modules table on `/platform`.<br>2. Register a module via API (and check if UI form exists). | Lists all 15+ core modules; platform-only registration enforced (`403` for tenant admin). |
| `TC-PLAT-018` | Shared `selectedTenantId` form interference bug check (`/platform#tenants`) | 2+ tenants on `/platform` | 1. Select Tenant A in Provision dropdown.<br>2. Inspect Add Domain dropdown & Grant Tenant field. | Provision and Add Domain forms share `selectedTenantId`; verify changing one does not accidentally target the wrong tenant! |

---

### Suite 04: Multi-Tenant Isolation & Support Access Governance (`F-01`, `F-02`, `J-02`, `J-09`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-ISO-001` | Multi-tenant user session switching (`/connect/memberships` & `/connect/session/tenant`) | User with memberships in `DEMO` and `DEMO2` | 1. Authenticate -> call `/connect/memberships`.<br>2. Switch to `DEMO2` via `#tenant-switcher` or `/connect/session/tenant`. | Token re-issued with `DEMO2` `tenant_id` & `membership_id`; only `DEMO2` users/org/docs appear. |
| `TC-ISO-002` | Spoofed `X-Tenant-Id` header rejected (`403 TENANT_MISMATCH`) | Authenticated in `DEMO` | 1. Send `GET /api/app/users` or `POST /api/app/org/units` with header `X-Tenant-Id: <DEMO2_Id>`. | Server middleware rejects immediately with `403 TENANT_MISMATCH`. |
| `TC-ISO-003` | Cross-tenant read by foreign GUID returns `404` (never leaks existence) | Resource IDs (`Document`, `EmailQueue`, `Workflow`, `Secret`) created in `DEMO` | 1. Authenticated in `DEMO2`, request `GET` on `DEMO`'s IDs. | All return `404 NOT_FOUND` (EF query filter + SQL Server RLS isolation). |
| `TC-ISO-004` | Cross-tenant mutation by foreign GUID fails | Resource IDs in `DEMO` | 1. Authenticated in `DEMO2`, attempt `POST /suspend`, `POST /cancel`, `DELETE`, `POST /approve` against `DEMO` IDs. | Rejected (`404`/`403`); `DEMO` records unchanged. |
| `TC-ISO-005` | Support Access Grant UI approve & revoke (`/support-access`) | Pending grant created for `DEMO` | 1. Log in as `demo@erp.local` -> open `/support-access`.<br>2. Click `Approve`.<br>3. Verify status `Active`.<br>4. Click `Revoke`. | Transitions `Pending -> Active -> Revoked`; audited in `/audit`. *(Verify whether `approvedByUserId` SoD rules & custom revoke reason work cleanly.)* |
| `TC-ISO-006` | Assigned Support Engineer assumes grant (scoped 15-min token) | `Active` grant assigned to Support Engineer E (`scope: users.read`) | 1. Engineer E calls `POST /api/app/platform/support-access/grants/{id}/assume?tenantId={DEMO}`. | Issues 15-min scoped JWT (`support_grant_id` claim); audit records assumption. |
| `TC-ISO-007` | Non-assigned engineer blocked from assuming someone else's grant | `Active` grant for Engineer E | 1. Different Platform Admin attempts `/assume`. | Fails `403 PERMISSION_DENIED`. |
| `TC-ISO-008` | Support grant scope permissions enforced strictly | Assumed grant token (`users.read` only) | 1. Call `GET /api/app/users`.<br>2. Call `POST /api/app/invitations` & `GET /api/app/secrets`. | `users.read` returns `200`; out-of-scope calls return `403 PERMISSION_DENIED`. |
| `TC-ISO-009` | Revoked or expired support grant immediately blocked | Assumed token; Tenant Admin clicks `Revoke` | 1. Repeat `GET /api/app/users` with assumed token after revocation (or after expiry). | Returns `403 SUPPORT_GRANT_EXPIRED_OR_REVOKED`. |
| `TC-ISO-010` | Tenant reviews support-access grant timeline | `DEMO` after grant actions | 1. Open `/support-access` as `DEMO` admin vs `DEMO2` admin. | `DEMO` sees full grant history; `DEMO2` sees zero `DEMO` grants. |
| `TC-ISO-011` | `Abp.CurrentTenant` & SQL Server `SESSION_CONTEXT` parity | Concurrent requests for `DEMO` and `DEMO2` | 1. Issue parallel reads/writes across both tenants simultaneously. | Zero cross-tenant leakage under concurrency. |
| `TC-ISO-012` | Cross-tenant `OrganizationUnitId` reference rejected during Transfer/Assignment | `DEMO2` org unit ID | 1. In `DEMO`, submit `POST /api/app/org/transfers` or `/invitations` referencing `DEMO2` unit ID. | Rejected cleanly (`404`/`422`). |

---

### Suite 05: Users, Invitations & User Lifecycle (`F-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-USR-001` | Users table renders active tenant users (`/users`) | Logged in as `demo@erp.local` | 1. Open `/users`. | Displays `Email`, `Name`, `Status`, `Membership`, action buttons (`Suspend`, `Disable`, `Reactivate`, `Terminate`); role dropdown populates from `/api/app/roles`. |
| `TC-USR-002` | Invite user by email with `bn-BD` locale & role | Valid `roleId`, `DataScope: Department` | 1. Fill `Email`, select `Role`, `DataScope`, `Locale: bn-BD`.<br>2. Click `Invite user`. | `POST /api/app/invitations` succeeds; `Invite` email queued in `/email-queue` with `bn-BD` locale (no inline SMTP); user appears in `/users` list as `Invited`. |
| `TC-USR-003` | Invite user by Employee ID without email | `Email` blank, `Employee ID: EMP-301` | 1. Fill `Employee ID`, select `Role`, click `Invite user`. | Creates invitation with `employeeId` metadata without failing on blank email. |
| `TC-USR-004` | Invite validation: both Email and Employee ID blank or missing Role | Blank form | 1. Click `Invite user` with empty fields. | UI validates or API returns `422 VALIDATION_FAILED` with localized message (never unhandled crash). |
| `TC-USR-005` | Pending invitations list & Resend Invitation functionality | Pending invitation created | 1. Inspect `/users` UI for pending invitations table and `Resend` button.<br>2. Test `POST /api/app/invitations/{id}/resend` via API. | API rotates token, extends expiry, and queues new email; log UI defect if pending invitations table / Resend button is absent in `/users` UI. |
| `TC-USR-006` | Accept invitation & sign in | Pending invitation raw token | 1. Accept via `/invitations/accept` (`displayName`, valid password, `bn-BD`).<br>2. Sign in on `/login`. | Membership transitions `Invited -> Active`; login succeeds and UI loads in `bn-BD`. |
| `TC-USR-007` | Reuse accepted or expired invitation token rejected | Accepted / expired token | 1. Resubmit `/invitations/accept`. | Returns `409 INVITATION_ALREADY_USED` or `410/422 INVITATION_EXPIRED`. |
| `TC-USR-008` | Suspend user from `/users` table | Active non-self test user | 1. Click `Suspend` button on row. | Transitions to `TemporarilySuspended`; sessions revoked; user login rejected `403`. *(Verify whether confirmation & custom reason input exist.)* |
| `TC-USR-009` | Disable & Reactivate user from `/users` table | Test user | 1. Click `Disable` -> verify `Disabled`.<br>2. Click `Reactivate` -> verify `Active` & login works. | Transitions succeed, central identity preserved, audit recorded. |
| `TC-USR-010` | Terminate user & reject invalid reactivation | Test user | 1. Click `Terminate` -> verify `Terminated`.<br>2. Click `Reactivate`. | `Terminated` user retains audit history; post-termination reactivation returns `409 CONFLICT`. |
| `TC-USR-011` | Prevent accidental self-lockout when clicking Suspend/Terminate on own user | Current logged-in `demo@erp.local` row in `/users` | 1. Observe own row's action buttons or attempt self-disable/self-terminate. | Admin should be warned/blocked from terminating/suspending their own sole active session without confirmation. |
| `TC-USR-012` | Password policy checks during invitation accept | Pending invitation | 1. Submit `< 8 chars`, common password (`admin123`), no digit, no letter. | Returns `422` (`PASSWORD_TOO_SHORT`, `PASSWORD_TOO_COMMON`, `PASSWORD_REQUIRES_DIGIT`, `PASSWORD_REQUIRES_LETTER`). |
| `TC-USR-013` | `orgUnitId` assignment on invitation | Org unit `DHK` exists | 1. Check whether `/users` Invite form includes `Organization Unit` dropdown; also test `POST /api/app/invitations` with `orgUnitId`. | API binds `orgUnitId` to role assignment; log UI gap if dropdown missing. |
| `TC-USR-014` | Update user language preference (`/api/app/users/me/preferences`) | Authenticated user | 1. Toggle language in header.<br>2. Sign out and sign back in fresh (clear `localStorage`). | Preference persisted on server and applied upon fresh sign-in. |
| `TC-USR-015` | Invalid preference language rejected | Authenticated user | 1. `PUT /api/app/users/me/preferences` `{ "language": "de-DE" }`. | Returns `422 VALIDATION_FAILED`. |
| `TC-USR-016` | Non-admin user denied user mutations | `Employee` role (`users.read` only) | 1. Open `/users` or call `POST /api/app/invitations` / `/suspend`. | Mutations return `403 PERMISSION_DENIED`. |

---

### Suite 06: Organization Structure, Positions, Effective-Dated Transfers & Reporting (`F-05`, `J-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-ORG-001` | Create full org unit hierarchy from `/organization` | On `/organization` | 1. Create `BusinessUnit` (`BU-01`), child `Branch` (`GZP`), child `Department` (`HR-OPS`), child `Team` (`PAY`).<br>2. Inspect Units table. | All 4 units appear in table; parent relationships preserved (check whether UI displays human-readable parent code vs raw `parentId` GUID!). |
| `TC-ORG-002` | Reject duplicate org unit code in tenant | `GZP` exists in `DEMO` | 1. Create another unit with `Code: GZP`. | UI displays `409 ORG_CODE_CONFLICT`. |
| `TC-ORG-003` | Delete org unit (UI availability + in-use protection) | Unused unit `TMP-1` & referenced unit `DHK` | 1. Check `/organization` Units table for `Delete` button.<br>2. Call `DELETE /api/app/org/units/{id}` on `TMP-1` then `DHK`. | Unused `TMP-1` deletes (`200`); `DHK` fails `409 ORG_UNIT_IN_USE`; log UI defect if Delete button missing. |
| `TC-ORG-004` | Create position linked to org unit | Unit `HR-OPS` exists | 1. Fill Position `Code`, `Title`, `Grade`, select `Unit`, submit `Create position`. | Position saved and rendered in Positions table. |
| `TC-ORG-005` | Effective-dated employee assignment & transfer | Units `DHK` & `HR`, `EMP-500` | 1. Submit Transfer to `DHK` (`Effective from: 2026-01-01`).<br>2. Submit Transfer to `HR` (`Effective from: 2026-07-01`, `Reason: Promotion`). | Closes `DHK` assignment at `2026-06-30` and opens `HR` effective `2026-07-01`; history preserved. |
| `TC-ORG-006` | Historical `asOf` query & assignment history UI verification | `EMP-500` transferred `2026-07-01` | 1. Check `/organization` UI for assignment history table / `asOf` date query.<br>2. Query `GET /api/app/org/employees/EMP-500/assignment?asOf=2026-06-30` & `?asOf=2026-07-01` and `/assignments`. | API returns `DHK` for `2026-06-30` and `HR` for `2026-07-01` and full list on `/assignments`; log UI gap if no history/lookup UI exists. |
| `TC-ORG-007` | Reject overlapping assignment date | `EMP-500` active from `2026-07-01` | 1. Submit Transfer with `Effective from: 2026-05-01`. | Returns `409 ASSIGNMENT_OVERLAP`. |
| `TC-ORG-008` | Transfer Position dropdown & optional employee user decoupling | Employee without `User` login (`EMP-EXT-9`) | 1. Check Transfer form for `Position` selector.<br>2. Transfer `EMP-EXT-9` with `positionId` via API. | Succeeds without requiring a login `User`; log UI gap if `positionId` selector missing. |
| `TC-ORG-009` | Create Primary, Secondary & Matrix reporting lines (`/organization`) | `EMP-500`, `MGR-1`, `MGR-2` | 1. Submit `Primary` (`2026-01-01`..empty).<br>2. Submit `Matrix` (`2026-02-01`..`2026-12-31`, `Acting`/`Delegated` checked). | Saved cleanly; `GET /api/app/org/employees/EMP-500/reporting?asOf=2026-06-01` returns both; `?asOf=2027-01-05` returns Primary only. |
| `TC-ORG-010` | Reporting lines view in UI & invalid date range rejection | On `/organization` | 1. Check if Reporting Lines table/lookup exists in UI.<br>2. Submit `From: 2026-08-01`, `To: 2026-07-01`. | Returns `422 INVALID_EFFECTIVE_RANGE`; log UI gap if reporting table/lookup missing. |
| `TC-ORG-011` | Bangla Unicode org unit & position names | On `/organization` | 1. Create unit `চট্টগ্রাম কারখানা` and position `উৎপাদন ব্যবস্থাপক`.<br>2. Reload page. | Renders crisp UTF-8 Bangla in tables and dropdowns. |
| `TC-ORG-012` | Org tree cache invalidation after unit creation | Units loaded once | 1. Create new unit `QA-DEPT` via UI.<br>2. Reload or call `GET /api/app/org/units`. | Immediately visible (cache invalidated on write). |
| `TC-ORG-013` | Blank org unit code/name or missing target unit validation | On `/organization` | 1. Submit Transfer without selecting `Target unit`. | Validation error displayed (`422 VALIDATION_FAILED`). |
| `TC-ORG-014` | Non-privileged user denied org mutations | `Employee` role (`organization.read`) | 1. Open `/organization` and try creating unit/position/transfer. | Read loads; mutations return `403 PERMISSION_DENIED`. |
| `TC-ORG-015` | Query unknown employee reference | `EMP-UNKNOWN-999` | 1. `GET /api/app/org/employees/EMP-UNKNOWN-999/assignments`. | Returns empty list/`404` cleanly, never `500`. |
| `TC-ORG-016` | Prevent unit self-parenting or circular parent cycle | Unit `U1` | 1. Attempt updating/linking `U1` to have `parentId = U1.id` (if applicable). | Rejected without infinite recursion in tree building. |

---

### Suite 07: Layered Authorization, Permissions Catalog, 9 Data Scopes, ABAC, Limits & Delegations (`F-06`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUTHZ-001` | Create role & verify permissions catalog UX (`/roles`) | On `/roles` | 1. Inspect whether Permissions Catalog (`GET /api/app/permissions`) is displayed/selectable in UI.<br>2. Create role `FIN_VIEW` with `organization.read,users.read`. | Role saved and appears in Roles table; log UX defect if admins must type permission codes blindly as CSV instead of checkboxes. |
| `TC-AUTHZ-002` | Reject duplicate role code in same tenant | `FIN_VIEW` exists | 1. Create `FIN_VIEW` again. | `409 CONFLICT`. |
| `TC-AUTHZ-003` | Role assignment form usability & table readability (`/roles`) | Existing membership & role | 1. Inspect `Membership ID` input and Assignments table.<br>2. Assign role with `DataScope: Branch` + `OrgUnit`. | Assignment saved; log UX defect if Membership requires typing raw GUID manually and Assignments/Limits tables display raw UUIDs instead of user email & role name. |
| `TC-AUTHZ-004` | Verify all 9 Data Scopes (`Own`, `Assigned`, `DirectReports`, `Team`, `Department`, `Branch`, `BusinessUnit`, `AllTenant`, `Explicit`) | Users assigned each scope across org hierarchy | 1. Assign each of the 9 scopes.<br>2. Query scoped endpoints & reject invalid scope `GlobalAll`. | Valid scopes persist and enforce record filtering; invalid scope fails `422`. |
| `TC-AUTHZ-005` | Approval Limit creation & BDT enforcement (`/roles`) | Manager role | 1. Create approval limit `maxAmount: 50000`, `currency: BDT`.<br>2. Test workflow approval `<= 50000` vs `> 50000`. | `<= 50000` allowed; `> 50000` denied (`403`); table shows limit. |
| `TC-AUTHZ-006` | Delegations table visibility & creation (`/roles`) | Valid delegator & delegate membership IDs | 1. Open `/roles` and inspect whether existing delegations are displayed in a table.<br>2. Create delegation (`startsAtUtc`..`endsAtUtc`). | `load()` fetches `delegations`, verify UI renders a Delegations table (currently missing in template!); API creates active delegation. |
| `TC-AUTHZ-007` | Expired or invalid delegation window denied | Delegation with `endsAtUtc` in past or `endsAtUtc < startsAtUtc` | 1. Create expired delegation & attempt approval.<br>2. Attempt `ends < starts`. | Expired approval denied `403 DELEGATION_EXPIRED`; invalid range rejected `422`. |
| `TC-AUTHZ-008` | ABAC Data Access Policies (`POST /api/app/data-access-policies`) | Tenant Admin | 1. Check `/roles` UI for Data Access Policy creation.<br>2. Create ABAC rule via API and verify denial when policy condition triggers. | API enforces ABAC denial (`403`); log UI defect if no ABAC policy UI exists. |
| `TC-AUTHZ-009` | Permission cache invalidation on role change | User currently signed in with `FIN_VIEW` | 1. Revoke/change permission.<br>2. Immediately invoke formerly permitted endpoint. | Next call reflects new permission immediately (`403 PERMISSION_DENIED`). |
| `TC-AUTHZ-010` | Segregation of Duties (SoD) — Self-approval denied | Workflow submitter also holds Manager role | 1. Attempt approving own submission. | Denied `403 SELF_APPROVAL_NOT_ALLOWED`. |
| `TC-AUTHZ-011` | Direct API call without UI still blocked by server | User lacking `secrets.manage` | 1. Call `GET /api/app/secrets` with valid JWT. | Returns `403 PERMISSION_DENIED` + audit denial event. |
| `TC-AUTHZ-012` | Negative or zero Approval Limit rejected | On `/roles` | 1. Submit `maxAmount: -500` or `0`. | Rejected `422 VALIDATION_FAILED`. |
| `TC-AUTHZ-013` | Non-admin user cannot view or mutate `/roles` | `Employee` role | 1. Open `/roles`. | Returns `403 PERMISSION_DENIED`. |
| `TC-AUTHZ-014` | Cross-tenant role assignment blocked | Role in `DEMO`, Membership in `DEMO2` | 1. `POST /api/app/roles/assignments` mixing tenants. | Rejected (`404`/`403`). |
| `TC-AUTHZ-015` | `GET /api/app/permissions` lists full permission catalog | Tenant Admin | 1. Call `GET /api/app/permissions`. | Returns structured permissions (`Code`, `Module`, `Resource`, `Action`, `DescriptionKey`). |
| `TC-AUTHZ-016` | Inactive membership denied even when role exists | Suspended membership | 1. Call any authorized endpoint. | Denied `403`. |

---

### Suite 08: Scoped Configuration, Versioning & Secret References (`F-07`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CFG-001` | List Configuration Definitions on `/configuration` | On `/configuration` | 1. Open `/configuration`. | Table displays seeded keys (`Security:MinimumPasswordLength`, `Communication:EmailQueue:DispatchIntervalSeconds=60`, Bangladesh defaults, `Pagination:DefaultPageSize`) with Default, Allowed scopes, Overridable, Minimum. |
| `TC-CFG-002` | Set Tenant/Branch/Module/User configuration value (`/configuration`) | On `/configuration` | 1. Enter `Key: Pagination:DefaultPageSize`, `Scope: Tenant`, `Value: 30`, submit `Save configuration`. | `PUT /api/app/config/values` saves v1 and shows success message. |
| `TC-CFG-003` | Mandatory non-overridable minimum rejected | `Security:MinimumPasswordLength` (`IsMandatoryMinimum=true`, `IsOverridable=false`) | 1. Try setting `Scope: Tenant`, `Value: 4` on `/configuration`. | Rejected `422 CONFIG_MINIMUM_VIOLATION` / `VALIDATION_FAILED`; original minimum untouched. |
| `TC-CFG-004` | Validation regex enforcement | `Localization:DefaultLanguage` | 1. Set `Value: invalid-lang`. | Rejected `422 VALIDATION_FAILED`. |
| `TC-CFG-005` | 5-level scope precedence (`Platform -> Tenant -> Branch -> Module -> User`) & `/config/resolve` | Key configured at Platform, Tenant, Branch, Module, User | 1. Check `/configuration` UI for config value resolver.<br>2. Query `GET /api/app/config/resolve?key=...&branch=DHK&module=Core`. | Most specific scope wins; log UI gap if `/config/resolve` tester is absent from `/configuration`. |
| `TC-CFG-006` | Effective-dated configuration history (`/config/history`) | Key updated twice with different effective dates | 1. Check `/configuration` UI for version history table.<br>2. Call `GET /api/app/config/history?key=...`. | History preserves all versions & timestamps without overwriting prior values; log UI gap if history viewer missing. |
| `TC-CFG-007` | Create new Config Definition (`POST /api/app/config/definitions`) | Tenant Admin | 1. Check UI for definition creation form; test via API. | Creates typed definition cleanly; log UI gap if absent. |
| `TC-CFG-008` | Tenant Admin cannot save `Scope: Platform` | `demo@erp.local` selects `Platform` in Scope dropdown on `/configuration` | 1. Submit `Scope: Platform`. | Rejected `403 PLATFORM_ACCESS_REQUIRED` (and UI should disable/hide `Platform` option for non-platform admins!). |
| `TC-CFG-009` | Save secret & verify masked hint (zero raw secret exposure) | On `/configuration` Secrets card | 1. Save secret (`Name: SmtpPass`, `Value: SecretPass!99`).<br>2. Inspect Secrets table, Network response, and `/audit`. | Table displays `SmtpPass`, `MaskedHint` (e.g., `****!99`), `Version: 1`; plaintext never appears in GET responses, UI DOM, logs, or cache. |
| `TC-CFG-010` | Rotate secret increments version & revokes prior version | Saved secret `SmtpPass` | 1. Select `SmtpPass` in Rotate form, enter new password, click `Rotate secret`. | `Version` becomes `2`, new `MaskedHint` shown, rotation audited. *(Verify `LastRotatedAtUtc` column visibility.)* |
| `TC-CFG-011` | Empty secret save/rotate rejected | On `/configuration` | 1. Submit empty `secretValue`. | Rejected `422 VALIDATION_FAILED`. |
| `TC-CFG-012` | Cross-tenant secret access/rotation blocked | Secret ID from `DEMO` | 1. In `DEMO2`, list secrets & try rotating `DEMO` secret ID. | `DEMO` secret invisible (`404` on rotate). |
| `TC-CFG-013` | Non-privileged user denied secrets management | `Employee` role | 1. Open `/configuration` or call `/api/app/secrets`. | Secrets endpoints return `403 PERMISSION_DENIED`. |
| `TC-CFG-014` | Config write invalidates tenant config cache immediately | Cached resolved key | 1. Update key via UI.<br>2. Immediately query `/config/resolve`. | Updated value served on next read. |

---

### Suite 09: Queued Email Outbox, 60s Configurable ABP Dispatcher & Templates (`F-08`, `F-09`, `F-10`, `AMD-03`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-MAIL-001` | Send Test Email enqueues to DB (no synchronous SMTP) | On `/email-queue` | 1. Enter recipient + `Locale: bn-BD`, click `Send test email`.<br>2. Inspect Email Queue table immediately. | Returns queued message; row appears with status `Queued`, localized Bangla subject/body snapshot; HTTP returns fast without SMTP delay. |
| `TC-MAIL-002` | Configure email provider with `SecretReference` | Saved secret in `/configuration` | 1. Fill Host, Port (`587`), Username, From/Reply-to, select `Secret`, check `TLS`, submit `Save provider`.<br>2. Check whether saved providers are listed in UI table and verify `GET /api/app/email/providers`. | Provider saved without storing plaintext password; log UI gap because saved Email Providers table is not displayed in `/email-queue`. |
| `TC-MAIL-003` | Enqueue custom email with priority & locale snapshot | On `/email-queue` | 1. Fill To, Subject, HTML, Text, `Locale: bn-BD`, `Priority: 1`, click `Enqueue custom email`. | Persists `EmailQueueMessages` row with `Queued` status, `Priority: 1`, `Locale: bn-BD`. |
| `TC-MAIL-004` | ABP Background Worker scheduled dispatcher defaults to 60s | Default config (`DispatchIntervalSeconds=60`) | 1. Enqueue email.<br>2. Check `/metrics` (`queue.intervalSeconds`) & `/health/ready` (`dispatcher.intervalSeconds`) and wait ~65s.<br>3. Refresh `/email-queue`. | `intervalSeconds == 60`; dispatcher claims due row, invokes adapter, updates status (`Sent` in capture mode) and records `EmailDeliveryAttempts`. |
| `TC-MAIL-005` | Configurable dispatcher interval override | Env `Communication__EmailQueue__DispatchIntervalSeconds=15` | 1. Verify `/metrics` `intervalSeconds == 15` and dispatch occurs within ~15s. | Interval overrides cleanly without code changes. |
| `TC-MAIL-006` | Inspect email detail & delivery attempt history (UI gap check) | Dispatched / retried email ID | 1. Check `/email-queue` table for `Inspect / Attempts` action.<br>2. Call `GET /api/app/email-queue/{id}` & `/attempts`. | API returns full queue details, safe preview, and per-attempt outcome/duration/masked error; log UI gap if queue detail/attempt modal is absent. |
| `TC-MAIL-007` | Admin Cancel queued email from UI (`/email-queue`) | Message in `Queued` (e.g. future scheduled) | 1. Click `Cancel` button on queued row.<br>2. Wait across dispatcher cycle. | Status becomes `Cancelled`; dispatcher never sends it; cancel audited. |
| `TC-MAIL-008` | Admin Retry DeadLettered / Failed email from UI (`/email-queue`) | Message in `DeadLettered` or `Failed` | 1. Click `Retry` button on failed row.<br>2. Verify status & audit. | Resets to `Queued` for next dispatcher cycle; manual retry audited. *(Verify `Cancel`/`Retry` invalid-state error handling when clicked on an already `Sent` row!)* |
| `TC-MAIL-009` | Future `ScheduledForUtc` holds message until due | `POST /api/app/communications/enqueue` with `scheduledForUtc = now + 5 min` | 1. Check status before and after due time. | Remains `Queued` before `ScheduledForUtc`; dispatched only after due. |
| `TC-MAIL-010` | Priority ordering prevents transactional starvation | 5 low-priority (`10`) + 1 high-priority (`1`) queued together | 1. Observe dispatch order timestamps. | High-priority message dispatches first. |
| `TC-MAIL-011` | Transient failures retry with exponential backoff+jitter -> `DeadLettered` | Failing provider config | 1. Enqueue email and observe attempts up to `MaxAttempts`. | Retries with increasing backoff; transitions to `DeadLettered`; increments `deadLetterCount` metric. |
| `TC-MAIL-012` | Email Suppression list creation & enforcement (`/email-queue`) | On `/email-queue` | 1. Add suppression `bounced@erp.local` (`Reason: HardBounce`).<br>2. Check UI for Suppressions table & `GET /api/app/email-queue/suppressions`.<br>3. Enqueue email to `bounced@erp.local`. | Suppression added & blocks delivery (`Suppressed`); log UI gap if Suppressions list table is absent from `/email-queue`. |
| `TC-MAIL-013` | Save & Publish localized email template (`bn-BD` & `en`) | On `/email-queue` Templates | 1. Create template `LeaveNotice` in `bn-BD` with `{{name}}` placeholder.<br>2. Click `Publish` button on row. | Template saved & transitions `Draft -> Published`; `Publish` updates status; audited. |
| `TC-MAIL-014` | Reject invalid template placeholders (`422 TEMPLATE_PLACEHOLDER_INVALID`) | On `/email-queue` Templates | 1. Submit unclosed `{{name` in subject or HTML. | Rejected `422 TEMPLATE_PLACEHOLDER_INVALID`. |
| `TC-MAIL-015` | Template locale fallback to `en` when `bn-BD` missing | Template published in `en` only | 1. Enqueue email with `bn-BD` recipient. | Falls back gracefully to `en` without `500`. |
| `TC-MAIL-016` | Idempotency key deduplication on `/email/test` & `/communications/enqueue` | Same `Idempotency-Key` | 1. Send identical request twice.<br>2. Send same key with modified recipient/subject. | 1st replays `messageId` (single row); 2nd returns `409 IDEMPOTENCY_CONFLICT`. |
| `TC-MAIL-017` | Multi-tenant provider credential isolation | `DEMO` & `DEMO2` each with separate provider/secret | 1. Enqueue & dispatch in both tenants. | Dispatcher uses `DEMO` credentials strictly for `DEMO` emails and `DEMO2` credentials strictly for `DEMO2`. |
| `TC-MAIL-018` | Multi-instance concurrent lease safety (no duplicate send) | 2+ running instances | 1. Enqueue 20 emails concurrently. | Each row dispatched once (`AttemptCount == 1` on success). |
| `TC-MAIL-019` | Retention cleanup deletes old expired queue records | Rows older than `RetentionDays` | 1. Run cleanup/retention policy. | Expired `Sent`/`DeadLettered` rows pruned per policy while recent rows remain. |
| `TC-MAIL-020` | Dispatcher health, heartbeat & metrics | Running API | 1. Check `/health/ready` & `/metrics`. | Exposes `isRunning`, `lastHeartbeatUtc`, `heartbeatFresh`, `queueDepth`, `oldestPendingAgeSeconds`, `deadLetterCount`. |
| `TC-MAIL-021` | Validation errors on invalid email addresses / missing subject | On `/email-queue` | 1. Submit invalid email `not-an-email` in Test Email / Enqueue / Suppression. | Returns `422 VALIDATION_FAILED`. |
| `TC-MAIL-022` | Non-admin denied email queue & provider APIs | `Employee` role | 1. Visit `/email-queue` or call endpoints. | Denied `403 PERMISSION_DENIED`. |

---

### Suite 10: Multilanguage (`bn-BD`/`en`), Regional Formatting & Bangla PDFs (`F-18`, `AMD-02`, `J-08`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-LOC-001` | Create, publish & retire localization resource (`/localization`) | On `/localization` | 1. Create `Module: Core`, `Key: custom.banner`, `Locale: bn-BD`, `Text: স্বাগতম ব্যানার`.<br>2. Click `Publish`.<br>3. Verify table visibility of `Text`, then click `Retire`. | Lifecycle transitions `Draft -> Published -> Retired`; audited & cache invalidated. *(Log UI defect if `Text` column is missing from table!)* |
| `TC-LOC-002` | Localization completeness check (`GET /api/app/localization/check`) | Dashboard & API | 1. Check Dashboard card `bn-BD/en complete` & API `/localization/check`. | Returns `complete: true` when `bn-BD` and `en` keys match; `false` if any baseline key is missing in one language. |
| `TC-LOC-003` | ABP `/api/abp/application-localization` serves `bn-BD` & `en` catalogs | Unauthenticated / authenticated | 1. `GET /api/abp/application-localization?cultureName=bn-BD` & `cultureName=en`. | Returns `resources.Erp.texts` in requested language matching `currentCulture`. |
| `TC-LOC-004` | Locale resolution precedence (`X-Locale > Accept-Language > User Pref > Tenant Default > en`) | User=`en`, Tenant=`bn-BD` | 1. Call `GET /api/app/localization/resolve?key=nav.dashboard` varying `X-Locale` and `Accept-Language` and unsupported `xx-YY`. | Resolves in exact precedence order and echoes `X-Resolved-Locale` response header. |
| `TC-LOC-005` | Stable error codes + localized Bangla/English error messages | Trigger `401`, `403`, `422` | 1. Repeat failing API/UI action in `en` and `bn-BD`. | Error `code` stays identical while `message` switches cleanly between English and Bangla. |
| `TC-LOC-006` | UTC persistence & `Asia/Dhaka` (UTC+6) Dashboard time display | Logged in on `/dashboard` | 1. Inspect `#local-time` on `/dashboard` vs UTC timestamps in `/audit` table. | `/audit` records UTC (`OccurredAtUtc`), while `/dashboard` formats display time in `Asia/Dhaka`. |
| `TC-LOC-007` | `BDT` currency & Bangla numerals formatting without altering stored amount | On `/dashboard` & `/workflows` | 1. Compare `#currency-format` and workflow amounts in `en` (`125,000.50 BDT`) vs `bn-BD` (`১,২৫,০০০.৫০ BDT` / `৳`). | Display adapts to locale; stored decimal amounts in DB/JSON remain unchanged. |
| `TC-LOC-008` | Bangla PDF rendering (`POST /api/app/localization/pdf`) | Authenticated user | 1. Check `/localization` UI for PDF test/preview button.<br>2. Post Bangla conjunct text (`বাংলাদেশ শ্রম আইন ২০০৬ — ক্ষ, জ্ঞ, শ্র`) to `/api/app/localization/pdf`. | Returns valid `application/pdf` embedding Bangla-capable font with legible conjuncts; log UI gap if no PDF test trigger exists in UI. |
| `TC-LOC-009` | Bangla Unicode normalization & search collation | Records in NFC vs NFD Bangla | 1. Search via `/api/app/search?q=বাংলাদেশ`. | Matches consistently without encoding loss. |
| `TC-LOC-010` | UTF-8 CSV/XLSX round-trip integrity | User/Unit with Bangla name `তানভীর আহমেদ` | 1. Export CSV & download import template.<br>2. Re-import via bulk dry-run. | Bangla characters preserve cleanly (no mojibake or `?`). |
| `TC-LOC-011` | Cross-tenant localization resource override isolation | Tenant A publishes override for `custom.x` | 1. Tenant B resolves `custom.x`. | Tenant B never sees Tenant A's custom text. |
| `TC-LOC-012` | Localization cache hit & publish invalidation | Same key read twice then published | 1. Read twice, publish v2, read again. | Read 2 hits cache; Read 3 immediately returns v2. |
| `TC-LOC-013` | `Publish` / `Retire` idempotency or invalid state transition | Already `Retired` resource | 1. Click `Publish` on `Retired` resource. | Handled cleanly (`409` or explicit validation error, no `500`). |
| `TC-LOC-014` | Missing required fields on resource creation | On `/localization` | 1. Submit blank `Key` or `Text`. | Rejected `422 VALIDATION_FAILED`. |
| `TC-LOC-015` | Non-admin denied localization publish/retire | `Employee` role | 1. Call `POST /api/app/localization/resources` or `/publish`. | Returns `403 PERMISSION_DENIED`. |
| `TC-LOC-016` | Fallback when remote localization endpoint fails | Blocked/offline remote fetch in UI | 1. Simulate failed `/localization/resources`. | UI falls back seamlessly to bundled `I18nService` translations without blank labels. |

---

### Suite 11: Bangladesh Jurisdiction & Labour-Law Compliance Framework (`F-19`, `AMD-01`, `J-06`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-LGL-001` | Seeded Bangladesh legal rule sets start in `PendingLegalReview` / `Draft` | Seeded tenant on `/legal` | 1. Open `/legal` and inspect rule sets & `/api/app/legal/rule-sets/{id}/versions` + `/legal/templates`. | Shows `BD-LABOUR-ANNUAL-LEAVE` & `BD-LABOUR-OVERTIME` (`PendingLegalReview`) and `StatutoryNotice` templates (`Draft`), never pre-approved without legal review. |
| `TC-LGL-002` | Create legal rule set from `/legal` UI | On `/legal` | 1. Submit `Code: BD-LABOUR-MATERNITY`, `Jurisdiction: BD`, `Legal source title`, `Name`. | Creates rule set and updates table. |
| `TC-LGL-003` | Create, Approve & Retire Legal Rule Version (UI + API) | Rule set ID | 1. Check `/legal` UI for Rule Versions form & Approve/Retire buttons.<br>2. Via API: create Draft v1 (`effectiveFrom: 2026-01-01`, `parametersJson: {"maternityWeeksMin":16}`) -> approve with empty `legalReviewReference` -> approve with `BD-LR-2026-01` -> retire. | Empty review ref returns `422 LEGAL_REVIEW_REQUIRED`; valid approval marks `Approved`; retire marks `Retired`. Log UI defect for missing Version/Approve/Retire UI controls. |
| `TC-LGL-004` | Effective-dated historical rule resolution (`asOf` date) | Approved v1 (`2026-01-01`..`2026-12-31`) & Approved v2 (`2027-01-01`..null) | 1. Call `GET /api/app/legal/rules/resolve?key=...&asOf=2026-12-31`.<br>2. Call `?asOf=2027-01-02`. | `2026-12-31` returns v1; `2027-01-02` returns v2; historical records never rewritten. |
| `TC-LGL-005` | Enforce mandatory Bangladesh legal minimum (`422 LEGAL_MINIMUM_VIOLATION`) | Approved `annualLeaveDaysMin = 20` | 1. Call `POST /api/app/legal/tenant-policy/validate` with `{ ruleKey: "annualLeaveDaysMin", value: 15 }`. | Rejected `422 LEGAL_MINIMUM_VIOLATION` naming the violated rule and version; check missing UI validator in `/legal`. |
| `TC-LGL-006` | Stricter/higher tenant policy accepted | Approved `annualLeaveDaysMin = 20` | 1. Validate `value: 25`. | Accepted (`200`). |
| `TC-LGL-007` | Missing / unapproved mandatory rule fails closed | Only `Draft` version exists for rule key | 1. Validate tenant policy against unapproved rule key. | Returns `422 LEGAL_RULE_UNAVAILABLE` / `LEGAL_RULE_NOT_FOUND`. |
| `TC-LGL-008` | Create & Approve Statutory Holiday Calendar (`bn-BD` / `en`) | On `/legal` | 1. Fill Calendar `Version`, `Effective from`, `Holiday date`, `Name (Bn)`, `Name (En)`, `Type`, click `Create calendar`.<br>2. Check UI for `Approve calendar` action & test `POST /api/app/legal/calendars/{id}/approve`. | Calendar saved; approval requires `legalReviewReference` (`422 LEGAL_REVIEW_REQUIRED` if blank); log UI gap if Approve button missing. |
| `TC-LGL-009` | Resolve statutory calendar `asOf` date in `bn-BD` & `en` | Approved 2026 calendar | 1. `GET /api/app/legal/calendars/resolve?asOf=2026-03-26&locale=bn-BD` & `locale=en`. | Returns holiday details in requested language plus rest-day metadata. |
| `TC-LGL-010` | Statutory templates create, approve & bilingual render | Statutory Templates table on `/legal` | 1. Check UI for Template create/approve/render controls.<br>2. Via API: create `bn-BD`/`en` statutory notice -> approve with ref -> `POST /api/app/legal/templates/render`. | Renders Bangla & English placeholders cleanly; log UI gap if controls absent. |
| `TC-LGL-011` | Qualified legal sign-off record (`POST/GET /api/app/legal/signoffs`) | Approved rule version / calendar | 1. Record sign-off via API (`reviewerName`, `reviewerOrganization`, `signoffReference`, `scope`).<br>2. Check `/legal` UI for Sign-off form/table. | Persists sign-off & audit; log UI gap if absent from `/legal`. |
| `TC-LGL-012` | Legal response includes "not legal advice" disclaimer metadata | Approved rule version | 1. Inspect `GET /api/app/legal/rules/resolve` payload. | Contains disclaimer & legal signoff metadata. |
| `TC-LGL-013` | Tenant defaults match Bangladesh (`BD`, `BDT`, `Asia/Dhaka`, `bn-BD,en`) | Newly provisioned tenant | 1. Inspect Dashboard summary & `/tenants/current/usage`. | Shows `BDT`, `Asia/Dhaka`, `bn-BD`, `bn-BD,en`. |
| `TC-LGL-014` | Cross-tenant legal rule isolation | Custom rule set created in `DEMO` | 1. Query rule sets & resolve in `DEMO2`. | `DEMO2` cannot see or approve `DEMO` tenant-scoped rule sets. |
| `TC-LGL-015` | Ambiguous overlapping approved rule versions rejected or flagged | Attempt overlapping approved versions for same key/date | 1. Create overlapping effective dates and attempt approval/resolve. | Enforces non-ambiguous resolution (`422`/`409 LEGAL_RULE_AMBIGUOUS`). |
| `TC-LGL-016` | Statutory numbering hook integration | Sequence with `gapPolicy: NoGaps` & `statutoryHookKey` | 1. Create sequence on `/numbering` & allocate. | Records statutory hook metadata & sequence audit. |
| `TC-LGL-017` | Malformed `ParametersJson` or invalid JSON rejected | `/legal/rule-sets/{id}/versions` | 1. Submit invalid JSON string `{bad`. | Returns `422 VALIDATION_FAILED`. |
| `TC-LGL-018` | Non-admin denied legal management mutations | `Employee` role (`legal.read`) | 1. Open `/legal` and attempt `Create legal rule set` / `Create calendar`. | Read succeeds; writes return `403 PERMISSION_DENIED`. |

---

### Suite 12: Hash-Chained Audit (`ErpAbpAuditStore`), Retention, Legal Hold & Exports (`F-12`, `F-23`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUD-001` | Security & admin actions emit hash-chained audit logs | Perform actions in `/users`, `/roles`, `/configuration` | 1. Open `/audit` and inspect table.<br>2. Inspect `GET /api/app/audit`. | Records `SequenceNumber`, `Action`, `ResourceType`, `Outcome`, `OccurredAtUtc`, `CorrelationId`, actor, and hash links; zero plaintext secrets. |
| `TC-AUD-002` | Verify audit hash chain from `/audit` UI | On `/audit` | 1. Click `Verify` button (`GET /api/app/audit/verify`). | Displays intact chain verification confirmation (`valid: true`). |
| `TC-AUD-003` | ABP `ErpAbpAuditLogContributor` / `ErpAbpAuditStore` integration | Actions executed through `/api/app/*` ABP proxies | 1. Run proxy mutations (`createRole`, `saveConfig`).<br>2. Query `/api/app/audit`. | Actions recorded cleanly in tenant audit stream without dropping correlation IDs. |
| `TC-AUD-004` | Audit is strictly tenant-scoped | Events in `DEMO` vs `DEMO2` | 1. Open `/audit` as `DEMO` admin. | Only `DEMO` events appear. |
| `TC-AUD-005` | Save retention policy from `/audit` UI | On `/audit` | 1. Set `Data category: Documents`, `Retention days: 90`, click `Save retention policy`. | Policy updated and rendered in Retention Policies table. |
| `TC-AUD-006` | Retention cleanup protects Legal Hold documents (`POST /api/app/retention/cleanup-documents`) | Expired doc with `legalHold=true` vs expired doc with `legalHold=false` | 1. Check `/audit` & `/documents` for cleanup trigger.<br>2. Call `POST /api/app/retention/cleanup-documents`. | Held doc retained; non-held expired doc deleted; action audited. Log UI gap if cleanup button is missing. |
| `TC-AUD-007` | Tenant data export request & download (`/bulk`) | On `/bulk` | 1. Select `json` then `csv`, click `Request tenant export`. | Generates expiring single-use token, downloads valid `.json`/`.csv` file (verify `responseType: 'blob'` works cleanly with ABP `BulkService`!), excludes secrets/hashes. |
| `TC-AUD-008` | Expired, wrong, or cross-tenant export download token rejected | Export created in `DEMO` | 1. Call `GET /api/app/exports/{id}/download?token=wrong` or as `DEMO2`. | Returns `404`/`403` and audits denial. |
| `TC-AUD-009` | Negative retention days rejected | On `/audit` | 1. Submit `retentionDays: -1` or `0`. | Returns `422 VALIDATION_FAILED`. |
| `TC-AUD-010` | Non-admin denied audit & data governance | `Employee` role | 1. Open `/audit` or call `/api/app/audit` / `/retention-policies`. | Returns `403 PERMISSION_DENIED`. |

---

### Suite 13: Workflow & Approvals Engine (`F-11`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-WF-001` | Create workflow definition (`/workflows`) | On `/workflows` | 1. Submit `Code: EXP_CLAIM`, `Name: Expense`, `Version: 1`, `Steps JSON`, `Conditions JSON`. | Definition added to Definitions table. |
| `TC-WF-002` | Dry-run workflow simulation (`/workflows`) | `EXP_CLAIM` exists | 1. Enter `Simulate code: EXP_CLAIM`, `Amount: 75000`, click `Simulate`. | Displays routing preview JSON without persisting an instance. |
| `TC-WF-003` | Submit workflow instance (`/workflows`) | `EXP_CLAIM` exists, submitter User A | 1. Fill `Code`, `Entity type`, `Entity ID`, `Amount: 25000`, `Currency: BDT`, submit. | Instance created in `Pending`/`InProgress` and appears in Instances table with localized `formatMoney()`. |
| `TC-WF-004` | Self-approval rejected (`403 SELF_APPROVAL_NOT_ALLOWED`) | User A submitted instance I1 | 1. User A clicks `Approve` on I1 in `/workflows`. | Rejected `403 SELF_APPROVAL_NOT_ALLOWED`; state unchanged. |
| `TC-WF-005` | Multi-step approve by different authorized user (User B) | Pending instance I1 submitted by User A | 1. Log in as User B (within approval limit) -> click `Approve`. | Instance transitions to next step / `Approved`; audit & transition recorded. |
| `TC-WF-006` | Reject workflow instance & Resubmit gap check | Pending instance I2 | 1. User B clicks `Reject` on I2.<br>2. Inspect `/workflows` UI for custom rejection comment input, transition history (`/workflow/instances/{id}`), and `Resubmit` button (`/resubmit`). | Transitions to `Rejected`; verify API `POST /api/app/workflow/instances/{id}/resubmit` works; log UI gaps if custom reject comment, transition history viewer, and Resubmit button are missing! |
| `TC-WF-007` | Cancel workflow instance (`/workflows`) | Pending instance I3 | 1. Click `Cancel` on I3.<br>2. Try clicking `Approve`. | Status becomes `Cancelled`; subsequent approve fails `409 CONFLICT`. |
| `TC-WF-008` | Approval exceeding User B's approval limit denied | User B limit `10,000 BDT`, claim `25,000 BDT` | 1. User B attempts `Approve`. | Denied `403` approval limit exceeded. |
| `TC-WF-009` | Delegation-backed approval | User B delegates to User C | 1. User C clicks `Approve`. | Succeeds with delegation audit trail. |
| `TC-WF-010` | Approve/Reject terminal (`Approved`) instance fails | `Approved` instance | 1. Click `Approve` or `Reject`. | Fails `409 CONFLICT`. |
| `TC-WF-011` | Cross-tenant workflow isolation | `DEMO` instance ID | 1. `DEMO2` requests `GET /api/app/workflow/instances/{id}` or `/approve`. | Returns `404 NOT_FOUND`. |
| `TC-WF-012` | Malformed JSON steps or invalid workflow code rejected | On `/workflows` | 1. Submit invalid JSON in `Steps JSON` or simulate unknown code. | Returns `422` / `404` cleanly. |

---

### Suite 14: Documents (`FormData`/Blob), Number Sequences & Scheduled Jobs (`F-13`, `F-14`, `F-15`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-OPS-001` | Upload valid PDF/CSV via ABP `DocumentsService` (`FormData` + trailing slash check) | On `/documents` | 1. Select valid `.pdf`, enter `Category: Contract`, click `Upload document`.<br>2. Inspect Network (`POST /api/app/documents/`) & table. | Multipart `FormData` succeeds (`201 Created`) without `Content-Type: application/json` interference or trailing-slash `404`; document appears in table. |
| `TC-OPS-002` | Reject disallowed file extensions (`.exe`, `.bat`, `.ps1`) | On `/documents` | 1. Attempt uploading `test.exe`. | Rejected `415 FILE_TYPE_NOT_ALLOWED`; nothing stored. |
| `TC-OPS-003` | Upload document version chain (`previousVersionId`) & inspect versions | Doc `D1` uploaded | 1. Paste `D1.id` into `Previous version ID`, upload `D2`.<br>2. Check UI for version history button (`GET /api/app/documents/{id}/versions`). | `D2` gets `version: 2`; API returns v1 & v2; log UI gap if version history viewer missing. |
| `TC-OPS-004` | Download document via ABP `DocumentsService` (`responseType: 'blob'`) | Uploaded Bangla PDF `চুক্তি.pdf` | 1. Click `Download` button on row in `/documents`.<br>2. Inspect downloaded file bytes & HTTP request. | Browser downloads intact, non-corrupted PDF file (`blob` forwarding works properly in ABP `RestService`). |
| `TC-OPS-005` | Legal Hold toggle & Delete protection (`/documents`) | Doc `D1` (`legalHold=false`) | 1. Click `Hold` -> confirm `DELETE` fails (`409`).<br>2. Click `Hold` again to release -> click `Delete`. | Held doc cannot be deleted; released doc deletes (`200`); log UI defect if table does not show `Legal Hold` status column (`true`/`false`)! |
| `TC-OPS-006` | Upload without selecting file | On `/documents` | 1. Click `Upload document` with no file chosen. | Shows friendly `FILE_REQUIRED` error. |
| `TC-OPS-007` | Create Number Sequence & Allocate sequentially (`/numbering`) | On `/numbering` | 1. Create `DocType: INV`, `Branch: DHK`, `Year: 2026`, `Prefix: INV-DHK-`, `Padding: 4`, `GapPolicy: AllowGaps`.<br>2. Click `Allocate` twice. | Success banner displays `Allocated: INV-DHK-0001` then `INV-DHK-0002`. |
| `TC-OPS-008` | Concurrent Number Sequence allocation (no duplicates) | Sequence `INV-DHK-` | 1. Fire 10 parallel `POST /api/app/numbering/sequences/{id}/allocate` calls. | 10 distinct sequential numbers returned; zero duplicates. |
| `TC-OPS-009` | `NoGaps` sequence creation & gap policy check | On `/numbering` | 1. Create `GapPolicy: NoGaps` with `Statutory hook: BD-REG`. | Persists `NoGaps` & hook; enforces policy on failure/rollback. |
| `TC-OPS-010` | Duplicate sequence configuration or negative padding | On `/numbering` | 1. Submit `padding: 0` or `-1`. | Returns `422 VALIDATION_FAILED`. |
| `TC-OPS-011` | Create Scheduled Job in `Asia/Dhaka` (`/jobs`) | On `/jobs` | 1. Create `Name: NightlyAudit`, `Type: AuditCheck`, `Cron: 0 2 * * *`, `TimeZone: Asia/Dhaka`, `Recurring: true`. | Job appears in Jobs table with `Asia/Dhaka`. |
| `TC-OPS-012` | Execute Scheduled Job & verify Execution History | Job in `/jobs` | 1. Click `Execute` on job row.<br>2. Check UI for Executions History viewer (`GET /api/app/jobs/{id}/executions`). | Execution succeeds; API logs timestamp, status & correlation ID; log UI gap if execution history UI is absent. |
| `TC-OPS-013` | Job transient failure triggers retry history | Job ID | 1. Call `POST /api/app/jobs/{id}/execute?transientFailure=true`.<br>2. Inspect `/executions`. | Failed attempt & retry state recorded. |
| `TC-OPS-014` | Cancel Scheduled Job blocks future execution | Job in `/jobs` | 1. Click `Cancel` on row.<br>2. Click `Execute`. | Status becomes `Cancelled`; execute fails (`409`). |
| `TC-OPS-015` | Job idempotency key deduplication | `Idempotency key: job-k1` | 1. Submit identical Create Job form twice with `job-k1`. | Only 1 job created. |
| `TC-OPS-016` | Non-admin denied document/numbering/job mutations | `Employee` role | 1. Attempt upload, allocate, create/execute job. | Returns `403 PERMISSION_DENIED`. |
| `TC-OPS-017` | Download non-existent document GUID | Random GUID | 1. `GET /api/app/documents/{guid}/download`. | Returns `404 NOT_FOUND`. |
| `TC-OPS-018` | Cross-tenant document/sequence/job access denied | `DEMO` IDs | 1. `DEMO2` requests `DEMO` doc/sequence/job ID. | Returns `404 NOT_FOUND`. |

---

### Suite 15: API Clients, Webhooks, Entitlements, Global Search, Notifications & Rate Limits (`F-15`, `F-16`, `F-26`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-INT-001` | Create API client displays one-time secret once (`/integrations`) | On `/integrations` | 1. Enter `Name: BiSync`, `Scopes: organization.read`, click `Create API client`.<br>2. Refresh page and inspect table. | Message displays one-time `secret` on creation; table never exposes raw secret afterward. |
| `TC-INT-002` | Rotate API client secret (`/integrations`) | API client row | 1. Click `Rotate secret` on row. | Displays new one-time secret; old secret invalidated; audited. |
| `TC-INT-003` | Create webhook subscription (`/integrations`) & missing delivery/secret UI check | On `/integrations` | 1. Create webhook (`Events: user.invited`, `Target URL: https://example.test/hook`).<br>2. Inspect UI for `SecretReference` picker, `Test/Trigger delivery` button, and Delivery History table (`POST/GET .../deliveries`). | Subscription appears in table; test `/deliveries` API directly and log UI gap if secret picker / trigger / history UI are absent. |
| `TC-INT-004` | Reject unsafe webhook Target URL (`javascript:` / malformed) | On `/integrations` | 1. Submit `targetUrl: "not-a-url"` or `javascript:alert(1)`. | Rejected `422 VALIDATION_FAILED`. |
| `TC-INT-005` | Save & view Feature Entitlements (`/entitlements`) | On `/entitlements` | 1. Toggle `module:hr.employees`, set `Limit: 250`, `Source: AddOn`, click `Save entitlement`. | Updates Entitlements table and invalidates entitlements cache. |
| `TC-INT-006` | Server-side Entitlement Gate enforcement (`403 ENTITLEMENT_REQUIRED`) | Disable `module:core.documents` via `/entitlements` | 1. Set `module:core.documents` `Enabled=false`.<br>2. Navigate to `/documents` and call `GET /api/app/documents`. | `EntitlementGateMiddleware` returns `403 ENTITLEMENT_REQUIRED`; re-enabling restores access. |
| `TC-INT-007` | Expired entitlement treated as disabled | Entitlement with past `ExpiresAtUtc` | 1. Save entitlement with yesterday's UTC timestamp and verify gating. | Feature denied as unentitled. |
| `TC-INT-008` | Global Search (`/api/app/search`) UI absence & permission/tenant filtering | Tenant A & B records matching `Dhaka` / `ঢাকা` | 1. Check header/sidebar for Global Search UI.<br>2. Call `GET /api/app/search?q=Dhaka` as full admin, then as `organization.read`-only user, then user with 0 read perms. | Admin gets Tenant A User/Org/Doc/Legal matches only; restricted user gets ONLY `OrganizationUnit`; 0-perm user gets `403`; log UI defect that Search UI is absent. |
| `TC-INT-009` | Bangla Global Search query | Record named `ঢাকা` | 1. `GET /api/app/search?q=ঢাকা`. | Accurately matches Bangla UTF-8 records. |
| `TC-INT-010` | Empty Search query returns `422 VALIDATION_FAILED` | Authenticated user | 1. `GET /api/app/search?q=`. | Returns `422 VALIDATION_FAILED`. |
| `TC-INT-011` | Create, Read & Archive in-app notifications (`/notifications`) | On `/notifications` | 1. Create notification for self (`Locale: bn-BD`).<br>2. Click `Read` -> verify `Read`.<br>3. Click `Archive` -> verify `Archived`. | Status transitions `Unread -> Read -> Archived` cleanly with audit. |
| `TC-INT-012` | Cross-user notification privacy | Notification addressed to User A | 1. User B in same tenant calls `POST /api/app/notifications/{id}/read`. | Returns `404 NOT_FOUND`. |
| `TC-INT-013` | Rate Limit enforcement (`429 RATE_LIMIT_EXCEEDED` + `Retry-After`) | Burst request test | 1. Exceed `RateLimit:PermitLimit` within `WindowSeconds`. | Returns `429` JSON `{ code: "RATE_LIMIT_EXCEEDED" }` with `Retry-After` header. |
| `TC-INT-014` | API Idempotency conflict (`409 IDEMPOTENCY_CONFLICT`) | Write endpoint with `Idempotency-Key` | 1. Send same `Idempotency-Key` twice with different request bodies. | Returns `409 IDEMPOTENCY_CONFLICT`. |
| `TC-INT-015` | Search never leaks password hashes, tokens, or secrets | `GET /api/app/search?q=demo` | 1. Inspect JSON fields of matched `User`. | Zero `PasswordHash`, `SecurityStamp`, or MFA secret fields returned. |
| `TC-INT-016` | Non-admin denied `/integrations` & `/entitlements` | `Employee` role | 1. Open `/integrations` & `/entitlements`. | Returns `403 PERMISSION_DENIED`. |
| `TC-INT-017` | OpenAPI spec matches live `/api/app/*` routes | Running API | 1. Fetch `GET /openapi/v1.json`. | Valid OpenAPI JSON listing `/api/app/*` endpoints. |
| `TC-INT-018` | Cross-tenant API client/webhook rotation/delivery rejected | `DEMO` client/webhook ID | 1. `DEMO2` attempts rotate/delivery on `DEMO` ID. | Returns `404 NOT_FOUND`. |

---

### Suite 16: Bulk Import / Export (`CSV`/`XLSX`) & Module Registry (`F-21`, `F-22`, `J-07`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-BULK-001` | Download localized `users` CSV & XLSX templates (`/bulk`) | On `/bulk` | 1. Switch UI to `বাংলা` -> click `Users CSV template` & `Users XLSX template`.<br>2. Repeat in `English`. | Downloads valid UTF-8 `.csv` & `.xlsx` files with localized headers (and verify `organization-units` template download via API / log missing UI button!). |
| `TC-BULK-002` | Bulk import Dry Run (`dryRun=true`) with Bangla UTF-8 data | CSV with valid English & Bangla names (`নাসরিন আক্তার`) | 1. Select file, `Import type: users`, `Mode: AllOrNothing`, check `Dry run`, click `Run import`.<br>2. Check `/users`. | `#bulk-result` shows `validRows`, `errorRows: 0`, `committedRows: 0`, `isDryRun: true`; **no users created**; dry run audited. |
| `TC-BULK-003` | `AllOrNothing` mode commits 0 rows if 1 row fails | CSV with 2 valid + 1 invalid email row | 1. Uncheck `Dry run`, `Mode: AllOrNothing`, click `Run import`.<br>2. Check `/users` & download `/api/app/imports/{id}/errors?locale=bn-BD`. | Batch status `Failed`/`Rejected`, `committedRows: 0`; localized CSV error report identifies failing row & column. |
| `TC-BULK-004` | `PartialSuccess` mode commits valid rows & reports failed row | CSV with 2 valid + 1 invalid row | 1. `Mode: PartialSuccess`, uncheck `Dry run`, click `Run import`.<br>2. Check `/users` & `/errors`. | Batch status `PartiallyCompleted`, `committedRows: 2`; 2 valid users exist in `/users`; error report contains only invalid row. |
| `TC-BULK-005` | Bulk import `organization-units` with Bangla UTF-8 | Valid `organization-units` CSV with Bangla names | 1. Upload on `/bulk` with `Import type: organization-units`, `Dry run: false`.<br>2. Check `/organization`. | Org units created with intact Bangla UTF-8 text. |
| `TC-BULK-006` | Large bulk import (>500 rows) background queuing & batch polling UI check | 505-row valid CSV | 1. Submit on `/bulk`.<br>2. Check UI for Batch History table, Status polling, `Cancel batch` button, and `Download error report` button. | Immediate response shows `Queued`; background worker completes processing (`GET /api/app/imports/{id}`); log UI gap if batch list/poll/cancel/errors UI are absent! |
| `TC-BULK-007` | File validation limits (empty, `.exe`, >10 MB, >10,000 rows) | Invalid test files | 1. Upload 0-byte, `.txt`/`.exe`, >10 MB, >10,000 rows. | Rejected (`422` / `415 FILE_TYPE_NOT_ALLOWED` / `413`); zero rows processed. |
| `TC-BULK-008` | Bulk import idempotency replay & conflict | Same file + `Idempotency key: imp-k1` | 1. Run twice with `imp-k1`.<br>2. Modify CSV & run again with `imp-k1`. | 2nd replays batch ID without duplicate import; 3rd returns `409 IDEMPOTENCY_CONFLICT`. |
| `TC-BULK-009` | Cancel queued import batch (`POST /api/app/imports/{id}/cancel`) | Queued >500-row batch | 1. Submit large batch and immediately cancel via API. | Batch transitions to `Cancelled`. |
| `TC-BULK-010` | Cross-tenant import batch & error report isolation | `batchId` from `DEMO` | 1. `DEMO2` calls `GET /api/app/imports/{id}` or `/errors` or `/cancel`. | Returns `404 NOT_FOUND`. |
| `TC-BULK-011` | List & toggle Module Enable/Disable (`/modules`) | On `/modules` | 1. Open `/modules`.<br>2. Click `Disable` on `core.documents` -> verify `GET /api/app/modules/core.documents/enabled` (`enabled: false`).<br>3. Click `Enable`. | Toggles module for active tenant only, invalidates cache, and `modules` table renders cleanly. *(Log UI defect: Modules table should show current `Enabled` state badge per tenant!)* |
| `TC-BULK-012` | Register valid Module Manifest (`POST /api/app/modules/register`) | Platform Admin (MFA active) | 1. Register valid manifest declaring `bn-BD` + `en` locales.<br>2. Register same `ModuleId` again. | 1st succeeds (`200`); duplicate returns `409 CONFLICT`. |
| `TC-BULK-013` | Reject Module Manifest missing `bn-BD` or `en` localization | Platform Admin | 1. Register manifest with `localizationLocales: ["en"]` only. | Rejected `422 VALIDATION_FAILED`. |
| `TC-BULK-014` | Bulk import `organization-units` template download button check | On `/bulk` | 1. Inspect `/bulk` UI buttons vs `GET /api/app/imports/templates/organization-units`. | API supports `organization-units` template; log UI gap if only `Users` template buttons exist. |
| `TC-BULK-015` | Export request & download button format `json` vs `csv` | On `/bulk` | 1. Download `json` export, then `csv` export. | Both produce valid, non-empty UTF-8 files matching selected format. |
| `TC-BULK-016` | Non-admin denied `/bulk` & `/modules` mutations | `Employee` role | 1. Attempt upload/export/enable/disable. | Returns `403 PERMISSION_DENIED`. |

---

### Suite 17: Tenant-Safe Caching, Operational Readiness, Security Headers & SLA (`F-20`, `F-25`, `AMD-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-SYS-001` | Cache hit/miss & invalidation metrics via `/metrics` | Clean `/metrics` snapshot | 1. Record `cache` counters.<br>2. Call `/api/app/localization/resources` twice.<br>3. Publish a resource and re-check `/metrics`. | Hits increase on repeat read; invalidations increase on write; zero secrets in `/metrics`. |
| `TC-SYS-002` | Cross-tenant cache isolation (`DEMO` vs `DEMO2`) | Different values for same config/localization key in `DEMO` and `DEMO2` | 1. Warm cache in `DEMO`.<br>2. Query same key in `DEMO2`. | `DEMO2` strictly gets `DEMO2` data (`tenant:{tenantId}:...` key isolation). |
| `TC-SYS-003` | `/health` & `/health/ready` liveness & readiness probes | Running API + SQL Server + ABP background worker | 1. Call `GET /health` and `GET /health/ready`. | `/health` -> `200 ok`; `/health/ready` -> `200 ready` with `database: true`, `dispatcher.isRunning`, `heartbeatFresh: true`, `intervalSeconds`. |
| `TC-SYS-004` | Security headers on both `200` and `4xx`/`500` responses | API + SPA routes | 1. Inspect HTTP headers on `/login`, `/api/app/users`, and failing `401`/`404` calls. | Present: `Content-Security-Policy`, `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `X-Correlation-Id`, `X-Resolved-Locale`. |
| `TC-SYS-005` | Disallowed CORS origin rejected | `Origin: https://attacker.example` | 1. Send `OPTIONS` preflight & `GET` with disallowed origin. | No `Access-Control-Allow-Origin: *` or echoed attacker origin returned. |
| `TC-SYS-006` | XSS & SQL injection neutralization across all admin forms | `/organization`, `/localization`, `/notifications`, `/workflows` | 1. Submit `<img src=x onerror=alert(1)>` and `' OR 1=1;--` into Name/Title/Text fields.<br>2. View rendered tables. | Safely escaped as plain text; zero script execution; parameterized EF queries unaffected. |
| `TC-SYS-007` | Zero secrets in browser JS bundle & `localStorage` | Browser DevTools on deployed site | 1. Inspect compiled JS bundles, `localStorage`, and `Network` JSON. | Zero JWT signing keys, DB strings, SMTP passwords, or seed admin passwords present in frontend assets. |
| `TC-SYS-008` | Interactive UI/API latency SLA (`95% <= 2s`, `p95 <= 500ms`) | Deployed `https://erp.radiowavehub.com` | 1. Measure 50 representative page navigations & reads. | Meets latency SLA; identify slow unpaged endpoints returning excessive rows. |
| `TC-SYS-009` | Concurrent cache single-flight resilience | Cold cache key | 1. Fire 10 simultaneous `GET /api/app/localization/resources` requests. | All 10 succeed (`200`) with identical results. |
| `TC-SYS-010` | `X-Correlation-Id` echo & generation | API client | 1. Send `X-Correlation-Id: qa-trace-001` -> verify echo.<br>2. Omit header -> verify generated ID. | Echoes custom correlation ID and includes it in error JSON `correlationId`. |
| `TC-SYS-011` | Malformed JSON body handled cleanly (`400`/`422`, no stack trace) | `POST /api/app/org/units` | 1. Send invalid JSON `{bad`. | Clean JSON error response without ASP.NET stack trace leakage. |
| `TC-SYS-012` | HTTPS redirect / HSTS check | HTTP request to host | 1. Request `http://` URL (on HTTPS deployment). | Redirects to `https://` or enforces HSTS. |
| `TC-SYS-013` | `Cache:Enabled=false` fallback verification | Ops/staging config toggle | 1. Disable cache via `Platform:Cache:Enabled=false`.<br>2. Read config/localization twice. | System operates normally from DB without throwing unhandled errors. |
| `TC-SYS-014` | Multi-tab session sign-out synchronization | Two open browser tabs | 1. Sign out in Tab 1.<br>2. Click Refresh in Tab 2. | Tab 2 gets `401`, clears session, redirects to `/login`. |
| `TC-SYS-015` | Browser Back/Forward navigation across admin routes | Navigate `/dashboard -> /users -> /organization -> /legal` | 1. Click browser Back & Forward repeatedly. | Each route reloads section data and updates `#erp-sidebar` active state cleanly. |
| `TC-SYS-016` | Unhandled global API errors never show `[object Object]` in UI | Trigger `409`, `422`, `500` during `AdminSectionComponent` actions | 1. Observe red error alert text in UI. | Human-readable `CODE: localized message` rendered, never `[object Object]`. |

---

## 4. Recommended Defect Triage & Execution Checklist

1. **Pass 1 — Server-Side Pagination Audit (`Suite 02`):** Execute `TC-PAGE-001` through `TC-PAGE-024` first by seeding >50 rows per entity (`users`, `org/units`, `email-queue`, `audit`, `localization/resources`, `tenants`) and logging every endpoint & UI table lacking server-side paging (`page`/`pageSize` or `skipCount`/`maxResultCount`, `totalCount`, and UI paginators).
2. **Pass 2 — Navigation, ABP Config & Auth (`Suite 00`, `Suite 01`, `Suite 04`):** Verify `#erp-sidebar`, `/platform` layout parity, empty `grantedPolicies` in `/api/abp/application-configuration`, 2-step MFA login + `/security` enrollment, and multi-tenant isolation.
3. **Pass 3 — Admin CRUD Completeness & Proxy Reliability (`Suite 05` – `Suite 16`):** Verify every broken or missing interactive admin action highlighted in Section 1.2 (especially `DocumentsService` `FormData`/`blob` handling, missing tables/actions on `users`, `organization`, `roles`, `configuration`, `email-queue`, `localization`, `legal`, `workflows`, `jobs`, `integrations`, `bulk`, `audit`, `support-access`, and `/platform`).
4. **Pass 4 — Full Sign-Off Re-Run:** Re-execute all **304** test cases after remediation of server-side pagination and admin UI defects.
