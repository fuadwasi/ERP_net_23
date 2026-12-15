---
trigger: always_on
description: >-
  Enforces SOLID, Repository + Unit of Work, modular monolith boundaries,
  server-side tenant isolation, layered authorization, mandatory pure unit tests,
  and AI-DLC + BMAD gate discipline in ERP_net_23.
---

# Architecture, Security & Delivery Gate Rules

## 1. Delivery & Gate Discipline
- Follow AWS AI-DLC rules in `.aidlc/aidlc-rules/` (never edit those files) and keep `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` current at every stage.
- Do NOT write application code, EF Core migrations, or solution skeletons until the Application Design and Units Generation gates are approved.
- Run one BMAD specialist per fresh chat; hand off upstream artifacts by file path.
- `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 to AMD-05) is binding. After each BMAD document batch (including Workflow Planning `execution-plan.md`) run `agy` print-mode verification, save command/prompt/output evidence and `AGY-xxx` issue log under `aidlc-docs/reviews/agy/`; no gate is approved with any unresolved valid finding (Blocking/Major fixed and re-verified; Minor fixed or explicitly PO-accepted with rationale; false positives cited; waivers documented); run the mandatory pre-release sweep before Build and Test / Release Readiness gates.

## 2. Architecture & Persistence Standards
- **Modular Monolith:** Every module exposes an explicit Module Manifest and Extension Contract (permissions, navigation, config, localization, jobs, events, migrations, entitlements). Modules MUST NOT reference another module's `DbContext` or internal types; cross-module communication uses contracts or integration events.
- **SOLID & Clean Layering:** Domain and Application layers depend only on abstractions; Infrastructure implements them; API depends on Application, never Infrastructure internals.
- **Repository & Unit of Work:** One repository interface per aggregate root in Domain/Application, implemented with EF Core in Infrastructure. Unit of Work owns transaction boundaries at the use-case level. Never inject `DbContext` into controllers, domain entities, or application services; never put business logic in repositories or controllers; never create a generic `IRepository<T>` that leaks `IQueryable` or EF types.
- **Bulk Import/Export:** All modules MUST use the shared Core Platform bulk import/export framework (CSV/XLSX templates, streaming validation, dry run, explicit mode, chunked background jobs, idempotency, row/field error reports, expiring authorized downloads, audit).

## 3. Tenant Isolation, Identity & Layered Authorization
- Never trust a client-supplied tenant ID on its own; resolve and validate tenant context server-side against authenticated `TenantMembership` (or explicitly approved, time-limited, audited support access).
- Separate `User` (central identity) from `Employee` (HR record), and keep organization assignments and reporting lines effective-dated.
- Enforce authorization server-side on every API endpoint, background job, report, search query, and export using RBAC + resource permissions + 9 data scopes + ABAC + approval limits/SoD/no self-approval.

## 4. Testing & Code Quality Floors
- Every story and business rule requires pure unit tests (`Method_WhenCondition_ExpectOutcome`) using fakes/abstractions—no database, network, file system, SMTP, or real clock.
- Repository, EF global query filter, RLS, migration, transaction, background job, and bulk import/export tests MUST run against real SQL Server 2022 (never EF InMemory).
- Architecture tests MUST enforce dependency direction, module isolation, repository/Unit of Work rules, no direct SMTP/provider SDK usage outside the email adapter, direct `IMemoryCache` confinement to the caching implementation, and no hardcoded user-visible strings where feasible. Maintain ≥80% API/domain line coverage, ≥65% Angular console coverage, zero compiler warnings, and zero lint errors.
- Add unit/integration/architecture tests for email queue dispatcher (default 60s configurable interval, locks/no duplicates, retries/dead-letter), localization (Bangla/English resources/fallback/PDF/exports), Bangladesh legal-rule effective dating/minimum enforcement, and caching (hit avoids DB call, invalidation, tenant-key isolation, no secrets).
