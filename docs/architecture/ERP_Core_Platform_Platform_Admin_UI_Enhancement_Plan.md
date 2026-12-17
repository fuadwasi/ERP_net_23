# Platform Admin UI & Configuration Enhancement Plan

| Field | Value |
|---|---|
| Date | 2026-12-17 |
| Repository | `ERP_net_23` |
| Scope | Platform Admin console UX, tenant/plan/module/config administration, monitoring visualization, configurable UI theme |
| Status | **Implemented and deployed** (code commit `d18dff4`) |
| Live target | `https://erp.radiowavehub.com` |

## 1. Requested Improvements and Decisions

| # | Request | Decision / Approach | Status |
|---|---|---|---|
| 1 | Infrastructure Monitoring showed raw JSON | Replace primary view with KPI cards and SVG charts (queue depth, sent/failed, API requests, cache hit/miss) with 10s auto-refresh; keep raw JSON in a collapsible diagnostics section. | Done |
| 2 | Platform Tenants fields not uniform / alignment poor | Rebuilt table with consistent columns: Tenant (name/code/legal name), Status, Plan, Users/limit, Locale/region, Created, Actions. Added responsive table wrappers and consistent cell alignment. | Done |
| 3 | Platform admin should view tenant users | Added `GET /api/app/platform/tenants/{id}/users` (paged) and a tenant users modal showing usage, domains, user status, membership status and MFA flag. | Done |
| 4 | Tenant action buttons not attractive | Added consistent button styles: primary, secondary (bordered soft), danger, ghost; compact table action buttons. | Done |
| 5 | Tenant status should use color | Added status badges with semantic colors for Active, Suspended, Retired, PendingProvisioning, Enabled/Disabled, etc. | Done |
| 6 | Show current user count in tenant table | Tenant list responses include `userCount`; table shows `current / maxUsers`. | Done |
| 7 | Separate form/modal to register tenant and add domain | Added modal forms for Register tenant, Provision tenant, Add domain, and View users. | Done |
| 8 | ABP tenant unique identifier / domain prefix | Current system stores explicit `TenantDomain` rows rather than auto-deriving ABP prefix domains. UI suggests `code.erp.radiowavehub.com` and enforces uniqueness without silently changing existing resolution behavior. | Documented |
| 9 | Plans & Entitlements CRUD; no delete; activate/deactivate; existing tenants keep plan; inactive plans cannot provision | Plans are database-backed (`Plans` table). Added platform plan APIs and UI CRUD with activate/deactivate only. Provisioning rejects inactive plans with `409 Plan is inactive`. Existing tenants keep their plan unchanged. | Done |
| 10 | Plans table too narrow on wide screens | Added `.platform-wide` content width (up to 1720px) and wider platform tables. | Done |
| 11 | Global module enable/disable if supported | Per-tenant enable/disable existed; added global enable/disable via `POST /api/app/modules/{moduleId}/global-enable|global-disable`. Global disable overrides tenant enablement. | Done |
| 12 | Global Config should be a table with row editing, save row/save all, modified highlighting | Added `GET /api/app/config/platform-values` and table UI with per-row Save, Save all changes, and `.modified-row` highlight. | Done |
| 13 | Color scheme dislike; use provided palettes; configurable from admin | Added CSS-variable theme system with 6 presets (Warm Amber default, Indigo, Ocean, Crimson Slate, Mustard Blue, Teal Mist). Platform Admin selects theme in Global Config; stored in platform config `UI:Theme` and cached locally. | Done |

## 2. Backend Changes

- `TenantService`: plan CRUD/activation, inactive-plan provisioning guard, tenant user count, tenant domain listing.
- `EndpointsCore`: platform plans endpoints, tenant users/domains endpoints, tenant `userCount`.
- `EndpointsOrgAuthConfig`: `GET /api/app/config/platform-values`, `GET /api/app/ui/theme`, `PUT /api/app/platform/ui/theme`.
- `ModuleRegistry`: `SetGlobalModuleEnabledAsync`; global disable check before tenant override.
- `EndpointsOps`: global module enable/disable endpoints.
- Contracts/repositories updated for plan lookup/update.

## 3. Frontend Changes

- `platform-monitoring.component.ts`: KPI cards + 4 SVG charts + collapsible raw JSON.
- `platform-tenants.component.ts`: uniform table, badges, user counts, modal forms, tenant users modal.
- `platform-plans.component.ts`: plan table + create/edit modal + activate/deactivate.
- `platform-modules.component.ts`: global status badge + global toggle.
- `platform-configuration.component.ts`: config value table + row/all save + modified highlight + theme picker.
- `theme.service.ts` + `web/src/styles.css`: theme presets via CSS variables.
- Proxy services updated for new endpoints.

## 4. Verification Evidence

- Local API tests: **122/122 passed** (4 new tests in `PlatformAdminEnhancementsTests` covering plan lifecycle/inactive provisioning, tenant users/domains, global module toggle, config/theme).
- Unit tests: **25/25**; Architecture tests: **26/26**; Angular tests: **24/24**; Playwright: **15/15**.
- Live deployment: commit `d18dff4`, backup `/opt/erp-backups/abp-full-20261217214250`, web bundle `main-TNNQTFQT.js`.
- Live API verification: tenant user counts present (`DEMO: 1/100`), tenant users endpoint returns `demo@erp.local`, domains endpoint 200, plans list `Enterprise/Standard`, platform config values 10 rows, modules include global flag, UI theme resolves.
- Live UI verification: 4 charts/7 KPIs on monitoring, tenant modals/users modal, plans create/edit modal, config modified-row highlight and save-all button, 6 theme swatches and live theme switch (verified Indigo then restored Warm Amber).
