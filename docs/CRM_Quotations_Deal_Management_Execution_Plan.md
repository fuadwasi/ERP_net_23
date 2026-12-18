# CRM Quotations & Deal Management - Full Execution Plan (v1.1)

**Status:** DRAFT v1.1 - READY FOR PRODUCT OWNER REVIEW; no CRM design, application code, or migration starts until this plan is approved
**Date:** 2026-12-18
**Branch:** `feature/crm-quotations-module` (created from updated `main` at `91d4b9c`)
**Governing specification:** `docs/CRM_Quotations_Deal_Management_Complete.md` (Revision 0.2 governs; Appendix Z is traceability only)
**Companion delivery runbook:** `docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md` (phase-by-phase BMAD/AI-DLC prompts, commands, gates, `agy` verification, test-server/deploy/bulk-data runbook and common-mistake guardrails)
**Delivery method:** AWS AI-DLC v1.0.0 rules (unchanged) + BMAD specialists + `bmad-review` + mandatory `agy` verification + real SQL Server/API/UI tests + controlled test-server deployment + bulk dummy data seeding
**Current main status:** `main` synced to `origin/main` at `91d4b9c`; all completed ERP core/tenant work (including multi-tenant switcher and Bangla localization fixes) is merged and pushed. The CRM specification and this execution plan are committed there; CRM implementation work will happen on `feature/crm-quotations-module`. No CRM application code, migration, or schema has been created yet.
**Confirmed architecture decision:** D-CRM-01 is confirmed by the Product Owner's instruction on 2026-12-18: add CRM as a **tenant-scoped module of `ERP_net_23`** (`crm.quotations`). The specification's D-01/OQ-02 standalone assumption is superseded.

### Reviewer quick guide

- **Review first:** Section 4 (remaining decisions), Section 5 (ERP module architecture), Section 9 (bulk dummy data), Section 10 (test-server deploy/test runbook), Section 13 (approval checklist).
- **Already confirmed:** CRM is a tenant-scoped ERP module (D-CRM-01), not the standalone single-company option.
- **Needs your confirmation before P1:** acceptance actor/channels (D-CRM-02), validity semantics, separation-of-duties setting, other defaults, bulk-data profile/placement, and test-server target/accounts.
- **No implementation before gates:** Requirements -> Stories -> Workflow Planning -> Application Design -> Units Generation, each with `bmad-review` + `agy` closure and Product Owner gate approval.

---

## 1. Executive Summary

This plan delivers the CRM Quotations & Deal Management module end to end as a tenant-scoped ERP module:

1. Convert the supplied CRM specification into AI-DLC/BMAD requirement, story, design, unit and test artifacts with recorded gates and `agy` evidence.
2. Implement the module as a tenant-scoped ERP module (`crm.quotations`) integrated with the existing platform's identity, RBAC/ABAC, localization, audit, queued email, PDF, documents, numbering, configuration, caching, module registry/entitlements and bulk-import foundations (D-CRM-01 confirmed).
3. Implement all 73 mandatory functional requirements, 22 business rules, 16 non-functional requirements, 25 edge cases and 88 acceptance tests (`AT-*`) — plus the 26 recommended functional requirements unless explicitly deferred by the Product Owner.
4. Verify locally with pure unit tests, architecture tests, real SQL Server API/integration tests, Angular tests/build and Playwright E2E.
5. Deploy to the existing test server (`demo.erp.radiowavehub.com` / `demo1.erp.radiowavehub.com` / `erp.radiowavehub.com`), apply additive CRM migrations/seed, insert deterministic Acme scenario data in DEMO plus bulk dummy data in DEMO2 through a guarded idempotent seeding mechanism, and execute a live black-box test plan/report.
6. Merge the completed feature branch back to `main` only after test-server verification and Product Owner approval.

The specification's original D-01 standalone assumption is replaced by the confirmed ERP multi-tenant module architecture. The acceptance/evidence decision (D-02) and the other defaults in Section 4 remain for Product Owner confirmation during plan review; they do not block writing this plan, but must be resolved before Requirements sign-off.

---

## 2. Scope Baseline

### 2.1 Governing input

- Source: `docs/CRM_Quotations_Deal_Management_Complete.md`
- Revision 0.2 is authoritative; where Revision 1.0 differs, 0.2 wins.
- Currency `BDT` (`decimal(18,2)`), UTC storage, `Asia/Dhaka` business dates/months and display, Bangla (`bn-BD`) + English (`en`) first-class UI/messages/PDFs/templates.

### 2.2 Requirement counts to trace

| Area | Count | Notes |
|---|---:|---|
| Functional requirements in governing section 8 | 99 (73 MANDATORY + 26 RECOMMENDED) | `DEAL` 11, `QUO` 15, `LIFE` 12, `APP` 10, `EXP` 9, `ACC` 10, `REJ` 6, `FIND` 6, `DASH` 8, `PDF` 4, `NOT` 2, `AUD` 6 |
| Business rules | 22 (`BR-01`..`BR-22`) | Server/domain + DB constraints |
| Non-functional requirements | 16 (`NFR-01`..`NFR-16`) | Security, reliability, performance, localization, logging, accessibility |
| Acceptance tests | 88 (`AT-*`) | `DEAL` 11, `QUO` 14, `LIFE` 8, `APP` 12, `EXP` 8, `ACC` 12, `LOST` 4, `SEC` 7, `AUD` 3, `DASH` 6, `PDF` 3 |
| Edge cases | 25 (`E-01`..`E-25`) | Includes concurrency, stale approvals, expiry boundary, Dhaka month boundary, manual-Won attempts |
| Decisions / settings | D-01..D-11, OQ-01..OQ-11, 9 settings | Settings audited; changes never rewrite sent quotation history. Spec D-01 is superseded by confirmed D-CRM-01 ERP multi-tenant module |

### 2.3 Explicitly out of scope (must stay absent)

Invoices, payments, delivery, stock, discounts, taxes, per-line price overrides, multi-currency, customer self-service portal (D-02), payroll, lead generation, marketing, customer service, reopening Lost deals in v1, intermediate deal stages unless OQ-09 changes.

---

## 3. Current Repository Baseline and Branch Hygiene

- `main` is up to date with `origin/main` at `91d4b9c` (`fix: multi-tenant switcher memberships and full Bangla DOM localization`), which includes all completed ERP core/tenant work plus the CRM specification and this execution-plan draft.
- The new CRM implementation branch is `feature/crm-quotations-module`, created from `main` at `91d4b9c`. All CRM implementation commits happen on this branch; `main` is not changed again until the module release gate.
- The existing unrelated modification to `docs/testing/ERP_Core_Platform_BlackBox_Feature_Test_Plan.md` is left untouched and uncommitted.
- AI-DLC rules in `.aidlc/aidlc-rules/` are never edited.
- Existing `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` remain append-only for core history; new module artifacts will live under `aidlc-docs/modules/crm/` and CRM gate/audit entries will be appended to the root audit/state at each approved gate.
- No CRM application code, EF migration, solution/project skeleton or schema changes are allowed until Application Design and Units Generation gates are approved.

### 3.1 Verified local baseline (before CRM work)

| Check | Result |
|---|---|
| API integration tests (`Erp.ApiTests`, real SQL Server `ErpNet_Test`) | **134/134 passed** |
| Unit tests | **25/25 passed** |
| Architecture tests | **26/26 passed** |
| Angular Vitest | **25/25 passed** |
| Angular production build | **Succeeded** (`main-VFABAO75.js` at last live deployment) |
| Latest live deployment backup | `/opt/erp-backups/abp-full-20261218223831` |
| Live `/health/ready` | 200 `ready` on Platform, DEMO and DEMO2; `lastError=null` |

### 3.2 Existing implementation anchors to follow for the CRM module

