# ERP Core Platform — Implemented Features Knowledge Document

| Field | Value |
|---|---|
| Document date | 2026-12-18 |
| Repository | `ERP_net_23` |
| Product | Bangladesh-focused, bilingual (`bn-BD` / `en`), multi-tenant SaaS ERP Core Platform |
| Current baseline | ABP Framework **10.7.1**, .NET 10, EF Core 10, SQL Server 2022 target, Angular 22 standalone, Playwright |
| Live target | `https://erp.radiowavehub.com` |
| Purpose | Single reference of features already implemented in the repository, with source, test, and design references |

> This document describes **implemented behavior** as of 2026-12-18. Requirement context is in [ERP_Core_Platform_Foundation_Knowledge.md](../Requirements/ERP_Core_Platform_Foundation_Knowledge.md), binding amendments are in [ERP_Core_Platform_Requirement_Amendments.md](../Requirements/ERP_Core_Platform_Requirement_Amendments.md), and conversion status is in [ERP_Core_Platform_ABP_Framework_Conversion_Plan.md](./ERP_Core_Platform_ABP_Framework_Conversion_Plan.md).

---

## 1. Solution Architecture and Module Layout

### 1.1 Host and module composition

- **API host:** `src/Erp.Api` — ASP.NET Core minimal API on ABP, Autofac, JWT authentication, OpenIddict server middleware, rate limiting, security headers, observability, and all endpoint mappings.
  - Host startup and middleware order: [`src/Erp.Api/Program.cs`](../../src/Erp.Api/Program.cs)
  - ABP API module registration: [`src/Erp.Api/ErpApiModule.cs`](../../src/Erp.Api/ErpApiModule.cs)
  - Endpoint composition: [`src/Erp.Api/ErpEndpoints.cs`](../../src/Erp.Api/ErpEndpoints.cs)
  - Request/response contracts: [`src/Erp.Api/ApiContracts.cs`](../../src/Erp.Api/ApiContracts.cs)
  - Error handling, metrics, paging, entitlement middleware: [`src/Erp.Api/ApiSupport.cs`](../../src/Erp.Api/ApiSupport.cs)
- **Shared contracts:** `src/Erp.Application.Contracts` — repository/application abstractions, permission/feature catalogs, stable error codes, policies, tenant-context bridge.
  - [`Repositories.cs`](../../src/Erp.Application.Contracts/Repositories.cs), [`Abstractions.cs`](../../src/Erp.Application.Contracts/Abstractions.cs), [`ErpPermissions.cs`](../../src/Erp.Application.Contracts/ErpPermissions.cs), [`ErpFeatures.cs`](../../src/Erp.Application.Contracts/ErpFeatures.cs), [`Errors.cs`](../../src/Erp.Application.Contracts/Errors.cs), [`TenantContext.cs`](../../src/Erp.Application.Contracts/TenantContext.cs)
- **Capability modules:** `src/Modules/Erp.<Capability>` with domain entities, `Erp.<Capability>.Application` services, and `Erp.<Capability>.Infrastructure` repositories/adapters:
  - Tenancy, Identity, Organization, Authorization, Configuration, Communication, Audit, Workflow, Documents, Localization, Legal, Operations, Integrations, Platform, Core.
- **Persistence/seed/migrator:**
  - Shared `ErpDbContext`, tenant filters, RLS session context, model configuration, migrations, deterministic seeder: [`src/Erp.Infrastructure/Persistence/`](../../src/Erp.Infrastructure/Persistence)
  - Clean database/provisioning console app: [`src/Erp.DbMigrator/Program.cs`](../../src/Erp.DbMigrator/Program.cs)
- **Web console:** Angular 22 standalone app under [`web/src/app/`](../../web/src/app) with ABP Angular packages, generated proxies, custom ERP shell, theme system, and bilingual UI.
- **Tests:** [`tests/Erp.UnitTests`](../../tests/Erp.UnitTests), [`tests/Erp.ArchitectureTests`](../../tests/Erp.ArchitectureTests), [`tests/Erp.ApiTests`](../../tests/Erp.ApiTests), [`e2e`](../../e2e), Angular specs under [`web/src/app/*.spec.ts`](../../web/src/app).
- **Architecture decisions and status references:**
  - [ABP Framework Conversion Plan](./ERP_Core_Platform_ABP_Framework_Conversion_Plan.md)
  - [Platform Admin UI Enhancement Plan](./ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md)
  - [Legacy Decommission Record](./ERP_Core_Platform_Legacy_Decommission_Record.md)
  - [ADR-0001 Tenancy/Identity/AuthZ](../../aidlc-docs/inception/application-design/adr/ADR-0001-tenancy-identity-authz.md)
  - [ADR-0002 Persistence/Module/Bulk/Testing](../../aidlc-docs/inception/application-design/adr/ADR-0002-persistence-module-bulk-testing.md)
  - [ADR-0003 Email Queue Dispatcher](../../aidlc-docs/inception/application-design/adr/ADR-0003-email-queue-dispatcher.md)
  - [ADR-0004 Localization/Legal/Caching](../../aidlc-docs/inception/application-design/adr/ADR-0004-localization-legal-caching.md)
  - [ADR-0005 Agy Verification and Module Contract](../../aidlc-docs/inception/application-design/adr/ADR-0005-agy-verification-and-module-contract.md)

### 1.2 ABP integration implemented

