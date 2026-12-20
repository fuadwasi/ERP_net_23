# Submission

## About you and the project

| | |
|---|---|
| Name | Fuad Hasan |
| Repo | https://github.com/fuadwasi/ERP_net_23 (public) |
| Branch | `main` (default branch and submitted branch) |
| Project | project-3 |
| Track | code |
| Stack | ASP.NET Core API on .NET 10, SQL Server with EF Core migrations/RLS, Angular console, Playwright E2E |
| Tag | `submission-v1` |
| Hosted demo | https://erp.radiowavehub.com (DEMO tenant: https://demo.erp.radiowavehub.com/login) |

## For the learner list

```yaml
  - name: Fuad Hasan
    repo: fuadwasi/ERP_net_23
    project: project-3
    track: code
    parts:
      - { path: src/Erp.Api, stack: dotnet }
      - { path: web, stack: angular }
      - { path: e2e, stack: playwright }
```

## How to run it

Docker single start command from the repository root:

```sh
cp .env.example .env     # replace every placeholder
docker compose up -d --build
```

This starts SQL Server (with the API applying EF Core migrations and idempotent seed data on startup) and serves the Angular console through nginx. The same setup can be run without Docker using `make install`, `make run` (starts SQL Server plus the API) and `cd web && npm start`; exact Windows/PowerShell equivalents are in `README.md`.

- API: `http://localhost:5080` (`/health`, `/health/ready`, `/openapi/v1.json`)
- Angular console: `http://localhost:4200`
- OpenAPI document: `docs/api/openapi.yaml`
- Hosted demo: `https://erp.radiowavehub.com` (DEMO: `https://demo.erp.radiowavehub.com/login`, DEMO2: `https://demo1.erp.radiowavehub.com/login`)

The hosted demo runs the API and console on the test server with synthetic `DEMO` and `DEMO2` tenants. Sign-in is required; seeded accounts are not committed to the repository. No credentials, `.env` files or private keys are stored in the repo or its history.

## How to test it

```sh
make test    # 37 unit, 30 architecture, 149 real-SQL API, 43 Angular, 18 Playwright
make lint    # dotnet format, Angular ESLint/Prettier, e2e ESLint/Prettier
```

`make test` runs the .NET solution against real SQL Server (`ErpNet_Test` via `.env`), Angular unit tests with coverage, and Playwright browser flows against a separate `ErpNet_E2E` database. Playwright starts the API and console through `e2e/playwright.config.ts`; Chromium is installed by `make install` or `cd e2e && npx playwright install chromium`. Fresh-database browser runs use `ErpNet_E2E` as documented in `README.md`.

Current verified results: all suites pass with zero skipped tests; Angular CRM module line coverage is 92.1% (the legacy whole console is 33.0% lines). The CRM black-box execution plan and report cover 14 suites and 216 cases: `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Execution_Plan.md` and `aidlc-docs/modules/crm/operations/blackbox-test-execution-report.md`.

## Graded behaviours

