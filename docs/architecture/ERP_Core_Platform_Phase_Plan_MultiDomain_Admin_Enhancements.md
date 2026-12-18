# Phase Plan & Checklist — Multi-Domain Mapping, Platform/Tenant Administration, Localization, Addresses, Event Logs, Keep-Me-Logged-In

| Field | Value |
|---|---|
| Date | 2026-12-18 |
| Target | `https://erp.radiowavehub.com` |
| New domains | `demo.erp.radiowavehub.com`, `demo1.erp.radiowavehub.com` |
| Scope | Domain mapping (nginx + tenant domains), richer Bangladeshi demo users/data, credentials refresh, MFA code management, platform/tenant user admin (edit/reset password/MFA), tenant details page + domain/address management, friendly plan modules/config labels, localization language packs + XML synchronization, country/state DB tables, event logs (global vs tenant), addresses, phone/email requirements, remember-me login, local tests, live deployment |

## Phase-by-Phase Checklist

### Phase 0 — Reconnaissance and Safety
- [x] Inspect existing OpenIddict/auth, localization, tenant, plan, module, config, and UI implementations.
- [x] Inspect server nginx and certificate layout; confirm new domains are routed to the hosted app on port 5080/443.
- [x] Inspect nopCommerce 5.00 source for ISO-3166 country data (`ISO3166.cs`) and state/province data (`states.txt`) to seed our own localized `Countries` / `StateProvinces` tables.
- [x] Keep secrets out of source; update only the existing gitignored `CREDENTIALS.md`.

### Phase 1 — Domain Mapping and Demo Tenant Data
- [x] Add nginx server blocks for `demo.erp.radiowavehub.com` and `demo1.erp.radiowavehub.com`, proxy `/api`, `/connect`, metadata/health endpoints, serve Angular app, and obtain/install TLS certificates.
- [x] Map `demo.erp.radiowavehub.com` → `DEMO` tenant domain and `demo1.erp.radiowavehub.com` → `DEMO2` tenant domain in the database (and seed).
- [x] Resolve tenant from incoming host/domain when no tenant header/token tenant is present (tenant-domain resolution support).
- [x] Seed realistic Bangladeshi demo users (minimum one user per role on demo tenants, including TenantOwner, TenantAdministrator, DemoAdministrator, Employee; platform admin exists) with real Bangladeshi names, phone numbers, emails, memberships, role assignments, org assignments, addresses, and demo domain data.
- [x] Update `CREDENTIALS.md` with all seeded demo account credentials and domain URLs (file remains gitignored).

### Phase 2 — Data Model, Migration, and Core Services
- [x] Add `User.PhoneNumber`; enforce phone and email mandatory on creation/update flows.
- [x] Add `Addresses` table (platform `TenantId = null` or tenant-scoped; owner type User/Tenant/Company; country/state, city, lines, postal code, phone, default flag).
- [x] Add `Countries` and `StateProvinces` tables with localized names; seed full ISO-3166 country list and nopCommerce state/province list (including all 64 Bangladesh districts).
- [x] Add `LanguagePacks` table; seed `en` and `bn-BD`; allow admin-added language packs.
- [x] Add `EventLogs` table (global `TenantId = null` visible to platform admin; tenant-specific visible to tenant admin); log global and tenant events/errors from middleware/services.
- [x] Add `PlatformMfaCodes` table (hashed codes, labels, active flag) with minimum-one enforcement; seed initial code from server-only `Security:Testing:FixedMfaCode`, never from source.
- [x] Add EF Core migration and update seeder/idempotent demo enrichment.
- [x] Extend localization XML sync: admin resource updates write/update locale XML files (`App_Data/Localization/{locale}.xml` or configured path) with `<resources><string key="...">...</string></resources>`.

### Phase 3 — Backend APIs
- [x] Platform + tenant admin user management: edit profile (name/email/phone/employeeId/language/status), reset password, enable/disable MFA anytime.
- [x] Platform/tenant address endpoints (list/upsert/delete) and country/state lookup endpoints; tenant management shows address info.
- [x] Event log endpoints: platform admin global + all logs; tenant admin tenant-scoped logs; middleware logs unhandled API errors globally or to tenant; structured JSON details.
- [x] Localization admin endpoints: list resource matrix grouped by key/locale, save single resource language row (publishes + XML file update), add language pack, list language packs.
- [x] MFA code management endpoints for platform admin: list masked codes, add code (unique, validate 6 digits), remove old code (block removal of last active code, minimum 1).
- [x] Remember-me login: token/login request accepts `rememberMe`; session expiry uses platform-configurable `Auth:RememberMeDays` (default 30), normal sessions remain 7 days; refresh preserves remember-me duration; expose config in platform config and UI.
- [x] Tenant detail endpoint (usage, domains, addresses, plan, audit summary), delete domain endpoint.
- [x] Tenant-domain host resolution for login/tenant context where applicable.
- [x] Ensure existing ABP/OpenIddict routes, RLS, permissions, audit chain, and tests remain intact.

### Phase 4 — Angular UI
- [x] Platform Admin:
  - [x] Tenants table links to dedicated tenant details page `/platform/tenants/:id` with full details, domains add/remove, addresses, users/plan/usage.
  - [x] Plans page: module checkboxes from module registry instead of raw JSON string; friendly module labels.
  - [x] Global Config table: friendly names/descriptions for every config key; remember-me days config editable; theme picker persists.
  - [x] Global/tenant event logs page (`/platform/event-logs` and tenant `/event-logs`) with severity/tenant/date/details.
  - [x] MFA code management panel/page (add/remove test MFA codes, keep minimum 1).
  - [x] Localization admin page: resource rows per key with locale columns, edit specific row/language, save, add language pack; XML sync confirmation.
  - [x] User administration panel (platform) to edit users, reset password, toggle MFA for any tenant.
  - [x] Countries/States admin lookup or address forms using DB country/state data; address forms for tenant/platform.
