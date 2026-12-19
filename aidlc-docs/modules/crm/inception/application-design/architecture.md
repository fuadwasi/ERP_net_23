# CRM Module Architecture (`crm.quotations`) - Application Design

**Author:** Winston (System Architect, BMAD)
**Date:** 2026-12-19
**Status:** Design batch ready for `bmad-review` and mandatory `agy` verification (pending Application Design gate approval)
**Sources:** CRM spec Revision 0.2, approved CRM BRD/PRD/SRS/stories/decisions/trace/workflow plan, existing ERP architecture/design under `aidlc-docs/inception/application-design/`, `AGENTS.md`/rules, AMD-01..05.

## 1. Context and Module Placement

CRM Quotations & Deal Management is delivered as a tenant-scoped **module of the existing ERP_net_23 modular monolith** (confirmed D-CRM-01; spec D-01 standalone superseded). It follows the existing module pattern (`src/Modules/Erp.Legal*`):

- `src/Modules/Erp.Crm` (`Erp.Crm.csproj`, `ErpCrmModule.cs`): domain marker/contracts dependency only.
- `src/Modules/Erp.Crm.Application` (`Erp.Crm.Application.csproj`, `ErpCrmApplicationModule.cs`): `CrmService` application use cases, domain rules, DTO/service contracts, pure logic helpers; defines one repository interface per aggregate root (`ICrmCustomerRepository`, `ICrmProductRepository`, `ICrmPriceListRepository`, `ICrmSalespersonRepository`, `ICrmDealRepository`, `ICrmQuotationRepository`, `ICrmIdempotencyRepository`, `ICrmNoticeLogRepository`) and Unit of Work usage.
- `src/Modules/Erp.Crm.Infrastructure` (`Erp.Crm.Infrastructure.csproj`, `ErpCrmInfrastructureModule.cs`): `CrmRepository` implementations, `CrmModelConfiguration : IErpModelConfiguration`, `CrmDemoDataSeeder`, CRM PDF/import adapters, DI registrations, mandatory hosted expiry job registration.
- API composition in `src/Erp.Api/EndpointsCrm.cs`, DTO contracts in `src/Erp.Api/ApiContractsCrm.cs`, registered from `ErpEndpoints.cs`. Wiring follows existing Legal pattern with no circular dependency: `ErpInfrastructureModule` depends on `ErpCrmModule` + `ErpCrmApplicationModule` only; `ErpApiModule` and `Erp.DbMigrator` additionally reference/depend on `ErpCrmInfrastructureModule`; `Erp.slnx` and `Erp.Api.csproj`/`Erp.DbMigrator.csproj` include the CRM projects.
- Shared persistence: entities in `src/Erp.Domain/Entities/CrmEntities.cs` deriving `TenantEntity`; `ErpDbContext` exposes CRM `DbSet`s; `CrmModelConfiguration` configures keys/indexes/check constraints; additive EF migration in `src/Erp.Infrastructure/Persistence/Migrations/` applies tables + SQL RLS filter/block predicates for every CRM table. No separate CRM `DbContext`.
- Core additive contracts (no public breaking changes): `IAuditService`/`IAuditRepository` resource-filtered query + Audit `(TenantId, ResourceType, ResourceId, OccurredAtUtc)` index; `ICrmPdfRenderer` (or extended `IPdfRenderer`) for snapshot tables, DRAFT watermark and deterministic metadata/hash; `IBulkImportTypeHandler` plugin contract in BulkImportService for CRM import types; `CrmMetadata` cache feature key/TTL registration; `/api/app/crm` entitlement gate + `module:crm.quotations` feature definition + `IModuleRegistry.IsModuleEnabledAsync` check; `ErpPermissionDefinitionProvider`/DbSeeder permission catalog registration.
- Angular: CRM routes/components under `web/src/app/crm/*`; `web/src/app/proxy/api/crm.service.ts` (`RestService` ABP proxy) for HTTP calls with `PagedApiService` for paged lists; `ApiService` used only for auth/session/tenant state; components must not call `this.api.get/post/put/delete` directly (architecture test). Routes/nav guarded by auth, tenant, module enablement and CRM permissions via extended layout/route guard; reuse shared table/pager/i18n/theme/styles.
- Module registry: `ModuleRegistrations` manifest `crm.quotations` seeded idempotently in `DbSeeder`; permissions/roles `CrmSalesperson`, `CrmSalesDirector`, `CrmAdmin`; DEMO/DEMO2 enabled with `module:crm.quotations` entitlement/tenant enablement.