| Capability | Implementation | Reference |
|---|---|---|
| ABP modules/DI | ABP module graph with Autofac across host/domain/application/infrastructure | [`src/Erp.Api/ErpApiModule.cs`](../../src/Erp.Api/ErpApiModule.cs), [`src/Erp.Application/ErpApplicationModule.cs`](../../src/Erp.Application/ErpApplicationModule.cs), [`src/Erp.Infrastructure/ErpInfrastructureModule.cs`](../../src/Erp.Infrastructure/ErpInfrastructureModule.cs) |
| Multi-tenancy bridge | `ErpCurrentTenant` bridges ABP `ICurrentTenant` to ERP `ITenantContext`; `IMultiTenant` entities + EF query filters + SQL RLS | [`TenantContext.cs`](../../src/Erp.Application.Contracts/TenantContext.cs), [`ErpDbContext.cs`](../../src/Erp.Infrastructure/Persistence/ErpDbContext.cs), [`TenantSessionContextInterceptor.cs`](../../src/Erp.Infrastructure/Persistence/TenantSessionContextInterceptor.cs) |
| Permission catalog | All ERP permission codes registered as ABP `PermissionDefinition`s; `ErpPermissionChecker` delegates to existing authorization engine | [`ErpPermissions.cs`](../../src/Erp.Application.Contracts/ErpPermissions.cs) |
| Localization resources | ABP `ErpResource` and localization catalog with `bn-BD`/`en` | [`src/Erp.Domain/Localization/ErpResource.cs`](../../src/Erp.Domain/Localization/ErpResource.cs), [`src/Erp.Application/AbpLocalizationCatalog.cs`](../../src/Erp.Application/AbpLocalizationCatalog.cs) |
| Settings/features adapters | `ErpSettingDefinitionProvider`/`ErpConfigurationSettingValueProvider` and `ErpFeatureDefinitionProvider`/`ErpFeatureValueProvider` expose ERP config/entitlements through ABP | [`ConfigurationAndSecretsService.cs`](../../src/Modules/Erp.Configuration.Application/ConfigurationAndSecretsService.cs), [`ErpSettings.cs`](../../src/Modules/Erp.Configuration.Application/ErpSettings.cs), [`ErpFeatures.cs`](../../src/Erp.Application.Contracts/ErpFeatures.cs) |
| Background email worker | `ErpEmailDispatchWorker` (`AsyncPeriodicBackgroundWorkerBase`) schedules existing queue dispatcher | [`ErpEmailDispatchWorker.cs`](../../src/Modules/Erp.Communication.Infrastructure/ErpEmailDispatchWorker.cs) |
| ABP audit bridge | `ErpAbpAuditLogContributor` enriches ABP audit info; `ErpAbpAuditStore` is a bounded non-authoritative diagnostic sink | [`ErpAbpAuditLogContributor.cs`](../../src/Erp.Application/ErpAbpAuditLogContributor.cs), [`ErpAbpAuditStore.cs`](../../src/Modules/Erp.Audit.Infrastructure/ErpAbpAuditStore.cs) |
| ABP Identity bridge | Existing ERP `Users`/`Roles` tables mapped to ABP `IdentityUser`/`IdentityRole`, repositories, password hasher, credential verifier | [`ErpIdentityRepositories.cs`](../../src/Modules/Erp.Identity.Infrastructure/ErpIdentityRepositories.cs), [`ErpIdentityStoreAdapter.cs`](../../src/Modules/Erp.Identity.Infrastructure/ErpIdentityStoreAdapter.cs), [`AuthService.cs`](../../src/Modules/Erp.Identity.Application/AuthService.cs) |
| OpenIddict stores | `IOpenIddictTokenStore` over `UserSessions`; `IOpenIddictApplicationStore` for ERP SPA client | [`OpenIddictStoreAdapters.cs`](../../src/Modules/Erp.Identity.Infrastructure/OpenIddictStoreAdapters.cs) |
| ABP Angular core/theme | `@abp/ng.core`, theme shared/basic, `/api/abp/*` compatibility metadata, ABP `RoutesService`, generated proxies | [`app.config.ts`](../../web/src/app/app.config.ts), [`EndpointsAbp.cs`](../../src/Erp.Api/EndpointsAbp.cs), [`src/app/proxy`](../../web/src/app/proxy) |
| Model configuration split | `IErpModelConfiguration` implementations live in capability infrastructure projects; `DbMigrator` loads all modules | [`ErpModelConfiguration.cs`](../../src/Erp.Infrastructure/Persistence/ErpModelConfiguration.cs), [`src/Modules/*/Persistence/*ModelConfiguration.cs`](../../src/Modules) |

### 1.3 Shared DbContext decision

- The modular monolith keeps one shared `ErpDbContext` and one SQL Server schema. Repositories and EF configurations are owned by capability infrastructure modules, while cross-module transactions, RLS/session context, audit hash-chain writes, one migration history, and `DbMigrator` provisioning remain consistent.
- Decision and rationale: [ERP_Core_Platform_ABP_Framework_Conversion_Plan.md — Explicit architecture decisions recorded](./ERP_Core_Platform_ABP_Framework_Conversion_Plan.md).

---

## 2. Authentication, Identity, MFA, and OpenIddict

### 2.1 OpenIddict server pipeline

- OpenIddict server middleware (`OpenIddict.Server.AspNetCore` 7.7.0, degraded mode) handles discovery and token endpoints:
  - `GET /.well-known/openid-configuration`
  - `/connect/token` password and `refresh_token` grants
  - Token request validation/sign-in/response pipeline delegates credentials, MFA, refresh rotation/reuse revocation, and session state to `AuthService`.
  - Custom ERP JWT access token + refresh token are injected into the OpenIddict response; protocol fields and Angular/API compatibility fields are both returned.
  - JSON token/revocation payload normalization converts existing client payload aliases (`identifier`, `mfaCode`, `tenantId`, `refreshToken`, implicit `grant_type`) to OpenIddict form contract.
- Code: [`src/Erp.Api/OpenIddictServerPipeline.cs`](../../src/Erp.Api/OpenIddictServerPipeline.cs), [`src/Erp.Api/EndpointsOpenIddict.cs`](../../src/Erp.Api/EndpointsOpenIddict.cs), [`src/Erp.Api/Program.cs`](../../src/Erp.Api/Program.cs)
- Issuer/discovery metadata includes `token_endpoint`, `revocation_endpoint`, `userinfo_endpoint`, `jwks_uri`, password/refresh grants, `openid`/`profile`/`email` scopes. Forwarded headers are honored so live metadata uses `https://`.
- Tests: [`OpenIddictContractTests.cs`](../../tests/Erp.ApiTests/OpenIddictContractTests.cs), [`OpenIddictStoreContractTests.cs`](../../tests/Erp.ApiTests/OpenIddictStoreContractTests.cs), architecture guards in [`ArchitectureTests.cs`](../../tests/Erp.ArchitectureTests/ArchitectureTests.cs).