- [x] Tenant Admin:
  - [x] Users section: edit user, reset password, enable/disable MFA, phone/email validation.
  - [x] Tenant settings/details page: company/tenant profile, address CRUD, domains read/config.
  - [x] Localization admin updates for tenant resources/languages where permitted.
  - [x] Event logs view filtered to own tenant.
- [x] Login:
  - [x] Add “Keep me logged in” checkbox; pass `rememberMe`; display validation; platform-configurable days respected.
  - [x] Phone mandatory on invitation/profile forms; email mandatory.
- [x] Theme system and responsive/accessibility preserved; no `/api/v1` requests; no console errors.

### Phase 5 — Local Tests and Fixes
- [x] Backend: unit, architecture, API integration against real SQL Server; add tests for new features (domains, MFA codes min-one, user admin, remember-me, addresses, countries/states, event logs global vs tenant, localization XML, language packs, plan module validation).
- [x] Frontend: Angular Vitest, production build, Playwright E2E (including platform admin, tenant details, remember-me, localization, event logs, theme).
- [x] Fix regressions; verify role boundaries/RLS/security.
- [x] Verify XML localization file update output locally.

### Phase 6 — Live Deployment and Verification
- [x] Publish API for `linux-x64` and build Angular; deploy atomically with backup under `/opt/erp-backups/`.
- [x] Run EF migration + seed/migrator on live database safely (idempotent; preserve existing demo/QA data where expected).
- [x] Configure nginx virtual hosts for new domains and verify HTTPS, Angular bundle, `/api`, `/connect`, OpenIddict metadata, health.
- [x] Map live tenant domains and seed additional Bangladeshi demo users/data.
- [x] Update `CREDENTIALS.md` locally (gitignored) with all credentials.
- [x] Live smoke/UI verification: domains, login + remember-me, MFA code add/remove min-one, user edit/password/MFA, tenant details/domains/addresses, plan module checkboxes, friendly config, localization language pack + row update + XML evidence, country/state lookup, event logs global vs tenant, existing pages.
- [x] Confirm no secrets tracked in git; commit code and docs.


## Completion Evidence (2026-12-18)

- Local tests: API 124/124 (122 existing + 2 new `PlatformAdminFeaturesTests`), Unit 25/25, Architecture 26/26, Angular 24/24, Angular production build succeeded.
- Live deployment commit deployed on 2026-12-18; backup `/opt/erp-backups/abp-full-20261218132457`; web bundle `main-46MJZKEU.js`.
- Nginx/certbot: `erp-core-tenants` vhost created with Let's Encrypt certificate `/etc/letsencrypt/live/erp-tenant-demos/` covering `demo.erp.radiowavehub.com` and `demo1.erp.radiowavehub.com`; both return HTTP 200 over HTTPS and `/health/ready` returns 200.
- Live DB mapping: `DEMO` has `demo.erp.radiowavehub.com` + `demo.erp.local`; `DEMO2` has `demo1.erp.radiowavehub.com` + `demo2.erp.local`.
- Live seeded users: DEMO has DemoAdministrator, TenantOwner (Tanvir Ahmed), TenantAdministrator (Farhana Akter), Employee (Mahmudul Hasan), Employee (Nusrat Jahan); DEMO2 has TenantOwner, TenantAdministrator (Sabbir Rahman), DemoAdministrator (Tasnim Chowdhury), Employee (Mehedi Hasan), Employee (Sadia Islam). All have phones and addresses.
- Live lookups: 249 countries and 64 Bangladesh state rows seeded from nopCommerce 5.00 ISO-3166/states data.
- Live API verification: MFA code list returns initial hashed code from server env; localization matrix returns 2 language packs + 71 keys; platform config includes `Auth:RememberMeDays`; tenant detail/domains/users/address endpoints work; tanvir.ahmed@erp.local login returns 200.
- Live UI verification: tenant detail route shows domains/countries/users; plans modal renders 16 module checkboxes; Global Config shows friendly names + MFA codes card; localization admin renders resource matrix; Event Logs page loads. Only console noise was a Cloudflare-injected beacon blocked by CSP (not app code).
- `CREDENTIALS.md` updated locally and remains gitignored.


## Migration Verification (2026-12-18, commit 31d2b65)

- Fresh provisioning verified locally with `Erp.DbMigrator --recreate` against a clean database: all 3 migrations applied (`InitialCreate`, `PlatformAdministrationEnhancements`, `EnsurePlatformTenantRls`); seeded 249 countries, 1,956 states, 2 language packs, 2 demo tenants, 11 users, 10 addresses, 4 tenant domains.
- Idempotent rerun verified: re-running the migrator without `--recreate` kept counts stable with no duplicate demo users/domains.
- Upgrade path verified locally: applying `InitialCreate` then updating to latest applied both later migrations cleanly and added RLS predicates for `Addresses` and `EventLogs`.
- SQL RLS verified: `TenantStrictPolicy` enabled with FILTER + BLOCK predicates for `Addresses` and `EventLogs`; without session context both tables return 0 rows (fail-closed), while platform-admin session context sees scoped rows.
- Live deployment after migration (commit `31d2b65`, backup `/opt/erp-backups/abp-full-20261218133705`): live `__EFMigrationsHistory` contains all 3 migrations; `TenantStrictPolicy` includes FILTER + BLOCK for `Addresses` and `EventLogs`; live counts: 249 countries, 1,956 states, 2 language packs, 11 users, 10 addresses, 4 tenant domains, 3 event logs; API `/health/ready` ready.
