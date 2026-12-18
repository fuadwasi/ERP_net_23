# ERP_net_23 — ERP Core Platform & Foundation

Bangladesh-focused, bilingual (Bangla `bn-BD` + English `en`), multi-tenant SaaS ERP Core Platform built with **ASP.NET Core (.NET 10 LTS)**, **EF Core**, **SQL Server 2022 target**, **Angular 22 standalone**, and **Playwright**, delivered with AWS AI-DLC and BMAD artifacts under `aidlc-docs/`.

**Release**: `v1.0.0` on `main` (merged from `release/erp-core-v1` via merge commit `1ea6210`; tag `v1.0.0`).

## Repository layout

| Path | Purpose |
|---|---|
| `src/Erp.Domain` | Domain entities (60 tables mapped) and invariants |
| `src/Erp.Application` | Use-case services, policies, repository/Unit of Work interfaces, stable error codes |
| `src/Erp.Infrastructure` | EF Core SQL Server persistence, migration with RLS, repositories, queued email dispatcher, cache, PDF/import-export infrastructure, seeding |
| `src/Erp.Api` | ASP.NET Core minimal API host, JWT/MFA, authorization, rate limits, security headers, OpenAPI |
| `tests/Erp.UnitTests` | Pure xUnit unit tests (22 tests) |
| `tests/Erp.ArchitectureTests` | Architecture/guardrail tests (13 tests) |
| `tests/Erp.ApiTests` | API/integration tests against real SQL Server (92 tests) |
| `web/` | Angular standalone admin console (18 unit tests) |
| `e2e/` | Playwright Chromium E2E tests (5 flows) |
| `docs/api/openapi.yaml` | OpenAPI 3 contract exported from the running API (134 paths) |
| `aidlc-docs/` | Official AI-DLC/BMAD artifacts: requirements, design, plans, construction/build evidence, operations runbooks, reviews/`agy` evidence & issue log |
| `docs/` | Source requirements, amendments AMD-01..AMD-05, execution pipeline/work plan (archived before public release; OpenAPI retained) |
| `_bmad/`, `.aidlc/aidlc-rules/`, `.agents/` | BMAD method/config, AWS AI-DLC v1.0.0 rules (unedited), project rules/skills |
| `docker-compose.yml`, `src/Erp.Api/Dockerfile`, `web/Dockerfile`, `Makefile`, `.github/workflows/ci.yml` | Deployment, single-command interface and CI pipeline |

## Features delivered

- **Multi-tenant core**: tenant registry/onboarding/provisioning/lifecycle/domains/plans, memberships, EF Core tenant query filters + SQL Server RLS, audit hash chain with tamper verification.
- **Identity & access**: PBKDF2 passwords, account lockout, JWT access + rotating refresh token families, mandatory MFA for platform/tenant admin accounts, queued invitation/recovery emails, user lifecycle, RBAC with nine data scopes, ABAC policies, approval limits, delegations, segregation of duties.
- **Organization**: units/positions, effective-dated employee assignments/transfers preserving history, reporting relationships.
- **Configuration & secrets**: scoped/versioned configuration with effective dates and cache invalidation, mandatory legal-minimum enforcement, secret references with AES-GCM protection/masking/rotation (never stored plaintext in config/API/logs/cache).
- **Communication (AMD-03)**: every outbound email persisted to the database queue and delivered by a scheduled dispatcher defaulting to **60 seconds** (configurable via `Communication:EmailQueue:DispatchIntervalSeconds`), SQL lease-safe claiming/priority, retries/backoff/dead-letter, suppression, attempts, admin cancel/retry audit; no inline SMTP/provider calls outside the adapter (enforced by architecture tests). Capture adapter is the reference test transport; bind a real provider behind `IEmailProviderAdapter` for production.
- **Localization (AMD-02)**: first-class `bn-BD`/`en` versioned resources/templates, resolution fallback chain, localized errors, Bangla Unicode/numerals/formatting, embedded Noto Sans Bengali PDF rendering, UTF-8 CSV/XLSX Round-trip, bilingual Angular UI.
- **Bangladesh jurisdiction & legal-rule framework (AMD-01)**: versioned, effective-dated legal rule sets/versions, legal review reference required for approval, signoff records, disclaimer ("not legal advice"), mandatory minimum refusal, statutory calendars/holidays, statutory templates, numbering hooks; seeded rule packs remain Draft/PendingLegalReview pending qualified legal/compliance sign-off.
- **Audit, governance & support access**: append-only hash-chained audit, retention policies/legal hold, single-use expiring export downloads, time-limited/revocable/audited support access grants.
- **Workflow, documents, numbering, jobs**: multi-level approvals with self-approval refusal/reject/resubmit/simulation, document upload/versioning/legal hold/download safety, concurrency-safe numbering with gap policy, tenant-aware jobs with retry/history/cancel.
- **API/integrations**: API clients with hashed scoped secrets/rotation, webhooks, entitlements, Bangla/English search, in-app notifications, rate limiting (429 + `Retry-After`), security headers, correlation IDs, health/readiness/metrics.
- **Modules & bulk import/export**: manifest registry with `bn-BD`/`en` localization and legal-policy hooks, enable/disable; shared CSV/XLSX import/export framework with dry-run, `AllOrNothing`/`PartialSuccess`, background processing >500 rows, idempotency, cancellation, localized error reports, secure expiring export downloads and audit.
- **Caching (AMD-04)**: tenant-scoped versioned keys over `ICacheService`/`IMemoryCache`, per-feature toggles/TTLs, single-flight, bounded eviction, metrics, no-secret guards, persisted version-stamp invalidation for multi-instance coherence; direct `IMemoryCache` usage confined to the cache implementation (architecture test).