| Concern | Existing repository anchor |
|---|---|
| Module project pattern (domain/application/infrastructure ABP modules) | `src/Modules/Erp.Legal/`, `Erp.Legal.Application/`, `Erp.Legal.Infrastructure/` (also `Erp.Organization`, `Erp.Authorization`) |
| Shared EF model registration | `src/Erp.Infrastructure/Persistence/ErpDbContext.cs`, `IErpModelConfiguration`, e.g. `src/Modules/Erp.Legal.Infrastructure/Persistence/LegalModelConfiguration.cs`; migrations in `src/Erp.Infrastructure/Persistence/Migrations/` |
| ABP/DI module wiring | `src/Erp.Infrastructure/ErpInfrastructureModule.cs`, `src/Erp.Api/ErpApiModule.cs`, module-specific `*Module.cs` and `Erp.*.csproj` |
| API composition | `src/Erp.Api/ErpEndpoints.cs`, `EndpointsCore.cs`, `EndpointsOrgAuthConfig.cs`, `EndpointsOps.cs`, `EndpointsPlatformAdmin.cs`; `ApiSupport.cs` (tenant context/permission middleware), `ApiDefinitionBuilder.cs` |
| Permissions, errors and contracts | `src/Erp.Application.Contracts/ErpPermissions.cs`, `Errors.cs`, `Abstractions.cs`, `Repositories.cs` |
| Audit / localization / email / PDF / numbering / caching / bulk | `Erp.Audit.*`, `Erp.Localization.*`, `Erp.Communication.*`, `Erp.Documents.*`, `Erp.Operations.*`, `ICacheService`, `IBulkImportFramework` |
| Seeding and module manifests | `src/Erp.Infrastructure/Persistence/DbSeeder*.cs`, `ModuleManifest`/`ModuleRegistration`, `TenantModuleEnablement`, `FeatureEntitlements` |
| Angular routes/navigation | `web/src/app/app.routes.ts`, `erp-route.provider.ts`, `admin-section.component.ts`, `admin-layout.component.ts`, `i18n.service.ts`, `api.service.ts` |
| Tests | `tests/Erp.UnitTests/`, `tests/Erp.ArchitectureTests/`, `tests/Erp.ApiTests/` (real SQL Server fixture), Angular `*.spec.ts`, `e2e/tests/` |
| Build/CI/quality gates | `Erp.slnx`, `Makefile`, `.github/workflows/ci.yml`, `coverlet.runsettings` |

---

## 4. Decisions Requiring Product Owner Confirmation

### 4.1 Proposed defaults / recommendation

| Decision | Status / proposed default for this ERP build | Why / effect if changed |
|---|---|---|
| **D-CRM-01 / D-01 / OQ-02: deployment model** | **CONFIRMED by user directive 2026-12-18: ERP multi-tenant module `crm.quotations`** inside `ERP_net_23`, tenant-scoped (`TenantId` on all CRM tables), reusing ERP identity, roles/ABAC, localization, audit, queued email, documents/PDF, numbering, caching and module registry. Reference masters (customers/products/price lists/salesperson profiles) are owned by CRM because ERP has no customer/product/price-list master yet; salesperson links to existing `User`/`TenantMembership`. | Confirmed: the module is added as a module of this ERP system and deployed to the existing test server. The specification's original standalone single-company assumption (spec D-01/OQ-02) is superseded; no further decision needed. |
| **D-CRM-02 / D-02 / OQ-01: acceptance actor/evidence** | **To confirm:** Salesperson (own) or Sales Director (any tenant deal) records acceptance with evidence type + evidence reference; optional uploaded signed copy via core Documents; channels: `SignedCopy`, `Email`, `PhoneNote`, `Other`. Customer self-service deferred. | If acceptance is Director-only or evidence type list differs, permission matrix/tests/API change. |
| **OQ-03 / D-03: 15-day validity** | `ValidUntil = SentAt + 15 × 24 hours` (UTC instant); acceptance checks `now >= ValidUntil` synchronously and refuses `QUOTATION_EXPIRED`; expiry job is idempotent safety net, never the correctness source. | Calendar-day semantics would change boundary tests `AT-EXP-01..08`. |
| **OQ-04: Director scope** | Sales Director sees all deals in the same tenant; Salesperson sees only own deals; generic Admin/tenant owner does not automatically see deals unless assigned a CRM sales role. Cross-tenant always 404. | Regional restriction would add data-scope filtering to all CRM queries/dashboard. |
| **OQ-05 / D-05: quantity** | Positive integer only (`>= 1`), decimals rejected with `LINE_QUANTITY_INVALID`. | Fractional quantity/serial units would change schema/validation. |
| **OQ-06: PDF terms text** | Configurable setting `Crm:Quotation:PdfTermsText` (default empty/placeholder until supplied); shown on PDF when set. | Provide final legal/terms text before build if required. |
| **OQ-07 / D-07: separation of duties** | Director cannot approve own quotation. Optional setting `Crm:Approval:AllowSelfApprovalForSoleDirector` default `false`; if enabled, requires explicit reason/audit. `AT-APP-10` stays mandatory. | If single-Director workflow must allow self-approval by default, confirm before Requirements gate. |
| **OQ-08: discard Drafts** | Salesperson may discard own Draft; Director may discard any Draft in tenant; discard is Cancelled/DiscardedDraft, never hard-delete. | Admin-only discard would change permission tests. |
| **OQ-09: deal stages** | Only `Open`, `Won`, `Lost` in v1; no intermediate stages. | Additional stages require state machine and UI changes. |
| **OQ-10: currency** | BDT only in v1; stored numeric amounts; display `৳` with lakh grouping (`1,00,000`), optional Bangla numerals per platform locale behavior. | Multi-currency is out of scope. |
| **OQ-11 / NFR-10: performance target** | Align to platform baseline: page default 50/max 200; API p95 target ≤ 500 ms server-side where feasible, interactive acceptance target ≤ 2 s; measure/report live test-server baseline without overstating SLA. | If strict p95 ≤ 500 ms is a gate on shared test hardware, include explicit performance tuning pass/acceptance note. |
| **Reference data ownership (D-01)** | Local CRM reference tables + admin UI + bulk CSV/XLSX import for customers, products, price lists and salesperson mappings; no duplicate identity/credential tables. Future Sales/Inventory can adopt contracts. | Using future external masters is not available today. |
| **Module identity / enablement** | Module ID `crm.quotations`; feature key `module:crm.quotations`; module manifest declares permissions/navigation/config/localization/jobs/events/migrations/entitlement; enabled for DEMO/DEMO2 test tenants, plan/module registry updated. | Different module ID/feature key changes DB seed/entitlement tests. |
| **Audit storage** | Use core hash-chained append-only `AuditEvents` as system of record; expose `/api/app/crm/.../audit` projections with actor/system, UTC, before/after details, correlation ID. No mutable CRM audit table. | A separate `CrmAuditEvent` table would duplicate the platform's immutable audit chain; design will map spec fields via core audit columns/details. |

### 4.2 Decisions to confirm at plan review

Before Phase 1 starts, please review and confirm:

1. **Plan approval:** approve this execution plan so Phase 0/1 can start with AI-DLC module workspace creation, BMAD Requirements specialists, and `agy` verification.
2. **D-CRM-02/OQ-01:** acceptance recorded by salesperson/director with evidence reference and/or uploaded file; confirm channels (`SignedCopy`, `Email`, `PhoneNote`, `Other`).
3. **OQ-03:** 15 × 24-hour validity from `SentAt` (exact boundary `now >= ValidUntil` refused).
4. **OQ-07:** disallow own approval by default (even sole Director) or allow via audited setting.
5. **OQ-04 / OQ-06 / OQ-08 / OQ-09 / OQ-10 / OQ-11:** confirm defaults above (Director sees all tenant deals; PDF terms text; Draft discard; only Open/Won/Lost; BDT only; performance target).
6. **Bulk dummy data volume/profile:** confirm Acme scenario + bulk volume defaults and placement in Section 9 (recommended: DEMO = `AcmeScenario`, DEMO2 = `BulkVolume`) or adjust counts.
7. **Test-server target/accounts:** confirm deploying to existing DEMO/DEMO2 test server with dedicated seeded CRM test accounts (Rahim salesperson, Karim salesperson, Director, CRM Admin), credentials in gitignored `CREDENTIALS.md`.

**Already confirmed, no response needed:** D-CRM-01 — CRM is an ERP multi-tenant module (`crm.quotations`) inside `ERP_net_23`.

---

## 5. Target Architecture & Integration Design (Proposed for Design Gate)

### 5.1 Module placement and boundaries

Following existing modular monolith conventions and the current repository's working module pattern:

- Domain/entities/ABP module: `src/Modules/Erp.Crm` (`Erp.Crm.csproj`, `ErpCrmModule.cs`) — add to `Erp.slnx` and `ErpInfrastructureModule` dependency graph.
- Application services/contracts: `src/Modules/Erp.Crm.Application` (`Erp.Crm.Application.csproj`, `ErpCrmApplicationModule.cs`).
- Infrastructure (EF model configuration, repositories, adapters, seeder, demo-data service): `src/Modules/Erp.Crm.Infrastructure` (`Erp.Crm.Infrastructure.csproj`, `ErpCrmInfrastructureModule.cs`).
- API composition: `src/Erp.Api/EndpointsCrm.cs` registered in `src/Erp.Api/ErpEndpoints.cs`; contracts in `ApiContractsCrm.cs` (or additive contract file); no controller/application reference to `DbContext`; application depends on contracts/abstractions; repository per aggregate + Unit of Work.
- Shared persistence: register `CrmModelConfiguration : IErpModelConfiguration` as singleton in `ErpCrmInfrastructureModule`; add `DbSet`s in `ErpDbContext`; single migration chain under `src/Erp.Infrastructure/Persistence/Migrations/`; fresh + existing test DB migrations verified. Follow `src/Modules/Erp.Legal.*` as the reference pattern.
- DI/module registration: add CRM module dependency to `ErpApiModule` and `ErpInfrastructureModule` / DbMigrator as appropriate (mirroring Legal/Operations); register `ErpCrmModule`/service registrations; ensure DbMigrator and tests see the module configuration.
- Module manifest/entitlement: seed `crm.quotations` manifest via idempotent seeder in `DbSeeder` (permissions, navigation keys, config keys, localization locales, jobs, events, migrations, entitlement `module:crm.quotations`, data ownership), register via `IModuleRegistry`, enable for DEMO/DEMO2 test tenants, and enforce entitlement server-side on every CRM route/background job/report.
- Angular: CRM routes/components under `web/src/app` (route paths under `/crm/...`), typed API service methods reusing `ApiService`/`PagedApiService`, route guards and permission-filtered sidebar entries in `erp-route.provider.ts`/layout; reuse shared pager/table bar/i18n/theme/formatting and module-owned `bn-BD`/`en` resources.
- Tests: `tests/Erp.UnitTests/Crm*`, `tests/Erp.ArchitectureTests/Crm*`, `tests/Erp.ApiTests/Crm*`, Angular spec files under `web/src/app/`, `e2e/tests/crm-*.spec.ts`.

