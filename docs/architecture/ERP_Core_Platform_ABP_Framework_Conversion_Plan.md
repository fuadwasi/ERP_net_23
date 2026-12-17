# ERP Core Platform — Phase-by-Phase Plan to Convert to an ABP Framework-Based Application

| Field | Value |
|---|---|
| Date | 2026-12-17 |
| Repository | `ERP_net_23` |
| Source application | ASP.NET Core (.NET 10) minimal APIs + EF Core SQL Server + Angular 22 standalone UI |
| Target framework | **ABP Framework 10.7** (open-source baseline, .NET 10 / EF Core 10 / Angular 22 line) |
| Optional later upgrade | ABP 11 / .NET 11 / Angular 22.1 after the conversion is stable |
| Status | **Planning artifact only — no application code changed by this document** |
| Binding constraints | `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01…AMD-05), `AGENTS.md`, current 278-case black-box suite, existing unit/architecture/API/UI tests |
| Data policy | **Code migration only; no legacy database migration.** The system is not in production and the existing database contains demo data only. The old database will be dropped/decommissioned and the new ABP application will use a clean schema with freshly seeded demo data. |

## Implementation status (2026-12-17)

Implemented in the current codebase as the first incremental ABP slice:

- **ABP 10.7.1 host and modules:** `ErpDomainModule`, `ErpApplicationModule`, `ErpInfrastructureModule`, and `ErpApiModule` use the ABP module graph, Autofac dependency injection, `AbpAspNetCoreMvcModule`, and `AbpAspNetCoreMultiTenancyModule`. The existing `/api/v1` endpoints remain the compatibility facade for the current Angular UI and regression suites.
- **Multi-tenancy bridge:** tenant-owned entities implement ABP `IMultiTenant`; `ErpCurrentTenant` bridges ABP `ICurrentTenant` to the existing claim/header-validated `ITenantContext`; SQL Server RLS and the existing query filters remain defence-in-depth.
- **Permissions and localization:** all existing permission codes are registered as ABP `PermissionDefinition`s; `ErpPermissionChecker` delegates to the existing authorization engine; `ErpResource` provides ABP localization resources in English and Bangla.
- **ABP Angular core, theme shared, basic theme, navigation and proxies:** `@abp/ng.core`, `@abp/ng.theme.shared` and `@abp/ng.theme.basic` 10.7.1 are wired through `provideAbpCore`, `provideAbpThemeShared` and `provideThemeBasicConfig` with the Angular environment configuration. The authenticated console uses a responsive ERP application shell with a persistent left navigation sidebar on desktop and an off-canvas drawer with backdrop on mobile; navigation labels are localized through the ERP i18n service, the Platform entry is restricted to platform administrators, and the top bar hosts the tenant switcher, Bangla/English toggle, refresh and logout controls. ABP `RoutesService` metadata and the header-controls nav item remain registered, while `@abp/ng.theme.basic` is configured for theme compatibility. The backend exposes `/api/abp/application-configuration`, `/api/abp/application-localization`, and `/api/abp/api-definition`; the API definition is built from the live endpoint table and exposes `/api/v1` and migrated `/api/app` controllers/actions, and ABP CLI proxy generation (`ng g @abp/ng.schematics:proxy-add`) produces the generated proxy services under `web/src/app/proxy/api` for every ERP controller (including multipart upload and blob-download metadata). All Angular data screens (dashboard, admin sections, platform console, recovery/invitation pages and header controls) now call the generated proxies through `firstValueFrom`; `ErpAuthInterceptor` supplies the ERP JWT/`Accept-Language` headers and maps HTTP failures to `ApiError`. `ApiService` is retained only for login/logout/tenant session state and root health/metrics calls. Playwright verifies ABP Angular core, theme-shared and basic-theme initialization, migrated navigation, generated-proxy data loading, desktop sidebar labels/active state, mobile drawer navigation without horizontal overflow, and a UI parity matrix covering desktop/tablet/mobile viewports, English/Bangla navigation/headings, accessible control labels and landmarks. Production nginx and the Angular shell emit CSP, HSTS, nosniff, frame-deny, referrer and permissions-policy security headers verified on the live site. The platform administrator console is split into dedicated routed pages (dashboard, tenants/onboarding, plans/entitlements, global configuration, support grants, monitoring, audit, modules) with a responsive left sidebar; platform tenants/plans/audit/modules and tenant users/audit/email-queue tables use server-side `page`/`pageSize` requests and paged response envelopes, with legacy array responses preserved when paging is not requested. Playwright covers platform-admin MFA sign-in, sidebar route navigation on desktop/mobile, paged API envelopes and console-error checks alongside the tenant-admin and bilingual/responsive matrix.
- **ABP Identity/current-user claim bridge and OpenIddict auth adapter:** ABP `AbpClaimTypes` is mapped to the ERP JWT claim names (`sub`, `email`, `display_name`, `tenant_id`, `role`, `session_id`), and `/api/abp/application-configuration` resolves `currentUser`/`currentTenant` through ABP `ICurrentUser`. The OpenIddict server middleware pipeline (`OpenIddict.Server.AspNetCore` 7.7.0, degraded mode) now serves `/.well-known/openid-configuration` and `/connect/token` (password and refresh_token grants) through OpenIddict request extraction, validation, sign-in and response handlers, while custom handlers delegate credential, MFA, refresh rotation/reuse revocation and session behavior to the existing `AuthService` and inject the ERP-issued access/refresh tokens into the OpenIddict response (retaining protocol fields and Angular/API compatibility fields). A JSON request-normalization middleware maps existing JSON token payloads and aliases (`identifier`, `mfaCode`, `tenantId`, `refreshToken`, implicit `grant_type`) onto the OpenIddict form contract. `/connect/revocation` delegates to `AuthService.RevokeByRefreshTokenAsync`; `/connect/userinfo` remains the authenticated minimal ERP endpoint advertised through OpenIddict discovery metadata; two-step MFA, session revocation, recovery and fail-closed test-code behavior remain authoritative. Contract tests cover discovery, password/refresh grants, revocation, MFA challenge/fail-closed test code and recovery. `Erp.Identity.Infrastructure` adds a write-capable ABP Identity projection adapter mapping existing ERP users/roles to ABP `IdentityUser`/`IdentityRole` without duplicate identity storage; updates persist to the existing `Users` table without changing password hashes or MFA state. The same project implements ABP `IIdentityUserRepository` and `IIdentityRoleRepository` over the existing ERP `Users`/`Roles`/membership tables, registers an ERP-compatible `IPasswordHasher<IdentityUser>`, and routes `AuthService` password verification through ABP `UserManager<IdentityUser>` via `IIdentityCredentialVerifier`. It also provides `IOpenIddictTokenStore<ErpOpenIddictToken>` backed by the existing `UserSessions` table and `IOpenIddictApplicationStore<ErpOpenIddictApplication>` for the configured ERP SPA client. The `/api/v1/auth` compatibility routes have been retired; discovery, token, refresh, revocation, userinfo and the ERP session/MFA/recovery/session-management extensions are served under `/connect`, the Angular client and generated auth proxy call `/connect`, and contract tests cover repository mapping, credential verification, MFA, recovery, session revocation, fail-closed test-code behavior and store persistence. The Organization capability has also moved from `/api/v1/org` to `/api/app/org`; its generated Angular proxy and tests use the new ABP-style route while `/api/v1/org` is retired. Configuration (`/api/app/config`), Secrets (`/api/app/secrets`), Workflow (`/api/app/workflow`), Numbering (`/api/app/numbering`), Jobs (`/api/app/jobs`), Authorization (`/api/app/roles`, `/api/app/permissions`, `/api/app/approval-limits`, `/api/app/delegations`, `/api/app/data-access-policies`), Audit (`/api/app/audit`), Modules (`/api/app/modules`), Governance/Retention (`/api/app/retention-policies`, `/api/app/retention/cleanup-documents`), Documents (`/api/app/documents`), Bulk Import/Export (`/api/app/imports`, `/api/app/exports`), Integrations (`/api/app/api-clients`, `/api/app/webhook-subscriptions`, `/api/app/entitlements`, `/api/app/search`, `/api/app/notifications`), Communication (`/api/app/email`, `/api/app/email-queue`, `/api/app/communications`), Localization (`/api/app/localization`), Legal (`/api/app/legal`), Tenancy (`/api/app/tenants`, `/api/app/platform/tenants`, `/api/app/platform/audit`), Users/Invitations (`/api/app/users`, `/api/app/invitations`) and Support Access (`/api/app/support-access`, `/api/app/platform/support-access`) have likewise been migrated to `/api/app` with updated proxies, entitlement gates and tests, retiring their `/api/v1` routes. All non-auth API endpoints are now served under `/api/app`; `/api/v1` remains retired (including auth and organization compatibility routes).
- **ABP module boundary projects and shared contracts:** `src/Erp.Application.Contracts` now holds the shared application contracts (interfaces, repository contracts, error codes, policies, tenant-context bridge, permission/feature catalogs). Fifteen capability module projects under `src/Modules/Erp.*` are referenced by `ErpInfrastructureModule`, and architecture tests enforce project boundaries. Domain entities for Tenancy, Identity, Organization, Communication, Configuration and Operations live in their module projects; all capability application services now live in dedicated `Erp.<Capability>.Application` projects (Tenancy, Identity, Organization, Communication, Operations, Configuration, Authorization, Audit, Workflow, Localization, Legal, Platform) that reference only `Erp.Application.Contracts` and their capability domain project. Infrastructure adapters were extracted into `Erp.Core.Infrastructure`, `Erp.Communication.Infrastructure` (including the ABP email dispatch worker), `Erp.Documents.Infrastructure`, `Erp.Operations.Infrastructure`, `Erp.Localization.Infrastructure`, `Erp.Identity.Infrastructure`, `Erp.Audit.Infrastructure`, `Erp.Tenancy.Infrastructure`, `Erp.Organization.Infrastructure`, `Erp.Configuration.Infrastructure`, `Erp.Workflow.Infrastructure`, `Erp.Legal.Infrastructure` and `Erp.Integrations.Infrastructure`. All 46 EF Core repository implementations now live in their capability infrastructure project's `Persistence` folder and are registered by that module; `Erp.Infrastructure` retains only `ErpDbContext`, `RepositoryBase`, Unit of Work, seeding, composition and shared service registration. Entity-specific EF Core model configuration (indexes, composite keys and row-version tokens) is now contributed by `IErpModelConfiguration` implementations in the capability infrastructure projects, leaving `ErpDbContext` responsible only for generic table mapping, tenant query filters and applying the registered module configurations; the DbMigrator loads the module infrastructure modules so fresh database provisioning receives the complete model. The legacy `Erp.Application` project contains only the ABP compatibility localization catalog, audit contributor bridge and module registration.
- **ABP settings and features adapters:** `ErpSettingDefinitionProvider` + `ErpConfigurationSettingValueProvider` expose the effective-dated ERP configuration engine through ABP `ISettingProvider`; `ErpFeatureDefinitionProvider` + `ErpFeatureValueProvider` expose tenant module entitlements through ABP `IFeatureChecker`. Integration tests cover both catalogs and adapters.
- **ABP audit contributor and diagnostic store adapter:** `ErpAbpAuditLogContributor` enriches ABP `AuditLogInfo` with ERP correlation/IP/tenant/user context and marks the existing hash-chained audit as authoritative; `Erp.Audit.Infrastructure` registers `ErpAbpAuditStore` as a bounded in-memory diagnostic `IAuditingStore` sink that never writes to the `AuditEvents` hash chain. The custom immutable hash chain remains the compliance source of truth, verified by contract tests.
- **ABP background worker adapter:** `ErpEmailDispatchWorker` (`AsyncPeriodicBackgroundWorkerBase`) schedules the existing queue-only email dispatcher through ABP background workers; the SQL lease-safe `EmailDispatcher` remains authoritative for claiming, retries, suppression, dead-lettering, retention and metrics. Integration tests verify the dispatcher is managed by the ABP worker rather than a direct hosted service.
- **EF Core and fresh database:** ABP EF Core SQL Server configuration is registered; a new `Erp.DbMigrator` ABP console application applies EF Core migrations and seeds deterministic demo data. `--recreate` drops the configured demo database first.
- **Deterministic demo seed:** two demo tenants (`DEMO` and `DEMO2`), demo users/memberships/roles, organization units/positions/assignments, configuration sample, workflow, numbering sequence, disabled webhook/job samples, email capture provider, entitlements, localization, legal templates and a fresh audit-chain baseline.
- **Regression evidence:** unit, architecture, API integration, and Angular unit/build checks pass; new tests cover ABP permission/localization resolution, the tenant bridge, and fresh demo seed content.
- **Legacy decommissioning:** the pre-ERP application directory, legacy systemd unit, legacy nginx site, `/opt/erp-core/api.old` and `web.old`, and pre-ERP Acme/ERP backup artifacts were removed from the live server; live SQL Server has no legacy ERP database and the current `AcmeLogistics` database contains only the 61-table ABP/ERP schema with zero legacy-prefixed tables. Legacy fallback configuration keys (`ERPNET_DB_CONNECTION`, `ERPNET_JWT_SIGNING_KEY`, `ERPNET_DATA_PROTECTION_KEY`, `Database:ConnectionString`) were removed from source, `.env.example`, and Compose; current configuration keys are required and covered by an architecture test. Evidence: `docs/architecture/ERP_Core_Platform_Legacy_Decommission_Record.md`.

### Explicit architecture decisions recorded

- **Shared `ErpDbContext` and `DbSet` ownership (2026-12-17):** Keep the single shared `ErpDbContext` and single SQL Server database/schema for the modular monolith; do not split `DbSet` ownership or create per-module DbContexts at this time. All 46 repositories already live in their capability infrastructure modules, and entity-specific EF model configuration is contributed through `IErpModelConfiguration` implementations, so module ownership is enforced at the repository/configuration boundary while the shared context preserves cross-module Unit of Work transactions, SQL Server RLS/session-context handling, the hash-chained audit transaction boundary, single migration history, and fresh `DbMigrator` provisioning. Revisit a physical DbContext/schema split only if a database-per-module or independent schema ownership requirement is introduced.

### Still planned / incremental next steps

- Re-run the full 304-case black-box regression suite against the fresh live ABP database (including the new OpenIddict `/connect/*` auth cases and server-side pagination/UI cases) and record results.
- Remove the remaining session-only `ApiService` usage only if a future UI change removes the last direct session-state calls; all non-auth API consumers already use generated `/api/app` proxies.

---

## 1. Short Answer and Recommendation

### 1.1 What ABP Framework is

ABP Framework is an opinionated, open-source application framework by Volosoft for building modular, maintainable ASP.NET Core applications with Domain-Driven Design, EF Core, multi-tenancy, authorization, audit logging, localization, settings, background jobs, event buses, caching, distributed locking, and pre-built application modules.

Key capabilities relevant to this platform:

- **Modular monolith and microservice foundations** with module dependency management and plug-in modules.
- **Layered/DDD building blocks**: entities/aggregate roots, value objects, repositories, domain services, application services, DTOs, Unit of Work, specifications, and auto-generated API controllers.
- **Multi-tenancy framework features**: `ICurrentTenant`, `IMultiTenant` entities, automatic tenant data filtering, tenant resolvers (header, query string, domain/subdomain, custom resolvers), host-vs-tenant context, and optional separate/hybrid tenant databases.
- **Identity and authentication modules** (open-source basic Identity/Account and OpenIddict integration; some advanced capabilities are commercial Pro).
- **Authorization and permission management** with permission definitions and policy providers; supports custom resource-based authorization and contributors.
- **Audit logging, setting management, feature management, background jobs, distributed caching, localization, BLOB storing, event bus, virtual file system, text templating, and testing infrastructure**.
- **Angular UI packages** that align with ABP versions and provide authentication, permission checks, localization, multi-tenancy headers, service proxies, theming, and module screens.

### 1.2 Licensing reality

ABP has an **open-source framework** and a **commercial Pro** tier:

- The open-source framework is suitable for this conversion.
- The open-source **Tenant Management** module provides basic tenant management, while the more complete **SaaS module**, advanced Identity/Account Pro features, LeptonX commercial theme, some Angular Pro components, and automated separate-tenant-database management are commercial.
- Recommendation: **start on the open-source ABP 10.7 baseline**. Evaluate commercial modules only after a formal license/cost decision and only where they replace real delivery effort without weakening the platform's Bangladesh legal, audit, or isolation requirements.

### 1.3 Can this application use ABP?

**Yes.** ABP is a good architectural fit for a multi-tenant ERP Core Platform, especially because the current application already has module-aligned capabilities (tenants, identity, organizations, authorization, configuration, communication, workflow, audit, documents, localization, legal rules, integrations, bulk import/export, caching, and platform governance).

However, this should be treated as a **controlled platform migration, not a package swap**. The current application has several deliberate, binding behaviours that ABP defaults must not silently replace:

- SQL Server RLS and tenant session context
- Hash-chained immutable audit trail
- Queue-only email with a configurable scheduled dispatcher (AMD-03)
- Tenant-scoped versioned caching (AMD-04)
- Bangladesh legal rule versioning, effective dating, review/sign-off, statutory calendars/templates, and mandatory minimum enforcement (AMD-01)
- Bangla/English localization, Bangla PDF/fonts, `Asia/Dhaka`, `BDT` formatting (AMD-02)
- Custom 9 data scopes, ABAC policies, approval limits, delegations, and SoD
- Two-step MFA login, recovery, session revocation, test-only fail-closed MFA code support, and audit requirements
- Existing `/api/v1` behaviour and 278-case regression baseline

### 1.4 Recommended code migration style

Use a **parallel ABP modular-monolith solution with a temporary API compatibility facade**, not a big-bang rewrite of the application:

1. Keep the current application code and its tests as the behavioural oracle while porting functionality.
2. Generate a new ABP 10.7 modular-monolith solution in a separate project/solution path.
3. Port platform foundations and one vertical capability slice at a time into ABP modules.
4. Keep `/api/v1` compatibility routes/contracts long enough to run the existing Angular UI and black-box suite against the new backend during the transition.
5. Port the Angular UI to the ABP Angular template/proxies after backend slices are stable, or run it behind the compatibility layer and migrate screens incrementally.
6. Provision a clean ABP database, seed fresh demo data, switch over once the full regression and multi-tenant/security suites pass, and then drop/decommission the old database.

**Indicative effort:** 20–28 weeks for a small experienced team, depending on how completely the Angular UI is migrated to ABP Angular conventions and whether Pro modules are purchased. This is an estimate for planning, not a commitment.

### 1.5 Data and database policy (decided)

The existing system is **not in production**, and all current records are disposable demo data. The conversion is therefore **code-only**; the old database is not a migration source.

In scope:

- Port application code, schema design, permissions, localization, legal rules, templates, configuration definitions, tests, and UI flows to the new ABP application.
- Create a clean SQL Server database from the new ABP EF Core migrations / `DbMigrator`.
- Build a deterministic, repeatable demo-data seeder for the new schema.
- After cutover is verified, drop/decommission the old database(s) and remove legacy connection strings and configuration.

Explicitly out of scope:

- Row-by-row or tool-based migration from old `Erp*` tables into new ABP/application tables.
- Preserving old record IDs, timestamps, statuses, queue history, document binaries, legal-version history, audit-chain continuity, or user sessions.
- Legacy data mapping matrices, checksum reconciliation, data dry runs, or a compatibility data-sync bridge.
- Keeping the old database as a long-term rollback source for business data.

The fresh demo seed must still be safe and reproducible: no live SMTP/provider secrets, real TOTP secrets, production credentials, or hardcoded test MFA codes in source or seed scripts. Test MFA code support remains server-environment-only, fail-closed, and disabled by default.

---

## 2. Target ABP Solution Architecture

### 2.1 Recommended solution shape

Use the **ABP layered modular monolith** template (`.NET 10`, SQL Server, OpenIddict auth, Angular UI), with a host/API project, auth server, shared host module, and platform modules.

Proposed logical modules:

| ABP Module | Responsibility | Source code module |
|---|---|---|
| `Erp.Core` | Shared domain primitives, localisation conventions, multi-tenant base types, cache/audit contracts | Common entities, cross-cutting policies |
| `Erp.Tenancy` | Host/tenant context, tenant registry/lifecycle, domains, provisioning, subscriptions/usage | TenantService, Tenant entities, tenant context |
| `Erp.Identity` | Users, memberships, invitations, sessions, MFA, recovery, employee-ID identity | AuthService, AccountService, Identity entities |
| `Erp.Organization` | Org units, positions, effective-dated assignments, reporting | OrganizationService |
| `Erp.Authorization` | Roles, permission assignments, data scopes, ABAC, approval limits, delegations | AuthorizationService |
| `Erp.Configuration` | Definitions, scoped values, versioning, mandatory minimums, secret references | ConfigurationService, SecretService |
| `Erp.Communication` | Queue-only email, provider configs, templates, dispatcher, suppressions, notifications | CommunicationService, EmailDispatcher |
| `Erp.Workflow` | Definitions, simulation, instances, transitions, SoD | AuditService workflow portion |
| `Erp.Audit` | Immutable hash-chained audit, verification, retention policies, exports | AuditService, DataGovernanceService |
| `Erp.Documents` | Document metadata, versioning, legal hold, storage, download | DocumentService, storage adapter |
| `Erp.Localization` | Localization resources/templates, locale chain, Bangla PDF/export helpers | LocalizationService, template renderers |
| `Erp.Legal` | Bangladesh rule sets, versions, sign-offs, calendars, statutory templates, phone rules | LegalService, Legal entities |
| `Erp.Operations` | Number sequences, scheduled jobs, module registry, bulk import/export | NumberSequenceService, JobService, Bulk services |
| `Erp.Integrations` | API clients, webhooks, entitlements, search, notifications | IntegrationService, Entitlement/Search |
| `Erp.Platform` | Platform-admin host APIs, support access, platform audit/monitoring | EndpointsCore platform portions |

Each module should follow ABP conventions:

```text
src/
  Erp.Core/
  Erp.Tenancy/
  Erp.Identity/
  Erp.Organization/
  ...
  modules/
    Erp.Tenancy.Domain/
    Erp.Tenancy.Application/
    Erp.Tenancy.Application.Contracts/
    Erp.Tenancy.EntityFrameworkCore/
    Erp.Tenancy.HttpApi/
    Erp.Tenancy.HttpApi.Client/
  hosts/
    Erp.HttpApi.Host/
    Erp.AuthServer/
    Erp.DbMigrator/
  angular/
    Erp.Angular/
```

Module boundaries must be enforced by .NET project references and architecture tests, not only folder conventions.

### 2.2 What stays custom or becomes an extension

| Concern | Recommended approach |
|---|---|
| Tenant data isolation | Implement `IMultiTenant` on tenant-owned entities **and** keep SQL Server RLS/session context as defence-in-depth; test both filters and RLS. |
| Hash-chained audit | Keep custom audit chain as the authoritative compliance log; integrate ABP audit contributors only as an optional additional sink. Do not let ABP's standard audit log replace immutable hash chaining. |
| Queued email | Keep database queue and dispatcher behaviour; use ABP background worker/job infrastructure only to schedule the dispatcher if desired. Never use inline SMTP sending from application services. |
| Five-level config precedence | Implement as a custom ABP settings/value provider rather than flattening into ABP `ISettingProvider` semantics; preserve effective dating and tenant minimum validation. |
| Bangladesh legal rules | Keep as a first-class custom module and extend ABP domain entities where useful; never fold legal rules into generic settings. |
| Data scopes/ABAC/limits/delegations | Keep custom domain authorizers and integrate them with ABP permission checks/resource-based authorization. |
| MFA | Use ABP Identity/OpenIddict for identity baseline only if it can be responsibly extended for current MFA, recovery, session revocation, two-step UX, and fail-closed test-code policy; otherwise retain custom auth services behind ABP authentication. |
| Secrets | Preserve server-side secret references and protected storage; never move secrets into readable ABP settings. |
| Localization | Use ABP localization resource system for resources, with custom tenant override/template publishing and per-tenant resource isolation (AMD-02); preserve `bn-BD` fallback and versioned templates. |
| Role/permission catalog | Define existing permission codes as ABP `PermissionDefinition`s and map existing roles/assignments; keep custom DataScope/ABAC/approval logic. |

---

## 3. Phase-by-Phase Conversion Plan

Each phase ends with a gate. No phase starts until the previous gate has evidence: build, automated tests, clean-database/demo-seed validation where relevant, and updated ADRs where decisions change. The legacy database is reference-only and is never part of a phase gate.

### Phase 0 — Discovery, Baseline Freeze, and Architecture Decisions (1–2 weeks)

**Goal:** Decide the exact ABP version, licensing tier, solution style, fresh-database strategy, and code migration approach before generating the new solution.

**Tasks:**

1. Freeze the current code baseline:
   - Record current Git commit/tag, configuration inventory, schema inventory for reference only, and the 278-case black-box report. The existing database contains disposable demo data and will not be migrated or backed up as part of this plan.
   - Export module/entity/endpoint maps from the existing `Erp_*` projects.
   - Capture baseline architecture tests, unit/API/UI tests, and performance numbers.
2. Confirm target platform:
   - Default recommendation: **ABP 10.7 on .NET 10 / EF Core 10 / Angular 22** to match the current stack.
   - Decide separately whether/when to move to ABP 11 / .NET 11 after conversion; do not combine both major changes.
3. License decision:
   - Confirm open-source-only baseline versus purchasing ABP Commercial modules (SaaS, Identity Pro, LeptonX, etc.).
   - Record the decision and cost/benefit in an ADR.
4. Multi-tenancy decision:
   - Keep **single shared database first** with `TenantId` + ABP data filters + RLS.
   - Decide whether separate tenant databases are a future option; if required now, address commercial SaaS module/database-per-tenant provisioning explicitly.
5. Auth decision:
   - Evaluate OpenIddict + ABP Identity/Account with custom MFA/2FA versus keeping the existing JWT/MFA services behind an ABP-compatible adapter.
   - Decide API URL compatibility strategy (`/api/v1` facade vs new `/api/app` endpoints).
6. UI strategy:
   - Decide whether to adopt ABP Angular startup template/proxies/themes now or migrate backend first behind the existing Angular UI.
7. Produce ADRs for:
   - ABP version and license
   - Modular monolith vs microservices
   - Authentication/OpenIddict strategy
   - Multi-tenancy data architecture
   - Fresh database and demo-data seeding strategy (no legacy data migration; old database dropped after cutover)
   - Audit chain preservation
   - Email queue/background-worker strategy
   - Angular UI migration approach
8. Run a small proof-of-concept (throwaway demo data only):
   - Generate an ABP 10.7 modular-monolith solution with SQL Server and Angular.
   - Prove clean EF Core database creation/DbMigrator seeding, host/tenant resolution, `IMultiTenant` filtering + SQL RLS, OpenIddict login, a custom permission, localization `bn-BD`/`en`, and one custom endpoint.
   - Measure startup, EF migration/seed, and test ergonomics.

**Deliverables:** ADR set, PoC report, code migration backlog, updated plan, baseline inventory, license decision, fresh-database/seed approach.

**Exit gate:** Product owner and architect approve ADRs, ABP version/license, code migration approach, and no-legacy-data-migration/fresh-seed policy.

---

### Phase 1 — Generate the ABP Solution Skeleton and CI Baseline (1–2 weeks)

**Goal:** Create an empty but buildable/deployable ABP solution matching the target module map.

**Tasks:**

1. Generate the ABP layered modular-monolith solution (10.7 line) with:
   - `HttpApi.Host`, `AuthServer`, `DbMigrator`, shared host module, module projects, and Angular workspace.
2. Configure:
   - SQL Server connection strings, EF Core migrations, `DbMigrator`, seed host/tenant admin.
   - OpenIddict/auth server settings, CORS, reverse-proxy forwarded headers, health checks, Swagger/OpenAPI.
3. Create module skeleton projects and reference rules for all modules in Section 2.1.
4. Add baseline build/test/CI:
   - `dotnet build`, ABP unit/integration test projects, Angular test/build/lint, architecture boundary tests, Docker Compose SQL Server, packaging/deploy scripts.
5. Add common conventions module:
   - Error-code/exception mapping compatible with current response envelopes where needed.
   - Correlation ID propagation and security headers.
   - UTC clock/`Asia/Dhaka` timing abstraction.
   - Audit/caching abstraction placeholders.
6. Do **not** migrate business logic yet; establish a green empty baseline.

**Deliverables:** Empty ABP solution, CI pipeline, documented local runbook, initial migrations.

**Exit gate:** Solution builds, starts, applies EF Core migrations to a clean test database, serves health/readiness, Angular shell builds, and CI is green.

---

### Phase 2 — Shared Platform Foundations and Cross-Cutting Conventions (2 weeks)

**Goal:** Establish the conventions every migrated module will use, so individual modules do not invent conflicting patterns.

**Tasks:**

1. Standardize DDD/application-service conventions:
   - Aggregate roots vs entities, repository boundaries, DTOs, validation, object mapping, Unit of Work, transaction boundaries.
2. Standardize errors and validation:
   - Stable `code`, localized `message`, `details`, `correlationId`.
   - Add `bn-BD`/`en` localization resources for platform error codes.
3. Standardize security middleware:
   - Correlation ID, security headers, rate limiter, request metrics, entitlement/permission hooks.
4. Implement shared caching policy:
   - Tenant-scoped versioned keys through `ICacheService`/ABP cache adapter; no secrets cached; invalidation counters; explicit TTLs.
5. Implement audit abstraction:
   - Application calls audit contract; hash-chained audit module remains authoritative; optional ABP audit contributor bridge.
6. Define background-work conventions:
   - ABP background workers/jobs vs custom dispatcher/queue workers; tenant context handling inside workers.
7. Create test harness patterns:
   - Pure unit tests with fakes; SQL Server integration tests for repositories/RLS/jobs/bulk imports; Playwright UI regression harness.
8. Add architecture tests:
   - No DbContext in API/Application/Domain, no generic repository leaking `IQueryable`, modules only depend on contracts/shared core, no direct SMTP outside infrastructure adapter.

**Deliverables:** Common module, conventions ADR updates, error/localization seed data, architecture tests, test harness templates.

**Exit gate:** A pilot endpoint demonstrates validation/errors/localization/audit/caching/background work using the agreed conventions.

---

### Phase 3 — Multi-Tenancy, Tenant Context, and Data Isolation (2–3 weeks)

**Goal:** Make ABP's multi-tenancy model the primary tenant context while preserving defence-in-depth isolation and existing tenant semantics.

**Tasks:**

1. Enable ABP multi-tenancy and implement tenant resolution:
   - Native ABP `__tenant` header support.
   - Compatibility resolver for existing `X-Tenant-Id` during transition if required.
   - Domain/subdomain resolver for `tenant.erp.example` style hosts.
   - Platform-host vs tenant context rules.
2. Implement/verify:
   - `IMultiTenant` on all tenant-owned entities.
   - `ICurrentTenant`/`CurrentTenant.Change(...)` usage in application services, jobs, dispatchers, and seeders.
   - SQL Server RLS policies plus session context interceptor; do not remove RLS as a second layer.
3. Port tenant registry and lifecycle:
   - Tenant code/name/legal name/status/country/currency/timezone/languages/plan/maxUsers.
   - Provisioning history, domain uniqueness, suspend/reactivate/retire transitions, provisioning, owner invitation, usage counters.
   - Decide whether to use open-source Tenant Management module surfaces and extend them via entity extensions/overrides, or expose custom application services while retaining ABP module entities.
4. Tenant switching and membership:
   - Multi-tenant user memberships, tenant selection, active-session revocation on suspension/retirement.
   - Platform admin host boundary and support-access grants (cross-tenant controlled context).
5. Fresh tenant demo seed:
   - Seed the host and representative demo tenants directly into the new ABP schema; do not import legacy tenant rows.
   - Validate every seeded row has the correct `TenantId` and that seeds are repeatable/idempotent.
6. Security tests:
   - Cross-tenant read/write IDOR tests, RLS bypass attempts, header/query spoofing, suspended/retired tenant checks, support-grant isolation, tenant-specific cache isolation.

**Deliverables:** Tenant/context module, tenant resolvers, RLS + filter tests, clean tenant demo seed, platform/tenant boundary tests.

**Exit gate:** All tenant isolation tests pass on real SQL Server; ABP filters and RLS both verified; platform/tenant context matches existing contract.

---

### Phase 4 — Identity, Authentication, MFA, and Security (2–3 weeks)

**Goal:** Move identity/authentication onto ABP conventions while preserving all account lifecycle, MFA, invitation, session, and security behaviours.

**Tasks:**

1. Choose and implement the identity provider boundary:
   - Preferred: ABP Identity + OpenIddict auth server, extended with custom fields/services.
   - Or temporary adapter: ABP authentication middleware/OpenIddict token validation in front of existing identity services.
2. Preserve account capabilities:
   - Email and Employee-ID login, invitations/resend/accept, preferred language, lockout and lockout recovery, refresh rotation/reuse detection, logout/session revocation, MFA enrollment/verify, recovery codes, recovery request/confirm anti-enumeration.
3. Implement MFA with ABP-compatible two-factor flow:
   - Password first, then second-step MFA challenge in UI.
   - TOTP + recovery codes, security stamp/session invalidation.
   - Keep test-only fixed MFA code feature fail-closed, environment-configuration-only, allowlisted, disabled by default, and audited without logging the code.
4. Decide identity entity extension:
   - Extend ABP `IdentityUser` for EmployeeId/MFA fields where appropriate, or maintain custom identity stores with ABP contracts; do not duplicate user identity between two tables.
5. Permission/token integration:
   - Platform admin flag, tenant membership claims, dynamic claims, token/session validation rules.
6. Security header/rate-limit/API-client auth compatibility.
7. Tests:
   - Unit tests for MFA/test-code/security stamp/lockout; integration tests for login/refresh/recovery/invitations/session revocation; API contract tests for two-step MFA.

**Deliverables:** Auth/Identity module, OpenIddict configuration, MFA/test-code guardrails, fresh demo seed for platform/tenant users, memberships, invitations, and reusable auth test fixtures.

**Exit gate:** All Suite 01 authentication cases and security tests pass against the ABP backend; no plaintext secret or fixed code is logged/stored in source.

---

### Phase 5 — Authorization, Permissions, Roles, Data Scopes, ABAC, Limits, and Delegations (2 weeks)

**Goal:** Combine ABP permission management with the platform's richer authorization model.

**Tasks:**

1. Define all platform permission codes as ABP `PermissionDefinition` groups/children.
2. Map system roles and tenant roles to ABP permission grants while preserving tenant-scoped role definitions.
3. Integrate custom authorization services:
   - 9 data scopes, org-unit subtree restrictions, ABAC conditions, approval limits, delegation windows/audit, SoD, denial audit.
   - Use ABP `IAuthorizationService`/resource-based authorization or custom policy providers that call these domain rules.
4. Platform boundary and MFA enforcement:
   - Platform-admin-only operations, tenant admin MFA, support-grant scoped permissions.
5. Seed default role assignments, approval limits, data policies, sample delegations, and role permissions in the fresh demo data.
6. Tests:
   - Role assign/unassign immediate cache invalidation, all 9 scopes, ABAC 403 + audit, limits, active/future delegations, self-approval, cross-tenant assignment denial, denial audit.

**Deliverables:** Authorization module, permission definitions, fresh demo grants seed, policy providers, authorization tests.

**Exit gate:** All Suite 06 authorization cases and authorization architecture tests pass; no UI-only hiding reliance.

---

### Phase 6 — Configuration, Settings, Secrets, and Entitlements/Features (2 weeks)

**Goal:** Rationalise ABP settings/features with the platform's five-level effective-dated config and commercial entitlement model.

**Tasks:**

1. Implement custom configuration resolution:
   - Platform → Tenant → Branch → Module → User precedence, effective dating, version history, validation pattern, mandatory minimum enforcement.
   - Use ABP `ISettingProvider`/custom value providers only where semantics match; do not flatten away scopes/effective dating.
2. Cache resolved config safely with tenant/branch/module/user versioned keys and invalidation counters.
3. Port secret references:
   - Masked hints/rotation/provider references; resolve actual values only in infrastructure adapters; never in readable settings/tables/logs.
4. Implement feature entitlement policy:
   - Plan feature flags, per-tenant overrides, expiry, limit values, quota (`maxUsers`) enforcement on invitation/bulk import, module enablement/entitlement gate for APIs.
5. Settings UI/API: definitions, values, history, validation errors (localized).
6. Tests:
   - 5-level precedence, platform-scope authorization, tenant admin 403, minimum password resolution, secret masking/rotation, expired/disabled entitlements, quota enforcement.

**Deliverables:** Configuration/secrets module, settings provider integration, feature policy, fresh seed of config definitions/demo values and non-secret secret references.

**Exit gate:** Suites 07 and entitlement/quota tests pass with equal-or-better behaviour.

---

### Phase 7 — Communication and Queue-Only Email Outbox (1–2 weeks)

**Goal:** Preserve AMD-03 mandatory queued email while aligning with ABP background job/email abstractions.

**Tasks:**

1. Keep authoritative email queue tables:
   - Queued/Processing/Sent/Failed/DeadLettered/Cancelled/Suppressed statuses, priority, scheduled time, attempts, lock owner/lease, retry/backoff, idempotency, correlation, retention.
2. Use ABP background worker/job infrastructure only for scheduling/triggering the dispatcher if beneficial; keep multi-instance safe SQL claiming semantics.
3. Preserve provider adapter boundary:
   - Only infrastructure adapter can reference SMTP/provider libraries; capture adapter and deterministic test failure markers remain test-safe.
   - Support real SMTP provider configuration later without changing queue semantics.
4. Seed demo email provider configurations (capture/non-secret), localized templates, and suppressions; the new queue starts empty with no legacy queue history.
5. Preserve admin APIs: inspect, attempts, cancel, retry, suppressions, providers, test email, idempotent enqueue, pagination totalCount.
6. Tests:
   - Queue-only request path, dispatcher cadence/config override, priority, future scheduled, suppression, retry/backoff/dead-letter, manual retry audit, multi-instance exact-once, locale fallback, pagination, provider/secret isolation.

**Deliverables:** Communication module integrated with ABP worker infrastructure, provider adapters, fresh email template/demo seed data, dispatcher health/metrics.

**Exit gate:** Suite 08 and AMD-03 architecture tests pass; no request path sends email directly.

---

### Phase 8 — Localization, Bangladesh Legal Rules, and Statutory Compliance (2–3 weeks)

**Goal:** Move language resources onto ABP localization while preserving Bangladesh legal-domain and Bangla rendering requirements.

**Tasks:**

1. Localization:
   - Seed `bn-BD` and `en` resources; locale resolution: explicit request → user preference → tenant default → `bn-BD`/`en` fallback chain per AMD-02.
   - Preserve tenant resource publishing/versioning/retirement, template locale fallback, remote resource API compatibility if needed.
   - Bangla search normalization, collation, numerals, date/currency formatting, `Asia/Dhaka`/`BDT`.
2. Legal module:
   - Rule sets/versions with jurisdiction, source title, effective dates, parameters, labels, legal review reference/sign-off, status transitions.
   - Statutory calendars/holidays, statutory templates, render/preview, disclaimer/legal metadata, BD phone normalization.
   - Keep mandatory minimum validation fail-closed and tenant policy validation contract.
   - Seed representative legal rule sets, versions, sign-offs, calendars, and templates in the fresh demo data; no legacy legal history is imported.
3. PDF/documents/report rendering:
   - Keep QuestPDF or ABP-supported renderer with Noto Sans Bengali embedded; verify Bangla PDF text/fonts and CSV/XLSX round-trip.
4. Tests:
   - Localization lifecycle/cache/precedence/fallback/completeness, legal approval/effective dating/calendars/templates/phone/minimums, Bangla PDF/export/search.

**Deliverables:** Localization/legal modules, fresh resource/template seed data, PDF renderer integration, Bangla compliance tests.

**Exit gate:** Suites 09 and 10 pass; no hardcoded user-visible strings; legal metadata/versioning behaviour preserved.

---

### Phase 9 — Audit, Governance, Documents, Workflow, Operations, Integrations, and Bulk (2–3 weeks)

**Goal:** Complete remaining platform modules while preserving compliance/security behaviours.

**Tasks:**

1. Audit and governance:
   - Keep hash-chained append-only audit, tamper verification, tenant isolation, correction/append-only semantics, retention policies, legal hold, export request/download token lifecycle/denial audit.
   - Optional ABP audit logging contributor bridge only if it does not pollute/alter chain integrity.
2. Documents:
   - Metadata, versioning, content type/size validation, SHA-256, localized file names, download auth, legal hold, retention cleanup with as-of simulation, storage adapter (ABP BLOB storing optional in infrastructure).
3. Workflow:
   - Definitions/versioning, simulation, multi-step approval, self-approval SoD, reject/resubmit/cancel, approval-limit/delegation integration, transitions/audit.
4. Operations:
   - Branch-aware number sequences with gap policies and void/reuse; scheduled jobs idempotency/cron validation/execute/cancel; background import worker.
5. Integrations:
   - API clients with secret rotation/auth endpoint; webhooks/deliveries; search with limits and type filtering; notifications read/archive; OpenAPI; entitlement gate; platform audit endpoint.
6. Bulk:
   - CSV/XLSX localized templates, dry-run, AllOrNothing/PartialSuccess, quota precheck, org parent resolution in-batch, idempotency, background progress/cancel, error reports.
7. Module registry/manifest:
   - Manifest validation, localization locale requirements, platform module registration/enablement/tenant isolation.
8. Tests: Suites 11–15 regression coverage on real SQL Server.

**Deliverables:** Complete remaining modules, fresh demo seed data for remaining modules (fresh audit chain baseline, sample documents/workflows/numbering/integrations), integration/background-job ADRs, regression test coverage.

**Exit gate:** Suites 11–15 pass; audit chain verification and multi-tenant isolation intact.

---

### Phase 10 — Angular UI Migration to ABP Angular Conventions (3–4 weeks)

**Goal:** Replace or progressively wrap the current Angular standalone admin UI with an ABP Angular application that uses ABP auth, multi-tenancy, permission checks, localization, and service proxies.

**Recommended approach:** Port the backend behind temporary compatibility endpoints first so the current Angular UI continues to work; then migrate the Angular UI slice by slice in parallel.

**Tasks:**

1. Create Angular 22 workspace from ABP 10.7 template:
   - `@abp/ng.core`, Angular basic theme or LeptonX Lite, environment configuration, route/menu providers, proxy generation.
2. Authentication UX:
   - Login first screen (identifier/password), conditional second-step MFA verification screen, recovery, invitation acceptance, session expiry/401 redirect, logout revoking server session, tenant switch.
3. Platform multi-tenancy:
   - `__tenant` header integration via ABP Angular multi-tenancy module; current tenant selector; host vs tenant console boundaries; domain/subdomain support if enabled.
4. Permission-aware navigation/actions:
   - Route guards, `*ngIf` permission checks for actions; API remains authoritative.
5. Migrate screens module by module:
   - 01 Dashboard, 02 Users/Invitations, 03 Organization, 04 Roles/Scopes/Limits/Delegations, 05 Config/Secrets, 06 Email Queue/Templates/Providers, 07 Localization, 08 Legal Rules/Calendars/Templates, 09 Workflows, 10 Documents, 11 Numbering, 12 Jobs, 13 Integrations/API clients/Webhooks, 14 Entitlements/Search/Notifications, 15 Bulk Import/Export, 16 Audit/Governance/Retention, 17 Support Access, 18 Modules, 19 Security/MFA/Sessions, 20 Platform Admin console.
6. Preserve:
   - Bangla/English toggle + persistence via user preference API; `Asia/Dhaka`/`BDT`/Bangla numeral rendering; responsive tablet/mobile; accessibility/focus rings; CSP compatibility; form/error localization.
7. Update generated proxies and API client usage; replace custom interceptor/fetch service with ABP HTTP interceptors where possible.
8. E2E/Playwright migration:
   - Port Suite 00 and key CRUD flows; run old UI regression until replacement is acceptable.
9. Decide final theme/branding:
   - ABP basic theme or LeptonX Lite (open source) unless commercial LeptonX is approved; preserve custom branding and bilingual fonts.

**Deliverables:** ABP Angular app, generated proxies, migrated admin/platform screens, updated Playwright suite, UX parity checklist.

**Exit gate:** UI parity matrix signed off; Suite 00 and critical module UI flows pass in English and Bangla on desktop/tablet/mobile; CSP/strict security headers verified.

---

### Phase 11 — Fresh Database Provisioning, Demo Data Seeding, and Cutover (1–2 weeks)

**Goal:** Provision a clean ABP database, seed deterministic demo data, switch the application to the new ABP codebase, and drop/decommission the old demo database. **No legacy data is migrated.**

**Tasks:**

1. Provision a clean ABP database:
   - Create empty SQL Server database(s) for the new ABP solution; run EF Core migrations / `DbMigrator`; configure RLS policies and tenant session context.
   - Do not import old `Erp*` tables or create legacy compatibility tables in the new schema.
2. Build and run the fresh demo-data seed:
   - Deterministic, repeatable, idempotent seeding for platform host, demo tenants, platform/tenant users, roles/permissions, org units/positions, configuration samples, localization resources, legal rule sets/calendars/templates, email templates/providers in capture mode, number sequences, workflow samples, document samples, entitlements, API clients, and a fresh audit-chain baseline.
   - Seed only demo/test credentials appropriate to the non-production environment; never embed real secrets, TOTP secrets, SMTP credentials, or a fixed test MFA code in seed files or source. Test MFA code support remains server-environment-only and fail-closed.
   - Validate row counts, referential integrity, tenant isolation/RLS, login/MFA, and key module flows against the seeded data.
3. Temporary API compatibility facade (code only):
   - Keep `/api/v1` routes/contract mapping where needed so the not-yet-ported Angular UI and black-box tests can run against the ABP backend during the transition.
   - No legacy session/token carry-over: users sign in fresh against the ABP auth system after cutover.
4. Deployment and cutover:
   - Side-by-side/blue-green host with nginx switch; apply clean EF migrations and seed; run smoke tests; keep the previous code deployment available for rollback if needed.
   - Because the old database is disposable demo data, no legacy data rollback or restore is required; if a new-database rollback is needed, re-provision and re-run the deterministic seed.
5. Full regression against staging/live ABP target:
   - Run the 278-case black-box suite, unit/architecture/API tests, fresh-seed checks, security/RLS tests, and performance smoke.
6. Decommission old database and compatibility code:
   - After cutover verification, drop/decommission old database(s), remove legacy connection strings/environment configuration, and clean up legacy migration/backup artifacts that are no longer needed.
   - Remove temporary `/api/v1` compatibility code only after the UI/API consumers are migrated or the agreed deprecation window ends.

**Deliverables:** Clean-database provisioning/seed runbook, deterministic demo-seed package/scripts, fresh-seed verification evidence, cutover/rollback runbook, updated 278-case results, old database decommission record.

**Exit gate:** New ABP database can be created from zero and seeded repeatably; all regression/security tests pass against the seeded database; old database(s) are dropped/decommissioned and legacy connection strings/configuration are removed; go/no-go approval recorded.

---

### Phase 12 — Hardening, Production Readiness, Documentation, and Handover (1–2 weeks)

**Goal:** Finish operational readiness and retire temporary conversion scaffolding safely.

**Tasks:**

1. Security review:
   - Tenant isolation/RLS/IDOR retest, authorization/ABAC/limits, secrets handling, rate limits, headers/CSP, MFA/two-step/recovery, test MFA code disabled in production, audit of privileged actions.
2. Performance and scalability:
   - Query/index review on ABP tables + custom tables, caching hit/miss/invalidation metrics, background worker concurrency, email dispatcher/multi-instance test, health/readiness.
3. Operations:
   - Docker/systemd/nginx deployment docs, environment variable reference, `DbMigrator` runbook, backup/restore, log/metrics/alerting, rollback.
4. Documentation:
   - Updated architecture/ERD/API docs, module guides, configuration keys, localization contributor guide, ABP customisation notes, operator handover.
5. Cleanup:
   - Remove dead legacy code/config after deprecation window; archive old solution; confirm old demo database(s) are dropped/decommissioned and legacy connection strings removed; remove test-only flags/codes from production environments; ensure licenses/notices are compliant.
6. Final UAT and retrospective.

**Deliverables:** Production readiness checklist, security/performance evidence, runbooks, handover pack, release notes, retrospective.

**Exit gate:** Release readiness approval and production go-live sign-off.

---

## 4. Phase Summary and Gates

| Phase | Focus | Indicative duration | Primary evidence required |
|---|---|---:|---|
| 0 | Discovery, PoC, ADRs, licensing/version decisions | 1–2 weeks | ADRs + PoC report + baseline freeze |
| 1 | Empty ABP solution, module skeleton, CI | 1–2 weeks | Green build + clean migrate + health |
| 2 | Shared conventions, errors, caching/audit/background/testing standards | 2 weeks | Pilot endpoint + architecture tests |
| 3 | Multi-tenancy, tenant context, RLS + ABP filters | 2–3 weeks | Tenant isolation/RLS test suite |
| 4 | Identity, OpenIddict/auth, MFA, sessions, invitations | 2–3 weeks | Suite 01 security/auth regression |
| 5 | Permissions, data scopes, ABAC, limits, delegations | 2 weeks | Suite 06 authorization regression |
| 6 | Config/settings/secrets, entitlements/quota | 2 weeks | Suites 07 + entitlement/quota tests |
| 7 | Queue-only email outbox + dispatcher | 1–2 weeks | Suite 08 + AMD-03 architecture test |
| 8 | Localization + Bangladesh legal/statutory compliance | 2–3 weeks | Suites 09–10 + Bangla PDF/export |
| 9 | Audit/governance/docs/workflow/ops/integrations/bulk | 2–3 weeks | Suites 11–15 regression |
| 10 | ABP Angular UI migration | 3–4 weeks | UI parity + Playwright English/Bangla |
| 11 | Fresh DB provisioning, demo-data seeding, cutover, old DB decommission | 1–2 weeks | Clean provision + seed verification + full 278-case suite + old DB dropped |
| 12 | Hardening, readiness, docs, handover | 1–2 weeks | Security/perf/ops readiness sign-off |

---

## 5. Key Risks and Mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| Big-bang rewrite breaks existing ERP behaviours | High | Parallel solution, temporary compatibility API facade, phase gates, keep current app/tests as behavioral oracle while porting code only. |
| ABP tenant filters mask RLS regressions or vice versa | Critical | Keep SQL RLS + tenant session context as defence-in-depth; run both ABP-filter and RLS-specific tests on every phase. |
| Replacing custom hash-chained audit with standard ABP audit loses compliance | Critical | Keep custom immutable audit chain authoritative; ABP audit contributors optional only. |
| Using inline email/ABP default email sender violates AMD-03 | Critical | Queue-only architecture test; only infrastructure adapter may reference SMTP/provider libraries; preserve dispatcher tests. |
| Flattening five-level config into ABP settings loses effective dating/minimums | High | Custom provider/domain model; ABP settings integration only as adapter, with precedence/history tests. |
| ABP Identity/OpenIddict migration breaks MFA/two-step/test-code/session semantics | High | Decide adapter vs full migration in Phase 0; write contract tests before replacing auth; preserve rate-limit/session revocation. |
| Commercial features creep (SaaS/Identity Pro/LeptonX) without license approval | Medium | Explicit license ADR in Phase 0; start open-source; require cost/benefit approval for Pro. |
| Angular UI migration underestimated | High | Keep existing UI working via compatibility facade; migrate screen slices with parity checklist; run old/new Playwright suites. |
| Fresh demo seed is incomplete/inconsistent or leaks real secrets | High | Deterministic, version-controlled, idempotent seed scripts; seed validation/row-count/RLS tests; no real secrets/TOTP secrets/fixed MFA code in seed; re-provision/reseed from zero for rollback. |
| Old demo database or legacy connection config is accidentally retained | Medium | Cutover checklist explicitly drops/decommissions old database(s), removes legacy connection strings/config, and records decommission evidence. |
| ABP 10 → 11 upgrade bundled into migration | Medium | Pin ABP 10.7/.NET 10/Angular 22 for conversion; evaluate .NET 11/ABP 11 separately after stable release. |
| Test-only MFA bypass leaks to production | High | Fail-closed default disabled, allowlist, server-env only, audit without code, production readiness checklist removes/rotates it. |

---

## 6. Decisions Required Before Phase 1

1. **ABP version baseline:** Confirm ABP **10.7** on .NET 10 / Angular 22 (recommended) vs waiting for/upgrading to ABP 11/.NET 11.
2. **License tier:** Open-source-only vs purchase ABP Commercial (SaaS/Identity Pro/LeptonX/etc.).
3. **Database tenancy:** Single shared SQL Server database with `TenantId` + RLS first (recommended) vs database-per-tenant from day one.
4. **Authentication model:** Full OpenIddict + ABP Identity migration vs temporary custom-auth adapter behind ABP authentication (recommended decision workshop in Phase 0).
5. **API compatibility:** Maintain existing `/api/v1` contracts behind a facade through cutover (recommended) vs breaking clients to ABP `/api/app` conventions.
6. **Angular strategy:** Migrate to ABP Angular 22 template/proxies (recommended eventually) while keeping current UI behind compatibility endpoints until parity.
7. **Commercial theme/UI:** Basic/LeptonX Lite open-source vs LeptonX commercial.
8. **Deployment topology:** Single modular-monolith host + separated auth server vs combined host for test/staging; plan production nginx/TLS/secret handling.
9. **Data reset and seeding (decided):** No legacy database migration; create a clean ABP database, seed deterministic demo data, drop/decommission old database(s) after cutover. Confirm seed scope/demo scenarios and which demo credentials remain test-only.

---

## 7. Definition of Done for the Conversion

- ABP 10.7 modular-monolith solution builds, provisions a clean SQL Server database from EF Core migrations/`DbMigrator`, deploys, and runs behind the production nginx/TLS configuration.
- All business modules are isolated ABP modules with enforced dependency boundaries.
- Multi-tenancy uses `IMultiTenant`/`ICurrentTenant` plus SQL Server RLS; cross-tenant isolation tests pass on real SQL Server.
- Existing authentication, two-step MFA, fail-closed test-code mode, recovery, sessions, invitations, and account lifecycle behaviours are preserved.
- Permissions/roles/data scopes/ABAC/approval limits/delegations are enforced server-side and audited.
- AMD-01 to AMD-05 behaviours remain intact: Bangladesh legal/statutory compliance, Bangla/English localization/PDF/exports, queue-only email dispatcher, tenant-safe caching, and verification evidence.
- Hash-chained audit, documents/legal hold, workflow, numbering, jobs, integrations, entitlements, search, bulk import/export, module registry, and support access regressions pass.
- Angular ABP UI reaches feature parity in English and Bangla, responsive layouts, localized time/currency, accessibility, CSP, and route/auth boundaries.
- Fresh ABP database is provisioned from zero and populated by a deterministic, idempotent demo seed; old demo database(s) are dropped/decommissioned and legacy connection strings/configuration removed; no legacy data-migration artifacts remain.
- Production readiness: secrets never in source/readable config, test MFA code disabled or rotated, demo/test credentials not carried into production, monitoring/health/metrics, backup/restore runbook for the new database, operator handover, and final 278-case regression report.
