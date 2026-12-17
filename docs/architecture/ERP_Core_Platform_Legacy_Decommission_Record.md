# ERP Core Platform - Legacy Application and Configuration Decommission Record

| Field | Value |
|---|---|
| Date | 2026-12-17 |
| Environment | Live server `100.66.227.99`, live target `https://erp.radiowavehub.com` |
| Current API service | `erp-core-api.service` (`/opt/erp-core/api`) |
| Current web root | `/opt/erp-core/web` |
| Current database | `AcmeLogistics` (ABP/ERP schema, 61 tables, `__EFMigrationsHistory` present) |
| Status | **Legacy pre-ERP application, service, config, and backup artifacts removed; legacy app configuration keys removed from code/templates** |

## Scope

The conversion plan requires code migration only and decommissioning of the old application, legacy configuration, and disposable pre-ERP database backups after cutover. The current ABP database is a fresh seeded schema with no legacy tables.

## Live server cleanup executed

Removed legacy pre-ERP application, configuration, unit, nginx, and backup artifacts:

- `/opt/acme-logistics`
- `/etc/acme-logistics`
- `/etc/nginx/sites-available/acme-logistics`
- `/etc/systemd/system/acme-logistics-api.service` (disabled legacy unit; `systemctl daemon-reload` executed)
- `/opt/erp-core/api.old`
- `/opt/erp-core/web.old`
- `/opt/erp-backups/AcmeLogistics-pre-erp-20261216-005458.bak`
- `/opt/erp-backups/AcmeLogistics-pre-erp-20261216-005511.bak`
- `/opt/erp-backups/acme-logistics-api.service.20261216-005458.bak`
- `/opt/erp-backups/acme-logistics-api.service.20261216-005511.bak`
- `/opt/erp-backups/acme-logistics-app-20261216-005458.tar.gz`
- `/opt/erp-backups/acme-logistics-app-20261216-005511.tar.gz`
- `/opt/erp-backups/acme-logistics.nginx.20261216-005458.bak`
- `/opt/erp-backups/acme-logistics.nginx.20261216-005511.bak`
- `/opt/erp-backups/acme.env.20261216-005458.bak`
- `/opt/erp-backups/acme.env.20261216-005511.bak`

Post-cleanup verification on the live server:

- Legacy paths above all absent.
- `remaining_acme_backups: []`.
- `nginx -t`: syntax OK.
- `erp-core-api.service`: `active`.
- `GET http://127.0.0.1:5080/health/ready`: HTTP `200`.

## Database decommission verification

The live SQL Server instance has no separate legacy ERP database. The current ERP database `AcmeLogistics` contains only the current ABP/ERP schema:

- Current ERP database table count: `61`.
- Tables matching legacy prefixes (`Acme%`, `Legacy%`): `0`.
- `sys.databases` contains no legacy Acme/ERP database; other databases on the host belong to unrelated applications.

## Fresh live database provisioning verification

After the legacy cleanup, the live ERP database was provisioned from zero using the published `Erp.DbMigrator --recreate` with the live environment file and a pre-fresh copy-only backup at `/var/opt/mssql/data/AcmeLogistics-pre-fresh-20261217192502.bak`.

- Fresh `AcmeLogistics` database created with the current EF migration and deterministic seed.
- Current ERP login `acme_app` mapped as `db_owner` in the fresh database.
- Fresh verification:
  - `61` tables, `2` SQL Server row-level security policies.
  - Tenants: `DEMO` (`Active`) and `DEMO2` (`Active`).
  - Users: `3`; seeded demo membership and role assignment present.
  - Localization resources: `142`.
  - Live demo login -> `/connect/memberships` returns `1` membership -> `/connect/session/tenant` returns `200`; `/api/app/users` and `/api/app/org/units` return `200`.
  - Live platform admin MFA re-enrolled; platform admin login with MFA succeeds; `/api/app/platform/tenants?page=1&pageSize=1` returns `200` with `totalCount: 2`.
  - Live Playwright verification: platform admin console and tenant admin console both pass with zero `/api/v1` requests and zero console errors.
- Legacy pre-ERP `.bak` files were also removed from `/var/opt/mssql/data`.
- Temporary `sa` recovery password was rotated to a new random value stored only in root-readable `/root/.mssql-sa-recovery.txt` (not in the repository).

## Legacy configuration cleanup in source

Removed legacy fallback configuration keys from the application and environment template:

- `ERPNET_DB_CONNECTION`
- `ERPNET_JWT_SIGNING_KEY`
- `ERPNET_DATA_PROTECTION_KEY`
- `Database:ConnectionString`

Current required configuration keys:

- `ConnectionStrings:Default` / `ConnectionStrings__Default` (API fails fast if missing)
- `Jwt:SigningKey` / `Jwt__SigningKey` (API fails fast if missing)
- `DataProtection:Key` or `Jwt:SigningKey` for protected secrets
- `Seed__*`, `Communication__EmailQueue__*`, `Platform__*`, `Security__Testing__*` as documented in `.env.example`

Updated files:

- `src/Erp.Infrastructure/ServiceCollectionExtensions.cs`
- `src/Erp.Api/ApiSupport.cs`
- `src/Modules/Erp.Core.Infrastructure/SecurityAndCacheServices.cs`
- `.env.example`
- `docker-compose.yml`

Architecture test added:

- `Abp_WhenLegacyConfigurationInspected_AppUsesOnlyCurrentConfigurationKeys` in `tests/Erp.ArchitectureTests/AbpArchitectureTests.cs`

## Local verification evidence

- `dotnet build Erp.slnx`: **Build succeeded**, 0 warnings, 0 errors.
- `Erp.UnitTests`: **25/25 passed**.
- `Erp.ArchitectureTests`: **26/26 passed** (including the new legacy-configuration guard).
- `Erp.ApiTests`: **118/118 passed** against real SQL Server.
- Fresh `Erp.DbMigrator --recreate` against temporary `ErpNet_MigratorTest`: completed successfully, `Tenants=2`, `Users=3`; temporary database dropped.

## Remaining conversion-plan items

- Full OpenIddict server middleware/token pipeline vs explicit acceptance of the existing OpenIddict-compatible adapter over `AuthService`.
- Optional split of the shared `ErpDbContext`/`DbSet` ownership into separate module DbContexts vs explicit acceptance of the current shared-context model with module-owned model configuration/repositories.
- Full black-box regression suite rerun against the post-conversion live target.