### 2.2 ERP `/connect/*` account endpoints

- `POST /connect/revocation` — revokes session by refresh token (`AuthService.RevokeByRefreshTokenAsync`).
- `GET /connect/userinfo` — authenticated minimal claims (`sub`, `email`, `name`, `tenant_id`, `membership_id`, `platform_admin`).
- `POST /connect/logout` — revokes current session.
- `GET /connect/memberships` — lists user tenant memberships.
- `POST /connect/session/tenant` — selects tenant session and issues tenant-scoped token.
- `POST /connect/mfa/enroll`, `POST /connect/mfa/verify` — TOTP enrollment/verification.
- `POST /connect/recovery/request`, `POST /connect/recovery/confirm` — queued email recovery flow.
- `GET /connect/sessions`, `DELETE /connect/sessions/{id}` — list/revoke active sessions.
- Code: [`src/Erp.Api/EndpointsOpenIddict.cs`](../../src/Erp.Api/EndpointsOpenIddict.cs)
- Auth/session behavior: [`AuthService.cs`](../../src/Modules/Erp.Identity.Application/AuthService.cs), [`AccountService.cs`](../../src/Modules/Erp.Identity.Application/AccountService.cs)
- Tests: [`TenantAuthApiTests.cs`](../../tests/Erp.ApiTests/TenantAuthApiTests.cs), [`CoreSmokeTests.cs`](../../tests/Erp.ApiTests/CoreSmokeTests.cs), [`OpenIddictContractTests.cs`](../../tests/Erp.ApiTests/OpenIddictContractTests.cs)

### 2.3 Identity and account lifecycle

- Users, tenant memberships, invitations, employee-ID identity, password hashing (PBKDF2), account lockout, MFA, recovery, session tracking, preferences, status transitions (suspend/disable/reactivate/terminate), and invitation acceptance.
- Platform/tenant admin protected APIs require MFA; unconfigured test MFA code fails closed; test MFA mode is server-environment-only and disabled by default.
- Code: [`src/Modules/Erp.Identity/Entities/IdentityEntities.cs`](../../src/Modules/Erp.Identity/Entities/IdentityEntities.cs), [`AuthService.cs`](../../src/Modules/Erp.Identity.Application/AuthService.cs), [`AccountService.cs`](../../src/Modules/Erp.Identity.Application/AccountService.cs), [`EndpointsCore.cs`](../../src/Erp.Api/EndpointsCore.cs)
- Tests: [`TenantAuthApiTests.cs`](../../tests/Erp.ApiTests/TenantAuthApiTests.cs), [`OpenIddictContractTests.cs`](../../tests/Erp.ApiTests/OpenIddictContractTests.cs), [`SecurityAndCacheIsolationTests.cs`](../../tests/Erp.ApiTests/SecurityAndCacheIsolationTests.cs)
- MFA test-code policy documentation: [`docs/testing/ERP_Core_Platform_MFA_Test_Code.md`](../testing/ERP_Core_Platform_MFA_Test_Code.md)

### 2.4 Authorization

- RBAC roles/permissions, 9 data scopes, ABAC/data-access policies, approval limits, delegations, separation of duties, resource-level checks, and audit of denials/privileged actions.
- Code: [`AuthorizationService.cs`](../../src/Modules/Erp.Authorization.Application/AuthorizationService.cs), [`Policies.cs`](../../src/Erp.Application.Contracts/Policies.cs), [`EndpointsOrgAuthConfig.cs`](../../src/Erp.Api/EndpointsOrgAuthConfig.cs)
- Tests: [`CoreSmokeTests.cs`](../../tests/Erp.ApiTests/CoreSmokeTests.cs), [`TenantAuthApiTests.cs`](../../tests/Erp.ApiTests/TenantAuthApiTests.cs), [`PolicyTests.cs`](../../tests/Erp.UnitTests/PolicyTests.cs), [`ArchitectureTests.cs`](../../tests/Erp.ArchitectureTests/ArchitectureTests.cs)

---

## 3. Tenancy, Platform Administration, and Plans

### 3.1 Tenant lifecycle

- Tenant registration, unique domain registration, provisioning (owner invitation + plan assignment), suspend/reactivate/retire, usage/limits, legal-document requirements, domain listing, and user counts.
- Code: [`TenantService.cs`](../../src/Modules/Erp.Tenancy.Application/TenantService.cs), [`src/Modules/Erp.Tenancy/Entities/TenancyEntities.cs`](../../src/Modules/Erp.Tenancy/Entities/TenancyEntities.cs), [`EndpointsCore.cs`](../../src/Erp.Api/EndpointsCore.cs)
- API routes under `/api/app`:
  - `POST /api/app/tenants`, `POST /api/app/tenants/{id}/provision`, `POST /api/app/tenants/{id}/domains`
  - `GET /api/app/platform/tenants`, `GET /api/app/platform/tenants/{id}/usage`
  - `GET /api/app/platform/tenants/{id}/users`, `GET /api/app/platform/tenants/{id}/domains`
  - `POST /api/app/tenants/{id}/suspend|reactivate|retire`
  - `GET /api/app/platform/audit`
  - Current-tenant `GET /api/app/tenants/current/usage` and legal-document CRUD.
- Tests: [`TenantAuthApiTests.cs`](../../tests/Erp.ApiTests/TenantAuthApiTests.cs), [`AbpIntegrationTests.cs`](../../tests/Erp.ApiTests/AbpIntegrationTests.cs), [`PlatformAdminEnhancementsTests.cs`](../../tests/Erp.ApiTests/PlatformAdminEnhancementsTests.cs)

### 3.2 Dynamic Plans & Entitlements