## Setup

### Prerequisites
- .NET SDK 10.0
- Node.js >= 20 and npm (verified with Node v26.14.0)
- SQL Server 2022+ (Docker Compose uses a pinned SQL Server 2022 image; an installed SQL Server works too)
- Playwright Chromium for E2E: `cd e2e && npx playwright install chromium`

### Install dependencies
```powershell
make install
```
or manually:
```powershell
dotnet restore Erp.slnx
cd web && npm ci
cd ..\e2e && npm ci
```

### Configure
Copy `.env.example` to a local git-ignored `.env` and replace placeholders. Never commit `.env`, passwords, signing keys, SMTP secrets or tokens. For local execution without Docker, export the required environment variables (for example a Windows-auth local SQL Server connection):
```powershell
$env:ConnectionStrings__Default = "Server=localhost;Database=ErpNet;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False"
$env:Jwt__SigningKey = "<random 32+ byte key>"
$env:Seed__AdminEmail = "admin@erp.local"
$env:Seed__AdminPassword = "<bootstrap password>"
dotnet run --project src/Erp.Api --urls http://localhost:5080
```
The API automatically applies EF Core migrations (including RLS) and idempotent seed data at startup.

### Fresh database and demo seed (ABP conversion)

The solution is hosted on **ABP Framework 10.7.1** (ABP modules including shared application contracts under `src/Erp.Application.Contracts`, capability domain and application projects under `src/Modules`, Autofac, multi-tenancy, permission definitions, localization resources, settings/features adapters, ABP background-worker scheduling for the email dispatcher, ABP audit contributor bridge, ABP Identity/current-user claim bridge, `@abp/ng.core` + `@abp/ng.theme.shared` + `@abp/ng.theme.basic` Angular initialization via `/api/abp/application-configuration` and `/api/abp/application-localization`, ABP `ApplicationLayoutComponent` and `RoutesService` navigation, generated ABP Angular proxies under `web/src/app/proxy` covering all ERP controllers and consumed by the Angular data screens through `ErpAuthInterceptor`, and an OpenIddict-compatible discovery/token/revocation/userinfo adapter delegating to the existing MFA/session-aware auth service) while the existing `/api/v1` contracts remain the compatibility facade for the current Angular UI.

To provision a clean database from scratch (drops the configured database first), run the ABP `Erp.DbMigrator` console application with the same connection/seed environment variables as the API:

```powershell
$env:ConnectionStrings__Default = "Server=localhost;Database=ErpNet;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False"
$env:Seed__DemoTenant = "true"
$env:Seed__AdminEmail = "admin@erp.local"
$env:Seed__AdminPassword = "<bootstrap password>"
$env:Seed__DemoEmail = "demo@erp.local"
$env:Seed__DemoPassword = "<demo password>"
dotnet run --project src/Erp.DbMigrator -- --recreate
```

Without `--recreate`, the migrator applies pending migrations and runs the idempotent demo seed. The seed creates deterministic `DEMO` and `DEMO2` demo tenants plus sample organization, workflow, numbering, webhook, job, configuration, email, entitlement, localization, and legal data. Never commit real secrets or the test-only MFA code to source; test MFA configuration stays server-environment-only and disabled by default.

### Run
```powershell
# Option A: Docker Compose (SQL Server 2022 + API + Angular web)
docker compose up -d --build

# Option B: local SQL Server + API + Angular dev server
docker compose up -d mssql
dotnet run --project src/Erp.Api
cd web && npm start
```
- API: `http://localhost:5080` (`/health`, `/health/ready`, `/metrics`, `/openapi/v1.json`)
- Angular console: `http://localhost:4200` (proxies `/api` to API on port 5080)
- OpenAPI contract: `docs/api/openapi.yaml` (134 paths)

## Test and lint

### All suites
```powershell
make test
make lint
```
Manual equivalents:
```powershell
dotnet build Erp.slnx
dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory artifacts/coverage
dotnet test tests/Erp.UnitTests/Erp.UnitTests.csproj
dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj
dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj
dotnet format Erp.slnx --verify-no-changes
cd web; npm test -- --watch=false --coverage; npm run lint; npm run format:check; npm run build
cd ..\e2e; npx playwright test; npm run lint; npm run format:check
```

