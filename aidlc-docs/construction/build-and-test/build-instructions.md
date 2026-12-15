# Build Instructions

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Date**: 2026-12-15
**Verified on**: Windows 11, .NET SDK 10.0, Node.js v26.14.0/npm 11.21.3, local SQL Server 2025 Developer service (`MSSQLSERVER`, Windows authentication)

## Prerequisites
- .NET SDK 10.0 (`dotnet --version`)
- Node.js >= 20 (verified with Node.js v26.14.0) and npm
- SQL Server 2022+ (Docker Compose defines `mcr.microsoft.com/mssql/server@sha256:aa8b3d8c1fcfbc2613c30c9f47df4cdb83cca7d1af3793809be23d9268dc8aff`, or use an installed SQL Server / SQL Server 2022 instance)
- Playwright Chromium (for E2E): `cd e2e && npx playwright install chromium`

## Backend build
```powershell
dotnet restore Erp.slnx
dotnet build Erp.slnx
```
Result: **Build succeeded, 0 Warning(s), 0 Error(s)** (7 projects: Erp.Domain, Erp.Application, Erp.Infrastructure, Erp.Api, Erp.UnitTests, Erp.ArchitectureTests, Erp.ApiTests).

## Frontend build
```powershell
cd web
npm ci
npm run build
```
Result: Angular production build succeeds (`web/dist/web`, initial bundle ~285 kB raw / 75 kB estimated transfer).

## E2E build/prepare
```powershell
cd e2e
npm ci
npx playwright install chromium
```

## Configuration
- Copy `.env.example` to a local ignored `.env` and replace placeholders. Never commit `.env`, keys, tokens or SMTP credentials.
- Required settings: connection string (`ConnectionStrings__Default` or `ERPNET_DB_CONNECTION`), `Jwt__SigningKey`/`ERPNET_JWT_SIGNING_KEY`, `Seed__AdminEmail`/`Seed__AdminPassword`, optional `Seed__Demo*`, `Communication__EmailQueue:*` (`DispatchIntervalSeconds` default 60), `Platform__Cache:*`, `Platform__Jurisdiction:*`, `Platform__Localization:*`, `Storage__LocalPath`.
- Local stack: `docker compose up -d mssql` then `dotnet run --project src/Erp.Api`; Angular dev server `cd web && npm start` (proxy to API on port 5080).

## Environment caveat recorded honestly
- On this build machine Docker Desktop/WSL Linux containers were unavailable (SQL Server container stuck in `Created`), so all verification ran against the locally installed SQL Server 2025 Developer service using Windows authentication and a real SQL Server database (`ErpNet_Test` for integration/E2E, recreated by the fixture/migration path).
- `src/Erp.Api/Dockerfile`, `web/Dockerfile`, `docker-compose.yml` and `.dockerignore` are committed and pinned; container image builds and `make` targets could not be executed on this machine (`make` is not installed; Docker/WSL unavailable). Exact commands are documented in README/Makefile/CI.

BMAD agent: Amelia