### 5.2 Platform foundations reused (no duplicate implementations)

| Need | Existing platform asset to reuse |
|---|---|
| Authentication/session/MFA | OpenIddict pipeline + JWT/session middleware; all CRM routes authenticated |
| Tenant context / isolation | `ITenantContext`, EF query filters, SQL Server RLS; add `TenantId` to every CRM entity and strict RLS filter/block predicates in migration; cross-tenant reads return 404 |
| Roles/permissions/ABAC | `AuthorizationService`, `ErpPermissions`, 9 data scopes, approval limits/delegation primitives; add CRM permission codes and dedicated roles |
| Users/salespeople | `User`, `TenantMembership`, optional `EmployeeReference`; CRM salesperson profile maps to existing user/membership; no duplicate credential store |
| Localization | Module-owned versioned `bn-BD`/`en` resources/templates; stable error codes + localized messages; Bangla fonts/UTF-8; no hardcoded UI strings |
| Audit | `IAuditService.AppendAsync` hash-chained `AuditEvents`; immutable/append-only; correlation ID from request context |
| Email/notifications | `ICommunicationService.EnqueueLocalizedAsync` only; queued in `EmailQueueMessages`, dispatched by existing 60s configurable worker; in-app `NotificationMessage`; architecture test forbids direct SMTP/provider in CRM |
| PDF/documents | Existing `IPdfRenderer` (Bangla-capable) + `IDocumentStorage`/`DocumentService` for optional evidence attachments; CRM PDF generated from snapshot lines, never current price list; store PDF content hash |
| Numbering | Core `NumberSequenceService` (or CRM-registered sequence scope) for readable `DL-YYYY-######`, concurrency-safe |
| Configuration/settings | Core `ConfigurationDefinitions`/`ConfigurationValues` with allowed scopes, validation, audit, history, cache invalidation; seeded CRM settings |
| Caching | `ICacheService` tenant-scoped cache for safe low-churn reference/config/navigation data only; never cache quotes/deals/PII/secrets; explicit invalidation on CRM reference/settings writes |
| Module registry/entitlement | `ModuleManifest` registration `crm.quotations`; `module:crm.quotations` entitlement gate; platform/tenant Modules UI can enable/disable; disabling preserves data |
| Bulk import/export | Existing CSV/XLSX template/dry-run/validation/idempotency/error-report framework extended with CRM reference-data import types |
| Background jobs/expiry | Existing hosted/background job infrastructure (or module manifest job) for idempotent expiry and 3-day notices; request path still performs synchronous expiry check |
| Idempotency | Existing `IdempotencyRecords` mechanism extended/used with tenant+actor+route scope and 30-day lifetime, or CRM-specific scoped table if core cannot represent scope/result; unique constraint and request-hash conflict |

### 5.3 CRM data model (tenant-scoped)