## 2. Layering and Dependencies

API -> Application (`CrmService`) -> contracts/repositories (one interface per aggregate root, `IUnitOfWork`, `IAuditService`, `INotificationMessageRepository`, `ICommunicationService`, `ICacheService`, `IModuleRegistry`, `IClock`, `ILocaleFormatter`, `ICrmPdfRenderer`/document storage, `IBulkImportTypeHandler`) -> Infrastructure implementations. Domain entities/constants have no EF/API/Infrastructure references. No `DbContext` in API/Application; repository methods expose aggregate methods/paged projections, not `IQueryable`. Cross-cutting core contracts are reused; no cross-module internal references. Background expiry and demo seeding create a fresh DI scope/connection per tenant before setting tenant context so SQL `SESSION_CONTEXT`/RLS is always set per tenant.

## 3. Tenant Isolation & Security Architecture

- Every CRM entity derives `TenantEntity` with `TenantId`; `ErpDbContext` global query filter restricts rows for tenant sessions (global/platform-admin bypass only for approved platform/support flows); migration adds strict SQL Server RLS filter/block predicates (`fn_TenantStrictPredicate`) on every CRM table.
- Server-side middleware enforces JWT auth, active user/session/security stamp, validated tenant context, module entitlement `module:crm.quotations`, and endpoint RBAC/resource permissions.
- Ownership/role matrix: Salesperson own deals/quotes; Director all tenant deals/approvals/dashboard/reassign; CRM Admin reference/settings/demo data only; System worker cross-tenant isolation via explicit per-record tenant context. Cross-tenant/missing/not-owned all return 404 `RESOURCE_NOT_FOUND`; role failures 403; validation 422; conflicts 409; unauth 401.
- Responses use stable `{code,message,details,correlationId}`; localized messages via `ILocalizationService`/resource keys; no stack traces/secrets; PDF/evidence/audit/export routes authorized; demo endpoint requires environment flag `Crm__DemoData__Enabled=true` (default false) + `crm.demo_data.manage` + `ResetEnabled` guard + audit.

## 4. Sequence Flow (Quotation to Acceptance) with Text Fallback

```mermaid
sequenceDiagram
  participant S as Salesperson
  participant API as Erp.Api / CRM endpoints
  participant C as CrmService
  participant DB as SQL Server (RLS)
  participant Q as Core email queue/audit
  S->>API: Create deal / Draft quote / add lines
  API->>C: authorized use case + tenant context
  C->>DB: persist snapshots/totals/content hash
  S->>API: Submit/send/accept with Idempotency-Key
  API->>C: validate role/ownership/idempotency/state
  C->>DB: transaction lock deal/quotation, write transitions
  C->>Q: queue notification/email + append audit (same UoW)
  DB-->>API: commit / conflict rollback
  API-->>S: response or stable error code
```

**Text fallback:** Salesperson calls CRM API with tenant session; CrmService validates permission/ownership/validation, persists snapshots/totals/hashes, uses Idempotency-Key where applicable, locks deal/quotation rows in transaction, transitions states, queues notifications/emails via core communication and appends audit in same UoW; commit or rollback returns success/stable error. Director/dashboard/PDF/notification flows reuse authorized projections/core services; system expiry job updates due Sent quotes idempotently.

## 5. Failure, Resiliency, Observability

Transactions for send/accept/Lost/approval protect invariants; rollback on failure; idempotent retry keys; expiry job idempotent and safe to rerun; email dispatcher core retry/backoff/dead-letter; audit stored same transaction. Health/readiness uses core `/health/ready`; structured logs include correlation ID, no secrets/PII beyond name/contact; metrics expose request/status/duration plus CRM module health via core; errors sanitized.

## 6. Test Architecture Summary

Unit (pure fakes) for all 22 BRs/pricing/approval/expiry/state/idempotency/helpers; architecture tests for layering/module/no direct SMTP/cache confinement/migration/RLS parity; real SQL Server API tests for all routes/roles/tenant/RLS/concurrency/rollback/idempotency/dashboard/PDF/audit/bulk/demo; Angular component/service tests + lint/build; Playwright bilingual flows for 9 C.5 scenarios; security/dependency/clean-clone checks. Never EF InMemory for persistence/RLS.

## 7. Decisions / ADRs
See `inception/application-design/adr/ADR-0001..0003`; D-CRM-01 confirmed; D-CRM-02..20 recorded in requirements decisions. Deviations from spec D-01 standalone captured in ADR-0001.

BMAD agent: Winston
