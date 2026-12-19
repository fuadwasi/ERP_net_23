# CRM Module Construction Implementation Evidence

**Module:** CRM Quotations & Deal Management (`crm.quotations`)  
**Date:** 2026-12-19  
**Branch:** `feature/crm-quotations-module`  
**Author/Implementer:** Amelia (BMAD Developer)

## 1. Delivered Units and Code Map

- **U-CRM-01 (module foundation/data/RLS/catalog):** `src/Modules/Erp.Crm` (`ErpCrmModule.cs`), `Erp.Crm.Application` (`CrmContracts.cs`, `CrmService.References.cs`, `CrmService.cs`), `Erp.Crm.Infrastructure` (`CrmModelConfiguration.cs`, `CrmRepositories.cs`, `ErpCrmInfrastructureModule.cs`), `src/Erp.Domain/Entities/CrmEntities.cs`, `ErpDbContext` DbSets + shared query filters, additive migration `20261218204043_CrmQuotationsModule` with all CRM tables/indexes/checks/RLS predicates/FK, `DbSeeder.Crm.cs` permissions/roles/manifest/entitlement/localization/templates, `ErpPermissionDefinitionProvider`/`ErpFeatures`/`ErpApiModule`/`Erp.DbMigrator`/`ErpInfrastructureModule` wiring, `/api/app/crm` entitlement gate with `IModuleRegistry.IsModuleEnabledAsync`.
- **U-CRM-02 (deals and Draft quotations):** `CrmService.Deals.cs`, `CrmService.Quotations.cs`, `EndpointsCrm.cs`, `CrmPolicies.cs` (integer quantity validation, server totals, deterministic content hash/variance, price snapshots, refresh preview/apply, warnings for removed price-list items, sequential versioning, ownership 404 filtering), reference/settings APIs.
- **U-CRM-03 (send/approval/expiry/lifecycle/audit):** `CrmService.Approvals.cs`, `CrmService.Audit.cs`, `CrmService.Pdf.cs`, `CrmExpiryJob.cs`; threshold strictly `> 100000`; hash-bound approvals; reject comments; `APPROVER_IS_CREATOR` with audited sole-director override setting; send idempotency; reject/withdraw/discard; 15×24h validity; mandatory hosted expiry worker with per-tenant scope and dedupe `CrmNoticeLog`; audit projections via additive resource-filtered audit query/index.
- **U-CRM-04 (acceptance/Lost/concurrency/idempotency):** `CrmService.Acceptance.cs`, `CrmService.Deals.cs` (mark-lost/reassign); deal row `UPDLOCK/ROWLOCK` transaction serializing accept/Lost, atomic Win + Accepted + cancel Draft/Sent versions with `AcceptedOtherVersion`, deal Lost -> Withdrawn `DealLost` / Draft Cancelled `DealLost`, synchronous expiry refusal, 30-day scoped idempotency table with replay/reuse conflict/upsert.
- **U-CRM-05 (dashboard/PDF/notifications):** `CrmService.Dashboard.cs` (Asia/Dhaka calendar-month UTC boundaries, won deals/value, accepted/sent raw counts, same-month % labelled, pipeline, lost by reason, needs reassignment + drill metrics), `CrmPdfRenderer.cs` (QuestPDF snapshot tables, Bangla font, DRAFT watermark, stored hash/document key, draft regeneration on content change), core `ICommunicationService` queued email + in-app `NotificationMessage` templates and dedupe.
- **U-CRM-06 (Angular CRM UI/localization/guard):** `web/src/app/proxy/api/crm.service.ts` (`RestService` + `PagedApiService`), `crm.guard.ts` (auth, tenant, module `crm.quotations` enablement, CRM permission, route permission), `web/src/app/crm/crm-deals.component.ts`, `crm-deal-detail.component.ts`, `crm-approvals.component.ts`, `crm-dashboard.component.ts`, `crm-reference.component.ts`, `crm-format.ts` (BDT lakh grouping/Bangla numerals/Asia/Dhaka), i18n bn-BD/en keys, routes and filtered navigation links.
- **U-CRM-07 (bulk import/demo data/ops):** `IBulkImportTypeHandler` extension in shared `BulkImportService` + four CRM handlers (`crm-customers`, `crm-products`, `crm-price-list-items`, `crm-salespeople`) with templates/validation/dry-run/error reports/Bangla UTF-8, `CrmDemoDataSeeder` deterministic idempotent `AcmeScenario` (DEMO-compatible exact Dec 2026 dashboard) and `BulkVolume` (100 customers/50 products/4 price-list versions/500 deals/900 quotations/2500 lines/150 approvals/100 evidence), guarded `POST /api/app/crm/admin/demo-data` with env flag/Reset guard/permission/audit/capacity precheck.