All tables include `TenantId`, `CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, `UpdatedBy`, `RowVersion` where mutable; UTC values via existing EF UTC converter.

| Table | Purpose / key fields / constraints |
|---|---|
| `CrmCustomers` | TenantId, code/name/contact/email/phone/city/address, isActive, unique tenant+code |
| `CrmProducts` | TenantId, code, name, isActive, unique tenant+code |
| `CrmPriceLists` | TenantId, code, name, currency BDT, isActive; versions |
| `CrmPriceListItems` | TenantId, PriceListId, VersionNumber, ProductId, UnitPrice decimal(18,2), effective/valid range; unique price list+version+product; historical rows immutable |
| `CrmSalespeople` | TenantId, UserId/TenantMembershipId, EmployeeReference optional, display name/code, isActive; unique tenant+user; no password/credential columns |
| `CrmDeals` | DealNumber unique tenant, CustomerId, OwnerSalespersonId, ExpectedAmount decimal(18,2)>=0, Stage Open/Won/Lost, WonAt/WonQuotationId (both/none check), LostAt/LostBy/LostReasonCode/LostReasonText (Lost check + Other requires text), RowVersion, FKs/checks |
| `CrmQuotations` | DealId, VersionNumber sequential unique (DealId, VersionNumber), status + approval status, TotalAmount, Currency BDT, ContentHash, sent/accepted/rejected/withdrawn/cancelled/expired fields, RowVersion, check constraints, filtered unique index one Accepted per DealId |
| `CrmQuotationLines` | QuotationId, ProductId, snapshots (code/name), PriceListId/Version, integer Quantity >=1 check, UnitPriceSnapshot decimal(18,2)>=0, LineTotal decimal(18,2), append/immutable after sent |
| `CrmQuotationApprovals` | QuotationId, ContentHash, RequestedBy/At, Decision Pending/Approved/Rejected, DecidedBy/At, Comment; only approval store; multiple records per resubmission |
| `CrmQuotationEvidence` | QuotationId, Type, Reference, optional FileRef/document id, RecordedBy/At; required for acceptance |
| `CrmQuotationPdf` (recommended) | QuotationId, ContentHash, stored PDF bytes/document reference, generated metadata |
| `CrmIdempotencyKeys` (if not using core) | Key, Scope(route+actor/tenant), RequestHash, ResultRef/Response, CreatedAt, ExpiresAt 30 days; unique(Key,Scope) |
| `CrmQuotationNoticeLog` / idempotency key | Prevent duplicate 3-day expiry notice per quotation/version |

Indexes: Deal (Stage, OwnerId, CustomerId, WonAt, LostAt), Quotation (DealId, Status, SentAt, AcceptedAt, ValidUntil), Audit (ResourceType, ResourceId, OccurredAt), Idempotency unique (Key, Scope), filtered unique accepted quotation per deal. Migration includes CHECKs, FKs, filtered unique indexes and strict SQL Server RLS filter/block predicates on every CRM table; migration parity checked against ERD.

### 5.4 Permissions and roles

Module permission codes (spec actors mapped onto platform RBAC; exact list finalized in Requirements/Design):

- Reference/data: `crm.customers.read/manage`, `crm.products.read/manage`, `crm.price_lists.read/manage`, `crm.salespeople.read/manage`
- Deals: `crm.deals.read`, `crm.deals.create`, `crm.deals.update`, `crm.deals.reassign`, `crm.deals.mark_lost`, `crm.deals.discard`
- Quotations: `crm.quotations.read`, `crm.quotations.manage`, `crm.quotations.approve`, `crm.quotations.pdf`
- Reporting/audit/admin: `crm.dashboard.director`, `crm.audit.read`, `crm.settings.manage`, `crm.demo_data.manage` (test-only guarded)
- Roles seeded by module contract: `CrmSalesperson` (own deals), `CrmSalesDirector` (all tenant deals + approval + dashboard + reassign), `CrmAdmin` (reference/settings, **no deal access**).
- TenantOwner/TenantAdministrator receive CRM admin/reference management permissions for governance but not deal/dashboard permissions by default; test users receive explicit CRM roles. Server-side ownership/resource checks always enforce 404 for not-owned records and 403 for role failures; UI hiding never substitutes for API enforcement.

### 5.5 API design (platform conventions: `/api/app/crm/...`)

The specification's `/api/v1/crm/...` routes are illustrative; implementation will follow existing `/api/app` conventions, response envelope/error format, tenant/session auth, query paging middleware, idempotency header, correlation IDs and module entitlement gate.

- Reference: `GET /api/app/crm/customers`, `GET /api/app/crm/products`, `GET /api/app/crm/price-lists`, `GET /api/app/crm/salespeople`; admin `POST/PUT/DELETE /api/app/crm/admin/customers|products|price-lists|price-list-items|salespeople`; settings `GET/PUT /api/app/crm/admin/settings`; bulk templates/import for reference data.
- Deals: `POST/GET /api/app/crm/deals`, `GET/PATCH /api/app/crm/deals/{id}`, `POST /api/app/crm/deals/{id}/mark-lost`, `POST /api/app/crm/deals/{id}/reassign`, `GET /api/app/crm/deals/{id}/quotations`, `GET /api/app/crm/deals/{id}/audit`.
- Quotations: create Draft under deal, get detail, add/update/delete Draft lines, refresh-prices preview/apply, submit-for-approval, approve/reject-approval, send, accept, reject, withdraw, discard, create-version, `GET .../pdf`, `GET .../history`, `GET .../audit`.
- Dashboard/queues: `GET /api/app/crm/dashboard/director?month=YYYY-MM`, `/drill?metric=&month=`, `GET /api/app/crm/quotations/expiring?days=3`, `GET /api/app/crm/approvals/pending` (director queue).
- Demo/test data (guarded): `POST /api/app/crm/admin/demo-data` — only when `Crm:DemoData:Enabled=true`, requires `crm.demo_data.manage`, tenant context and audit; supports profiles AcmeScenario/BulkVolume, idempotent.
- Stable error codes exactly per spec section 10.5 plus platform codes; add CRM codes to `ErrorCodes`/localization (`bn-BD`/`en`); validation returns field-level `422`; conflicts `409`; ownership `404`; role failures `403`.
- Mutating send/accept/approve support `Idempotency-Key` header with same-resource replay vs different-resource `409 IDEMPOTENCY_KEY_REUSED`; all routes auth/tenant/permission/entitlement server-side.

### 5.6 State machine, concurrency, expiry and audit rules

- Named actions only; no generic status/PATCH stage update. Transition matrix and guards exactly per spec section 9.
- Draft only editable; Sent/Accepted/Rejected/Expired/Withdrawn/Cancelled immutable; revision = create new version copying lines; version numbers never reused; discard Draft = Cancelled/DiscardedDraft.
- Approval: threshold `> 100,000 BDT` strictly (exactly 100,000 no approval); content hash covers lines/prices/quantities/total; any Draft edit after approval invalidates approval; send checks approval status/hash/deal Open/lines/validity; approver cannot be creator.
- Send: locks quotation row in transaction, rechecks current ContentHash, lines present, deal Open, approval eligibility; sets SentAt/ValidUntil; enqueues notification/email via outbox; idempotent key.
- Acceptance: one SQL transaction with deal row update lock (`UPDLOCK`/`ROWLOCK` or equivalent EF `FromSql`/stored procedure/transaction helper), validates Sent, unexpired, deal Open, no accepted version; records Accepted + evidence + deal Won/WonQuotationId + cancels every other Draft/Sent quotation with reason AcceptedOtherVersion (Draft Cancelled; Sent Cancelled per transition matrix), writes audit rows with same correlation ID, stores idempotency result; any failure rolls back; concurrent acceptances serialize and loser gets `DEAL_ALREADY_CLOSED`; Lost race shares same lock.
- Lost: transaction with same deal lock; reason required + controlled list + Other text; sets Lost fields; Sent quotations -> Withdrawn with DealLost; Drafts -> Cancelled with DealLost; final in v1; reopen rejected `REOPEN_NOT_ALLOWED`.
- Expiry: `ValidUntil = SentAt + 15*24h`; synchronous check on acceptance; idempotent background expiry job changes Sent->Expired with ExpiredAt; no duplicate audit/second transition; 3-day notice idempotent; settings changes do not rewrite history.
- Audit: every create/update/action/decision/transition writes core append-only audit event in same UoW/transaction with actor or `System`, UTC, correlation ID, before/after where material; no audit update/delete routes.
- ContentHash canonicalization: deterministic hash over version lines sorted by stable key (product/line/price/qty/line total + quotation total + currency), recomputed on Draft edits; approval records hash; send verifies hash; PDF hash based on stored snapshot data.

### 5.7 UI scope (Angular standalone, bilingual, responsive)

| Route | Screen | Key capabilities |
|---|---|---|
| `/crm/deals` | Deal list | Deal ref, customer, owner, expected BDT, stage, updated; stage/customer filters, server paging/sorting/search; salesperson sees own only; create deal |
| `/crm/deals/:id` | Deal detail | Header/customer/owner/expected/stage/won/lost info; quotation version list with statuses; create new quotation/version; mark Lost with reason dialog; Director reassign; history/audit; no manual Won button |
| `/crm/deals/:id/quotations/:quotationId` | Quotation editor/detail | Draft: product selector, quantity, saved unit price, line total, quotation total, add/edit/remove line, refresh-price preview/apply, submit approval, send, discard; Sent/final: read-only lines/prices/total/status/sent/valid-until/approval/outcome; approve/reject decision (Director), accept with evidence, reject/withdraw, create version, PDF download |
| `/crm/approvals` | Director approval queue | Pending high-value quotations with deal/customer/salesperson/version/total/submission/lines; approve/reject with required comment; permission-gated |
| `/crm/dashboard` | Director dashboard | Month selector (Dhaka month), KPI cards deals won count, won value BDT, accepted/sent raw counts + optional percentage labelled same-month, outstanding pipeline, lost by reason; drill-down to lists |
| `/crm/reference` | CRM Admin reference & settings | Customers, products, price lists/items, salespeople tabs; CRUD forms; CSV/XLSX template download/import + error report; settings editor (threshold, validity, expiring window, currency, terms, timezone, idempotency lifetime); no deal access |

UI must be responsive (mobile/tablet/desktop), avoid horizontal overflow, use real labels, keyboard usable, localized error messages explaining blocked actions; `bn-BD`/`en` switch updates labels/messages/PDFs/formatting; BDT lakh formatting (`৳1,00,000`) and Dhaka display times.

### 5.8 PDF, notifications, caching

- PDF: generated from stored snapshots via core PDF renderer; Draft watermarked DRAFT (not sendable); Sent/final shows company name, deal ref, version, dates, customer, lines/qty/unit prices/totals, valid-until, terms from settings; Bangla/English content/fonts; store content hash and verify regeneration hash matches; authorized route only (ownership/Director; non-owned 404).
- Notifications/email: approval requested/decided, deal Won, expiry approaching (3 days) via core in-app notifications and `EmailQueueMessages` templates (localized bn-BD/en, versioned, queued only, retry/dead-letter handled by core dispatcher). Idempotent dedupe keys; no SMTP code in CRM module.
- Caching: tenant-scoped cache for safe low-churn reference/config/navigation data (customers PII handled carefully or not cached; products/price lists/settings/navigation cached with explicit TTL and invalidation on CRM writes); never cache deals/quotations/approval/transactional state or secrets; cache metrics/isolation tests.

---

## 6. AI-DLC + BMAD Execution Phases and Gates

**Rule:** One BMAD specialist per fresh chat; hand off artifacts by file path. No application code/migrations/skeleton until Application Design and Units Generation gates approved. After every BMAD document batch run `bmad-review` and mandatory `agy` print-mode verification; log findings as `AGY-CRM-xxx` under `aidlc-docs/modules/crm/reviews/agy/` (mirroring root issue log conventions); no gate approved with unresolved valid findings.

| Phase | AI-DLC stage / BMAD owner | Artifacts & activities | Exit gate |
|---|---|---|---|
| **P0. Plan approval & setup** | Delivery Lead + Product Owner | Confirm decisions in Section 4; commit plan/spec on feature branch; create module AI-DLC workspace `aidlc-docs/modules/crm/{inception,construction,operations,reviews}`; initialize module state/audit; tool check (`agy AGY_OK`, dotnet/node/sqlcmd); `bmad-project-context` refresh if needed; append CRM section to root state/audit | Plan approved by PO; decisions recorded; no code yet |
| **P1. Requirements** | AI-DLC Inception Requirements; **Mary** (`bmad-agent-analyst`) + **John** (`bmad-agent-pm`) in fresh chats | BRD, PRD, SRS, requirement verification questions/answers, decision register (D-01..D-11/OQ-01..OQ-11 resolved), trace matrix v1 from source spec (FR/BR/NFR/AT/E), acceptance evidence; map ERP integration decision | `bmad-review` + `agy` closure; **Requirements gate approved** |
| **P2. User stories & QA** | AI-DLC User Stories/Story; **Sofia** (`bmad-agent-po`) | Personas (Salesperson, Sales Director, CRM Admin/System), epics, stories with acceptance criteria mapped 1:1 to 88 AT tests/edge cases, QA checkpoints, story generation plan/assessment, trace matrix closure | `bmad-review` + `agy` closure; **Story gate approved** |
| **P3. Workflow planning** | AI-DLC Workflow Planning; **John** | Formalize this plan into `aidlc-docs/modules/crm/inception/plans/execution-plan.md`; detail phases/units/waves, quality gates, test/deploy/bulk data workstreams, risks/open decisions, Mermaid with text fallback; write/approve module plan | `bmad-review` + `agy` closure; **Workflow Planning gate approved** |
| **P4. Application design** | AI-DLC Application Design; **Winston** (`bmad-agent-architect`) + UX input **Sally** if needed | Architecture/integration with ABP/ERP modules; ERD + migration parity checklist (all CRM tables/FKs/checks/indexes/RLS/tenant); module contract/manifest/permissions/navigation/settings; API design/OpenAPI contract; lifecycle/state machine; concurrency/idempotency/transaction design; audit/email/PDF/numbering/caching design; security review; UI/UX screen specs (bilingual/responsive); ADRs: multi-tenant integration, snapshot pricing, lifecycle/approval, atomic acceptance/idempotency, audit, module bulk/demo seeding, persistence; test architecture; implementation plan | `bmad-review` + `agy` closure; **Application Design gate approved**; no code yet |
| **P5. Units generation** | AI-DLC Units Generation; **Sofia** | Unit plan (Section 7 units), dependencies/waves, story->unit->test trace closure, ticket tree, construction exit criteria, demo data/deploy unit scope | `bmad-review` + `agy` closure; **Units Generation gate approved** |
| **P6. Construction (per unit)** | AI-DLC Construction; **Amelia** (`bmad-build`) per unit in fresh chat; independent `bmad-code-review` per unit/milestone | For each unit: functional design -> NFR requirements -> NFR design -> infrastructure design -> code-generation plan -> implementation + pure unit/architecture/API integration/Angular tests -> code review -> `agy` batch closure where needed; update module state/audit/trace matrix continuously | Each unit exits only when its exit tests pass, code review clean, no open valid findings; unit approvals recorded |
| **P7. Build & Test** | AI-DLC Build and Test; Delivery Lead + reviewers | Full `dotnet build` warnings/errors zero; `dotnet test` all suites on fresh real SQL Server; Angular tests/lint/format/build; Playwright E2E bilingual; coverage floors; security/performance/RLS/tenant/concurrency tests; OpenAPI regenerated; pre-release `agy` sweep on complete CRM artifact set; fix closure | **Build and Test gate approved** |
| **P8. Test-server deployment, bulk data & live verification** | Delivery Lead + QA + Winston | Deploy branch build to existing test server; backup; migration/seed; register/enable CRM module; seed Acme + bulk dummy data; execute live black-box test plan (API/UI/E2E) and record evidence in gitignored report; fix/retest any valid findings | **Test-server acceptance gate approved** by PO |
| **P9. Release / merge** | Delivery Lead + PO | Merge feature branch to `main` with `--no-ff` after approval; push; optional tag; update implemented-features knowledge, OpenAPI, deployment/ops notes, retrospective; ensure no secrets/test reports committed | Merge/tag done; smoke checks recorded |

### 6.1 Per-phase `agy` evidence process

- Command pattern: `agy -p "<verification prompt with artifact paths, spec path and gate criteria>" --print-timeout 15m --output-format text` (verify tool availability with `agy -p "Reply with exactly: AGY_OK" --output-format text` during P0).
- Save command, full prompt and raw output under `aidlc-docs/modules/crm/reviews/agy/{yyyyMMdd-HHmm}-{batch}.md`.
- Maintain `aidlc-docs/modules/crm/reviews/agy/issue-log.md` with `AGY-CRM-xxx`, severity, file/section, issue, disposition, owner, fix reference, re-verified date/status.
- Gate rule: no unresolved valid Finding; Blocking/Major fixed and re-verified; Minor fixed or PO-accepted with rationale; false positives cited; waivers in audit. `agy` never replaces `bmad-review`, AI-DLC gates or human/legal approval.
- Append CRM state/gate entries to `aidlc-docs/modules/crm/aidlc-state.md`/`audit.md` and append CRM section to root `aidlc-docs/audit.md`/`aidlc-state.md` (append-only; do not rewrite core history).
- Commit after each verified batch with focused messages (spec/plan, requirements, stories, design, units, per-unit implementation/tests, deploy runbook updates); never commit reports, credentials, `.env`, or unrelated modified files.

---

## 7. Units and Construction Order (Indicative, final in P5)

| Unit | Scope | Depends on | Main acceptance |
|---|---|---|---|
| `U-CRM-01` Module foundation, data model, reference data & settings | Project/module scaffolding, manifest/permissions/roles, EF config/migration/RLS, CRM customers/products/price-lists/salespeople, settings/config, numbering, cache invalidation, module seed/enablement, admin/reference API/UI, security/ownership baseline | P4/P5 gates | All CRM tables/RLS/migration; reference CRUD/import API; module registration `crm.quotations`; all roles/permissions; no code before gates |
| `U-CRM-02` Deals & Draft quotations | Deal create/list/detail/update/filter/ownership, Lost API/domain, Draft quote create/edit/lines/quantity validation/price snapshots/totals/server hash, refresh prices, version creation basics | U-CRM-01 | `AT-DEAL-01..11`, `AT-QUO-01..14`, `AT-LIFE-01..05`, `AT-SEC-01..07` |
| `U-CRM-03` Lifecycle, send, approval & expiry | Send checks/immutability/history, submit/reject/approve loop/hash invalidation/SOD, withdraw/reject/discard, expiry sync check + idempotent job + expiring-soon + notices | U-CRM-02 | `AT-LIFE-06..08`, `AT-APP-01..12`, `AT-EXP-01..08`, `AT-AUD-01..03`, `AT-SEC-04..07` |
| `U-CRM-04` Acceptance, Lost, idempotency & concurrency | Atomic acceptance/win/cancel others, evidence, idempotency keys/replay/conflict, deal/quote locks, Lost race/transitions, audit transaction + correlation, append-only audit endpoints | U-CRM-03 | `AT-ACC-01..12`, `AT-LOST-01..04`, `AT-SEC-*`, concurrency tests |
| `U-CRM-05` Director dashboard, PDF & notifications | Reporting definitions/Dhaka months/drill-down/KPIs/pipeline/lost; PDF snapshot + hash + draft watermark + Bangla/English; in-app/email notifications queued/idempotent | U-CRM-04 | `AT-DASH-01..06`, `AT-PDF-01..03`, `AT-AUD-*`, notification queue tests |
| `U-CRM-06` Angular CRM UI & localization | All CRM screens/routes/permission-filtered nav/forms/tables/dialogs/errors, BDT lakh/Dhaka formatting, bn-BD/en resources/templates/PDF UI, responsive/keyboard behavior | U-CRM-01..05 APIs | Angular component tests + Playwright bilingual E2E |
| `U-CRM-07` Bulk reference import, demo data & ops | Bulk CSV/XLSX import for CRM reference data (templates, dry run, validation, errors, idempotency, Bangla UTF-8), `CrmDemoDataSeeder` Acme/Bulk profiles + guarded endpoint/CLI, test-server seed script, migration/rollback runbook, OpenAPI/docs | U-CRM-01..06 | Import tests, seeder idempotency/counts, deploy/test-server smoke, full suite |

**Construction discipline:** each unit is built via `bmad-build` in a fresh chat using only approved design/unit artifacts; every business rule/test named with `Method_WhenCondition_ExpectOutcome`; no hidden cross-module references; commit per unit/milestone with tests and review evidence; update trace matrix (FR/BR/NFR/AT/E -> tests).

---

## 8. Test & Quality Verification Strategy

### 8.1 Static/architecture/security gates

- `dotnet build` zero errors/warnings (existing warning baseline to be kept zero where feasible; no new warnings).
- Architecture tests:
  - Domain/Application have no EF/Infrastructure/API references; no `DbContext` outside Infrastructure; repository per aggregate + UoW; no generic `IRepository<T>`/`IQueryable` leakage.
  - CRM module only references contracts/core abstractions, not another module's internals; module manifest declares `bn-BD`+`en` resources, permissions, navigation, config, jobs, migrations, entitlement, data ownership.
  - No direct SMTP/provider SDK usage in CRM; all email via `ICommunicationService`/queue; direct `IMemoryCache` only in caching implementation; no hardcoded user-visible strings in Angular/PDF/errors.
  - Tenant RLS/migration parity; CRM tables include `TenantId` and strict SQL RLS predicates; idempotency uniqueness/checks.
- Secret scan/build artifacts: no credentials/test report committed; add/extend `.gitignore` rule (`docs/testing/CRM_*_Test_Report*.md`) before creating CRM report artifacts; existing `.env`/credential rules preserved. Verification commands include `dotnet build Erp.slnx`, `dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj`, `dotnet format Erp.slnx --verify-no-changes`, `npm run lint`, `npm run format:check`, `npm run build` (in `web/`), and `git status --short` before every commit.

### 8.2 Pure unit tests (fakes only; no DB/network/file/SMTP/real clock)

- Domain/service tests for every BR-01..22, NFR-relevant policy, state transition and edge case.
- Name tests after AT IDs / rules: `AtDeal01_WhenDealCreated_ExpectOpenAndGeneratedNumber`, etc.; map all 88 AT tests:
  - `AT-DEAL-01..11`
  - `AT-QUO-01..14`
  - `AT-LIFE-01..08`
  - `AT-APP-01..12`
  - `AT-EXP-01..08`
  - `AT-ACC-01..12`
  - `AT-LOST-01..04`
  - `AT-SEC-01..07` (unit + API where appropriate)
  - `AT-AUD-01..03`
  - `AT-DASH-01..06`
  - `AT-PDF-01..03`
- Specific pure unit focus: price snapshots unaffected by price-list changes; quantity/invalid decimals; content hash invalidation; threshold 100,000 vs 100,001; 15×24h boundaries inclusive/exclusive; acceptance cancellation matrix; Lost transition; dashboard month boundary definitions; PDF snapshot/hash; format/BDT lakh/Dhaka time helpers; state transition guards.

### 8.3 Real SQL Server API/integration tests (`ErpNet_*` fresh database, never EF InMemory)

- Migration applies cleanly from empty database and upgrades existing schema; seed idempotent; module registration/entitlement; localization/templates seeded; existing core suites remain green (**134 API + 25 unit + 26 architecture baseline** on `main` at `91d4b9c`, plus 25 Angular tests).
- Local integration test command uses real SQL Server (`ERPNET_TEST_CONNECTION`, default `Server=localhost;Database=ErpNet_Test;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False`): `dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj`. Fresh database plus existing-schema upgrade tests both required; never EF InMemory.
- API tests for every endpoint/route: auth 401, role 403, ownership 404 anti-enumeration, validation 422 field errors, conflicts 409 stable codes; cross-tenant DEMO/DEMO2 404; reference CRUD/import; all lifecycle/approval/send/accept/Lost/expiry; dashboard definitions; PDF authorization/content hash; audit immutability/correlation; notification/email queue enqueue with no inline send.
- Concurrency/transactional tests on real SQL Server:
  - Two simultaneous acceptances on same deal -> exactly one succeeds, other `DEAL_ALREADY_CLOSED`, filtered unique index prevents two Accepted.
  - Acceptance vs Lost race -> one commits, other refused; full rollback injection test after quotation update before cancellations leaves no partial state.
  - Duplicate send/accept/approve with same Idempotency-Key returns original result; different resource same key -> `IDEMPOTENCY_KEY_REUSED`; 30-day expiry/unique scope.
  - Concurrent send vs Draft edit/approval invalidation; stale hash `APPROVAL_STALE`.
  - Expiry job run twice/late -> idempotent single Expired/audit; acceptance synchronous check works even when job not run.
  - Month boundary UTC 30 Nov 23:30 -> Dhaka December; accepted in Dec vs sent in Nov; exact Acme dashboard seed (7, 420,000, 7 of 18).
- Idempotency/outbox/cache:
  - Every notification/email persisted in `EmailQueueMessages` within same transaction; no direct provider; dispatcher handles queued messages; templates bn-BD/en.
  - Cache hit avoids DB/invalidation on reference/settings changes/tenant isolation; no PII/secrets cached.
  - Audit hash verify passes; no update/delete route.

### 8.4 Angular unit tests / lint / build

- Component/service/guard tests for deal list filters/paging, detail actions, quotation editor calculations/read-only/blocked messages, approval queue, dashboard metrics/drill-down, reference admin/import, error localization, role/permission menu filtering, BDT lakh and Dhaka date display, bn-BD/en resources.
- Commands: `npm test -- --watch=false`, `npm run lint`, `npm run format:check`, `npm run build`; coverage target ≥65% console (baseline 25 tests on `main`; add CRM specs under `web/src/app/`); production build must succeed and no hardcoded user-visible CRM strings remain.

### 8.5 Playwright E2E (local + test-server smoke)

- Bilingual (`en` and `bn-BD`) browser flows:
  1. Salesperson creates deal, creates draft quote with sofa/cushion, verifies total 63,000, price snapshot survives price list change, sends/creates version.
  2. High-value quote >100,000 -> submit -> Director approves -> salesperson sends; reject-with-comment path.
  3. Acceptance with evidence -> deal Won, other versions cancelled, dashboard updates; Lost with reason; expired acceptance refusal.
  4. Unauthorized salesperson cannot access another's deal/quote/PDF; no manual Won action.
  5. Director dashboard drill-down + PDF download.
- Test against local test stack and deployed test server URL after seed; record evidence in gitignored report.

### 8.6 Black-box live test plan/report

- Create `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md` (88 AT + edge/security/UI cases mapped to spec) and gitignored test report `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md`; add `.gitignore` rule `docs/testing/CRM_*_Test_Report*.md` before creating report files. Test plan itself is tracked; report/credentials are local-only and never committed.
- Execute live API + browser/Playwright checks on DEMO/DEMO2 test server, record case ID/status/evidence; triage real defects -> fix -> rerun local regression -> redeploy -> retest; keep report untracked per existing policy.
- Evidence includes API status/error codes, calculated totals, snapshot immutability, exact dashboard numbers, cross-tenant 404/403, concurrency/idempotency traces, PDF/hash results, UI screenshots/observations, bulk seed counts.

---

## 9. Bulk Dummy Data Plan (Test Server)

### 9.1 Placement, tenant capacity and safety

- **Recommended placement:** `DEMO` = `AcmeScenario` only; `DEMO2` = `BulkVolume`. This keeps DEMO's December 2026 dashboard numbers exact for `AT-DASH-01..06` and spec C.5 scenarios, while DEMO2 exercises volume/paging/performance and cross-tenant isolation. Loading `BulkVolume` on DEMO is allowed only if all generated records are in prior months (July-November 2026) and the December seed numbers remain unchanged, and only after checking the tenant seat cap.
- **Capacity pre-check:** before seeding, call `GET /api/app/tenants/current/usage` on DEMO and DEMO2 and record `currentUsers`/`maxUsers` in the test report. DEMO is Standard capped at 100 (last live count 59 users); adding 4 CRM test users must remain within cap. DEMO2 is Enterprise capped at 500 (last live count 6 users) and can host the 20-25 bulk salesperson users. If DEMO's cap is too low at deploy time, use a dedicated test tenant or raise DEMO's plan only through the approved platform test-data process; do not silently bypass the limit in application code.
- **No real personal data / no real emails:** all customers/salespeople are synthetic Acme/Bangladesh demo records using test-safe email addresses (`@example.test` or documented test mailboxes). All notifications/emails go through the queued `EmailQueueMessages` path and the test capture transport; no inline SMTP and no real customer recipients. Seed code/logs/API responses never include passwords or secrets.
- **Credentials:** dedicated CRM test accounts (Rahim - Salesperson, Karim - Salesperson, Director - SalesDirector, CRM Admin - CrmAdmin, plus bulk users) are created through the normal identity/role flows using test-server-only environment configuration; credentials are stored only in gitignored `CREDENTIALS.md`, never committed or printed in logs/reports.

### 9.2 Dataset profiles

**Profile A - `AcmeScenario` (DEMO, deterministic, exact spec examples):**

- Reference masters:
  - Customers: `Mr Hasan` (active, primary example), `Rahman Enterprise`, `Chattogram Traders`, plus an inactive customer for E-01.
  - Products: `SOFA-3S` Sofa `BDT 60,000`; `CUSHION` Cushion `BDT 1,500`; at least 8 more furniture items (dining table, chair, bed, wardrobe, etc.).
  - Price lists: `ACME-2026` version 1 (Sofa 60,000, Cushion 1,500); version 2 (Sofa 65,000) to prove existing snapshots stay 60,000 and explicit refresh preview/apply works.
  - Salespeople/users: Rahim (Salesperson), Karim (Salesperson), Director (SalesDirector), CRM Admin (CrmAdmin), mapped to real DEMO `User`/`TenantMembership` records with dedicated roles.
- December 2026 Dhaka-month dashboard scenario: exactly **7 Won deals**, total **BDT 420,000**, **7 accepted of 18 sent** quotations in December, plus:
  - one deal won at 30 Nov 2026 23:30 UTC (= 1 Dec 2026 Asia/Dhaka, counted in December),
  - one quotation sent in November and accepted in December (counted accepted in December, not sent in December),
  - 18 sent in December across statuses (accepted/rejected/expired/withdrawn/cancelled/sent), Draft/Pending/Approved/Rejected approval states, one quote exactly 100,000 (no approval), one 100,001/120,000 (requires approval),
  - Lost deals with each `LostReasonCode` including `Other` text, Open deals with Drafts and outstanding pipeline.
- Must support all 9 detailed scenarios in spec C.5 and the named `AT-*` tests without ad hoc data creation where possible.

**Profile B - `BulkVolume` (DEMO2, configurable volume):**

- Default targets: 100-120 customers (active/inactive mix), 50 products, 4 price-list versions, 20-25 salesperson users mapped to DEMO2 memberships, 500 deals (Open/Won/Lost mix), ~900 quotation versions across all statuses/approval states, ~2,500 lines, ~150 approval records, ~100 evidence records, ~2,500 audit events.
- Use prior months (July-November 2026) plus enough current-month Open/Sent/Pending items to exercise filters; because the profile is on DEMO2, it cannot change DEMO's exact dashboard numbers. Include inactive owners/customers and at least one deal needing reassignment (E-02) and one expiring-soon quote for UI filters.
- Generate through CRM domain/application services in batches — never raw SQL bypassing rules — preserving price snapshots, content hashes, lifecycle statuses, approvals, audit trail and per-tenant RLS context; deterministic seed keys make re-runs idempotent.

### 9.3 Insertion mechanism and guarded operations

- Implement `CrmDemoDataSeeder` (application/infrastructure service) with idempotent deterministic seed keys and profiles `AcmeScenario` and `BulkVolume`. Return counts/summary only (no secrets/passwords).
- Optional startup seeding for test/demo environments only: `Seed:DemoTenant=true` and `Seed:CrmDemo=true` (or `Seed:CrmDemoProfile=AcmeScenario|BulkVolume`); never enable bulk volume by default in production.
- Primary test-server path: guarded endpoint `POST /api/app/crm/admin/demo-data` with body `{ "profile": "AcmeScenario" | "BulkVolume" | "Both", "reset": false }`. Tenant comes from the authenticated session server-side (never trust a client tenant field); optional platform/admin selection only through approved audited support flow. Requires authenticated CRM Admin with `crm.demo_data.manage`; enabled only when `Crm:DemoData:Enabled=true` (test-server env only, default false); `reset` requires separate `Crm:DemoData:ResetEnabled=true` plus explicit backup; every call audited; idempotent by seed keys and returns created/existing counts.
- Equivalent CLI path for automated deployment scripts: `Erp.DbMigrator` option `--crm-demo-seed DEMO AcmeScenario` / `--crm-demo-seed DEMO2 BulkVolume` (implemented in U-CRM-07; same service/validation as endpoint).
- Seed order: reference masters -> CRM salesperson profiles/users/roles -> price-list versions -> deals and Draft/Sent/final quotations through named domain actions -> evidence/approvals/notifications -> audit verification. Run `AcmeScenario` for DEMO first, then `BulkVolume` for DEMO2.
- Bulk reference import: U-CRM-07 also wires CRM reference-data import types (customers, products, price-list items, salespeople) into the shared CSV/XLSX `IBulkImportFramework` with templates, dry run, validation, error report, Bangla UTF-8 preservation, idempotency and audit; bulk volume seeding itself stays on domain services.

### 9.4 Post-seed verification (test-server acceptance)

- Counts: DEMO has Acme profiles/customers/products/price lists/users/7 Won deals/18 December sent quotations/expected statuses and approval states; DEMO2 has ~100-120 customers/50 products/500 deals/~900 quotations etc.; second seed call returns no duplicate rows (counts unchanged).
- Dashboard: DEMO December 2026 returns exactly `7` deals won, `BDT 420,000`, `7` accepted of `18` sent; month-boundary and November-sent/December-accepted cases match `AT-DASH-01..03`; Dashboard rejects Salesperson (`403`).
- Integrity: historical lines retain snapshots after price-list change; sent quotations immutable; at least one Pending approval, one Expired, one Withdrawn, one Cancelled (DealLost/AcceptedOtherVersion/DiscardedDraft), one Lost per reason code; audit rows exist and verify; PDF renders from snapshots and hash matches; queued email rows exist (not inline-sent).
- Isolation/UI: DEMO data not visible from DEMO2 and vice versa (404/not listed); pagination default 50/max 200; bulk UI filters/paging/performance smoke on DEMO2; English/Bangla switch works; no test report/credential committed.

---

## 10. Test-Server Deployment & Verification Runbook (Post-Gates)

**Test environment inventory (verified during prior ERP delivery):**
- Platform: `https://erp.radiowavehub.com`
- DEMO tenant: `https://demo.erp.radiowavehub.com`
- DEMO2 tenant: `https://demo1.erp.radiowavehub.com`
- Backend systemd service: `erp-core-api.service`; local listen `http://127.0.0.1:5080`; deployed app dirs `/opt/erp-core/api` and `/opt/erp-core/web`; backup convention `/opt/erp-backups/abp-full-<YYYYMMDDHHMMSS>` (mode 0700).
- Existing deployment helpers live in the local temp workspace (e.g. `deploy_web_full.py`, `erp_ssh_run.py`, `sftp_put.py`) and follow stop service -> backup `/opt/erp-core/{api,web}` -> extract `api-linux`/`web-dist` tar -> chown/chmod -> start -> poll readiness. Reuse this established pattern; never commit helper scripts containing host/credential details.
- Test credentials live only in gitignored `CREDENTIALS.md`; exact server/DB values are never printed in reports or committed.
- Test-server-only environment settings (use .NET environment-variable form where applicable): `Crm__DemoData__Enabled=true` during seeding/acceptance (default `false`; turn back off after seed if not needed), `Crm__DemoData__ResetEnabled=false`, and optional `Seed__CrmDemo=false`/explicit profile. Production-like environments keep CRM demo seeding disabled.