| Behaviour | Where |
|---|---|
| Multi-tenant isolation: EF tenant filters and SQL Server row-level security across core and all 14 CRM tables; cross-tenant access returns 404 | `src/Erp.Infrastructure/Persistence/ErpDbContext.cs`, `src/Modules/Erp.Crm.Infrastructure/Persistence/CrmModelConfiguration.cs`, migration `src/Erp.Infrastructure/Persistence/Migrations/20261218204043_CrmQuotationsModule.cs`, tests `tests/Erp.ArchitectureTests/CrmArchitectureTests.cs`, `tests/Erp.ApiTests/SecurityAndCacheIsolationTests.cs` |
| Queued-only email: every outbound message persists to the tenant email queue; scheduled dispatcher defaults to 60 seconds with retries, backoff and dead-letter; no inline SMTP in request paths | `src/Modules/Erp.Communication.Infrastructure/EmailInfrastructure.cs`, `src/Erp.Application.Contracts/Policies.cs`, tests `tests/Erp.ApiTests/EmailLegalLocalizationApiTests.cs`, `tests/Erp.ArchitectureTests/ArchitectureTests.cs` |
| Tenant-scoped cache with invalidation: metadata/config/permissions/localization cached under tenant keys; CRM reference writes and imports invalidate metadata; no CRM transactional state or secrets cached | `src/Modules/Erp.Core.Infrastructure/SecurityAndCacheServices.cs`, `src/Modules/Erp.Crm.Application/CrmService.References.cs`, `src/Modules/Erp.Crm.Infrastructure/CrmImportHandlers.cs`, tests `tests/Erp.ApiTests/CrmReferenceSettingsApiTests.cs`, `tests/Erp.ApiTests/SecurityAndCacheIsolationTests.cs` |
| Bangladesh localization and formatting: Bangla `bn-BD` and English `en`, BDT lakh grouping, UTC storage, `Asia/Dhaka` display, Bangla PDF rendering with embedded Noto Sans Bengali, queued bilingual templates | `web/src/app/i18n.service.ts`, `web/src/app/crm/crm-format.ts`, `src/Modules/Erp.Crm.Infrastructure/Pdf/CrmPdfRenderer.cs`, tests `tests/Erp.UnitTests/CrmPolicyTests.cs`, `tests/Erp.ApiTests/CrmDemoPdfApiTests.cs`, `e2e/tests/crm-flows.spec.ts` |
| CRM quotation lifecycle: versioned Draft/Sent/Accepted/Rejected/Withdrawn/Expired/Cancelled quotations, immutable snapshots, content hash, approval strictly above BDT 100,000 with separation of duties and invalidation, expiry job, atomic acceptance/Lost races and idempotency | `src/Modules/Erp.Crm.Application/CrmService.Quotations.cs`, `CrmService.Approvals.cs`, `CrmService.Acceptance.cs`, `CrmService.Deals.cs`, `src/Modules/Erp.Crm.Infrastructure/CrmExpiryJob.cs`, tests `tests/Erp.ApiTests/CrmQuotationLifecycleApiTests.cs`, `tests/Erp.ApiTests/CrmAcceptanceExpiryApiTests.cs` |
| Director dashboard in Dhaka calendar months with exact synthetic Acme scenario and drill-downs | `src/Modules/Erp.Crm.Application/CrmService.Dashboard.cs`, `src/Modules/Erp.Crm.Application/CrmDemoDataSeeder.cs`, tests `tests/Erp.ApiTests/CrmDemoPdfApiTests.cs`, `tests/Erp.UnitTests/CrmPolicyTests.cs` |
| Append-only hash-chained audit, ownership 404, role 403 and RBAC/ABAC enforcement | `src/Modules/Erp.Audit.Application/AuditService.cs`, `src/Modules/Erp.Crm.Application/CrmService.Audit.cs`, tests `tests/Erp.ApiTests/CrmAcceptanceExpiryApiTests.cs`, `tests/Erp.ApiTests/CrmReferenceSettingsApiTests.cs`, `tests/Erp.ArchitectureTests/CrmArchitectureTests.cs` |
| Bulk import/export framework and guarded idempotent CRM synthetic seeding/import handlers | `src/Modules/Erp.Operations.Application/BulkImportService.cs`, `src/Modules/Erp.Crm.Infrastructure/CrmImportHandlers.cs`, `src/Modules/Erp.Crm.Application/CrmService.Demo.cs`, tests `tests/Erp.ApiTests/CrmBulkImportDemoApiTests.cs` |
| Angular CRM workspace: nested left CRM submenu, focused pages, customer CRUD modal popup with Active/Inactive status toggle, active-only customer/owner pickers, bilingual labels and responsive layout | `web/src/app/admin-layout.component.ts`, `web/src/app/crm/`, routes/guard in `web/src/app/app.routes.ts`, `tests` in `web/src/app/crm/crm.spec.ts` and `e2e/tests/crm-flows.spec.ts` |

## Hosted demo

The demo is live at `https://erp.radiowavehub.com`; the DEMO tenant login is `https://demo.erp.radiowavehub.com/login`. The deployed build includes the CRM workspace redesign, customer CRUD modal/status toggle and live verification evidence. Synthetic data seeded in DEMO includes the Acme Quotations scenario (32 deals, 33 quotations, pending approvals, accepted/sent history and exact December 2026 dashboard totals of 7 Won, BDT 4,20,000 and 7 of 18); DEMO2 carries the BulkVolume dataset (500 deals, 900 quotations) for paging and tenant-isolation checks. Deployment and live smoke evidence are recorded in `aidlc-docs/modules/crm/operations/`; no credentials are stored in the repository.

## Notes

- `docs/api/openapi.yaml` is the committed OpenAPI 3.1.1 contract exported from the running API: 178 paths and 218 operations, including all CRM `/api/app/crm/*` routes. Refresh it from `/openapi/v1.json` when routes change.
- `aidlc-docs/` holds the full AI-DLC/BMAD record: requirements, architecture and ERD under `aidlc-docs/inception/application-design/`, module designs/plans/construction/operations under `aidlc-docs/modules/crm/`, and current `aidlc-state.md`/`audit.md`. `_bmad/` and the unedited `.aidlc/aidlc-rules/` are committed, and business documents name their BMAD agent.
- `Dockerfile` exists for the API and web console, each with a sibling `.dockerignore`; the root `.dockerignore` excludes Git metadata, local env files and secrets. `docker-compose.yml` defines SQL Server, API and web services. On the build workstation Docker Desktop/WSL could not start Linux containers, so local verification used installed SQL Server directly and the test server deployment was verified separately; this is disclosed in `README.md`.
- The capture email provider is the test/reference transport. Production binding of a real SMTP/provider adapter and external secret store is documented in `aidlc-docs/operations/release-checklist.md`. Seeded Bangladesh legal rule packs remain Draft/PendingLegalReview for qualified legal/compliance sign-off and are not legal advice.
- `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md` and its execution plan/report document the 216-case black-box test pass; `web` has four dev-only transitive npm advisories in `@abp/ng.schematics` tooling (no runtime exposure), tracked for a dependency refresh.

## Before you send it

- [x] The repo is public on `main` and all changes are pushed; only the last commit before the deadline is relevant.
- [x] `_bmad/` is committed, `.aidlc/aidlc-rules/` is unedited, and business documents name their BMAD agent.
- [x] No angle-bracket template placeholders remain in `aidlc-docs/`, `README.md` or this file.
- [x] `README.md` explains setup, usage and tests with exact commands.
- [x] Tests pass locally; no `.env`, password, key or token is committed.
- [x] A `.dockerignore` sits beside each Dockerfile and the starter `.gitignore` remains in place.

BMAD agent: Winston
