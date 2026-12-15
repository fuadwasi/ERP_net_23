# ERP Core Platform (`ERP_net_23`) — Comprehensive Black-Box Feature Test Plan

> **Target Application:** `https://erp.radiowavehub.com`  
> **Scope:** Full Black-Box QA Test Plan covering **F-01 through F-26**, **J-01 through J-09**, **AMD-01 through AMD-05**, UI Left-Side Navigation Menu, Tenant Admin Console, Platform Admin Console, and REST APIs (`/api/v1/*`, `/health`, `/health/ready`, `/metrics`).  
> **Source Baselines:**
> - [ERP_Core_Platform_Foundation_Knowledge.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md)
> - [ERP_Core_Platform_Requirement_Amendments.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md) (`AMD-01`–`AMD-05`)
> - [prd.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/inception/requirements/prd.md) (`F-01`–`F-26`, `J-01`–`J-09`)
> - [qa-checkpoints.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/inception/requirements/qa-checkpoints.md) (`QA-001`–`QA-054`)
> - Implemented UI/API surface (`web/src/app/*`, `src/Erp.Api/Endpoints*.cs`)

---

## 1. Test Environment, Accounts & Pre-Execution Triage Notes

### 1.1 Environment & Account Matrix

| Item | Value / Placeholder | Notes |
|---|---|---|
| Base URL | `https://erp.radiowavehub.com` | HTTPS production/staging target |
| API Base Path | `https://erp.radiowavehub.com/api/v1` | REST endpoints (134 paths in OpenAPI) |
| Operational Probes | `/health`, `/health/ready`, `/metrics`, `/openapi/v1.json` | Health, readiness, cache/queue metrics |
| Tenant Admin Account | `demo@erp.local` / `<TENANT_ADMIN_PASSWORD>` | Retrieve password from QA vault / test run brief (never commit secrets) |
| Platform Admin Account | `admin@radiowavehub.com` / `<PLATFORM_ADMIN_PASSWORD>` | Retrieve password from QA vault / test run brief (never commit secrets) |
| Supported Locales | `bn-BD` (Bangla), `en` (English) | Default tenant jurisdiction: `BD`, `BDT`, `Asia/Dhaka` |
| Browsers / Viewports | Chromium, Firefox, Edge (`1440×900`, `1280×800`, `768×1024`, `375×812`) | Desktop, tablet, and mobile responsive checks |

### 1.2 Known UI Implementation Findings (Observed in Angular Source Before Execution)

Inspection of the current Angular codebase (`web/src/app/`) reveals the root causes behind the reported missing/non-working admin UI functions and left-side menu behavior. **QA must still execute the UI test cases below and log each missing control as a confirmed `FAIL / UI Not Implemented` defect:**