### 10.1 Pre-deployment checklist

- All gates P0-P7 approved with `agy` issue log closed or documented waivers; plan approval and remaining decisions recorded in module audit/state.
- All local suites green on final code: API tests (real SQL Server fresh + upgrade), Unit, Architecture, Angular tests/lint/format/build, Playwright E2E; OpenAPI regenerated; coverage floors met; secret scan clean.
- Migration reviewed: additive new CRM tables/constraints/indexes/RLS/seed only; no unintended change to existing core tables except additive permission/module/config/localization/template/sequence seed rows; migration parity checked against ERD; rollback/backup plan ready.
- Feature branch `feature/crm-quotations-module` clean, all tests/design artifacts committed; `git status` verified; no reports/credentials/unrelated plan modifications staged.
- Live baseline captured before deploy: `/health/ready` on all three domains, active service, current DEMO/DEMO2 usage/seat counts, and **SQL Server database backup** confirmed (the app-directory backup alone does not protect schema/data).

### 10.2 Deploy steps

1. **Build production artifacts from the approved commit:**
   - `dotnet publish src/Erp.Api/Erp.Api.csproj -c Release -r linux-x64 --self-contained false -o <stage>/api-linux` (run normal restore/publish; ensure target runtime assets exist rather than stale `--no-restore` assets)
   - `cd web && npm ci && npm run build`; copy `web/dist/web/browser/*` to `<stage>/web-dist`
   - package `api-linux` and `web-dist` into `<stage>/erp-abp-update.tar.gz`; record artifact hash/commit in test report.