- Plans are database-backed (`Plans` table) and seeded with `Standard` and `Enterprise`.
- Platform plan CRUD implemented with **no delete**; activate/deactivate only.
- Deactivated plans cannot provision new tenants (`409 Plan is inactive`); existing tenants keep their assigned plan and `maxUsers` unchanged when a plan is edited or deactivated.
- Platform UI includes create/edit modal and activate/deactivate actions; wide-screen layout.
- Endpoints: `GET/POST /api/app/platform/plans`, `PUT /api/app/platform/plans/{id}`, `POST /api/app/platform/plans/{id}/activate|deactivate`.
- Code: [`TenantService.cs`](../../src/Modules/Erp.Tenancy.Application/TenantService.cs), [`TenancyRepositories.cs`](../../src/Modules/Erp.Tenancy.Infrastructure/Persistence/TenancyRepositories.cs), [`EndpointsCore.cs`](../../src/Erp.Api/EndpointsCore.cs)
- UI: [`platform-plans.component.ts`](../../web/src/app/platform-plans.component.ts), [`tenants.service.ts`](../../web/src/app/proxy/api/tenants.service.ts)
- Tests: [`PlatformAdminEnhancementsTests.cs`](../../tests/Erp.ApiTests/PlatformAdminEnhancementsTests.cs)
- Plan/UI documentation: [Platform Admin UI Enhancement Plan](./ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md)

### 3.3 Platform Admin Console

- Dedicated routed pages under `/platform` with responsive sidebar: dashboard, tenants, plans, configuration, support, monitoring, audit, modules.
- Tenants page: uniform columns, semantic status badges, user count (`current / maxUsers`), action buttons, modal forms for Register tenant / Provision tenant / Add domain, and tenant-users modal with usage/domains/users.
- Global Config: platform configuration table with per-row editing/saving, Save all, modified-row highlighting, and theme selector.
- Modules: global module status and global enable/disable toggle.
- Monitoring: KPI cards + SVG charts for queue depth, sent/failed, API requests, cache hit/miss; raw JSON in collapsible diagnostics.
- Code: [`web/src/app/platform-*.component.ts`](../../web/src/app), [`web/src/app/app.routes.ts`](../../web/src/app/app.routes.ts), [`web/src/app/platform-layout.component.ts`](../../web/src/app/platform-layout.component.ts)
- Theme service/theme presets: [`theme.service.ts`](../../web/src/app/theme.service.ts), [`web/src/styles.css`](../../web/src/styles.css)
- Tests: [`platform-pages.spec.ts`](../../web/src/app/platform-pages.spec.ts), [`e2e/tests/platform-admin.spec.ts`](../../e2e/tests/platform-admin.spec.ts), [`PlatformAdminEnhancementsTests.cs`](../../tests/Erp.ApiTests/PlatformAdminEnhancementsTests.cs)

### 3.4 Support Access

- Time-limited, revocable, audited support grants; request/approve/revoke/assume endpoints and support-token issuance.
- Code: [`SupportAccessService.cs`](../../src/Modules/Erp.Platform.Application/SupportAccessService.cs), [`EndpointsCore.cs`](../../src/Erp.Api/EndpointsCore.cs)
- Tests: [`TenantAuthApiTests.cs`](../../tests/Erp.ApiTests/TenantAuthApiTests.cs), [`PlatformAdminEnhancementsTests.cs`](../../tests/Erp.ApiTests/PlatformAdminEnhancementsTests.cs)

---

## 4. Organization

- Organization units (Branch/BusinessUnit/Department/Team), positions, effective-dated employee assignments/transfers, assignment history, reporting lines, and in-use/deletion validation.
- Code: [`OrganizationService.cs`](../../src/Modules/Erp.Organization.Application/OrganizationService.cs), [`OrganizationEntities.cs`](../../src/Modules/Erp.Organization/Entities/OrganizationEntities.cs), [`EndpointsOrgAuthConfig.cs`](../../src/Erp.Api/EndpointsOrgAuthConfig.cs)
- Routes under `/api/app/org/*`: units, positions, transfers, employee assignment/history, reporting.
- Tests: [`CoreSmokeTests.cs`](../../tests/Erp.ApiTests/CoreSmokeTests.cs), [`AbpIntegrationTests.cs`](../../tests/Erp.ApiTests/AbpIntegrationTests.cs)

---

## 5. Configuration and Secrets

- Five-level scoped configuration (Platform, Tenant, Branch, Module, User) with effective dating, version history, mandatory-minimum enforcement, overridability rules, validation patterns, cache invalidation, and ABP `ISettingProvider`/`IFeatureChecker` adapters.
- Platform configuration values listing API (`GET /api/app/config/platform-values`) and UI table.
- UI theme configuration key `UI:Theme` (Platform scope) and authenticated `GET /api/app/ui/theme`.
- Secret references with protected storage, masking, rotation, never exposed in plaintext config/API/cache/logs.
- Code: [`ConfigurationAndSecretsService.cs`](../../src/Modules/Erp.Configuration.Application/ConfigurationAndSecretsService.cs), [`ConfigurationEntities.cs`](../../src/Modules/Erp.Configuration/Entities/ConfigurationEntities.cs), [`ConfigurationRepositories.cs`](../../src/Modules/Erp.Configuration.Infrastructure/Persistence/ConfigurationRepositories.cs), [`EndpointsOrgAuthConfig.cs`](../../src/Erp.Api/EndpointsOrgAuthConfig.cs), [`ErpSettings.cs`](../../src/Modules/Erp.Configuration.Application/ErpSettings.cs)
- UI: [`platform-configuration.component.ts`](../../web/src/app/platform-configuration.component.ts)
- Tests: [`CoreSmokeTests.cs`](../../tests/Erp.ApiTests/CoreSmokeTests.cs), [`CacheServiceTests.cs`](../../tests/Erp.ApiTests/CacheServiceTests.cs), [`PlatformAdminEnhancementsTests.cs`](../../tests/Erp.ApiTests/PlatformAdminEnhancementsTests.cs)

---

## 6. Communication and Queue-Only Email (AMD-03)