1. **Read-Only Dashboard Cards Only ([dashboard.component.ts](file:///c:/00_WorkingDir/LnD/ERP_net_23/web/src/app/dashboard.component.ts)):**  
   `/dashboard` renders a left sidebar (`<nav class="sidebar">`) with anchor links (`Dashboard`, `Users`, `Organization`, `Email Queue`, `Localization`, `Legal Rules`, plus `Platform` for platform admins). However, `#users`, `#organization`, `#email-queue`, `#localization`, and `#legal` only scroll to **read-only count summary cards** (top 5 items). There are **no forms, modals, action buttons, tables, or dedicated sub-routes** for creating, editing, deleting, approving, retrying, uploading, or configuring any admin feature.
2. **Missing Left-Side Menu Items:**  
   Sections required by the PRD Admin Screen Inventory are absent from `<nav class="sidebar">` (e.g., *Roles & Permissions*, *Configuration & Secrets*, *Workflows*, *Documents*, *Number Sequences*, *Scheduled Jobs*, *API Clients & Webhooks*, *Entitlements*, *Audit Logs*, *Support Access*, *Bulk Import/Export*, *Retention & Data Export*, *Modules*, *Notifications*, *Global Search*).
3. **Platform Admin Page Has No Left Menu & No Functionality ([platform.component.ts](file:///c:/00_WorkingDir/LnD/ERP_net_23/web/src/app/platform.component.ts)):**  
   `/platform` renders `<main class="content standalone">` with **no left-side sidebar**, no top header/language switcher/sign-out button, and no tenant registry, provisioning, suspension, global config, monitoring, audit, or support-access controls—only a heading, a static message, and a link back to `/dashboard`.
4. **Missing MFA & Self-Service Auth UI ([login.component.ts](file:///c:/00_WorkingDir/LnD/ERP_net_23/web/src/app/login.component.ts), [ApiSupport.cs](file:///c:/00_WorkingDir/LnD/ERP_net_23/src/Erp.Api/ApiSupport.cs)):**  
   Backend enforces mandatory MFA (`403 MFA_REQUIRED`) for `PlatformAdministrator`, `TenantOwner`, and `TenantAdministrator` accounts, yet `LoginComponent` has no MFA code input, and no UI screens exist for MFA enrollment (`/auth/mfa/enroll`), MFA verification (`/auth/mfa/verify`), password recovery (`/auth/recovery/*`), invitation acceptance (`/invitations/accept`), or tenant switcher (`/auth/memberships`, `/auth/session/tenant`).
5. **Platform Admin Landing on `/dashboard` Without Tenant Context ([api.service.ts](file:///c:/00_WorkingDir/LnD/ERP_net_23/web/src/app/api.service.ts)):**  
   When `admin@radiowavehub.com` logs in without a tenant membership, `tenantId` remains `null`. Every tenant-scoped API call on `/dashboard` returns `403` and is silently caught (`catch(() => ...)`), leaving summary cards blank/`0`.

> **Testing Strategy:** Execute every test case **first via the Web UI** (to verify actual end-user behavior, left-side menu, forms, validation, and bilingual rendering) and **second via the REST API** (using Swagger/Postman/curl/Playwright) to determine whether a failure is **UI-only (missing/broken frontend)** or **End-to-End (backend defect)**.

---

## 2. Feature Coverage & Traceability Matrix

| Suite | Feature / Amendment IDs | Area Covered | Test Case IDs | Count |
|---|---|---|---|---|
| 00 | `F-17`, `F-18` | UI Shell, Left-Side Menu, Navigation, Responsive, Bilingual UI | `TC-UI-001` – `TC-UI-020` | 20 |
| 01 | `F-03`, `F-04` | Authentication, Lockout, MFA, Refresh Rotation, Recovery, Sessions | `TC-AUTH-001` – `TC-AUTH-020` | 20 |
| 02 | `F-01`, `F-02` | Platform Admin Console, Tenant Onboarding, Lifecycle, Boundaries | `TC-PLAT-001` – `TC-PLAT-018` | 18 |
| 03 | `F-01`, `F-02`, `J-02`, `J-09` | Multi-Tenant Isolation, Tenant Switching, Support Access Grants | `TC-ISO-001` – `TC-ISO-012` | 12 |
| 04 | `F-04` | Users, Invitations, Employee-ID Invite, User Lifecycle, Preferences | `TC-USR-001` – `TC-USR-016` | 16 |
| 05 | `F-05`, `J-04` | Organization Units, Positions, Effective-Dated Transfers, Reporting | `TC-ORG-001` – `TC-ORG-016` | 16 |
| 06 | `F-06` | RBAC, 9 Data Scopes, ABAC, Approval Limits, Delegations, SoD | `TC-AUTHZ-001` – `TC-AUTHZ-016` | 16 |
| 07 | `F-07` | 5-Level Scoped Config, Versioning, Mandatory Min, Secret References | `TC-CFG-001` – `TC-CFG-014` | 14 |
| 08 | `F-08`, `F-09`, `F-10`, `AMD-03` | Queued Email Outbox, 60s Configurable Dispatcher, Retries, Templates | `TC-MAIL-001` – `TC-MAIL-022` | 22 |
| 09 | `F-18`, `AMD-02`, `J-08` | Bangla (`bn-BD`) / English (`en`), Fallback, BST/BDT, Bangla PDF/Export | `TC-LOC-001` – `TC-LOC-016` | 16 |
| 10 | `F-19`, `AMD-01`, `J-06` | Bangladesh Jurisdiction, Labour Law Rule Packs, Calendars, Statutory Docs | `TC-LGL-001` – `TC-LGL-018` | 18 |
| 11 | `F-12`, `F-23` | Hash-Chained Audit, Tamper Verification, Retention, Legal Hold, Exports | `TC-AUD-001` – `TC-AUD-010` | 10 |
| 12 | `F-11` | Workflow Definitions, Simulation, Multi-Step Approval, Self-Approval | `TC-WF-001` – `TC-WF-012` | 12 |
| 13 | `F-13`, `F-14`, `F-15` | Document Management, Number Sequences & Gap Policies, Scheduled Jobs | `TC-OPS-001` – `TC-OPS-018` | 18 |
| 14 | `F-15`, `F-16`, `F-26` | API Clients, Webhooks, Entitlements, Global Search, Notifications, Limits | `TC-INT-001` – `TC-INT-018` | 18 |
| 15 | `F-21`, `F-22`, `J-07` | Bulk Import/Export (`CSV`/`XLSX`), Dry Run, Modes, Module Registry | `TC-BULK-001` – `TC-BULK-016` | 16 |
| 16 | `F-20`, `F-25`, `AMD-04` | Tenant-Safe In-Memory Cache, Health/Metrics, Security Headers, Performance | `TC-SYS-001` – `TC-SYS-016` | 16 |
| **Total** | **`F-01`–`F-26`, `AMD-01`–`AMD-05`** | **All Platform & Tenant Features** | — | **278** |

> *Note on `F-24` (`AMD-05` — Independent Document Verification Governance):* `F-24` governs pre-gate `agy` verification evidence and `AGY-xxx` issue logs in `aidlc-docs/reviews/agy/` rather than a runtime end-user feature on `https://erp.radiowavehub.com`.

---

## 3. Detailed Black-Box Test Cases

### Suite 00: UI Shell, Left-Side Navigation Menu, Responsive Layout & Bilingual UI (`F-17`, `F-18`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-UI-001` | Login page initial render & fields | Unauthenticated browser | 1. Open `https://erp.radiowavehub.com`.<br>2. Observe redirect and form elements. | Redirects to `/login`; displays app title, subtitle, Email/Identifier input, Password input, Sign-in button, and language switcher (`বাংলা` / `English`). Zero console/4xx/5xx errors. |
| `TC-UI-002` | Left-side menu presence on Tenant Admin Dashboard | Logged in as `demo@erp.local` | 1. Sign in.<br>2. Inspect left edge of viewport at `1440×900`. | Persistent left-side vertical sidebar (`~220px`+ wide) is visible on the left side of the layout beside main content. |
| `TC-UI-003` | Left-side menu completeness for Tenant Admin | Logged in as `demo@erp.local` | 1. Inspect every link in the left sidebar. | Left menu exposes dedicated navigable sections for all Tenant Admin areas: Dashboard, Users & Invitations, Organization & Transfers, Roles & Permissions, Configuration & Secrets, Communication / Email Queue & Templates, Localization, Bangladesh Legal Rules, Workflows, Documents, Numbering, Jobs, Integrations / API & Webhooks, Entitlements, Bulk Import/Export, Audit & Governance, Support Access, Notifications. |
| `TC-UI-004` | Left-side menu navigation opens real interactive pages (not dead anchors) | Logged in as `demo@erp.local` | 1. Click each left-menu item one by one. | Clicking each menu item navigates to a dedicated functional view/route (e.g., `/users`, `/organization`, `/email-queue`, etc.), highlights the active menu item, and displays interactive tables/forms/buttons (not static count-only cards). |
| `TC-UI-005` | Left-side menu presence on Platform Admin console (`/platform`) | Logged in as `admin@radiowavehub.com` | 1. Navigate to `/platform`.<br>2. Inspect layout. | Left-side sidebar menu remains visible on `/platform` (and all sub-pages) with Platform Admin links: Platform Dashboard, Tenants / Onboarding, Plans & Entitlements, Global Config, Support Access Grants, Infrastructure Monitoring, Platform Audit, Modules, plus Back to Tenant Console (if member). *(Known gap in `platform.component.ts`: `standalone` layout lacks sidebar.)* |
| `TC-UI-006` | Platform menu hidden from Tenant Admin | Logged in as `demo@erp.local` | 1. Inspect left sidebar.<br>2. Manually browse to `https://erp.radiowavehub.com/platform`. | `Platform` menu link is hidden from Tenant Admin. Direct URL navigation to `/platform` redirects away (to `/dashboard` or access denied) and never renders platform data. |
| `TC-UI-007` | Admin CRUD UI actions functional — Users & Invitations | Logged in as `demo@erp.local` | 1. Open Users section from left menu.<br>2. Attempt to invite user, resend invite, suspend/disable/reactivate user, assign role. | Interactive Invite form, user action buttons, and feedback banners work end-to-end with API persistence and UI list refresh. |
| `TC-UI-008` | Admin CRUD UI actions functional — Organization | Logged in as `demo@erp.local` | 1. Open Organization section.<br>2. Attempt to create Business Unit/Branch/Department, create Position, execute Transfer, add Reporting line. | Interactive forms & org tree render; creating/transferring updates tree and history immediately. |
| `TC-UI-009` | Admin CRUD UI actions functional — Roles, Scopes & Approvals | Logged in as `demo@erp.local` | 1. Open Roles & Permissions section.<br>2. Attempt to create role, assign permissions, assign role + data scope, configure approval limit & delegation. | Interactive role matrix, scope dropdown (all 9 scopes), limit and delegation controls operate without errors. |
| `TC-UI-010` | Admin CRUD UI actions functional — Config & Secrets | Logged in as `demo@erp.local` | 1. Open Configuration section.<br>2. Edit config value, view history, add/rotate secret. | Config changes save with effective date; secrets mask hint and never display plaintext after save. |
| `TC-UI-011` | Admin CRUD UI actions functional — Email Queue & SMTP | Logged in as `demo@erp.local` | 1. Open Email Queue section.<br>2. Configure SMTP provider, click **Send Test Email**, inspect queue item, cancel queued item, retry dead-lettered item, view suppressions & templates. | Test email shows "Queued" status immediately; retry/cancel/suppression/template publish buttons trigger API and update queue status. |
| `TC-UI-012` | Admin CRUD UI actions functional — Localization & Legal Rules | Logged in as `demo@erp.local` | 1. Open Localization & Legal sections.<br>2. Add/publish `bn-BD`/`en` resource, create/approve legal rule version, calendar, statutory template. | All forms, approval reference inputs, and render previews function cleanly in UI. |
| `TC-UI-013` | Admin CRUD UI actions functional — Workflow, Docs, Numbering, Jobs, Bulk, Audit | Logged in as `demo@erp.local` | 1. Open each operational section.<br>2. Create workflow/upload doc/allocate sequence/create job/run dry-run bulk import/verify audit chain. | Each admin module provides working interactive UI controls and accurate status/error messages. |
| `TC-UI-014` | Platform Admin UI actions functional — Tenant Registry & Lifecycle | Logged in as `admin@radiowavehub.com` | 1. Open `/platform`.<br>2. Register tenant, provision with BD defaults, add domain, suspend, reactivate, inspect usage, issue support grant. | All Platform Admin workflows execute cleanly in UI with confirmation and updated status badges. |
| `TC-UI-015` | Top header controls — Refresh, Language Toggle, Tenant Switcher, Sign Out | Logged in on `/dashboard` | 1. Click Refresh.<br>2. Click Language Switch.<br>3. Click Sign Out. | Refresh reloads dashboard data; Language switch toggles UI immediately between `en` and `bn-BD`; Sign Out clears tokens and returns to `/login`. |
| `TC-UI-016` | Bilingual toggle persistence across reload | Logged in as `demo@erp.local` | 1. Switch UI to `বাংলা`.<br>2. Hard reload (`F5`).<br>3. Switch back to `English` and reload. | All sidebar labels, headers, buttons, card headings, and API errors render in Bangla (`সারসংক্ষেপ`, etc.) and persist after reload via `localStorage` + `/users/me/preferences`. |
| `TC-UI-017` | Unknown route fallback & AuthGuard redirect | Unauthenticated user | 1. Visit `/dashboard`, `/platform`, `/unknown-route` directly while logged out. | Redirects to `/login`. Logged-in unknown route `/unknown-route` redirects cleanly to `/dashboard`. |
| `TC-UI-018` | Responsive layout at Tablet (`768×1024`) & Mobile (`375×812`) | Logged in on `/dashboard` & `/platform` | 1. Resize viewport to `768px` and `375px`.<br>2. Inspect left sidebar, header buttons, cards, and tables. | No horizontal overflow (`scrollWidth <= innerWidth`), sidebar adapts cleanly (drawer/wrap), buttons and text remain clickable and readable in both `en` and `bn-BD`. |
| `TC-UI-019` | Keyboard accessibility & focus order | Login & Dashboard pages | 1. Navigate using `Tab`, `Shift+Tab`, `Enter`. | Logical tab order across header, left-side menu, forms, and buttons; visible focus rings; `role="alert"` announces errors. |
| `TC-UI-020` | Console & unhandled HTTP error check on login/navigation | Clean browser DevTools open | 1. Log in as Tenant Admin.<br>2. Log in as Platform Admin.<br>3. Inspect Console and Network tabs. | Zero uncaught JS exceptions; zero silent swallowed `403`/`500` calls on initial landing (Platform Admin must not fire tenant-scoped calls without selected tenant). |

---

### Suite 01: Authentication, MFA, Password Recovery & Session Lifecycle (`F-03`, `F-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUTH-001` | Valid Tenant Admin sign-in (Email) | Active `demo@erp.local` | 1. Enter email and valid password on `/login`.<br>2. Submit. | `POST /api/v1/auth/login` returns `200`, issues JWT `accessToken` + `refreshToken`, resolves tenant membership, redirects to `/dashboard`. |
| `TC-AUTH-002` | Valid user sign-in via Employee ID | User with `employeeId` (e.g., `EMP-100`) and active status | 1. Enter `EMP-100` (non-email identifier) + password.<br>2. Submit via login form or `POST /api/v1/auth/login`. | Authenticates user, returns `200` with user & tokens. *(Note: UI `<input type="email">` currently blocks non-email Employee ID entry—test both UI input constraint and API!)* |
| `TC-AUTH-003` | Invalid password shows localized error (`en` and `bn-BD`) | Valid email | 1. Submit wrong password in English.<br>2. Switch login page to `বাংলা` and submit wrong password. | `401 UNAUTHENTICATED`; UI displays localized error (`Authentication is required.` / `প্রমাণীকরণ প্রয়োজন।`), never revealing whether email exists. |
| `TC-AUTH-004` | Blank/missing credentials validation | On `/login` or API | 1. Submit empty identifier or empty password. | UI prevents submission or shows field validation; API returns `422 VALIDATION_FAILED`. |
| `TC-AUTH-005` | Account lockout after 5 consecutive failed attempts | Dedicated disposable test user | 1. Submit wrong password 5 times.<br>2. Submit **correct** password on 6th attempt. | Attempts 1–4 return `401`; 5th locks account for 15 minutes; 6th attempt with valid password returns `423 ACCOUNT_LOCKED`; `auth.login.locked` audited. |
| `TC-AUTH-006` | Lockout recovery after lockout window expires | Locked test user after 15 mins | 1. Wait until `LockoutEndUtc` passes.<br>2. Log in with correct password. | Login succeeds (`200`), `AccessFailedCount` resets to `0`. |
| `TC-AUTH-007` | Suspended / Disabled / Terminated user login denied | Test user transitioned to `TemporarilySuspended` / `Disabled` / `Terminated` | 1. Attempt login with valid password.<br>2. Also test calling protected endpoint with previously issued JWT. | Login returns `403 FORBIDDEN`; existing JWT immediately fails with `401 UNAUTHENTICATED` on next API call. |
| `TC-AUTH-008` | Mandatory MFA enforcement for Platform & Tenant Admins | Admin user (`PlatformAdministrator`, `TenantOwner`, `TenantAdministrator`) with `MfaEnabled=false` | 1. Log in.<br>2. Call any privileged tenant/platform endpoint. | API returns `403 MFA_REQUIRED` (`MFA enrollment and verification is required for administrator accounts`); UI must prompt MFA enrollment rather than dead-ending. |
| `TC-AUTH-009` | MFA TOTP enrollment & verification flow | Authenticated user without MFA | 1. Trigger `POST /api/v1/auth/mfa/enroll` (or UI security page).<br>2. Capture TOTP `secret`/`otpauthUri` and `recoveryCodes`.<br>3. Submit valid 6-digit TOTP to `/auth/mfa/verify`. | Returns `verified: true`, sets `mfaEnabled: true`, rotates `security_stamp`, allows admin endpoints after re-auth. |
| `TC-AUTH-010` | MFA login with valid TOTP vs invalid TOTP vs recovery code | User with `MfaEnabled=true` | 1. Call login without `mfaCode`.<br>2. Call login with wrong `mfaCode`.<br>3. Call login with valid TOTP.<br>4. Call login with one-time recovery code (then retry same recovery code). | Missing code -> `403 MFA_REQUIRED`; invalid -> `401`; valid TOTP -> `200`; recovery code works **once** then rejected on reuse. |
| `TC-AUTH-011` | Tenant cannot disable mandatory admin MFA policy | Tenant Admin | 1. Attempt to disable admin MFA via config/policy UI or API. | Admin MFA remains mandatory; platform minimum cannot be undercut. |
| `TC-AUTH-012` | Refresh token rotation & normal renewal | Valid session `refreshToken` | 1. Call `POST /api/v1/auth/refresh` with `refreshToken`. | Returns new `accessToken` + new `refreshToken`; old `refreshToken` is marked revoked. |
| `TC-AUTH-013` | Refresh token reuse detection revokes entire session family | Rotated `refreshToken` (already used once) | 1. Replay old `refreshToken` to `/auth/refresh`.<br>2. Call protected API with newer access token from that user. | Returns `401 UNAUTHENTICATED`, revokes **all** sessions for that user, logs `auth.refresh.reuse` security audit event. |
| `TC-AUTH-014` | Password recovery anti-enumeration | Known email & unknown email | 1. Call `POST /api/v1/auth/recovery/request` for `demo@erp.local`.<br>2. Call same endpoint for `nobody@unknown.test`. | Both return identical HTTP `200` generic queued message (localized); only known active user generates an `EmailQueueMessages` `PasswordRecovery` row; no SMTP sent inline. |
| `TC-AUTH-015` | Password recovery confirmation & password policy enforcement | Valid recovery token | 1. Confirm with weak password (`12345678`, `<8 chars`, no digit, no letter).<br>2. Confirm with strong password (`ValidPass!2026`).<br>3. Replay same recovery token. | Weak passwords fail `422` (`PASSWORD_TOO_SHORT`/`COMMON`/`REQUIRES_LETTER`/`REQUIRES_DIGIT`); valid resets password, revokes prior sessions, returns `confirmed: true`; token replay fails. |
| `TC-AUTH-016` | Unverified phone number insufficient for recovery | User with phone metadata only | 1. Attempt account recovery via unverified phone number. | Refused; unverified phone never bypasses verified email/MFA recovery. |
| `TC-AUTH-017` | Active sessions view & single-session revocation | User logged in on 2 browsers/sessions | 1. Fetch `GET /api/v1/auth/sessions`.<br>2. Revoke Session B (`DELETE /api/v1/auth/sessions/{id}`).<br>3. Make API call using Session B's JWT. | Session B disappears from active sessions and its JWT immediately returns `401`, while Session A remains active. |
| `TC-AUTH-018` | Sign out revokes active session | Logged-in user | 1. Click Sign out (calls `/auth/logout` or clears client).<br>2. Attempt API call with old JWT after `/auth/logout`. | Client clears `erp.token`, `erp.user`, `erp.tenantId`, redirects to `/login`; `/auth/logout` revokes server session. |
| `TC-AUTH-019` | Expired or tampered JWT rejected | Protected endpoint | 1. Send request with missing `Authorization`, tampered signature, or expired JWT. | Returns `401 UNAUTHENTICATED` with `X-Correlation-Id` and localized error payload. |
| `TC-AUTH-020` | Unauthenticated user calling any protected endpoint | No token | 1. Request `/api/v1/users`, `/api/v1/platform/tenants`, `/api/v1/email-queue`, etc. | All return `401 UNAUTHENTICATED`. |

---

### Suite 02: Platform Administration, Tenant Onboarding & Lifecycle (`F-01`, `F-02`, `J-01`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-PLAT-001` | Platform Admin login & console access | `admin@radiowavehub.com` (MFA enrolled) | 1. Sign in.<br>2. Open `/platform` (and `GET /api/v1/platform/tenants`). | `/platform` displays platform console with left sidebar and lists all registered tenants with status, country, currency, timezone, plan, and user limits. |
| `TC-PLAT-002` | Register new Bangladesh tenant application | Authenticated Platform Admin (MFA active) | 1. Submit Register Tenant (`code: BENGAL`, `name: Bengal Textiles Ltd.`, `legalName`, `registrationDetails`, `domain: bengal.erp.local`). | `201 Created`; tenant created in `PendingProvisioning` status; audit event recorded. |
| `TC-PLAT-003` | Reject duplicate tenant code | `BENGAL` already exists | 1. Register another tenant with `code: BENGAL` (or case-variant `bengal`). | `409 TENANT_CODE_CONFLICT`; no duplicate created. |
| `TC-PLAT-004` | Provision tenant defaults to Bangladesh jurisdiction & locale | Tenant `BENGAL` in `PendingProvisioning` | 1. Provision with `planCode: Standard`, `ownerEmail`, `legalCategory: Garments`, `requiredDocuments: ["Trade License","Factory License","TIN"]`. | Status becomes `Active`; defaults applied: `country: BD`, `currency: BDT`, `timeZone: Asia/Dhaka`, `defaultLanguage: bn-BD`, `supportedLanguages: bn-BD,en`; owner user/membership & `Invite` email queued; provisioning history recorded. |
| `TC-PLAT-005` | Tenant domain registration & duplicate rejection | Two tenants `T1`, `T2` | 1. Add domain `t1.erp.local` to `T1`.<br>2. Attempt to add `t1.erp.local` to `T2`. | First returns `200`; second fails `409 DOMAIN_ALREADY_ASSIGNED`. |
| `TC-PLAT-006` | Tenant legal-document checklist CRUD (configurable per category) | Tenant Admin with `config.manage` | 1. List `/tenants/current/legal-document-requirements`.<br>2. Add `RMG` / `Factory License` (`isRequired: true`).<br>3. Update item (`PUT`).<br>4. Delete item (`DELETE`). | Checklist is persisted and configurable per tenant/category—not hardcoded to one universal list. |
| `TC-PLAT-007` | Platform view of tenant usage & plan limits | Platform Admin | 1. Open usage for tenant `DEMO` (`GET /api/v1/platform/tenants/{id}/usage`). | Returns `tenantCode`, `plan`, `maxUsers`, active user count, `currency`, `timeZone`, `defaultLanguage`, `supportedLanguages`. |
| `TC-PLAT-008` | Suspend active tenant invalidates cache & denies access | Active tenant with logged-in member & cached config | 1. Platform Admin suspends tenant (`POST /api/v1/tenants/{id}/suspend`).<br>2. Member calls tenant API. | Tenant status becomes `Suspended`; active sessions/cache invalidated; member API calls return `403 FORBIDDEN`; audit logged. |
| `TC-PLAT-009` | Reactivate suspended tenant | Suspended tenant | 1. Platform Admin calls `POST /api/v1/tenants/{id}/reactivate`.<br>2. Tenant member logs in and queries data. | Tenant returns to `Active`; authorized members regain access. |
| `TC-PLAT-010` | Retire tenant preserves history & blocks unauthorized reactivate | Active or Suspended tenant | 1. Platform Admin retires tenant (`POST /api/v1/tenants/{id}/retire`).<br>2. Check tenant list in `/platform/tenants`.<br>3. Attempt normal tenant operations. | Status becomes `Retired`; tenant remains queryable with full audit/provisioning history; tenant member operations denied. |
| `TC-PLAT-011` | Invalid tenant state transition rejected | Retired or Active tenant | 1. Attempt invalid transition (e.g., suspend an already `PendingProvisioning` or reactivate `Retired` improperly). | Returns `409 INVALID_TENANT_TRANSITION`; state unchanged. |
| `TC-PLAT-012` | Tenant Admin blocked from Platform endpoints | `demo@erp.local` | 1. Call `GET /api/v1/platform/tenants`, `POST /api/v1/tenants`, `POST /api/v1/tenants/{id}/suspend`, `POST /api/v1/modules/register`. | Every call returns `403 PLATFORM_ACCESS_REQUIRED` (or `403 MfaRequired`/`403 PermissionDenied`). |
| `TC-PLAT-013` | Tenant Admin cannot escalate self to `IsPlatformAdmin` | `demo@erp.local` | 1. Inspect user update/invite/role endpoints for any flag injection (`isPlatformAdmin: true`). | Ignored or rejected; `IsPlatformAdmin` remains `false`. |
| `TC-PLAT-014` | Platform Admin without tenant selection blocked from tenant endpoints | `admin@radiowavehub.com` with `tenantId=null` | 1. Call `GET /api/v1/users` or `/org/units` without selecting tenant or support grant. | Returns `403 TENANT_MISMATCH` (`Tenant context is required`). |
| `TC-PLAT-015` | Tenant plan maxUsers enforcement check | Tenant with `Plan.MaxUsers = 2`, 2 active users | 1. Attempt to invite/activate a 3rd user beyond plan limit. | Enforces limit per plan/entitlement rules or records usage quota violation cleanly. |
| `TC-PLAT-016` | Platform vs Tenant UI boundary consistency | Both portals | 1. Compare available features in Tenant Dashboard vs Platform Console. | Tenant Console manages single-tenant operations only; Platform Console manages registry, onboarding, plans, global configs, monitoring, support governance. |
| `TC-PLAT-017` | Tenant registration input validation | Platform Admin | 1. Submit empty `code`, overly long/invalid characters, invalid domain format. | Returns `422 VALIDATION_FAILED` with localized validation details. |
| `TC-PLAT-018` | Platform Admin view of tenant audit & system health | Platform Admin | 1. Check `/health`, `/health/ready`, `/metrics` and platform audit stream. | Reports database health, email queue metrics/heartbeat, cache metrics, and platform-level audit events without exposing secrets. |

---

### Suite 03: Multi-Tenant Isolation, Tenant Switching & Support Access Governance (`F-01`, `F-02`, `J-02`, `J-09`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-ISO-001` | Multi-tenant user lists memberships & switches tenant | Consultant user with active memberships in Tenant A & Tenant B | 1. Login without `requestedTenantId`.<br>2. Call `GET /api/v1/auth/memberships`.<br>3. Select Tenant A via `/auth/session/tenant`.<br>4. Switch to Tenant B via `/auth/session/tenant`. | Memberships lists both tenants; selecting Tenant A issues token scoped to A; switching to Tenant B issues new token scoped solely to B's roles/data. |
| `TC-ISO-002` | Client `X-Tenant-Id` header spoofing rejected | Authenticated in Tenant A | 1. Send `GET /api/v1/users` or `POST /api/v1/org/units` with header `X-Tenant-Id: <TenantB_Id>`. | Server middleware detects mismatch against JWT `tenant_id` claim and immediately rejects with `403 TENANT_MISMATCH`. |
| `TC-ISO-003` | Cross-tenant resource read by ID returns `404` (no existence leak) | Document/OrgUnit/Workflow/Email ID from Tenant A | 1. As Tenant B user, request `GET /api/v1/documents/{tenantA_docId}/download` or `GET /api/v1/email-queue/{tenantA_msgId}`. | Returns `404 NOT_FOUND` (not `403` and not data), confirming EF global filters + RLS isolation. |
| `TC-ISO-004` | Cross-tenant write/modify by foreign ID fails | Workflow/Doc/Email/User ID from Tenant A | 1. As Tenant B admin, attempt `POST /api/v1/users/{tenantA_userId}/suspend` or `POST /api/v1/email-queue/{tenantA_msgId}/cancel`. | Rejected (`404`/`403`); Tenant A record untouched. |
| `TC-ISO-005` | Support Access Grant request by Platform Admin | Platform Admin + Support Engineer user ID + Tenant A | 1. Call `POST /api/v1/platform/support-access/grants` with `purpose`, `scopePermissions: ["users.read"]`, `expiresAtUtc` (+1 hour). | Grant created in `Pending` state; support engineer cannot yet access Tenant A. |
| `TC-ISO-006` | Tenant approves Support Access Grant | Pending grant for Tenant A | 1. Tenant A Admin (different user, enforcing SoD if required) approves via `/support-access/grants/{id}/approve`. | Grant becomes `Active` with approver ID, timestamp, expiry, and audit log. |
| `TC-ISO-007` | Assigned Support Engineer assumes active grant (scoped + 15-min token) | Active grant assigned to Engineer E | 1. Engineer E calls `POST /api/v1/platform/support-access/grants/{id}/assume?tenantId={TenantA}`. | Issues temporary access token (`support_grant_id` claim, 15m TTL); audit records `support.assume`. |
| `TC-ISO-008` | Unassigned user cannot assume someone else's support grant | Active grant for Engineer E | 1. Different Platform Admin attempts `assume` on Engineer E's grant. | Returns `403 PERMISSION_DENIED` (`Only the assigned support engineer can assume this grant`). |
| `TC-ISO-009` | Support grant scope permissions enforced strictly | Active grant with only `users.read` | 1. Engineer E calls `GET /api/v1/users` (allowed).<br>2. Engineer E calls `POST /api/v1/invitations` or `GET /api/v1/secrets` (outside scope). | `users.read` returns `200`; out-of-scope endpoints return `403 PERMISSION_DENIED`. |
| `TC-ISO-010` | Revoked support grant immediately blocks access | Active grant assumed by Engineer E | 1. Tenant Admin revokes grant (`POST /api/v1/support-access/grants/{id}/revoke`) with reason.<br>2. Engineer E calls `GET /api/v1/users`. | Immediately fails with `403 SUPPORT_GRANT_EXPIRED_OR_REVOKED`; revocation audited. |
| `TC-ISO-011` | Expired support grant denied | Grant past `ExpiresAtUtc` | 1. Attempt `assume` or API call after expiry. | Fails `403 SUPPORT_GRANT_EXPIRED_OR_REVOKED`. |
| `TC-ISO-012` | Tenant admin reviews full support-access history | Tenant A after grant lifecycle | 1. Call `GET /api/v1/support-access/grants` as Tenant A Admin.<br>2. Call as Tenant B Admin. | Tenant A sees full timeline (request, purpose, scope, approver, expiry/revocation); Tenant B sees empty/own only. |

---

### Suite 04: Users, Invitations & User Lifecycle (`F-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-USR-001` | List tenant users | Tenant Admin | 1. Open Users page / `GET /api/v1/users`. | Lists only users belonging to active tenant with status, role/email/employeeId, preferredLanguage. |
| `TC-USR-002` | Invite new user via email with `bn-BD` locale | Valid `roleId`, optional `orgUnitId`, `dataScope: Department` | 1. Submit `POST /api/v1/invitations` with `email`, `roleId`, `locale: bn-BD`. | Creates `Invitation` (hashed token only), `Invited` membership, and `EmailQueueMessages` row with `Invite` template & `bn-BD` snapshot; HTTP returns fast without opening SMTP. |
| `TC-USR-003` | Invite user via Employee ID without corporate email | Employee `EMP-205` without email | 1. Submit `POST /api/v1/invitations` with `employeeId: EMP-205`, `email: null`, `roleId`. | Invitation succeeds with `employeeId` metadata; does not crash on null email. |
| `TC-USR-004` | Resend invitation | Pending invitation ID | 1. Call `POST /api/v1/invitations/{id}/resend`. | Issues new token/expiry, invalidates/rotates prior token, queues new invitation email, audits resend. |
| `TC-USR-005` | Accept valid invitation & verify login | Pending invitation raw token | 1. Call `POST /api/v1/invitations/accept` with `token`, `displayName`, valid password, `preferredLanguage: bn-BD`.<br>2. Log in with new credentials. | Activates `User` & `TenantMembership` (`Active`), assigns invited `RoleId` + `DataScope`, login succeeds (`200`). |
| `TC-USR-006` | Reuse already-accepted invitation token rejected | Accepted invitation token | 1. Resubmit `POST /api/v1/invitations/accept` with same token. | Returns `409 INVITATION_ALREADY_USED`; no duplicate membership. |
| `TC-USR-007` | Expired or invalid invitation token rejected | Expired (>7 days) or bogus token | 1. Submit `POST /api/v1/invitations/accept`. | Returns `410`/`422 INVITATION_EXPIRED` (or `404`/`422`); membership remains inactive. |
| `TC-USR-008` | Accept invitation with weak password fails policy | Pending invitation | 1. Submit `accept` with password `password` or `abc12`. | Returns `422` validation errors (`PASSWORD_TOO_COMMON` / `PASSWORD_TOO_SHORT`); invitation remains unconsumed. |
| `TC-USR-009` | Suspend user revokes sessions & blocks login | Active tenant user | 1. Suspend user (`POST /api/v1/users/{id}/suspend`) with reason.<br>2. Try existing token & fresh login. | User & membership status becomes `TemporarilySuspended`, sessions revoked, API/login denied, central identity & audit preserved. |
| `TC-USR-010` | Disable user | Active or suspended user | 1. Disable user (`POST /api/v1/users/{id}/disable`) with reason. | Status becomes `Disabled`; access blocked; historical audit/business links retained. |
| `TC-USR-011` | Reactivate suspended/disabled user | Suspended/Disabled user | 1. Reactivate (`POST /api/v1/users/{id}/reactivate`).<br>2. Log in. | Status becomes `Active`; user can authenticate again. |
| `TC-USR-012` | Terminate user & reject invalid reactivation | Active/Suspended user | 1. Terminate (`POST /api/v1/users/{id}/terminate`) with reason.<br>2. Attempt reactivation or login. | Status becomes `Terminated`; identity & audit history preserved permanently; invalid post-termination reactivation rejected (`409`). |
| `TC-USR-013` | Multi-tenant identity suspension/termination boundary | User with memberships in Tenant A and Tenant B | 1. Suspend/terminate user in Tenant A.<br>2. Log in and select Tenant B. | Membership status in Tenant A is isolated vs central user transitions (verify expected tenant-level membership vs central user behavior and ensure Tenant B data remains isolated). |
| `TC-USR-014` | Update current user language preference | Any authenticated user | 1. `PUT /api/v1/users/me/preferences` with `{"language": "bn-BD"}` then `"en"`. | Updates `User.PreferredLanguage`; invalidates relevant cache; persists across fresh sign-in. |
| `TC-USR-015` | Invalid language preference rejected | Authenticated user | 1. `PUT /api/v1/users/me/preferences` with `{"language": "fr-FR"}`. | Returns `422 VALIDATION_FAILED`. |
| `TC-USR-016` | Non-admin user denied user management endpoints | User with `Employee` role (`users.read` only) | 1. Call `POST /api/v1/invitations` or `POST /api/v1/users/{id}/suspend`. | Returns `403 PERMISSION_DENIED`. |

---

### Suite 05: Organization Structure, Positions & Effective-Dated History (`F-05`, `J-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-ORG-001` | Create full organization hierarchy | Tenant Admin | 1. Create `BusinessUnit` (`BU-RMG`), child `Branch` (`DHK-01`), child `Department` (`FIN`), child `Team` (`PAY`).<br>2. List `/api/v1/org/units`. | All 4 units persisted with valid `ParentId` hierarchy and returned scoped to active tenant. |
| `TC-ORG-002` | Reject duplicate org unit code within tenant | `FIN` exists in Tenant A | 1. Create another unit with `code: FIN` in Tenant A.<br>2. Create `FIN` in Tenant B. | Tenant A rejects with `409 ORG_CODE_CONFLICT`; Tenant B succeeds (codes are tenant-scoped). |
| `TC-ORG-003` | Delete unused org unit succeeds; delete referenced unit fails | Unused unit `U1` vs unit `U2` with active position/assignment/child | 1. `DELETE /api/v1/org/units/{U1}`.<br>2. `DELETE /api/v1/org/units/{U2}`. | `U1` deletes (`200`); `U2` rejects with `409 ORG_UNIT_IN_USE` preserving integrity. |
| `TC-ORG-004` | Create & list positions linked to org units | Valid org unit `DHK-01` | 1. `POST /api/v1/org/positions` (`code: MGR-FIN`, `title: Finance Manager`, `grade: G7`, `organizationUnitId`).<br>2. `GET /api/v1/org/positions`. | Position created and listed with unit linkage. |
| `TC-ORG-005` | Initial employee assignment & transfer (effective-dated) | Org units `Gazipur` (`GZP`) & `Chattogram` (`CTG`), `EMP-001` | 1. Transfer/assign `EMP-001` to `GZP` effective `2026-01-01`.<br>2. Transfer `EMP-001` to `CTG` effective `2026-07-01` with reason. | First assignment gets `EffectiveTo: 2026-06-30`; second assignment opens `EffectiveFrom: 2026-07-01`, `EffectiveTo: null`; both retained in history. |
| `TC-ORG-006` | Historical as-of organization query | `EMP-001` transferred `2026-07-01` | 1. Query `GET /api/v1/org/employees/EMP-001/assignment?asOf=2026-06-30`.<br>2. Query `?asOf=2026-07-01`. | `2026-06-30` returns `GZP`; `2026-07-01` returns `CTG`; `GET .../assignments` returns both records chronologically. |
| `TC-ORG-007` | Reject overlapping employee assignment | `EMP-001` assigned from `2026-07-01` onward | 1. Attempt transfer/assignment with earlier date (`2026-05-01`) overlapping active/existing range. | Returns `409 ASSIGNMENT_OVERLAP` without corrupting history. |
| `TC-ORG-008` | User vs Employee boundary verification | Employee `EMP-NO-USER` with no `User` login | 1. Assign/transfer `EMP-NO-USER` in org endpoints without creating a `User` account. | Succeeds; employee assignments do not require a login account, and disabling a login `User` does not erase employee org history. |
| `TC-ORG-009` | Create Primary & Matrix reporting lines | `EMP-001`, managers `MGR-1` & `MGR-2` | 1. `POST /api/v1/org/reporting` (`Primary`, `2026-01-01`..null).<br>2. `POST /api/v1/org/reporting` (`Matrix`, `2026-02-01`..`2026-12-31`). | Both saved; as-of `2026-06-01` returns both Primary & Matrix; as-of `2027-01-05` returns Primary only. |
| `TC-ORG-010` | Acting / Delegated reporting flags | `EMP-001`, acting manager `MGR-3` | 1. Create reporting line with `isActing: true`, `isDelegated: true`, effective dates. | Persists flags accurately and resolves during window. |
| `TC-ORG-011` | Reject invalid effective date range (`EffectiveTo < EffectiveFrom`) | Manager/employee refs | 1. `POST /api/v1/org/reporting` with `effectiveFrom: 2026-06-01`, `effectiveTo: 2026-05-01`. | Returns `422 INVALID_EFFECTIVE_RANGE`. |
| `TC-ORG-012` | Bangla Unicode names in org units & positions | Tenant Admin | 1. Create unit `ঢাকা প্রধান কার্যালয়` and position `মানবসম্পদ কর্মকর্তা`.<br>2. Fetch & search. | Stores and renders UTF-8 Bangla cleanly with zero `????` mojibake. |
| `TC-ORG-013` | Organization cache invalidation after write | Read `/org/units` twice, then create new unit | 1. `GET /api/v1/org/units` (populates cache).<br>2. `POST /api/v1/org/units` (creates `OPS`).<br>3. `GET /api/v1/org/units`. | Third call immediately includes `OPS` (no stale cached tree). |
| `TC-ORG-014` | Non-privileged user denied org mutations | `Employee` role (`organization.read` only) | 1. `GET /api/v1/org/units` (`200`).<br>2. `POST /api/v1/org/units` & `POST /api/v1/org/transfers`. | Read succeeds; writes return `403 PERMISSION_DENIED`. |
| `TC-ORG-015` | Query non-existent employee assignment/history | Unknown `EMP-99999` | 1. Call `GET /api/v1/org/employees/EMP-99999/assignment`. | Returns clean empty/`404` response without `500`. |
| `TC-ORG-016` | Cross-tenant transfer target unit rejected | `targetOrgUnitId` from Tenant B | 1. In Tenant A, call `POST /api/v1/org/transfers` referencing Tenant B's `OrganizationUnit.Id`. | Returns `404`/`422`; never links Tenant A employee to Tenant B org unit. |

---

### Suite 06: Layered Authorization, 9 Data Scopes, ABAC, Limits & Delegations (`F-06`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUTHZ-001` | List seeded permissions & roles | Tenant Admin | 1. Call `GET /api/v1/permissions` & `GET /api/v1/roles`. | Lists all 32+ permissions and system roles (`PlatformAdministrator`, `TenantOwner`, `TenantAdministrator`, `DemoAdministrator`, `Employee`) + tenant roles. |
| `TC-AUTHZ-002` | Create custom role & verify permission enforcement | Custom role `HR_AUDIT` with `[users.read, audit.read]` | 1. `POST /api/v1/roles`.<br>2. Assign to user membership.<br>3. User calls `/users` & `/audit` vs `/roles` POST. | Allowed endpoints return `200`; unassigned permissions (`authorization.manage`, `users.manage`) return `403 PERMISSION_DENIED`. |
| `TC-AUTHZ-003` | Role assignment invalidation refreshes permissions immediately | User currently logged in with cached permissions | 1. Remove/change user's role or data access policy.<br>2. Immediately call restricted endpoint with existing JWT. | Cache invalidation fires; removed permission is denied (`403`) on next request without waiting for token expiry. |
| `TC-AUTHZ-004` | Enforce all 9 Data Scopes | Test records/users across Own, Assigned, DirectReports, Team, Department, Branch, BusinessUnit, AllTenant, Explicit | 1. Assign roles with each of the 9 `DataScope` values (`POST /api/v1/roles/assignments`).<br>2. Query scoped resources (documents/search/org/approvals). | Each scope restricts visibility strictly to its boundary; invalid scope name rejected at assignment (`422`). |
| `TC-AUTHZ-005` | Data scope `Branch` denies foreign branch access | User with `Branch` scope = Gazipur (`GZP`) | 1. Access Gazipur resource vs Chattogram (`CTG`) resource. | Gazipur succeeds; Chattogram denied (`403`/`404`). |
| `TC-AUTHZ-006` | ABAC contextual policy creation & enforcement | `POST /api/v1/data-access-policies` | 1. Create ABAC rule (`conditionsJson`, e.g., deny export when state is `Posted` or outside hours).<br>2. Trigger matching operation. | Denied with `403` / ABAC policy code and audit logged. |
| `TC-AUTHZ-007` | Approval limit enforcement (`BDT` currency) | Manager limit = `100,000 BDT` (`POST /api/v1/approval-limits`) | 1. Approve workflow/request for `50,000 BDT`.<br>2. Attempt approval for `150,000 BDT`. | `50,000` succeeds; `150,000` is denied (exceeds authority limit) and audited. |
| `TC-AUTHZ-008` | Segregation of Duties (SoD) — No self-approval | User A submits workflow request | 1. User A (even if Manager/Admin) attempts to approve own submission. | Denied `403 SELF_APPROVAL_NOT_ALLOWED`. |
| `TC-AUTHZ-009` | Temporary delegation active window | Delegation from Manager M to Delegate D (`StartsAtUtc <= now <= EndsAtUtc`) | 1. `POST /api/v1/delegations`.<br>2. Delegate D acts within scope during window. | Permitted and audit logs both Delegate actor and Delegator authority. |
| `TC-AUTHZ-010` | Expired or future delegation denied | Delegation expired yesterday or starting tomorrow | 1. Delegate attempts approval/action. | Denied `403 DELEGATION_EXPIRED` (or unauthorized). |
| `TC-AUTHZ-011` | UI hiding never bypasses API authorization | User lacking `exports.manage` | 1. Bypass UI via direct `POST /api/v1/exports` using user's JWT. | Returns `403 PERMISSION_DENIED` and writes security denial audit event. |
| `TC-AUTHZ-012` | Suspended membership denied even with valid role assignment | Membership `TemporarilySuspended` | 1. User calls authorized endpoint. | Denied `403`. |
| `TC-AUTHZ-013` | Tenant A role cannot be assigned to Tenant B membership | Role in Tenant A, Membership in Tenant B | 1. `POST /api/v1/roles/assignments` mixing tenants. | Rejected (`404`/`403`). |
| `TC-AUTHZ-014` | List role assignments, approval limits & delegations | Tenant Admin | 1. Call `GET /api/v1/roles/assignments`, `/approval-limits`, `/delegations`. | Returns tenant-scoped lists only. |
| `TC-AUTHZ-015` | Invalid approval limit (`MaxAmount <= 0`) rejected | Tenant Admin | 1. Submit `maxAmount: -100`. | Returns `422 VALIDATION_FAILED`. |
| `TC-AUTHZ-016` | Non-admin cannot create roles or policies | `Employee` role | 1. Attempt `POST /api/v1/roles` or `POST /api/v1/data-access-policies`. | Returns `403 PERMISSION_DENIED`. |

---

### Suite 07: Configuration Precedence, Versioning & Secret Management (`F-07`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CFG-001` | List & create configuration definitions | Tenant/Platform Admin | 1. `GET /api/v1/config/definitions`.<br>2. `POST /api/v1/config/definitions` with `dataType`, `allowedScopesCsv`, `validationPattern`, `isOverridable`. | Lists platform defaults (password min length, dispatch interval, BD defaults, page size); new definition created cleanly. |
| `TC-CFG-002` | 5-level resolution precedence (`Platform -> Tenant -> Branch -> Module -> User`) | Overridable key `Pagination:DefaultPageSize` | 1. Set Platform=`20`, Tenant=`50`, Branch(`DHK`)=`30`, Module(`Core`)=`40`, User=`25`.<br>2. Call `GET /api/v1/config/resolve` progressively adding `branch`, `module`, `user`. | Resolves most specific scope (`User` > `Module` > `Branch` > `Tenant` > `Platform`) and reports resolution source. |
| `TC-CFG-003` | Mandatory non-overridable platform minimum enforced | `Security:MinimumPasswordLength` (`IsOverridable=false`, `IsMandatoryMinimum=true`, value `8`) | 1. Tenant Admin calls `PUT /api/v1/config/values` setting Tenant scope to `4`. | Rejected with `422 CONFIG_MINIMUM_VIOLATION` (or `VALIDATION_FAILED`); original value `8` unchanged. |
| `TC-CFG-004` | Validation regex enforced on config value | `Localization:DefaultLanguage` (`^(bn-BD|en)$`) | 1. Set value to `es-ES`. | Rejected with `422 VALIDATION_FAILED`. |
| `TC-CFG-005` | Effective-dated configuration versioning & history | Key `Custom:TaxRate` | 1. Set v1=`10` effective `2026-01-01`.<br>2. Set v2=`15` effective `2026-12-01`.<br>3. Call `GET /api/v1/config/history?key=Custom:TaxRate`. | Both versions preserved with `Version`, `EffectiveFromUtc`, `EffectiveToUtc`; history never overwrites v1. |
| `TC-CFG-006` | Config update invalidates tenant cache immediately | `GET /config/resolve` called before & after update | 1. Resolve key (cached).<br>2. Update value via `PUT /api/v1/config/values`.<br>3. Resolve immediately. | Returns updated value immediately. |
| `TC-CFG-007` | Tenant Admin cannot overwrite `Platform` scope config | `demo@erp.local` | 1. Send `PUT /api/v1/config/values` with `scope: "Platform"`. | Denied (`403 PLATFORM_ACCESS_REQUIRED` / `PERMISSION_DENIED`) unless Platform Admin. |
| `TC-CFG-008` | Save secret via `/api/v1/secrets` & verify zero raw leakage | Tenant Admin | 1. `POST /api/v1/secrets` (`name: SmtpPrimary`, `value: SuperSecret123!`).<br>2. Call `GET /api/v1/secrets`, `GET /audit`, `/metrics`. | Create & list return only `Id`, `Name`, `MaskedHint` (`****123!`), `Version`; raw secret NEVER appears in any API response, audit log, queue row, or cache. |
| `TC-CFG-009` | Rotate secret increments version & revokes old | Saved secret ID | 1. `POST /api/v1/secrets/{id}/rotate` with new secret.<br>2. List secrets. | `Version` increments (`v2`), `LastRotatedAtUtc` updates, new `MaskedHint` shown, rotation audited. |
| `TC-CFG-010` | Non-authorized member denied secrets access | User without `secrets.manage` | 1. `GET /api/v1/secrets` or `POST /api/v1/secrets`. | Returns `403 PERMISSION_DENIED` (or `SECRET_ACCESS_DENIED`). |
| `TC-CFG-011` | Cross-tenant secret rotation rejected | Secret ID belonging to Tenant A | 1. Tenant B admin calls `POST /api/v1/secrets/{tenantA_id}/rotate`. | Returns `404 NOT_FOUND`; Tenant A secret intact. |
| `TC-CFG-012` | Email queue dispatcher interval config visible (`60s` default) | Config definitions | 1. Inspect `Communication:EmailQueue:DispatchIntervalSeconds` & `/metrics`. | Default value is `60` seconds. |
| `TC-CFG-013` | Save empty secret value rejected | Tenant Admin | 1. Submit `POST /api/v1/secrets` with empty `value`. | Returns `422 VALIDATION_FAILED`. |
| `TC-CFG-014` | Config history scoped to tenant | Config key set in Tenant A and Tenant B | 1. Tenant A queries `/config/history`. | Sees only Tenant A + Platform entries, never Tenant B values. |

---

### Suite 08: Queued Email Outbox, Scheduled 1-Minute Dispatcher & Localized Templates (`F-08`, `F-09`, `F-10`, `AMD-03`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-MAIL-001` | Configure tenant SMTP/Email Provider using `SecretReference` | Saved `SecretReferenceId` in active tenant | 1. `POST /api/v1/email/providers` with `host`, `port`, `useTls`, `username`, `fromAddress`, `secretReferenceId`, `maxPerCycle`.<br>2. `GET /api/v1/email/providers`. | Provider metadata saved & listed without plaintext password/token. |
| `TC-MAIL-002` | "Send Test Email" enqueues to DB table (never sends inline) | Tenant Admin | 1. Call `POST /api/v1/email/test` (`toAddress`, `locale: bn-BD`).<br>2. Immediately inspect `GET /api/v1/email-queue`. | API returns fast `200` with `{ messageId, status: "Queued", queued: true }`; row appears in queue with `Queued` status; no synchronous SMTP attempt occurs during HTTP request. |
| `TC-MAIL-003` | Custom enqueue snapshots locale & respects priority | Tenant Admin | 1. `POST /api/v1/communications/enqueue` with `locale: bn-BD`, `priority: 1`, `idempotencyKey`.<br>2. Inspect `/email-queue/{id}`. | Stores `TenantId`, `ToAddress`, sender, subject, rendered content, `Locale: bn-BD`, `Status: Queued`, `Priority: 1`, `IdempotencyKey`, `CorrelationId`. |
| `TC-MAIL-004` | Invitation & recovery emails enqueue in transaction (no direct SMTP) | Trigger user invitation / password recovery | 1. Invite user or request password recovery.<br>2. Inspect `/email-queue`. | Corresponding `Invite` / `PasswordRecovery` message appears in `EmailQueueMessages` with recipient resolved locale. |
| `TC-MAIL-005` | Scheduled dispatcher defaults to 60-second interval | Unmodified default config | 1. Enqueue test email.<br>2. Observe `/metrics` (`queue.intervalSeconds`) & `/health/ready` (`dispatcher.intervalSeconds`) and wait up to ~65s. | `intervalSeconds == 60`; dispatcher wakes within ~60s, picks up due row, invokes provider adapter, updates status (`Sent` or retry/failure depending on test SMTP capture/sink), records `EmailDeliveryAttempts`. |
| `TC-MAIL-006` | Configurable dispatcher interval override | Env/config `Communication:EmailQueue:DispatchIntervalSeconds=15` (ops test) | 1. Start/check instance with `15`s override.<br>2. Enqueue email and observe `/metrics` & dispatch latency. | `intervalSeconds == 15`; dispatches within ~15s without code changes or recompilation. |
| `TC-MAIL-007` | Future `ScheduledForUtc` message held until due time | `scheduledForUtc = now + 5 mins` | 1. Enqueue future email.<br>2. Wait across 1–2 dispatcher ticks (< 5 mins).<br>3. Check after 5 mins. | Stays `Queued` before `ScheduledForUtc`; dispatches only once due. |
| `TC-MAIL-008` | High-priority email dispatched before lower priority bulk rows | Queue 5 low-priority + 1 high-priority (`priority: 1`) message | 1. Enqueue batch.<br>2. Inspect dispatch timestamps in `attempts`. | High-priority transactional email is claimed/dispatched ahead of lower-priority backlog. |
| `TC-MAIL-009` | Delivery attempt history & detail inspection | Dispatched or retried email ID | 1. Call `GET /api/v1/email-queue/{id}` & `GET /api/v1/email-queue/{id}/attempts`. | Returns attempt number, start/end timestamps, outcome, duration, masked provider code/message (zero secrets). |
| `TC-MAIL-010` | Transient failure retries with exponential backoff & dead-letter | Provider configured to fail transiently (e.g., unreachable SMTP port) | 1. Enqueue email.<br>2. Monitor attempts across cycles until `AttemptCount == MaxAttempts`. | Retries with increasing `NextAttemptAtUtc` delay (`AttemptCount` increments); after `MaxAttempts` transitions to `DeadLettered`, increments `deadLetterCount` metric, redacts sensitive errors. |
| `TC-MAIL-011` | Admin manual retry of Failed / DeadLettered email | Message in `DeadLettered` or `Failed` | 1. Click Retry / `POST /api/v1/email-queue/{id}/retry`.<br>2. Check queue row & audit log. | Status resets to `Queued`; eligible for next 60s dispatcher tick; manual retry recorded in audit trail. |
| `TC-MAIL-012` | Admin cancel of Queued email prevents dispatch | Message in `Queued` (e.g., future scheduled) | 1. `POST /api/v1/email-queue/{id}/cancel`.<br>2. Wait past scheduled time + dispatcher tick. | Status transitions to `Cancelled`; dispatcher never sends it; cancel action audited. |
| `TC-MAIL-013` | Suppression list blocks outbound email to bounced/opted-out address | `bounced@example.test` added via `POST /api/v1/email-queue/suppressions` | 1. Verify `GET /email-queue/suppressions`.<br>2. Enqueue email to `bounced@example.test` and wait for dispatcher tick. | Message transitions to `Suppressed` (or blocked from sending); provider is not called; metrics updated. |
| `TC-MAIL-014` | Idempotency key prevents duplicate email queueing | Same `Idempotency-Key` & body | 1. Send `POST /api/v1/email/test` twice with same `Idempotency-Key`.<br>2. Send third request with same key + different recipient. | 2nd call replays 1st `messageId` (only 1 queue row created); 3rd returns `409 IDEMPOTENCY_CONFLICT`. |
| `TC-MAIL-015` | Multi-tenant email provider & credential isolation | Tenant A (Provider A) & Tenant B (Provider B) | 1. Enqueue emails in both tenants.<br>2. Verify queue isolation & attempt execution. | Tenant A admin cannot view Tenant B queue (`404`); dispatcher resolves Tenant A secret solely for Tenant A rows and Tenant B secret solely for Tenant B rows. |
| `TC-MAIL-016` | Multi-instance concurrency safe lease (no duplicate send) | 2+ API/worker instances running | 1. Enqueue 20 emails simultaneously while 2 workers run. | Each `messageId` is sent **exactly once** (verified via `AttemptCount` & audit/capture count). |
| `TC-MAIL-017` | Email queue pagination & status filtering | 25+ queue rows across `Queued`, `Sent`, `Cancelled` | 1. Query `GET /api/v1/email-queue?status=Queued&page=1&pageSize=10`. | Returns matching status slice and accurate pagination metadata. |
| `TC-MAIL-018` | Create, validate & publish localized email template (`bn-BD` / `en`) | Tenant Admin | 1. `POST /api/v1/communications/templates` (`templateKey: LeaveNotify`, `locale: bn-BD`, subject/html/text).<br>2. `POST /api/v1/communications/templates/{id}/publish`. | Template version created and published; subsequent queued emails with `bn-BD` use published Bangla template. |
| `TC-MAIL-019` | Reject malformed template placeholders (`422`) | Template endpoint | 1. Submit unclosed placeholder `{{name` or mismatched braces `{bad}` in template. | Rejected with `422 TEMPLATE_PLACEHOLDER_INVALID`. |
| `TC-MAIL-020` | Template locale fallback chain when `bn-BD` template missing | Key `CustomAlert` published in `en` only | 1. Enqueue email using `CustomAlert` for `bn-BD` recipient. | Falls back cleanly to `en` template without throwing unhandled `500`. |
| `TC-MAIL-021` | Queue health, readiness & stall/backlog metrics | Running system | 1. Query `/health/ready` & `/metrics`. | Reports `dispatcher.isRunning`, `lastRunAtUtc`, `lastHeartbeatUtc`, `heartbeatFresh`, `queueDepth`, `oldestPendingAgeSeconds`, `deadLetterCount`. |
| `TC-MAIL-022` | Unauthorized user cannot view or mutate email queue | `Employee` role | 1. Call `/email-queue`, `/email/providers`, `/email/test`, `/cancel`, `/retry`. | All return `403 PERMISSION_DENIED`. |

---

### Suite 09: Bangla (`bn-BD`) & English (`en`) Localization, Formatting & PDFs (`F-18`, `AMD-02`, `J-08`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-LOC-001` | List, create, publish & retire localization resources | Tenant Admin | 1. `GET /api/v1/localization/resources?module=Core&locale=bn-BD`.<br>2. `POST /api/v1/localization/resources` (`key: custom.greeting`, `locale: bn-BD`, `text: শুভেচ্ছা`).<br>3. Publish, verify `/localization/resolve`, then retire. | Versioned resource lifecycle works (`Draft -> Published -> Retired`); cache invalidates on publish; audited. |
| `TC-LOC-002` | Localization completeness check (`bn-BD` and `en` parity) | Localization resources | 1. Call `GET /api/v1/localization/check`. | Returns `complete: true` when all required baseline keys exist in both `bn-BD` and `en`; `false` if a key is missing in one baseline locale. |
| `TC-LOC-003` | Locale resolution precedence chain | User pref=`en`, Tenant default=`bn-BD` | 1. Request `/localization/resolve?key=nav.dashboard` with `X-Locale: bn-BD`.<br>2. Request with `Accept-Language: bn-BD` only.<br>3. Request with no headers.<br>4. Request with unsupported `xx-YY`. | 1 & 2 resolve `bn-BD`; 3 resolves user pref `en`; 4 falls back to tenant default `bn-BD` -> `en`; `X-Resolved-Locale` header matches resolved locale. |
| `TC-LOC-004` | Stable error codes + localized API messages | Any failing endpoint | 1. Trigger `401`, `403`, `422` with `Accept-Language: bn-BD` then `en`. | JSON `code` stays identical/stable (e.g., `LEGAL_MINIMUM_VIOLATION`) while `message` switches between Bangla and English. |
| `TC-LOC-005` | Timezone UTC persistence & `Asia/Dhaka` (BST, UTC+6) display | Events created around UTC midnight (e.g., `20:00 UTC`) | 1. Create audit/email/job record.<br>2. Inspect API timestamp and UI formatted time. | Stored timestamps are UTC (`Z`); UI/localized outputs render in `Asia/Dhaka` (`+06:00`, next calendar day after 18:00 UTC). |
| `TC-LOC-006` | `BDT` currency & Bangla numerals display without altering stored numbers | Amount `125000.50 BDT` | 1. Display/format in `bn-BD` (including Bangla numerals if enabled) and `en`.<br>2. Inspect API JSON numeric values. | UI shows localized formatting (`৳` / `BDT` / `১২৫,০০০.৫০` when Bangla numerals enabled); stored decimal value `125000.50` remains invariant. |
| `TC-LOC-007` | Bangla Unicode normalization & search collation | Records containing Bangla conjuncts (e.g., `হাসান`, `বাংলাদেশ`, decomposed/NFC Unicode) | 1. Search via `/search?q=...` in Bangla.<br>2. Test partial/NFC-normalized Bangla text. | Matches accurately across stored Bangla records; zero encoding corruption. |
| `TC-LOC-008` | Bangla PDF rendering embeds Bengali font cleanly | `POST /api/v1/localization/pdf` | 1. Send Bangla title & body containing conjunct characters (যুক্তবর্ণ: `ক্ষ`, `জ্ঞ`, `শ্র`, `ব্লক`).<br>2. Download `document.pdf` and open in PDF viewer / extract text. | Valid `application/pdf` file returned (`200`); `Noto Sans Bengali` (or Bangla-capable font) renders conjuncts legibly with no broken boxes (`□□□`). |
| `TC-LOC-009` | English PDF rendering | `POST /api/v1/localization/pdf` | 1. Send `locale: en` title & body. | Renders clean English PDF. |
| `TC-LOC-010` | UI language switch updates login error messages immediately | On `/login` | 1. Trigger wrong-password alert in `en`.<br>2. Toggle to `বাংলা` and resubmit. | Error text switches cleanly between English and Bangla. |
| `TC-LOC-011` | Cross-tenant custom localization resource isolation | Tenant A overrides resource `custom.banner` | 1. Tenant A publishes custom text.<br>2. Tenant B resolves `custom.banner`. | Tenant B never receives Tenant A's tenant-scoped text. |
| `TC-LOC-012` | Localization cache hit & publish invalidation | Same key resolved twice, then updated & published | 1. Resolve key twice.<br>2. Publish new version.<br>3. Resolve again. | Read #2 uses cache; Read #3 immediately returns newly published text. |
| `TC-LOC-013` | Long Bangla text layout wrapping (no truncation/overlap) | Dashboard/sidebar/cards in `bn-BD` | 1. Inspect every sidebar menu link, card heading, table header, button in `bn-BD`. | No overlapping text, clipped buttons, or broken flexbox/grid wrapping. |
| `TC-LOC-014` | CSV & XLSX Bangla UTF-8 export/import round-trip | Employee/user with Bangla name `রহিম উদ্দীন` | 1. Export CSV.<br>2. Open as UTF-8 / re-import via bulk import dry run. | `রহিম উদ্দীন` round-trips identically without `?` replacement. |
| `TC-LOC-015` | Non-admin user cannot publish/retire localization resources | `Employee` role | 1. Call `POST /api/v1/localization/resources` or `/publish`. | Returns `403 PERMISSION_DENIED`. |
| `TC-LOC-016` | Unsupported locale parameter graceful fallback | Request with `Accept-Language: ja-JP` | 1. Call any localized endpoint. | Resolves gracefully via fallback chain (`tenant default` -> `en`), never throws `500`. |

---

### Suite 10: Bangladesh Jurisdiction & Labour-Law Compliance Framework (`F-19`, `AMD-01`, `J-06`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-LGL-001` | Seeded Bangladesh legal rule sets visible & in `PendingLegalReview`/`Draft` | Clean or seeded environment | 1. Call `GET /api/v1/legal/rule-sets` and inspect versions + `GET /api/v1/legal/templates`. | Shows seeded Bangladesh Labour Act 2006 / Rules 2015 rule sets (`BD-LABOUR-ANNUAL-LEAVE`, `BD-LABOUR-OVERTIME`) in `PendingLegalReview` and statutory templates in `Draft` (not falsely marked `Approved` without review). |
| `TC-LGL-002` | Create new legal rule set & Draft version | Compliance/Admin user (`legal.manage`) | 1. `POST /api/v1/legal/rule-sets` (`code: BD-LABOUR-MATERNITY`, `jurisdiction: BD`, `legalSourceTitle: Bangladesh Labour Act, 2006 s.46`).<br>2. `POST /api/v1/legal/rule-sets/{id}/versions` (`version: 1`, `effectiveFrom: 2026-01-01`, `parametersJson`, `labelsJson`). | Created in `Draft` / `PendingLegalReview` with bilingual labels and parameters. |
| `TC-LGL-003` | Approval rejected without `LegalReviewReference` | Draft legal rule version | 1. Call `POST /api/v1/legal/rule-versions/{id}/approve` with empty `legalReviewReference`. | Returns `422 LEGAL_REVIEW_REQUIRED`; version remains unapproved. |
| `TC-LGL-004` | Approve legal rule version with valid review reference | Draft version | 1. Approve with `legalReviewReference: BD-LAW-2026-001`.<br>2. Query `GET /api/v1/legal/rules/resolve?key=...&asOf=2026-06-01`. | Status becomes `Approved`; `resolve` returns v1 parameters, legal source, review reference, and not-legal-advice / signoff metadata. |
| `TC-LGL-005` | Effective-dated historical rule resolution (amendment simulation) | Approved v1 (`2026-01-01`..`2026-12-31`, retired) and Approved v2 (`2027-01-01`..null) | 1. Resolve rule `asOf=2026-12-31`.<br>2. Resolve rule `asOf=2027-01-02`. | `2026-12-31` resolves v1; `2027-01-02` resolves v2; amending law never retroactively corrupts 2026 historical calculations. |
| `TC-LGL-006` | Retire approved rule version | Approved rule version v1 | 1. Call `POST /api/v1/legal/rule-versions/{id}/retire`. | Status becomes `Retired` and action is audited. |
| `TC-LGL-007` | Tenant policy undercutting Bangladesh mandatory minimum rejected | Approved rule minimum `annualLeaveDaysMin: 20` | 1. Call `POST /api/v1/legal/tenant-policy/validate` with `ruleKey: annualLeaveDaysMin`, `value: 15`. | Returns `422 LEGAL_MINIMUM_VIOLATION` naming the violated rule key and rule version; rejected cleanly. |
| `TC-LGL-008` | Tenant policy exceeding or matching mandatory minimum accepted | Approved rule minimum `20` | 1. Validate `value: 20` and `value: 25`. | Accepted (`200`), allowing stricter company-beneficial policies. |
| `TC-LGL-009` | Missing/unapproved rule causes safe fail-closed rejection | Key with only `Draft` or nonexistent rule | 1. Validate tenant policy against unapproved rule key. | Returns `422 LEGAL_RULE_UNAVAILABLE` / `LEGAL_RULE_NOT_FOUND` (never silently allows). |
| `TC-LGL-010` | Create & approve Bangladesh statutory calendar (weekend + festival holidays) | Admin with `legal.manage` | 1. `POST /api/v1/legal/calendars` with 2026 Bangladesh holidays (e.g., `2026-02-21` শহীদ দিবস / International Mother Language Day, `2026-03-26` স্বাধীনতা দিবস / Independence Day, Friday weekly rest day).<br>2. Approve with `legalReviewReference`. | Calendar saved and approved with bilingual (`NameBn`, `NameEn`), holiday type, and `IsRestDay` flags. |
| `TC-LGL-011` | Statutory calendar approval rejected without review reference | Draft calendar | 1. Approve calendar with blank `legalReviewReference`. | Returns `422 LEGAL_REVIEW_REQUIRED`. |
| `TC-LGL-012` | Resolve statutory calendar as-of date in Bangla & English | Approved calendar | 1. `GET /api/v1/legal/calendars/resolve?asOf=2026-03-26&locale=bn-BD` and `&locale=en`. | Returns versioned holidays and localized names matching requested locale. |
| `TC-LGL-013` | Statutory document/register template CRUD, approval & bilingual render | Admin with `legal.manage` | 1. Create `bn-BD` & `en` statutory notice templates (`POST /api/v1/legal/templates`).<br>2. Attempt approve without ref -> fail; approve with ref -> pass.<br>3. Render via `POST /api/v1/legal/templates/render` with Bangla data. | Renders localized Bangla & English statutory output accurately with placeholder substitution. |
| `TC-LGL-014` | Record qualified Bangladesh legal sign-off | Approved rule version / calendar | 1. `POST /api/v1/legal/signoffs` (`reviewerName`, `reviewerOrganization`, `signoffReference`, `scope`).<br>2. `GET /api/v1/legal/signoffs`. | Sign-off recorded and returned with audit trail. |
| `TC-LGL-015` | Statutory numbering sequence with `NoGaps` & statutory hook | Sequence with `gapPolicy: NoGaps`, `statutoryHookKey: BD-REG-FORM` | 1. Create via `POST /api/v1/numbering/sequences`.<br>2. Allocate numbers. | Sequence enforces statutory prefix/padding/gap-policy hook and audits allocations. |
| `TC-LGL-016` | Response includes non-legal-advice disclaimer metadata | Legal rule resolve endpoint | 1. Inspect payload from `GET /api/v1/legal/rules/resolve`. | Includes disclaimer / legal review status metadata clarifying rule content is not legal advice without qualified review. |
| `TC-LGL-017` | Bangladesh phone validation/normalization rule (if exposed) | Phone inputs (`01712345678`, `+8801712345678`, invalid `12345`) | 1. Submit valid/invalid BD phone numbers where supported. | Normalizes BD mobile format (`+8801XXXXXXXXX`) and rejects malformed inputs cleanly. |
| `TC-LGL-018` | Non-privileged user cannot create or approve legal rules/calendars | `Employee` role (`legal.read` only) | 1. Read rule sets (`200`).<br>2. Attempt create/approve rule version or calendar. | Writes return `403 PERMISSION_DENIED`. |

---

### Suite 11: Audit Trail, Hash-Chain Verification, Retention & Legal Hold (`F-12`, `F-23`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-AUD-001` | Security & business events recorded in audit log | Perform login, invite, role change, config change | 1. Query `GET /api/v1/audit?limit=100`. | Lists append-only audit rows with `ActorUserId`, `TenantId`, `Action`, `ResourceType`, `ResourceId`, `Outcome`, `CorrelationId`, `CreatedAtUtc` (UTC), change details, and hash chain links; zero plaintext secrets/passwords. |
| `TC-AUD-002` | Hash-chain verification passes on intact stream | Tenant with audit events | 1. Call `GET /api/v1/audit/verify`. | Returns valid/intact chain verification result (`200`). |
| `TC-AUD-003` | Audit list limit boundary enforcement | Tenant with >100 events | 1. Query `?limit=0` and `?limit=5000`. | Clamps safely (`1..1000`) without crashing or unbounded dump. |
| `TC-AUD-004` | Audit is tenant-isolated | Tenant A & Tenant B events | 1. Query `/api/v1/audit` as Tenant A Admin. | Returns only Tenant A events, never Tenant B's audit logs. |
| `TC-AUD-005` | Configure retention policy per data category | Admin with `data-governance.manage` | 1. `GET /api/v1/retention-policies`.<br>2. `PUT /api/v1/retention-policies` (`dataCategory: Documents`, `retentionDays: 90`). | Updates policy for active tenant and audits change. |
| `TC-AUD-006` | Retention cleanup respects Legal Hold | Expired doc WITHOUT legal hold + expired doc WITH legal hold (`hold=true`) | 1. Trigger `POST /api/v1/retention/cleanup-documents`.<br>2. Query `/api/v1/documents`. | Non-held expired document is deleted per retention policy; legal-held document is retained and deletion skipped with audit. |
| `TC-AUD-007` | Tenant data export request generates expiring download token | Admin with `exports.manage` | 1. Call `POST /api/v1/exports` (`exportType: TenantData`, `format: json` / `csv`). | Returns `exportId`, single-use/time-limited `downloadToken`, `expiresAtUtc`; audited. |
| `TC-AUD-008` | Authorized export download succeeds & excludes secrets | Valid `exportId` + `downloadToken` | 1. Call `GET /api/v1/exports/{id}/download` with `X-Download-Token` (or `?token=`). | Returns downloadable `.json`/`.csv` with UTF-8 Bangla intact; secrets/SMTP passwords/password hashes excluded. |
| `TC-AUD-009` | Expired, invalid, or cross-tenant export download denied | Wrong token / expired token / Tenant B user | 1. Attempt `/exports/{id}/download` with invalid token or as Tenant B. | Returns `404`/`403` and logs denial/failure cleanly. |
| `TC-AUD-010` | Non-authorized user cannot view audit or request exports | `Employee` role | 1. Call `/api/v1/audit`, `/audit/verify`, `/retention-policies`, `/exports`. | All return `403 PERMISSION_DENIED`. |

---

### Suite 12: Workflow & Approvals Engine (`F-11`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-WF-001` | Create & list versioned workflow definitions | Admin with `workflow.manage` | 1. `POST /api/v1/workflow/definitions` (`code: EXPENSE_APP`, `version: 1`, `stepsJson`, `conditionsJson` with amount threshold `50000`).<br>2. `GET /api/v1/workflow/definitions`. | Definition saved and listed with version metadata. |
| `TC-WF-002` | Workflow dry-run simulation | Definition `EXPENSE_APP` | 1. `POST /api/v1/workflow/simulate` for `amount: 25000` and `75000`. | Returns expected routing steps/approvers without persisting an instance. |
| `TC-WF-003` | Submit workflow instance & route by amount threshold | User U1, Definition `EXPENSE_APP` | 1. `POST /api/v1/workflow/instances` (`amount: 75000`, `currency: BDT`).<br>2. `GET /api/v1/workflow/instances/{id}`. | Instance created in `InProgress`/`Pending`, routed to threshold-appropriate step, records definition version ID. |
| `TC-WF-004` | Self-approval blocked (SoD) | Instance submitted by U1 | 1. U1 attempts `POST /api/v1/workflow/instances/{id}/approve`. | Rejected `403 SELF_APPROVAL_NOT_ALLOWED`; workflow state unchanged. |
| `TC-WF-005` | Multi-step approval by authorized User U2 | Instance pending approval; U2 has sufficient approval limit | 1. U2 calls `POST /api/v1/workflow/instances/{id}/approve` with comment.<br>2. Inspect `/workflow/instances/{id}`. | Transitions to next step or `Approved`; transition history records U2, timestamp, and comment. |
| `TC-WF-006` | Reject & resubmit workflow instance | Pending instance | 1. U2 calls `POST /api/v1/workflow/instances/{id}/reject` with reason.<br>2. U1 calls `POST /api/v1/workflow/instances/{id}/resubmit`. | State transitions `Pending -> Rejected -> Pending/InProgress`; full transition history and reasons audited. |
| `TC-WF-007` | Cancel workflow instance by requester/admin | Pending instance | 1. Call `POST /api/v1/workflow/instances/{id}/cancel`.<br>2. Attempt later approve on cancelled instance. | Status becomes `Cancelled`; post-cancel approve rejected (`409 CONFLICT`). |
| `TC-WF-008` | Approval exceeding approver's BDT limit denied | U2 limit=`30000 BDT`, claim=`75000 BDT` | 1. U2 attempts `/approve`. | Rejected (`403` approval limit exceeded). |
| `TC-WF-009` | Delegation-backed workflow approval | U2 delegates approval authority to U3 during active window | 1. U3 approves workflow instance on behalf of U2. | Succeeds with audit tracking U3 acting under delegation. |
| `TC-WF-010` | Approve already-approved/rejected instance fails | Terminal instance | 1. Call `/approve` on `Approved` instance. | Returns `409 CONFLICT`. |
| `TC-WF-011` | Cross-tenant workflow isolation | Tenant A instance ID | 1. Tenant B admin calls `GET` / `POST /approve` on Tenant A instance ID. | Returns `404 NOT_FOUND`. |
| `TC-WF-012` | Reject without comment validation (if required) / malformed steps JSON | Workflow endpoints | 1. Submit invalid definition JSON or non-existent workflow code. | Returns `422 VALIDATION_FAILED` / `404`. |

---

### Suite 13: Documents, Number Sequences & Scheduled Jobs (`F-13`, `F-14`, `F-15`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-OPS-001` | Upload valid PDF/PNG/CSV document & list metadata | Tenant Admin (`documents.manage`) | 1. Multipart upload to `POST /api/v1/documents` (`category: Contract`, `relatedResourceType: Employee`, `relatedResourceId: EMP-001`).<br>2. `GET /api/v1/documents`. | Stores file, SHA-256 hash, size, content type, version `1`, audit record; appears in tenant list. |
| `TC-OPS-002` | Reject disallowed file extensions (`.exe`, `.bat`, `.ps1`, `.sh`) | Upload endpoint | 1. Upload `malware.exe` or spoofed binary. | Rejected `415 FILE_TYPE_NOT_ALLOWED` (or `422`); nothing persisted. |
| `TC-OPS-003` | Upload new version chain & list versions | Existing doc `D1` (v1) | 1. Upload `D2` passing `previousVersionId = D1.Id`.<br>2. Call `GET /api/v1/documents/{D2.Id}/versions`. | Version chain links v1 -> v2; both versions downloadable with authorized permissions. |
| `TC-OPS-004` | Secure authorized download & Bangla filename handling | Uploaded doc `চুক্তি-২০২৬.pdf` | 1. `GET /api/v1/documents/{id}/download` with authorized user.<br>2. Try with user lacking `documents.read`. | Authorized returns exact bytes & safe disposition; unauthorized gets `403`. |
| `TC-OPS-005` | Legal hold blocks manual document deletion | Doc `D1` | 1. Enable legal hold (`POST /api/v1/documents/{id}/legal-hold` `{ "hold": true }`).<br>2. Attempt `DELETE /api/v1/documents/{id}`.<br>3. Release hold (`hold: false`) and delete. | Delete fails (`409 CONFLICT`) while held; succeeds after hold released. |
| `TC-OPS-006` | Upload without multipart form / missing file rejected | Upload endpoint | 1. Send JSON body or empty multipart form. | Returns `422 VALIDATION_FAILED`. |
| `TC-OPS-007` | Create & list configurable number sequence | Admin (`numbering.manage`) | 1. `POST /api/v1/numbering/sequences` (`module: Core`, `documentType: Invoice`, `branchReference: DHK`, `financialYear: 2026-27`, `prefix: INV-DHK-`, `padding: 4`, `gapPolicy: AllowGaps`).<br>2. `GET /api/v1/numbering/sequences`. | Sequence created & listed. |
| `TC-OPS-008` | Sequential number allocation & concurrent uniqueness | Sequence `INV-DHK-` | 1. Call `POST /api/v1/numbering/sequences/{id}/allocate` 10 times concurrently. | Returns 10 unique sequential padded values (`INV-DHK-0001`..`INV-DHK-0010`) with zero duplicates. |
| `TC-OPS-009` | `NoGaps` vs `AllowGaps` gap policy behavior | Sequence with `NoGaps` | 1. Verify `NoGaps` sequence creation and statutory hook metadata. | Sequence enforces configured gap policy and records audit trail. |
| `TC-OPS-010` | Cross-tenant sequence allocation denied | Tenant A sequence ID | 1. Tenant B admin calls `/numbering/sequences/{id}/allocate`. | Returns `404 NOT_FOUND`. |
| `TC-OPS-011` | Create tenant-scoped scheduled job in `Asia/Dhaka` | Admin (`jobs.manage`) | 1. `POST /api/v1/jobs` (`name: DailySummary`, `jobType: Report`, `cron: 0 9 * * *`, `timeZone: Asia/Dhaka`, `recurring: true`, `idempotencyKey`).<br>2. `GET /api/v1/jobs`. | Job created with tenant context & `Asia/Dhaka` timezone. |
| `TC-OPS-012` | Execute job successfully & inspect execution history | Scheduled job ID | 1. `POST /api/v1/jobs/{id}/execute`.<br>2. `GET /api/v1/jobs/{id}/executions`. | Records execution status (`Succeeded`), timestamps, attempt count, and correlation ID. |
| `TC-OPS-013` | Job transient failure triggers retry & history retention | Job ID | 1. `POST /api/v1/jobs/{id}/execute?transientFailure=true`.<br>2. Inspect `/jobs/{id}/executions`. | Records failed attempt + retry/backoff state (`AttemptCount` / error summary) cleanly. |
| `TC-OPS-014` | Cancel scheduled job skips future runs | Scheduled job ID | 1. `POST /api/v1/jobs/{id}/cancel`.<br>2. Attempt `/execute`. | Job status `Cancelled`; execution skipped/rejected (`409`); cancellation audited. |
| `TC-OPS-015` | Job creation idempotency | Same `idempotencyKey` | 1. Submit identical job request twice. | No duplicate job created. |
| `TC-OPS-016` | Non-privileged user denied docs/numbering/jobs | `Employee` role | 1. Attempt upload doc, allocate sequence, create/execute job. | Returns `403 PERMISSION_DENIED`. |
| `TC-OPS-017` | Download non-existent document ID | Random GUID | 1. `GET /api/v1/documents/{randomGuid}/download`. | Returns `404 NOT_FOUND`. |
| `TC-OPS-018` | Invalid job cron / empty name validation | Jobs endpoint | 1. Submit empty job name or invalid input. | Returns `422 VALIDATION_FAILED`. |

---

### Suite 14: API Clients, Webhooks, Entitlements, Search, Notifications & Rate Limiting (`F-15`, `F-16`, `F-26`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-INT-001` | Create API client returns raw secret once & masks subsequent reads | Admin (`integrations.manage`) | 1. `POST /api/v1/api-clients` (`name: HrSync`, `scopes: ["organization.read"]`).<br>2. `GET /api/v1/api-clients`. | Create returns one-time `clientId` + raw `secret`; `GET` list shows only `Id`, `ClientId`, `Name`, `ScopesCsv`, `IsActive`, `LastUsedAtUtc` (no raw secret). |
| `TC-INT-002` | Rotate API client secret | Existing API client ID | 1. `POST /api/v1/api-clients/{id}/rotate`. | Returns new secret; old secret invalidated; audited. |
| `TC-INT-003` | Create webhook subscription & list | Admin (`integrations.manage`) | 1. `POST /api/v1/webhook-subscriptions` (`eventTypes: ["user.invited"]`, `targetUrl: https://example.test/hook`, optional `secretReferenceId`).<br>2. `GET /api/v1/webhook-subscriptions`. | Subscription persisted scoped to tenant. |
| `TC-INT-004` | Enqueue webhook delivery & inspect delivery history | Webhook subscription ID | 1. `POST /api/v1/webhook-subscriptions/{id}/deliveries` with event payload.<br>2. `GET /api/v1/webhook-subscriptions/{id}/deliveries`. | Delivery queued & recorded with status/attempt metadata; cross-tenant webhook ID returns `404`. |
| `TC-INT-005` | Manage feature entitlements & limits | Admin (`entitlements.manage`) | 1. `GET /api/v1/entitlements`.<br>2. `PUT /api/v1/entitlements` (`featureKey: module:hr.employees`, `isEnabled: true`, `limit: 500`). | Updates tenant entitlement and invalidates entitlement cache. |
| `TC-INT-006` | Entitlement denial (`403 ENTITLEMENT_REQUIRED`) | Disable `module:core.documents` or unentitled feature for tenant | 1. Admin disables entitlement/module.<br>2. Authorized user calls disabled module endpoint or checks entitlement state. | Server enforces entitlement gate (`403 ENTITLEMENT_REQUIRED` / module disabled), never relying on UI hiding. |
| `TC-INT-007` | Global search respects user permissions & tenant scope | Tenant A has User, OrgUnit, Document, LegalRule matching `Dhaka` / `ঢাকা`; Tenant B also has `Dhaka` | 1. Search `GET /api/v1/search?q=Dhaka` as full Tenant A Admin.<br>2. Search as user with ONLY `organization.read` (no `users.read` / `documents.read`).<br>3. Search with user having zero readable types. | 1 returns only Tenant A matches (0 from Tenant B); 2 returns ONLY `OrganizationUnit` matches; 3 returns `403 PERMISSION_DENIED`. |
| `TC-INT-008` | Bangla search matching | Records in Bangla (`ঢাকা`, `বার্ষিক`) | 1. `GET /api/v1/search?q=ঢাকা`. | Accurately returns matching Bangla records without corruption. |
| `TC-INT-009` | Create, list, read & archive in-app notifications | User U1, Admin | 1. Admin creates notification for U1 (`POST /api/v1/notifications`, `locale: bn-BD`).<br>2. U1 calls `GET /api/v1/notifications`.<br>3. U1 calls `.../read` then `.../archive`. | Notification starts `Unread` with localized snapshot; transitions `Unread -> Read -> Archived` with audit. |
| `TC-INT-010` | Notification ownership isolation (another user cannot read/mark) | Notification owned by U1 | 1. User U2 in same tenant calls `POST /api/v1/notifications/{u1_notifId}/read`. | Returns `404 NOT_FOUND` (no cross-user leak). |
| `TC-INT-011` | Rate limit enforcement (`429 RATE_LIMIT_EXCEEDED`) | Burst caller script | 1. Exceed configured per-client/IP rate limit window rapidly. | Returns `429 RATE_LIMIT_EXCEEDED` with `Retry-After` header and does not mutate target resource. |
| `TC-INT-012` | Search `limit` clamping & empty query validation | Authenticated user | 1. Call `/search?q=&limit=9999`. | Rejects empty query cleanly (`422`) or clamps limit without returning unbounded results. |
| `TC-INT-013` | Webhook target URL validation (reject invalid/non-HTTP URLs) | Integrations endpoint | 1. Submit `targetUrl: "not-a-url"` or `javascript:alert(1)`. | Rejected `422 VALIDATION_FAILED`. |
| `TC-INT-014` | Entitlement expiry respected | Entitlement with `ExpiresAtUtc` in past | 1. Check module/feature entitlement check. | Expired entitlement treated as not enabled. |
| `TC-INT-015` | API Idempotency conflict check | Write endpoint supporting `Idempotency-Key` (`/email/test`, `/exports`, `/imports`) | 1. Send Request 1 with key `K1`, Body A.<br>2. Send Request 2 with key `K1`, Body B. | Request 2 returns `409 IDEMPOTENCY_CONFLICT`. |
| `TC-INT-016` | Non-admin cannot create notifications or API clients | `Employee` role | 1. Call `POST /api/v1/notifications` or `POST /api/v1/api-clients`. | Returns `403 PERMISSION_DENIED`. |
| `TC-INT-017` | Search result contains zero sensitive secret/password fields | Search matches `User` | 1. Inspect JSON returned by `GET /api/v1/search`. | Never exposes `PasswordHash`, `SecurityStamp`, MFA secrets, or tokens. |
| `TC-INT-018` | OpenAPI contract accessibility | API host | 1. Request `/openapi/v1.json` (or compare against `docs/api/openapi.yaml`). | Valid OpenAPI 3 specification served/matches deployed routes. |

---

### Suite 15: Bulk Import / Export Framework & Module Registry (`F-21`, `F-22`, `J-07`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-BULK-001` | Download localized bulk import templates (`CSV` & `XLSX`) | Tenant Admin (`imports.manage`) | 1. Download `GET /api/v1/imports/templates/users?format=csv&locale=bn-BD`.<br>2. Download `users?format=xlsx&locale=en`.<br>3. Download `organization-units?format=csv&locale=en`. | Returns valid `.csv` / `.xlsx` files with localized headers in Bangla (`bn-BD`) or English (`en`). |
| `TC-BULK-002` | Bulk import dry run (`dryRun=true`) previews without committing | Valid CSV with English & Bangla names (`আরিফ হোসেন`) | 1. Upload to `POST /api/v1/imports` with `importType=users`, `dryRun=true`, `Idempotency-Key`.<br>2. Check `/api/v1/users`. | Returns `TotalRows`, `ValidRows`, `ErrorRows: 0`, `CommittedRows: 0`; **no users created** in DB; dry run audited. |
| `TC-BULK-003` | Dry run / import with invalid rows produces localized error report | CSV with 1 valid row, 1 invalid email, 1 missing required field | 1. Submit import.<br>2. Download `GET /api/v1/imports/{id}/errors?locale=bn-BD` and `locale=en`. | Error CSV report specifies row number, column/field, stable error code, and localized Bangla/English error message. |
| `TC-BULK-004` | `AllOrNothing` mode rejects entire batch on 1 invalid row | 2 valid rows + 1 invalid row; `mode=AllOrNothing`, `dryRun=false` | 1. Submit `POST /api/v1/imports`.<br>2. Poll `/api/v1/imports/{id}` & check `/users`. | Batch fails (`Failed`/`Rejected`), `CommittedRows == 0`, neither valid row is persisted. |
| `TC-BULK-005` | `PartialSuccess` mode commits valid rows & reports failed row | 2 valid rows + 1 invalid row; `mode=PartialSuccess`, `dryRun=false` | 1. Submit `POST /api/v1/imports`.<br>2. Poll status & check `/users` & `/errors`. | Batch status `PartiallyCompleted`, `CommittedRows == 2`, 2 valid users appear in `/users`, error report lists only the 1 failed row. |
| `TC-BULK-006` | Bulk import organization units with Bangla UTF-8 | Valid `organization-units` CSV/XLSX with Bangla names | 1. Upload with `dryRun=false`, `mode=AllOrNothing`.<br>2. Query `/api/v1/org/units`. | New org units created with intact Bangla UTF-8 names. |
| `TC-BULK-007` | Large import (>500 rows) runs as background job | Valid CSV with `505` rows | 1. Submit `POST /api/v1/imports`.<br>2. Observe immediate response (`Queued`, background flag).<br>3. Poll `GET /api/v1/imports/{id}` until complete. | Returns fast with `Queued` status; background worker processes rows asynchronously and updates counts/completion timestamp. |
| `TC-BULK-008` | File validation limits (empty, `.exe`, >10 MB, >10,000 rows) | Invalid test files | 1. Upload 0-byte file.<br>2. Upload `.exe`/`.txt`.<br>3. Upload >10 MB file.<br>4. Upload >10,000-row CSV.<br>5. Submit unsupported `importType`. | Returns `422` (empty/type), `415 FILE_TYPE_NOT_ALLOWED`, `413` (>10MB / >10k rows); nothing processed. |
| `TC-BULK-009` | Bulk import idempotency replay & conflict | Same file + `Idempotency-Key` | 1. Re-submit identical request.<br>2. Re-submit same key with modified file/mode. | 1st replay returns original `batchId` without duplicate commit; 2nd returns `409 IDEMPOTENCY_CONFLICT`. |
| `TC-BULK-010` | Cancel queued/pending import batch | Queued large batch | 1. Submit 600-row import and immediately call `POST /api/v1/imports/{id}/cancel`. | Batch transitions to `Cancelled`; remaining execution aborted. |
| `TC-BULK-011` | Cross-tenant import batch isolation | Import `batchId` from Tenant A | 1. Tenant B admin calls `GET /api/v1/imports/{id}` or `/errors` or `/cancel`. | Returns `404 NOT_FOUND`. |
| `TC-BULK-012` | List registered modules & manifest metadata | Authenticated user | 1. Call `GET /api/v1/modules`. | Lists all 15+ core modules (`core.tenant`, `core.identity`, `core.legal`, `core.caching`, etc.) with `ModuleId`, `DisplayName`, `Version`, `CoreCompatibilityRange`. |
| `TC-BULK-013` | Register new module manifest (Platform Admin) & duplicate conflict | Platform Admin (`platform.modules.manage` + MFA) | 1. `POST /api/v1/modules/register` with valid `ModuleManifest` declaring `bn-BD` and `en` resources, permissions, navigation keys.<br>2. Register duplicate `ModuleId`. | 1 registers cleanly (`200`); duplicate `ModuleId` returns `409 CONFLICT`. |
| `TC-BULK-014` | Reject module manifest missing `bn-BD` or `en` localization | Platform Admin | 1. Register manifest with `localizationLocales: ["en"]` only (missing `bn-BD`). | Rejected `422 VALIDATION_FAILED`. |
| `TC-BULK-015` | Tenant enable/disable module & check enabled state | Tenant Admin (`modules.manage`) | 1. `POST /api/v1/modules/core.documents/disable`.<br>2. `GET /api/v1/modules/core.documents/enabled`.<br>3. Re-enable via `/enable`. | Toggles module enablement for active tenant only without affecting other tenants; invalidates module cache. |
| `TC-BULK-016` | Tenant Admin denied platform module registration | `demo@erp.local` | 1. Call `POST /api/v1/modules/register`. | Returns `403 PLATFORM_ACCESS_REQUIRED`. |

---

### Suite 16: Caching, Operational Monitoring, Security Headers & Performance (`F-20`, `F-25`, `AMD-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-SYS-001` | Cache hit increments cache hit counter without DB error | Clean metrics baseline | 1. Record `/metrics` `cache` counters.<br>2. Call `/api/v1/localization/resources` or `/config/resolve` twice.<br>3. Re-check `/metrics`. | First call records cache miss + load; second call records cache hit without redundant DB load. |
| `TC-SYS-002` | Cache invalidation on write updates metrics & freshness | Cached resource/config/role/org | 1. Update resource/config/org.<br>2. Immediately read via API and inspect `/metrics` `invalidations`. | Invalidation counter increments and next read reflects new state immediately. |
| `TC-SYS-003` | Cross-tenant cache isolation | Tenant A & Tenant B have different values for same config/localization key | 1. Tenant A reads key (warms cache).<br>2. Tenant B reads same key. | Tenant B strictly receives Tenant B's value (`tenant:{tenantId}:...` key isolation). |
| `TC-SYS-004` | `/health` & `/health/ready` liveness and readiness | Running API + SQL Server + dispatcher | 1. Call `GET /health` & `GET /health/ready`. | `/health` -> `200 { status: "ok" }`; `/health/ready` -> `200` with `database: true`, `dispatcher.heartbeatFresh: true`, `intervalSeconds`. |
| `TC-SYS-005` | `/metrics` exposes queue, cache, and API counters without secrets | Running API | 1. Call `GET /metrics`. | Exposes queue depth/sent/failed/dead-letter/interval/heartbeat, cache hits/misses/evictions/invalidations, API counters; zero secrets or PII. |
| `TC-SYS-006` | Security response headers enforced on all responses (incl. errors) | Valid `200` and error `401`/`404` responses | 1. Inspect HTTP response headers on HTML & API endpoints. | Includes `Content-Security-Policy`, `Strict-Transport-Security` (`max-age>=31536000`), `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `X-Correlation-Id`. |
| `TC-SYS-007` | CORS disallowed origin rejected | Browser/HTTP client with `Origin: https://evil.example.com` | 1. Send preflight `OPTIONS` and `GET` with `Origin: https://evil.example.com`. | Does not return `Access-Control-Allow-Origin: *` or allow disallowed origin on authenticated endpoints. |
| `TC-SYS-008` | SQL injection & XSS payload safety in inputs | Text inputs (org name, search query, localization text, template) | 1. Submit `' OR 1=1 --` and `<script>alert(1)</script>` in inputs.<br>2. View rendered UI & API JSON. | Parameterized EF queries prevent SQLi; Angular/JSON escaping prevents script execution (`alert` never fires). |
| `TC-SYS-009` | Interactive API latency SLA (`95% <= 2s`, `p95 <= 500ms`) | Deployed `https://erp.radiowavehub.com` | 1. Execute 50 representative auth/read/write UI & API calls measuring duration. | Cached & standard interactive calls complete well under 500ms–2s SLA. |
| `TC-SYS-010` | No secrets exposed in frontend JS bundle or browser storage | Browser DevTools on `https://erp.radiowavehub.com` | 1. Inspect Angular `main-*.js`, `localStorage`, `sessionStorage`, network payloads. | Zero JWT signing keys, SMTP passwords, DB connection strings, or admin bootstrap passwords embedded in client assets. |
| `TC-SYS-011` | `X-Correlation-Id` propagation & echo | Client supplies `X-Correlation-Id: test-corr-123` | 1. Send API request with custom `X-Correlation-Id`.<br>2. Send without header. | Response echoes `test-corr-123`; missing header generates unique correlation ID. |
| `TC-SYS-012` | Large payload / malformed JSON rejection | Write endpoints | 1. Send malformed JSON `{bad` to `/api/v1/org/units`. | Returns clean `400`/`422` structured error JSON (never raw stack trace or `500` HTML). |
| `TC-SYS-013` | HTTPS enforcement & cookie/token transport safety | `http://erp.radiowavehub.com` -> `https://` | 1. Access `http://erp.radiowavehub.com`. | Redirects to `https://` or enforces HSTS cleanly. |
| `TC-SYS-014` | Concurrent read cache single-flight resilience | Cold cache key | 1. Fire 10 simultaneous `GET /api/v1/localization/resources` requests. | All 10 succeed (`200`) with identical consistent payload and minimal DB misses. |
| `TC-SYS-015` | Graceful handling when backend returns `401` mid-session | Expired/revoked token in `localStorage` | 1. Revoke session externally.<br>2. Click Refresh or navigate in UI. | `ApiService` detects `401`, logs out client state, redirects cleanly to `/login`. |
| `TC-SYS-016` | Browser multi-tab session & language synchronization check | Two tabs open on `https://erp.radiowavehub.com` | 1. Sign out or switch language in Tab 1.<br>2. Refresh/interact in Tab 2. | Tab 2 picks up updated `localStorage` locale/logged-out state on reload/navigation cleanly. |

---

## 4. Recommended QA Execution Order for Current Build (`https://erp.radiowavehub.com`)

1. **Gate 1 — UI Shell & Navigation Smoke (`TC-UI-001`–`TC-UI-006`, `TC-UI-015`–`TC-UI-020`):**  
   Log in as both `demo@erp.local` and `admin@radiowavehub.com`. Record defects immediately for:
   - Missing left-side sidebar on `/platform`.
   - Read-only cards & missing interactive admin pages/forms for all sidebar sections.
   - Missing MFA login/enroll UI and missing tenant-switcher for Platform Admin.
2. **Gate 2 — Security, Isolation & Auth Verification (`Suite 01`, `Suite 03`, `TC-PLAT-012`–`014`, `TC-SYS-006`–`010`):**  
   Verify backend isolation (`X-Tenant-Id` spoofing, cross-tenant `404`, lockout `423`, mandatory MFA `403`, Support Access expiry/revocation) using API requests.
3. **Gate 3 — Core Functional & Binding Amendment Verification (`Suite 04`–`Suite 15`):**  
   Validate Bangladesh jurisdiction defaults & legal minimum enforcement (`AMD-01`), Bangla/English UTF-8/PDF/exports (`AMD-02`), DB email queue + 60s scheduled dispatcher (`AMD-03`), and cache hit/invalidation (`AMD-04`).
4. **Gate 4 — Re-Test After Angular Admin Console Implementation:**  
   Once the left-side navigation routes and interactive admin CRUD screens are built in `web/`, re-execute **all 278 test cases** end-to-end strictly through the browser UI before release sign-off.