### Integration/E2E database
Integration tests and Playwright E2E require a real SQL Server database (never EF InMemory). Set `ERPNET_TEST_CONNECTION` in `.env` or the environment, e.g.:
```
ERPNET_TEST_CONNECTION=Server=localhost;Database=ErpNet_Test;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False
```
The test fixture applies the real migration/RLS/seed to `ErpNet_Test`; Playwright uses a separate `ErpNet_E2E` database. To recreate the test database after schema changes:
```powershell
sqlcmd -S localhost -E -C -Q "IF DB_ID('ErpNet_Test') IS NOT NULL BEGIN ALTER DATABASE ErpNet_Test SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ErpNet_Test; END"
```
Test-only seed credentials are deterministic in fixtures (documented in `tests/Erp.ApiTests/ApiTestFixture.cs`); they are not production secrets. Use unique strong passwords and disable the demo tenant (`Seed__DemoTenant=false`) in production.

### Verified results (2026-12-15)
- `dotnet build Erp.slnx`: **0 warnings, 0 errors**
- Unit **22 passed**, Architecture **13 passed**, API/Integration **92 passed** (real SQL Server)
- Backend coverage (API suite, generated migrations/OpenAPI source excluded via `coverlet.runsettings`): **92.93% line** (Api 96.44%, Application 92.10%, Domain 99.20%, Infrastructure 89.09%); branch 63.52%
- Angular **18 passed**; statements 91.60%, branches 77.65%, functions 80.95%, lines 96.42% (floor >= 65%)
- Playwright **4 passed** Chromium
- Lint/format clean (ESLint/Prettier/`dotnet format --verify-no-changes`); `npm audit` 0 vulnerabilities; `dotnet list package --vulnerable` none; no tracked secret files/private keys
- OpenAPI exported (134 paths)

See `aidlc-docs/construction/build-and-test/` for detailed test evidence and `aidlc-docs/operations/` for production readiness, runbooks, migration/release checklists and retrospective.

## Configuration and compliance notes

- **Email queue**: `Communication__EmailQueue__DispatchIntervalSeconds` default 60; `Enabled`, `BatchSize`, `MaxAttempts`, `RetryBaseDelaySeconds`, `LockLeaseSeconds`, `RetentionDays`, `ProviderMode=Capture`. Never send email inline; use the queue/service.
- **Caching**: `Platform__Cache__Enabled`, `DefaultTtlSeconds`, `MaxEntries`, per-feature toggles/TTL. Secrets/tokens are never cached.
- **Bangladesh defaults**: `BD`, `BDT`, `Asia/Dhaka`, `bn-BD`/`en`; all timestamps stored UTC and displayed in `Asia/Dhaka`.
- **Legal rule content**: configurable/versioned/effective-dated and approval/legal-review controlled; no tenant setting may undercut mandatory Bangladesh legal minimums. Seeded rule packs remain Draft/PendingLegalReview; production requires qualified Bangladesh legal/compliance sign-off and is not legal advice without it.

## Known environment limitations (disclosed honestly)
- Pre-release `agy` sweep raised valid findings AGY-063..AGY-083 (RLS/catalog write hardening, cross-tenant template/localization isolation, persisted cache version stamps, locale fallback/preferences/UI wiring, email UoW/template protection/provider settings/retention, legal contracts/signoff/cross-tenant checks, real tenant export, Bangla PDF test assertions, doc wording); all were addressed in code/tests/docs and submitted to re-verification before gate approval. See `aidlc-docs/reviews/agy/issue-log.md`.
- On the local build workstation Docker Desktop/WSL Linux containers were unavailable (SQL Server container stuck in `Created`) and GNU `make` was not installed. Dockerfiles, compose, Makefile and GitHub Actions CI are committed; local verification used the installed SQL Server 2025 Developer service via Windows auth and direct commands.
- In-memory secret store and capture email transport are reference implementations; production must bind an external secret manager (`ISecretStore`) and real SMTP/provider adapter (`IEmailProviderAdapter`).
- Qualified Bangladesh legal/compliance sign-off, backup/restore drill, production-scale load/DR test and pre-release `agy` verification sweep status are tracked in `aidlc-docs/operations/release-checklist.md` and `aidlc-docs/reviews/agy/issue-log.md`.

## Documentation references
- `docs/architecture/ERP_Core_Platform_Implemented_Features_Knowledge.md` - implemented features knowledge base with source/test references
- `docs/ERP_Core_Platform_Full_Execution_Pipeline.md` - end-to-end delivery pipeline
- `docs/ERP_Core_Platform_Work_Plan.md` — delivery work plan
- `AGENTS.md` — repository rules, conventions and verification commands
- `aidlc-docs/aidlc-state.md`, `aidlc-docs/audit.md` — AI-DLC stage/gate/audit history
- `aidlc-docs/reviews/agy/` — verification evidence and `issue-log.md` (`AGY-xxx`)