- Every outbound email is persisted to the database queue inside the transaction; no inline SMTP/provider sending from request paths.
- ABP background worker schedules the SQL lease-safe `EmailDispatcher` every **60 seconds by default**, configurable via `Communication:EmailQueue:DispatchIntervalSeconds`.
- Features: priority ordering, retries/backoff, dead-lettering, suppression, attempts history, admin cancel/retry, tenant retention cleanup, provider configuration with secret references, capture transport for tests, template enqueue with locale fallback, metrics, multi-instance lease-safe claiming.
- Code: [`CommunicationService.cs`](../../src/Modules/Erp.Communication.Application/CommunicationService.cs), [`EmailInfrastructure.cs`](../../src/Modules/Erp.Communication.Infrastructure/EmailInfrastructure.cs), [`ErpEmailDispatchWorker.cs`](../../src/Modules/Erp.Communication.Infrastructure/ErpEmailDispatchWorker.cs), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs)
- Configuration template: [`.env.example`](../../.env.example)
- Tests: [`EmailLegalLocalizationApiTests.cs`](../../tests/Erp.ApiTests/EmailLegalLocalizationApiTests.cs), [`AbpIntegrationTests.cs`](../../tests/Erp.ApiTests/AbpIntegrationTests.cs), architecture guard in [`ArchitectureTests.cs`](../../tests/Erp.ArchitectureTests/ArchitectureTests.cs)
- Requirements: AMD-03 in [ERP_Core_Platform_Requirement_Amendments.md](../Requirements/ERP_Core_Platform_Requirement_Amendments.md)

---

## 7. Localization, Bangla/English, and Bangladesh Legal Rules (AMD-01, AMD-02)

### 7.1 Localization

- First-class `bn-BD` and `en` resources/templates with versioning, publish/retire, completeness check, locale resolution precedence (request/user → tenant → English fallback), localized error messages, Bangla Unicode/numerals, Asia/Dhaka/BDT defaults, Bangla PDF rendering with embedded fonts, bilingual Angular UI and language persistence.
- Code: [`LocalizationService.cs`](../../src/Modules/Erp.Localization.Application/LocalizationService.cs), [`QuestPdfRenderer.cs`](../../src/Modules/Erp.Localization.Infrastructure/QuestPdfRenderer.cs), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs), [`i18n.service.ts`](../../web/src/app/i18n.service.ts)
- Tests: [`EmailLegalLocalizationApiTests.cs`](../../tests/Erp.ApiTests/EmailLegalLocalizationApiTests.cs), [`SecurityAndCacheIsolationTests.cs`](../../tests/Erp.ApiTests/SecurityAndCacheIsolationTests.cs), [`i18n.service.spec.ts`](../../web/src/app/i18n.service.spec.ts)
- Requirements: AMD-02 in [ERP_Core_Platform_Requirement_Amendments.md](../Requirements/ERP_Core_Platform_Requirement_Amendments.md)

### 7.2 Bangladesh legal-rule framework

- Versioned, effective-dated legal rule sets/versions, legal review reference required for approval, mandatory-minimum rejection, statutory calendars/holidays, statutory templates and rendering, legal sign-off records, tenant policy validation, disclaimers, and numbering hooks.
- Seeded rule packs remain Draft/PendingLegalReview pending qualified legal/compliance sign-off (not legal advice without review).
- Code: [`LegalService.cs`](../../src/Modules/Erp.Legal.Application/LegalService.cs), [`src/Modules/Erp.Legal/`](../../src/Modules/Erp.Legal), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs)
- Tests: [`EmailLegalLocalizationApiTests.cs`](../../tests/Erp.ApiTests/EmailLegalLocalizationApiTests.cs), [`SecurityAndCacheIsolationTests.cs`](../../tests/Erp.ApiTests/SecurityAndCacheIsolationTests.cs)
- Requirements: AMD-01 in [ERP_Core_Platform_Requirement_Amendments.md](../Requirements/ERP_Core_Platform_Requirement_Amendments.md)

---

## 8. Audit, Data Governance, and Documents

- **Hash-chained audit:** append-only `AuditEvents` chain with previous hash/event hash, tamper verification endpoint, correlation/IP/tenant/user context, privileged action auditing, denial auditing, and non-authoritative ABP diagnostic sink.
  - Code: [`AuditService.cs`](../../src/Modules/Erp.Audit.Application/AuditService.cs), [`ErpAbpAuditStore.cs`](../../src/Modules/Erp.Audit.Infrastructure/ErpAbpAuditStore.cs), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs)
  - Tests: [`EmailLegalLocalizationApiTests.cs`](../../tests/Erp.ApiTests/EmailLegalLocalizationApiTests.cs), [`AbpIntegrationTests.cs`](../../tests/Erp.ApiTests/AbpIntegrationTests.cs)
- **Governance:** retention policies, tenant-owned overrides, retention cleanup with legal-hold protection, single-use expiring export downloads, cross-tenant denial audits.
  - Code: [`DataGovernanceService.cs`](../../src/Modules/Erp.Audit.Application/DataGovernanceService.cs), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs)
  - Tests: [`DocumentsBulkIntegrationsApiTests.cs`](../../tests/Erp.ApiTests/DocumentsBulkIntegrationsApiTests.cs), [`SecurityAndCacheIsolationTests.cs`](../../tests/Erp.ApiTests/SecurityAndCacheIsolationTests.cs)
- **Documents:** upload validation, metadata/SHA-256, versioning, legal hold, safe downloads, deletion rules, local storage adapter.
  - Code: [`src/Modules/Erp.Documents.Infrastructure/`](../../src/Modules/Erp.Documents.Infrastructure), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs)
  - Tests: [`DocumentsBulkIntegrationsApiTests.cs`](../../tests/Erp.ApiTests/DocumentsBulkIntegrationsApiTests.cs)

---

## 9. Workflow, Numbering, Jobs, and Bulk Import/Export

- **Workflow:** definitions, simulation, multi-level approval, self-approval refusal, reject/resubmit/cancel, approval limits, audited transitions.
  - Code: [`WorkflowService.cs`](../../src/Modules/Erp.Workflow.Application/WorkflowService.cs), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs)
  - Tests: [`CoreSmokeTests.cs`](../../tests/Erp.ApiTests/CoreSmokeTests.cs), [`EmailLegalLocalizationApiTests.cs`](../../tests/Erp.ApiTests/EmailLegalLocalizationApiTests.cs)
- **Numbering:** concurrency-safe sequence allocation, branch/financial-year patterns, gap policies (`AllowGaps`/void/gap handling), statutory hooks, allocation history.
  - Code: [`OperationsService.cs`](../../src/Modules/Erp.Operations.Application/OperationsService.cs), [`OperationsRepositories.cs`](../../src/Modules/Erp.Operations.Infrastructure/Persistence/OperationsRepositories.cs)
  - Tests: [`DocumentsBulkIntegrationsApiTests.cs`](../../tests/Erp.ApiTests/DocumentsBulkIntegrationsApiTests.cs)