2. **Upload and deploy via the established test-server pattern:**
   - upload tar via SFTP to the test host; run the deploy helper (stop `erp-core-api.service`; backup existing `/opt/erp-core/api` + `/opt/erp-core/web` to `/opt/erp-backups/abp-full-<stamp>` with mode 0700; extract new `api-linux`/`web-dist`; rename to `/opt/erp-core/api`/`web`; `chown -R root:root`, `chmod -R a+rX`; start service).
   - **Database backup before migration:** take a verified SQL Server backup (e.g. `BACKUP DATABASE [<live DB>] TO DISK = N'<backup path>/ErpNet-pre-crm-<stamp>.bak' WITH COPY_ONLY, INIT, CHECKSUM` through the existing DB administration mechanism; exact DB name/credentials remain server-side, not in repo), record path/result in gitignored report.
3. **Startup migration/seed:** `Program` calls `InitializeErpDatabaseAsync`, which runs `Database.MigrateAsync` and idempotent `DbSeeder`; confirm from service logs/journal that the CRM migration applied with zero errors and that module manifest `crm.quotations`, permissions/roles (`CrmSalesperson`, `CrmSalesDirector`, `CrmAdmin`), settings/config definitions, `bn-BD`/`en` localization resources, notification/email templates, number sequence and DEMO/DEMO2 module enablement/entitlements were seeded. Verify existing core seed data is unchanged.
4. **Health/readiness verification:**
   - poll `http://127.0.0.1:5080/health/ready` (up to ~90 attempts x 2s) and require `status=ready`, `database=true`, dispatcher running/heartbeat fresh, `lastError=null`;
   - verify HTTPS `200` on `/health`, `/health/ready`, `/api/abp/application-configuration`, `/api/abp/application-localization?cultureName=bn-BD`, `/api/abp/api-definition`, and `/` on all three domains; confirm `main-*.js` bundle changed and `systemctl is-active erp-core-api.service` is active.