## 2. NFR / Platform Rule Verification

- **Tenant isolation/RLS:** all 14 CRM entities derive `TenantEntity`, EF global query filter applies, migration adds `TenantStrictPolicy` FILTER+BLOCK predicates on all 14 tables (verified in live test DB: 28 predicates); all repository queries filter tenant explicitly; cross-owner/tenant returns 404 `RESOURCE_NOT_FOUND`.
- **Auth/SoD/security:** JWT active user/session/security stamp middleware unchanged; every endpoint calls service permission checks; permission/ownership failures 403/404; sensitive secrets never stored; no direct SMTP/provider references in CRM module (architecture test); raw SQL only parameterized; validation stable codes.
- **Transactional integrity:** acceptance/Lost/send transactions with deal/quotation locks; idempotency rows persisted in transaction; rollback verified by constraint failure during development and concurrent HTTP acceptance test (`200/409` exactly one win).
- **Email outbox:** notifications call `ICommunicationService.EnqueueLocalizedAsync(..., deferSave: true)` inside same UoW; no inline provider send.
- **Cache:** safe reference DTO/settings caching through `ICacheService` feature `CrmMetadata` (default TTL registered); explicit invalidation on reference/settings writes; no deals/quotations/approvals/evidence/audits/secrets cached; no direct `IMemoryCache` outside core.
- **Localization/time/currency:** bn-BD/en translations for new UI keys and API error resources; templates localized; BDT decimal(18,2), lakh formatting; UTC storage and Asia/Dhaka display/month boundaries; PDF embeds Noto Sans Bengali.
- **Audit:** all mutations append to core hash-chained append-only `AuditEvents` via `IAuditService` in same transaction; correlation ID shared across acceptance/win/cancellation rows; expiry uses system actor (no user).
- **Hygiene:** small typed commits, no AI co-author lines, no committed reports/credentials/secrets/course material; migration additive except audit index and seed rows.

## 3. Commands and Results (2026-12-19)

- `dotnet build Erp.slnx -c Release` — succeeded.
- `dotnet test tests/Erp.UnitTests/Erp.UnitTests.csproj -c Release` — **37/37 passed** (baseline 25 + 12 CRM policy cases).
- `dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj -c Release` — **30/30 passed** (baseline 26 + 4 CRM architecture tests).
- `dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj -c Release` — **148/148 passed** (baseline 134 + 14 real-SQL CRM API/integration facts covering references/settings/entitlement, lifecycle/approval/SoD/idempotency, Lost/reassign/finality, atomic acceptance/concurrency/rollback injection/Lost race/same-key replay/cross-tenant document denial/zero-diff refresh retention/expiry job notices/dedupe/ownership, cache invalidation, Acme seed/dashboard/PDF status regeneration/bn-BD Unicode/notifications, bulk CSV import, BulkVolume seed/isolation).
- `web`: `npm run build` succeeded; `npm test -- --watch=false` — **33/33 passed** (baseline 25 + 8 CRM specs); `npm run lint` — 0 errors; CRM folder line coverage **73.2%** (68.7% incl. guard + proxy); `npm run format:check` — our CRM/new files pass with `.prettierrc` `endOfLine: auto`; remaining baseline files still have pre-existing style differences (not introduced by CRM).
- `e2e`: `npx playwright test tests/crm-flows.spec.ts` — **2/2 passed** against real SQL Server-seeded API + Angular dev server; `npm run lint` — 0 errors.
- `dotnet format whitespace Erp.slnx` applied repository-wide; `dotnet format Erp.slnx --verify-no-changes` passes.
- `Erp.DbMigrator --recreate --crm-demo-seed DEMO AcmeScenario` on a fresh database passed (schema/migration/seed + AcmeScenario created counts).
- E2E config enables guarded CRM demo seed for acceptance tests only (`Crm__DemoData__Enabled=true`); production default remains false.

## 4. Known Scope / Boundaries

- Out-of-scope modules (invoices, payments, delivery, stock, discounts, taxes, customer portal, payroll/leads/marketing) remain absent.
- Independent review remediation: fresh-context review initially found 3 Major defects (cross-tenant evidence document, concurrent same-key idempotency, zero-diff refresh approval invalidation) plus valid minors; all fixed with regression tests, localized-status encoding regression corrected, final re-review PASS (`reviews/bmad-code-review-crm-independent.md`).
- Clean-clone `make install` equivalent (`dotnet restore`; `web`/`e2e` npm ci; Playwright Chromium), build, lint/format, suites and one-command Docker compose verification recorded under operations evidence; `web/.npmrc` (`legacy-peer-deps=true`) added so clean-clone `npm ci` succeeds and `web/Dockerfile` copies it.
- Live test-server deployment and production release are tracked separately under operations/release in `aidlc-state.md`.