- **Scheduled jobs:** tenant-aware jobs, cron validation, idempotency keys, execution history, retry/transient failure, cancel.
  - Code: [`OperationsService.cs`](../../src/Modules/Erp.Operations.Application/OperationsService.cs), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs)
  - Tests: [`DocumentsBulkIntegrationsApiTests.cs`](../../tests/Erp.ApiTests/DocumentsBulkIntegrationsApiTests.cs), [`CoverageApiTests.cs`](../../tests/Erp.ApiTests/CoverageApiTests.cs)
- **Bulk import/export:** CSV/XLSX templates, dry-run, `AllOrNothing`/`PartialSuccess`, background processing above threshold, idempotency, cancellation, localized error reports, secure expiring export downloads.
  - Code: [`BulkImportService.cs`](../../src/Modules/Erp.Operations.Application/BulkImportService.cs), [`ImportExportAndQueueServices.cs`](../../src/Modules/Erp.Operations.Infrastructure/ImportExportAndQueueServices.cs)
  - Tests: [`DocumentsBulkIntegrationsApiTests.cs`](../../tests/Erp.ApiTests/DocumentsBulkIntegrationsApiTests.cs), [`CoverageApiTests.cs`](../../tests/Erp.ApiTests/CoverageApiTests.cs)

---

## 10. Integrations, Modules, Notifications, Search

- **API clients:** hashed scoped secrets, secret returned once on create/rotate, credential authentication endpoint with scope checks, rotation audit.
- **Webhooks:** subscriptions, secret references, delivery trigger/history, audit.
- **Entitlements:** tenant feature entitlements, plan source, expiry, enforcement gate middleware and ABP feature adapter.
- **Search & notifications:** Bangla/English search, in-app notifications create/list/read/archive.
- **Module registry:** manifest registration with `bn-BD`/`en` localization and legal-policy hooks, per-tenant enable/disable, global enable/disable, entitlement-aware checks, paged listing.
  - Global toggle API: `POST /api/app/modules/{moduleId}/global-enable|global-disable`; UI in [`platform-modules.component.ts`](../../web/src/app/platform-modules.component.ts)
- Code: [`OperationsService.cs`](../../src/Modules/Erp.Operations.Application/OperationsService.cs), [`ModuleRegistry.cs`](../../src/Modules/Erp.Operations.Application/ModuleRegistry.cs), [`IntegrationRepositories.cs`](../../src/Modules/Erp.Integrations.Infrastructure/Persistence/IntegrationRepositories.cs), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs)
- Tests: [`DocumentsBulkIntegrationsApiTests.cs`](../../tests/Erp.ApiTests/DocumentsBulkIntegrationsApiTests.cs), [`PlatformAdminEnhancementsTests.cs`](../../tests/Erp.ApiTests/PlatformAdminEnhancementsTests.cs)

---

## 11. Caching, Observability, and Security Hardening (AMD-04)

- **Tenant-safe caching:** `ICacheService` over `IMemoryCache` with tenant/platform namespaced versioned keys, TTLs, per-feature toggles, bounded eviction, single-flight, metrics, persisted cache version stamps for multi-instance coherence, secret-like key/value guards; direct `IMemoryCache` confined to implementation.
  - Code: [`SecurityAndCacheServices.cs`](../../src/Modules/Erp.Core.Infrastructure/SecurityAndCacheServices.cs), [`Erp.Infrastructure`](../../src/Erp.Infrastructure)
  - Tests: [`CacheServiceTests.cs`](../../tests/Erp.ApiTests/CacheServiceTests.cs), [`SecurityAndCacheIsolationTests.cs`](../../tests/Erp.ApiTests/SecurityAndCacheIsolationTests.cs)
  - Requirements: AMD-04 in [ERP_Core_Platform_Requirement_Amendments.md](../Requirements/ERP_Core_Platform_Requirement_Amendments.md)
- **Operational endpoints:** `/health`, `/health/ready` (DB + dispatcher heartbeat), `/metrics` (queue/cache/API counters), `/openapi/v1.json`, `/api/abp/*`.
  - Code: [`EndpointsCore.cs`](../../src/Erp.Api/EndpointsCore.cs), [`EndpointsAbp.cs`](../../src/Erp.Api/EndpointsAbp.cs), [`ApiSupport.cs`](../../src/Erp.Api/ApiSupport.cs)
  - Tests: [`CoreSmokeTests.cs`](../../tests/Erp.ApiTests/CoreSmokeTests.cs)
- **Security:** JWT validation, role/permission/data-scope/ABAC checks, tenant header/claim validation, SQL RLS/session context, rate limiting (`429` + `Retry-After`), security headers, correlation IDs, fail-closed MFA test code, no secrets in source.
  - Code: [`Program.cs`](../../src/Erp.Api/Program.cs), [`ApiSupport.cs`](../../src/Erp.Api/ApiSupport.cs), [`TenantSessionContextInterceptor.cs`](../../src/Erp.Infrastructure/Persistence/TenantSessionContextInterceptor.cs), [`EndpointsOrgAuthConfig.cs`](../../src/Erp.Api/EndpointsOrgAuthConfig.cs)
  - Tests: [`SecurityAndCacheIsolationTests.cs`](../../tests/Erp.ApiTests/SecurityAndCacheIsolationTests.cs), [`TenantAuthApiTests.cs`](../../tests/Erp.ApiTests/TenantAuthApiTests.cs), [`AbpArchitectureTests.cs`](../../tests/Erp.ArchitectureTests/AbpArchitectureTests.cs), [`ArchitectureTests.cs`](../../tests/Erp.ArchitectureTests/ArchitectureTests.cs)

---

## 12. Database Provisioning, Migrations, and Demo Seed