5. **Enable CRM module and seed dummy data (approved profiles):**
   - verify `module:crm.quotations` is registered and enabled for DEMO and DEMO2 (platform/tenant modules API/UI and entitlement check); verify `Crm__DemoData__Enabled=true` on test server only.
   - authenticate as seeded CRM Admin (credentials from gitignored `CREDENTIALS.md`) and call `POST /api/app/crm/admin/demo-data` with `{ "profile": "AcmeScenario" }` in DEMO and `{ "profile": "BulkVolume" }` in DEMO2; record created/existing counts.
   - call each seed again with the same profile and confirm idempotent (`created=0`/no duplicate rows, counts unchanged). Do not run destructive `reset` unless explicitly approved; if used, take fresh DB backup first.
   - verify seeded data counts/dashboard/snapshots/statuses as in Section 9.4; confirm no real external email was sent (queued rows/capture transport only).
6. **Run live smoke and acceptance verification:**
   - baseline ERP smoke: existing admin/tenant logins, tenant switcher, dashboard/company profile/users/email queue/localization in `en` and `bn-BD`, existing routes still healthy;
   - execute the live CRM black-box plan (API + Playwright UI) against `demo.erp.radiowavehub.com` and `demo1.erp.radiowavehub.com` (plus platform module registration); record case IDs/status/evidence in gitignored `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md`; include API statuses/error codes/totals, dashboard exact numbers, price snapshots, immutable sent records, approval/SOD/hash, expiry boundary, concurrent acceptance/Lost/idempotency, cross-tenant 404, audit/correlation, PDF/hash, BDT/Dhaka, Bangla/English and responsive/keyboard checks, and bulk seed counts; save raw evidence files outside git;
   - if any valid defect: fix on `feature/crm-quotations-module`, rerun full local regression, commit, rebuild/redeploy with a new backup stamp, retest failed cases plus regression sweep, update report/logs; repeat to closure.
