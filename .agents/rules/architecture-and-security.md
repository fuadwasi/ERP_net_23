---
trigger: always_on
description: >-
  Enforces SOLID, Repository + Unit of Work, modular monolith boundaries,
  server-side tenant isolation, layered authorization, mandatory pure unit tests,
  clean-clone verification and AI-DLC + BMAD gate discipline in ERP_net_23.
---

# Architecture, Security & Delivery Gate Rules

## 1. Delivery & Gate Discipline
- Follow AWS AI-DLC rules in `.aidlc/aidlc-rules/` (never edit those files) and keep `aidlc-docs/aidlc-state.md`, `aidlc-docs/audit.md` and any module state/audit current at every stage and gate. They are append-only; never rewrite core history.
- Do NOT write application code, EF Core migrations, or solution skeletons until the Application Design and Units Generation gates are approved.
- Run one BMAD specialist per fresh chat; hand off upstream artifacts by file path. Use the BMAD stages/prompts in the relevant `*_Full_Execution_Pipeline.md` and update artifacts under `aidlc-docs/` (module work under `aidlc-docs/modules/<module>/` with root state/audit append entries).
- `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 to AMD-05) is binding. After each BMAD document batch (including Workflow Planning `execution-plan.md`) run `agy` print-mode verification, save command/prompt/output evidence and `AGY-xxx`/module issue log under `aidlc-docs/.../reviews/agy/`; no gate is approved with any unresolved valid finding (Blocking/Major fixed and re-verified; Minor fixed or explicitly PO-accepted with rationale; false positives cited; waivers documented); run the mandatory pre-release sweep before Build and Test / Release Readiness gates.
- Do not enable OpenSpec unless the Product Owner explicitly approves it; never let it replace AI-DLC gates or the architect's ERD.
- Avoid the common delivery mistakes in `.agents/rules/delivery-hygiene-and-common-mistakes.md` and skill `erp-delivery-hygiene`: complete docs/no placeholders/`[Answer]:`/`BMAD agent:` lines/Given-When-Then, current audit trail, small typed commits with no AI co-author, strict `.gitignore` and stray-file control, no secrets/course material/tool files, linters and tests before push, clean-clone `make install && make test`, one-command startup with health checks, safe dependencies, short focused methods/tests and no copy-paste/risky code.
- Never commit `.env`/secrets/credentials/test reports; only `.env.example` with placeholders. Never disable linter rules or skip failing tests/coverage floors. Keep Dockerfiles, `docker-compose.yml`, `Makefile`, README setup/usage/test instructions, OpenAPI, migrations/seed data and `SUBMISSION.md` (where required) present and working from a fresh clone.

## 2. Architecture & Persistence Standards
- **Modular Monolith:** Every module exposes an explicit Module Manifest and Extension Contract (permissions, navigation, config, localization, jobs, events, migrations, entitlements). Modules MUST NOT reference another module's `DbContext` or internal types; cross-module communication uses contracts or integration events. Follow the repository's module project pattern (`src/Modules/Erp.*`, ABP module classes, shared `ErpDbContext`, `IErpModelConfiguration`, migration chain, `DbSeeder` manifests/roles/settings).
- **SOLID & Clean Layering:** Domain and Application layers depend only on abstractions; Infrastructure implements them; API depends on Application, never Infrastructure internals.
- **Repository & Unit of Work:** One repository interface per aggregate root in Domain/Application, implemented with EF Core in Infrastructure. Unit of Work owns transaction boundaries at the use-case level. Never inject `DbContext` into controllers, domain entities or application services; never put business logic in repositories or controllers; never create a generic `IRepository<T>` that leaks `IQueryable` or EF types.
- **Bulk Import/Export:** All modules MUST use the shared Core Platform bulk import/export framework (CSV/XLSX templates, streaming validation, dry run, explicit mode, chunked background jobs, idempotency, row/field error reports, expiring authorized downloads, audit).
- **Messages/Events/Jobs:** Use shared core contracts (audit, communication email queue, cache abstraction, PDF/documents, numbering, configuration, clock, idempotency). New modules add additive migrations/constraints/indexes/RLS; never alter unrelated core tables.

## 3. Tenant Isolation, Identity & Layered Authorization
- Never trust a client-supplied tenant ID on its own; resolve and validate tenant context server-side against authenticated `TenantMembership` (or explicitly approved, time-limited, audited support access).
- Every tenant-scoped table has `TenantId` + EF query filter + strict SQL Server RLS filter/block predicates; cross-tenant reads/writes return 404 without revealing existence. Apply isolation to background jobs, reports, exports, caches and seeded/demo data.
- Separate `User` (central identity) from `Employee` (HR record); keep organization assignments/reporting lines effective-dated and never overwrite history.
- Enforce authorization server-side on every API endpoint, background job, report, search query and export using RBAC + resource permissions + 9 data scopes + ABAC + approval limits/SoD/no self-approval. UI-hidden menus and flags are never authorization. Ownership failures return 404 (anti-enumeration); role failures 403; validation 422; conflicts 409.
- Testing/clean-clone requirements never relax security rules; test/demo data endpoints must be disabled by default in production and guarded by permission + environment flag + audit + idempotency.

## 4. Testing & Code Quality Floors
- Every story and business rule requires pure unit tests (`Method_WhenCondition_ExpectOutcome`) using fakes/abstractions — no database, network, file system, SMTP, or real clock. Keep tests short, focused and one case per test.
- Repository, EF global query filter, RLS, migration, transaction, background job and bulk import/export tests MUST run against real SQL Server 2022 (never EF InMemory), including fresh-database and existing-schema upgrade paths.
- Architecture tests MUST enforce dependency direction, module isolation, repository/Unit of Work rules, no direct SMTP/provider SDK usage outside the email adapter, direct `IMemoryCache` confinement to the caching implementation, migration/RLS parity and no hardcoded user-visible strings where feasible.
- Maintain ≥80% API/domain line coverage, ≥65% Angular console coverage, zero compiler warnings and zero lint errors. Print coverage; never disable a linter rule or skip a test to make a check pass.
- Add unit/integration/architecture tests for email queue dispatcher (default 60s configurable interval, locks/no duplicates, retries/dead-letter), localization (Bangla/English resources/fallback/PDF/exports), Bangladesh legal-rule effective dating/minimum enforcement, caching (hit avoids DB call, invalidation, tenant-key isolation, no secrets), and module-specific rules (CRM pricing snapshots, lifecycle/approval hash, expiry boundary, atomic acceptance/concurrency/idempotency, dashboard definitions, PDF hash, demo-data idempotency).
- Run linters/formatters before every push; check dependency vulnerabilities (`dotnet list Erp.slnx package --vulnerable --include-transitive`, `npm audit --audit-level=high`); verify a fresh clone with `make install && make test && make lint` and one-command `docker compose up` before release. If clean-clone fails, fix repository setup/Makefile/README/CI rather than adding undocumented manual steps.
- Review with `bmad-code-review` (or equivalent independent review) and resolve blocking findings before moving on. Avoid overly long/complex methods and duplicated/copy-pasted logic; use shared helpers.