- EF Core SQL Server migrations include RLS setup; `Erp.DbMigrator` can apply migrations and seed, with `--recreate` for clean provisioning.
- Deterministic, idempotent seed data: `DEMO` and `DEMO2` tenants, users/memberships/roles, organization units/positions/assignments/reporting, workflow definition, number sequence, disabled webhook/job samples, email capture provider, entitlements, localization resources, legal templates, configuration definitions/values, and audit baseline.
- Code: [`ErpDbContext.cs`](../../src/Erp.Infrastructure/Persistence/ErpDbContext.cs), [`Migrations/`](../../src/Erp.Infrastructure/Persistence/Migrations), [`DbSeeder.cs`](../../src/Erp.Infrastructure/Persistence/DbSeeder.cs), [`DbSeeder.DemoData.cs`](../../src/Erp.Infrastructure/Persistence/DbSeeder.DemoData.cs), [`Erp.DbMigrator`](../../src/Erp.DbMigrator)
- Tests: [`AbpIntegrationTests.cs`](../../tests/Erp.ApiTests/AbpIntegrationTests.cs), [`AbpArchitectureTests.cs`](../../tests/Erp.ArchitectureTests/AbpArchitectureTests.cs)
- Live provisioning/legacy removal evidence: [ERP_Core_Platform_Legacy_Decommission_Record.md](./ERP_Core_Platform_Legacy_Decommission_Record.md)

---

## 13. Angular UI Features

- ABP Angular core/theme initialization; `/api/abp/application-configuration`, `/api/abp/application-localization`, `/api/abp/api-definition`; generated proxies under `web/src/app/proxy`.
- Responsive ERP shell with sidebar/drawer, 20 tenant admin sections, platform admin routed pages, tenant switcher, language toggle, refresh/logout, route guards, 401 handling, two-step MFA login, recovery, invitation acceptance, bilingual labels/formatters.
- Server-side paging for platform tenants/plans/audit/modules and tenant users/audit/email queue, with pager UI; legacy arrays remain when paging omitted.
- Theme system with 6 admin-selectable presets via CSS variables and `ThemeService`.
- Accessibility/parity coverage in Playwright; security headers/CSP verified.
- Code: [`app.routes.ts`](../../web/src/app/app.routes.ts), [`admin-layout.component.ts`](../../web/src/app/admin-layout.component.ts), [`admin-section.component.ts`](../../web/src/app/admin-section.component.ts), [`platform-*.component.ts`](../../web/src/app), [`api.service.ts`](../../web/src/app/api.service.ts), [`erp-auth.interceptor.ts`](../../web/src/app/erp-auth.interceptor.ts), [`i18n.service.ts`](../../web/src/app/i18n.service.ts), [`theme.service.ts`](../../web/src/app/theme.service.ts), [`pager.component.ts`](../../web/src/app/pager.component.ts)
- Tests: [`app.spec.ts`](../../web/src/app/app.spec.ts), [`behavior.spec.ts`](../../web/src/app/behavior.spec.ts), [`platform-pages.spec.ts`](../../web/src/app/platform-pages.spec.ts), [`i18n.service.spec.ts`](../../web/src/app/i18n.service.spec.ts), [`e2e/tests/`](../../e2e/tests)
- UI enhancement record: [ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md](./ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md)

---

## 14. Verification Evidence and Test Coverage

Latest local verification (2026-12-17/18, real SQL Server for API/E2E):

| Suite | Result | Reference |
|---|---:|---|
| `tests/Erp.ApiTests` | **122/122 passed** | [`tests/Erp.ApiTests`](../../tests/Erp.ApiTests) |
| `tests/Erp.UnitTests` | **25/25 passed** | [`tests/Erp.UnitTests`](../../tests/Erp.UnitTests) |
| `tests/Erp.ArchitectureTests` | **26/26 passed** | [`tests/Erp.ArchitectureTests`](../../tests/Erp.ArchitectureTests) |
| Angular Vitest | **24/24 passed** | [`web/src/app/*.spec.ts`](../../web/src/app) |
| Playwright E2E | **15/15 passed** | [`e2e/tests`](../../e2e/tests) |
| Angular production build | succeeded | `npm run build` in `web/` |

Architecture guards cover module boundaries, no direct DB in API/application, queue-only email adapter restriction, cache implementation confinement, ABP/OpenIddict delegation, migrated route retirement, and required configuration key discipline. See [`ArchitectureTests.cs`](../../tests/Erp.ArchitectureTests/ArchitectureTests.cs) and [`AbpArchitectureTests.cs`](../../tests/Erp.ArchitectureTests/AbpArchitectureTests.cs).

Black-box history: the 278-case suite results and remediation context are recorded in [`ERP_Core_Platform_BlackBox_Feature_Test_Report.md`](../testing/ERP_Core_Platform_BlackBox_Feature_Test_Report.md). The expanded 304-case plan is in [`ERP_Core_Platform_BlackBox_Feature_Test_Plan.md`](../testing/ERP_Core_Platform_BlackBox_Feature_Test_Plan.md) (rerun against the latest fresh deployment remains a follow-up item).

---

## 15. Known Limits and Follow-Up Items

- Full 304-case black-box suite rerun against the fresh live database is still pending.
- Production must bind an external secret manager (`ISecretStore`) and a real SMTP/email provider adapter (`IEmailProviderAdapter`); current in-memory secret store and capture transport are reference implementations.
- Seeded Bangladesh legal rule packs remain Draft/PendingLegalReview pending qualified legal/compliance sign-off (not legal advice without review).
- Shared `ErpDbContext` remains intentionally unified per the recorded architecture decision; physical split is only needed if database-per-module/schema ownership becomes a requirement.
- Test MFA fixed-code mode is environment-only, disabled by default, fail-closed, and must be removed/disabled in production.

---

## 16. Reference Index