7. **Post-acceptance cleanup/state:** restore any temporary settings/test data changed during checks; disable `Crm__DemoData__Enabled` if it is not required to remain on (or document PO decision); leave approved Acme/Bulk seed data in DEMO/DEMO2 for reviewer verification; confirm all three domains healthy and report/credential files remain untracked.

### 10.3 Rollback / recovery

- **Application rollback:** stop `erp-core-api.service`, restore `/opt/erp-core/api` and `/opt/erp-core/web` from `/opt/erp-backups/abp-full-<pre-deploy stamp>`, start service, verify `/health/ready` on all domains.
- **Database/migration rollback:** CRM schema is additive; if migration/seed causes issues, restore the verified pre-migration SQL Server backup (documented path/stamp) or (if approved by DBA/PO and schema remains backward-compatible) keep additive tables and disable module routes via entitlement. Never drop/alter core tables; record chosen recovery action in gitignored report and module audit.
- **Feature/module switch:** disabling `module:crm.quotations` entitlement/module blocks CRM APIs/jobs/reports and hides CRM navigation without deleting CRM data; `Crm__DemoData__Enabled=false` closes the guarded seed endpoint immediately.

### 10.4 Merge to main / release

- Only after PO accepts test-server verification and the black-box report: merge `feature/crm-quotations-module` to `main` with `--no-ff` (after syncing with `origin/main` and PR/branch review), rerun full local regression on the merged head, push `main`, optional release tag e.g. `crm-v1.0.0` after release gate; append module/root AI-DLC state/audit entries; update `docs/architecture/ERP_Core_Platform_Implemented_Features_Knowledge.md`, `docs/api/openapi.yaml`, README/ops docs, and retrospective. Do not commit gitignored test reports, credentials, `.env`, or unrelated plan modification.

---

## 11. Risks and Mitigations

| Risk | Mitigation |
|---|---|
| Spec originally assumed standalone D-01 while CRM must be an ERP module | D-CRM-01 confirmed as ERP multi-tenant module `crm.quotations`; carry the deviation register and tenant column/RLS/reuse requirements from spec section 4.4 into Requirements and Design; no standalone code path |
| Price/approval integrity broken by lifecycle edits | Snapshot prices, content hash, immutable Sent records, server-only totals, domain/DB constraints, named tests |
| Concurrency/race acceptance/Lost/send | DB deal/quotation row locks, filtered unique accepted index, rowversion, atomic UoW, injected failure rollback tests, concurrency SQL tests |
| Idempotency/duplicate email/notification/win | 30-day scoped idempotency, outbox-only email, unique keys, acceptance transaction/idempotency tests |
| Tenant leakage/ownership mistakes | TenantId + EF filters + SQL RLS + API ownership 404 + route-by-route tests; DEMO vs DEMO2 isolation tests |
| Expiry/month timezone boundary bugs | UTC storage + Dhaka conversion helper, synchronous expiry acceptance check, idempotent expiry worker, fixed-clock tests, boundary tests |
| UI/dashboard inconsistencies or untranslated strings | Shared/module i18n bn-BD/en resources, lint/architecture tests for hardcoded strings, Playwright bilingual, BDT lakh/Dhaka format tests |
| Bulk dummy data polluting exact scenarios | Deterministic seed profiles, DEMO=AcmeScenario / DEMO2=BulkVolume split, idempotent seed keys, guarded test-only endpoint/flag, reset disabled by default, capacity pre-check |
| Test-server deployment regression or migration/data loss | Additive migration/seed, verified SQL DB backup before migration plus `/opt/erp-backups/abp-full-<stamp>` app backup, full existing core regression suites before/after deploy, module disable switch, documented rollback runbook |
| Blocking/timed-out deploy or bad health | Poll `/health/ready` on all 3 domains, check systemd/journal logs, rollback script tested, no silent failure; record backup stamps/evidence in gitignored report |
| BMAD/agy gate timing | One specialist per fresh chat; after each batch `bmad-review` + `agy` issue log closure; pre-release sweep; block gates on unresolved valid findings |
| Scope creep (invoices/payments/discounts/taxes) | Explicit out-of-scope list in requirements/design/DoD/tests; reject additions unless PO changes scope |

---

## 12. Definition of Done (Module Acceptance)

- All 73 mandatory FRs implemented and mapped to named tests; 26 recommended items either implemented or explicitly documented/deferred with PO approval; all 22 BRs, 16 NFRs, 25 edge cases, 9 settings and D/OQ decisions covered.
- All 88 `AT-*` tests pass; all existing core suites remain green (baseline on `main` at `91d4b9c`: 134 API, 25 unit, 26 architecture, 25 Angular); architecture/security/localization/RLS/idempotency/concurrency/PDF/audit tests pass; coverage floors (≥80% API/domain line, ≥65% console) and zero build/lint/format errors.
- Manual Won impossible on every route; Sent records immutable; prices survive price-list changes/PDFs; expired cannot be accepted even if the job is late; acceptance/Lost/send atomic/idempotent/concurrency-safe; dashboard exact definitions and December seed scenario; audit append-only with correlation; all APIs reject cross-tenant access and ownership returns 404 while role denial returns 403.
- CRM is registered as ERP module `crm.quotations` with manifest/entitlement/permissions/navigation/settings/localization/email templates/numbering; existing ERP routes/tenant switcher/Bangla localization remain healthy.
- Angular CRM screens complete in `bn-BD` and `en`, responsive/keyboard usable, permission-filtered, no hardcoded strings; Playwright E2E flows pass.
- Deployed to test server with pre-deploy app + SQL database backup/rollback evidence; CRM module registered/enabled; Acme scenario in DEMO and bulk dummy data in DEMO2 seeded idempotently through guarded mechanism; live black-box plan/report complete (report gitignored); no secrets/credentials/test reports in git.
- All AI-DLC/BMAD gates approved with `agy` evidence and issue log closed/waivered; OpenAPI/implemented knowledge/ops docs updated; feature branch merged to `main` only after test-server acceptance.

---

## 13. Approval Needed to Start Phase 1

Please review this v1.1 plan and reply with approval or changes. **D-CRM-01 is already confirmed** (ERP multi-tenant module `crm.quotations`); remaining confirmations requested:

1. **Remaining decisions:** D-CRM-02/OQ-01 acceptance actor/evidence channels; OQ-03 15×24h validity; OQ-07 no self-approval default; OQ-04/OQ-06/OQ-08/OQ-09/OQ-10/OQ-11 defaults in Section 4.
2. **Bulk dummy data profiles/counts/placement:** confirm DEMO = `AcmeScenario` (exact December 2026: 7 won, BDT 420,000, 7 accepted of 18 sent) and DEMO2 = `BulkVolume` (~100-120 customers, 50 products, 500 deals, ~900 quotes, 20-25 salesperson users) in Section 9; adjust counts if desired.
3. **Test-server scope/accounts:** confirm deploying to existing DEMO/DEMO2 test server and creating dedicated seeded CRM test accounts (Rahim, Karim, Director, CRM Admin; bulk users) with credentials only in gitignored `CREDENTIALS.md`.
4. **Plan approval:** approve this execution plan so Phase 0/1 can start with AI-DLC module workspace creation, BMAD Requirements specialists (Mary/John) in fresh chats, and `agy` verification. No application code, migration or solution changes start before Application Design and Units Generation gates are approved.

**Suggested reply format:** `Plan approved (or changes: ...); decisions confirmed: ...; bulk placement/counts: ...; test-server accounts: ...`.

**Next action after your approval:** P0 setup (module AI-DLC workspace/state/audit, confirm tool/`agy` check, commit plan baseline on `feature/crm-quotations-module`) -> P1 Requirements Analysis with designated BMAD specialists -> `bmad-review` + `agy` closure before Requirements gate.