### Requirements and design
- [AGENTS.md](../../AGENTS.md) — repository conventions and policy rules
- [README.md](../../README.md) — setup, run, test, configuration overview
- [ERP_Core_Platform_Foundation_Knowledge.md](../Requirements/ERP_Core_Platform_Foundation_Knowledge.md)
- [ERP_Core_Platform_Requirement_Amendments.md](../Requirements/ERP_Core_Platform_Requirement_Amendments.md) (AMD-01..AMD-05, D-27..D-31)
- [ERP_Core_Platform_Work_Plan.md](../ERP_Core_Platform_Work_Plan.md)
- [ERP_Core_Platform_Full_Execution_Pipeline.md](../ERP_Core_Platform_Full_Execution_Pipeline.md)
- [ERP_Core_Platform_ABP_Framework_Conversion_Plan.md](./ERP_Core_Platform_ABP_Framework_Conversion_Plan.md)
- [ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md](./ERP_Core_Platform_Platform_Admin_UI_Enhancement_Plan.md)
- [ERP_Core_Platform_Legacy_Decommission_Record.md](./ERP_Core_Platform_Legacy_Decommission_Record.md)
- [OpenAPI contract](../api/openapi.yaml)
- [AI-DLC state and audit](../../aidlc-docs/aidlc-state.md), [`aidlc-docs/audit.md`](../../aidlc-docs/audit.md)

### Key source entry points
- API host and endpoints: [`Program.cs`](../../src/Erp.Api/Program.cs), [`ErpEndpoints.cs`](../../src/Erp.Api/ErpEndpoints.cs), [`EndpointsCore.cs`](../../src/Erp.Api/EndpointsCore.cs), [`EndpointsOrgAuthConfig.cs`](../../src/Erp.Api/EndpointsOrgAuthConfig.cs), [`EndpointsOps.cs`](../../src/Erp.Api/EndpointsOps.cs), [`EndpointsOpenIddict.cs`](../../src/Erp.Api/EndpointsOpenIddict.cs), [`OpenIddictServerPipeline.cs`](../../src/Erp.Api/OpenIddictServerPipeline.cs), [`EndpointsAbp.cs`](../../src/Erp.Api/EndpointsAbp.cs)
- Domain/infrastructure modules: [`src/Modules`](../../src/Modules), [`src/Erp.Infrastructure`](../../src/Erp.Infrastructure), [`src/Erp.Application.Contracts`](../../src/Erp.Application.Contracts)
- Web console: [`web/src/app`](../../web/src/app), [`web/src/styles.css`](../../web/src/styles.css)
- Tests: [`tests`](../../tests), [`e2e/tests`](../../e2e/tests)

---

## 17. CRM Quotations & Deal Management (`crm.quotations`) - 2026-12-19

- Tenant-scoped ERP module (`module:crm.quotations`) with 14 CRM tables (`CrmCustomers`, `CrmProducts`, `CrmPriceLists`, `CrmPriceListItems`, `CrmSalespeople`, `CrmDeals`, `CrmQuotations`, `CrmQuotationLines`, `CrmQuotationApprovals`, `CrmQuotationEvidence`, `CrmQuotationPdfs`, `CrmIdempotencyKeys`, `CrmNoticeLogs`, `CrmSettings`), EF global filters and SQL Server RLS FILTER/BLOCK predicates (28 predicates), additive migration `20261218204043_CrmQuotationsModule`, audit resource index and `WonQuotationId` FK.
- Reference/admin CRUD APIs and settings (`/api/app/crm/admin/*`), 22 CRM permissions, roles `CrmSalesperson`/`CrmSalesDirector`/`CrmAdmin`; Salesperson own-data scope, Director all-tenant, CrmAdmin reference/settings without deal permissions; permission/ownership failures 403/404.
- Deals Open/Won/Lost with server-computed deal numbers; versioned quotations with server totals, immutable snapshots/content hash, Draft line quantity edit, refresh-prices preview/apply differences, removed-product warnings; strict approval above BDT 100,000 bound to content hash with SoD/self-approval refusal/invalidation/rejection/resubmission; 15 x 24h validity with synchronous expiry checks and idempotent hosted expiry sweep/notices deduplicated in `CrmNoticeLogs`.
- Atomic acceptance and Lost under deal row `UPDLOCK/ROWLOCK`: Won via acceptance only, evidence validation including cross-tenant document denial, cancellation of other Draft/Sent versions (`AcceptedOtherVersion`), Lost reason/finality, 30-day scoped idempotency reservation/replay with concurrent same-key serialization, concurrency-safe deal numbers.
- Director dashboard: Asia/Dhaka calendar months, exact Acme December 2026 verification (`7` Won, `BDT 420,000`, `7 of 18` accepted/sent), drill metrics, pipeline, lost reasons, needs reassignment.
- PDF snapshots with embedded Noto Sans Bengali, DRAFT watermark, hash headers, status/locale/terms/party-aware regeneration; queued-only email via `ICommunicationService` plus in-app notifications (`CrmApprovalRequested`, `CrmApprovalDecided`, `CrmDealWon`, `CrmExpirySoon`), localized decision labels and Dhaka expiry dates.
- Safe `CrmMetadata` cache via `ICacheService`, invalidated on CRM reference/settings writes, demo seed and `crm-*` bulk imports; no deal/quotation/secret caching.
- Guarded idempotent synthetic demo/bulk seeding (`AcmeScenario`, `BulkVolume`), `Erp.DbMigrator --crm-demo-seed`, CRM CSV/XLSX import handlers; modular Angular CRM workspace (`web/src/app/crm/`) with nested left sidebar CRM submenu, focused pages for Deals, Quotations, Quotation Workspace, Deal Overview, Audit Trail, Approvals, Dashboard, Reference Overview, Customers, Products, Price Lists, Salespeople, Import & Demo Data and CRM Settings; customer CRUD modal popup with Active/Inactive status toggle and active-only deal customer/owner pickers; routes/guard, bilingual en/bn-BD i18n, responsive professional workspace styling and Playwright flows.
- Verification: Unit 37/37, Architecture 30/30, API real SQL Server 149/149, Angular 43/43 + build (CRM coverage 92.1% lines), CRM Playwright 3/3, fresh-DB E2E 18/18, independent review PASS, live test-server deployment/seeding/black-box pass, and 216-case black-box execution report (`aidlc-docs/modules/crm/operations/blackbox-test-execution-report.md`; execution plan `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Execution_Plan.md`).
- Known follow-ups: dashboard tenant dataset loads in memory before projection optimization; first concurrent PDF generation retries unique race; whole legacy Angular console coverage remains below 65% despite CRM module 73.2% lines; `web` dev-only `@abp/ng.schematics` transitive npm advisories accepted pending refresh; test-server memory pressure slowed DEMO2 heavy calls during acceptance.
