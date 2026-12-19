# CRM Module Production Readiness - `crm.quotations`

**Project:** ERP_net_23 CRM Quotations & Deal Management  
**Date:** 2026-12-19  
**Owner:** Winston (System Architect)  
**Scope:** U-CRM-01..07 on `feature/crm-quotations-module`; additive module over ERP Core Platform.

## 1. Environment Configuration and Secrets

- Module entitlement key: `module:crm.quotations`. Tenant DEMO and DEMO2 entitlements are seeded enabled; production tenants must be explicitly entitled by plan/configuration.
- Guarded demo/bulk seeding: `Crm__DemoData__Enabled` defaults to `false`; `Crm__DemoData__ResetEnabled` defaults to `false`; reset requests are refused with 409 and require an external verified backup workflow.
- Background expiry sweep: hosted worker `crm.expiry-sweep` scans per tenant; default interval configurable, safe idempotent re-runs; notices deduplicated via `CrmNoticeLog` unique `(TenantId, DedupeKey)`.
- CRM role/permission catalog: 22 permissions, roles `CrmSalesperson`, `CrmSalesDirector`, `CrmAdmin`; `TenantOwner`/`TenantAdministrator`/`DemoAdministrator` receive CRM admin/import permissions as seeded; no CRM settings can weaken approval threshold or legal rules.
- Limits/settings are tenant-scoped in `CrmSettings`: approval threshold (default BDT 100,000; approval strictly above), validity days (default 15 x 24h), default currency BDT only, stages Open/Won/Lost, cancel reasons, expiring-soon days (default 3), idempotency lifetime days (default 30), timezone Asia/Dhaka, PDF terms text, sole-director self-approval setting (default `false`).
- Secrets: no CRM credentials or SMTP secrets are stored in source, configuration rows, logs, reports or cache. Seeded CRM demo user passwords come only from environment `Seed__DemoPassword` (never committed); test-server credentials live in gitignored `CREDENTIALS.md`.
- Production external prerequisites remain unchanged from core: bind a real secret manager behind `ISecretStore` and a real SMTP/provider adapter behind `IEmailProviderAdapter`; CRM emails are always queued through `ICommunicationService.EnqueueLocalizedAsync` and dispatched by the core one-minute default dispatcher.

## 2. Data, Tenant Isolation and RLS

- 14 CRM entities derive `TenantEntity`; EF Core global query filters apply and migration `20261218204043_CrmQuotationsModule` adds SQL Server RLS FILTER and BLOCK predicates on all 14 tables (28 predicates) plus `FK_CrmDeals_CrmQuotations_WonQuotationId` and additive audit resource query index `IX_AuditEvents_TenantId_ResourceType_ResourceId_OccurredAtUtc`.
- Ownership: `Salesperson` sees/edits own deals/quotations; `CrmSalesDirector` accesses all tenant deals and approves; `CrmAdmin` manages references/settings/demo data and has no deal permissions; cross-owner and cross-tenant requests return 404 (anti-enumeration); permission failures return 403.
- Server-computed totals, line totals, content hash and immutable snapshots; sent quotations immutable; explicit refresh-prices preview/apply with differences/warnings; removed price-list items surface warnings.
- Approval: required above threshold; approval bound to content hash and invalidated on content change; self-approval refused with audited sole-director override only when the optional setting is enabled and no other active director exists.
- Acceptance/Lost: deal row `UPDLOCK/ROWLOCK` serializes acceptance, Lost and concurrent races; acceptance atomically marks Won, records evidence, cancels other Draft/Sent versions with `AcceptedOtherVersion`; Lost requires valid reason (Other text required) and is final; synchronous expiry refusal plus idempotent expiry worker; evidence documents validated for tenant ownership (cross-tenant or missing returns 404).
- 30-day scoped idempotency: key row `(TenantId, Key, OperationScope, ActorUserId)` reserved inside the transaction before the action so concurrent same-key retries serialize on the unique index and the loser replays the winner response; differing request body returns 409 `IDEMPOTENCY_KEY_REUSED`.
- Audit: every mutation appends to core hash-chained append-only `AuditEvents` in the same transaction; acceptance/win/cancellation share correlation metadata; system expiry audit uses no user actor.

## 3. Dashboard, PDF, Notifications and Localization

- Director dashboard uses Asia/Dhaka calendar-month UTC boundaries with exact Acme scenario verified for December 2026: 7 Won deals, BDT 420,000 total won value, 7 Accepted of 18 Sent (`7 of 18`), pipeline, lost-by-reason distribution, needs-reassignment and drill metrics.
- PDF renders from server-side snapshots with embedded Noto Sans Bengali; Draft PDF carries `DRAFT` watermark; Sent/Accepted copies regenerate without watermark; cache key includes content hash, status, locale, terms hash and party/company display names; Bengali PDF statuses and seeded resources verified with Unicode assertions.
- Notifications: in-app `NotificationMessages` plus queued localized email templates `CrmApprovalRequested`, `CrmApprovalDecided`, `CrmDealWon`, `CrmExpirySoon`; approval decision labels localized (bn-BD/en), expiry-soon date formatted Asia/Dhaka; dedupe keys prevent duplicate emails/notices; no inline SMTP/provider use.
- Cache: low-churn references/settings cached via `ICacheService` feature `CrmMetadata` (TTL 600s); explicit invalidation on CRM reference/settings writes, demo seed and `crm-*` bulk imports; deals/quotations/approvals/evidence/audits/secrets are never cached; direct `IMemoryCache` confined to core cache implementation.

## 4. Local Verification Evidence (2026-12-19)

- `.NET` Release build succeeded; Unit 37/37; Architecture 30/30; API real SQL Server 148/148 (clean post-commit run ~1m21s).
- Angular Vitest 33/33, production build succeeded, ESLint/Prettier pass; CRM Playwright flows 3/3 (reference CRUD + en/bn-BD switch, protected dashboard route, Acme exact dashboard/deep-link/approvals/deals).
- Fresh database `Erp.DbMigrator --recreate --crm-demo-seed DEMO AcmeScenario` passed (schema/migration/RLS/catalog/exact Acme seed).
- `dotnet format Erp.slnx --verify-no-changes`, `web` lint + `format:check`, `e2e` lint + `format:check` pass.
- Independent fresh-context code review initially found 3 Major defects (cross-tenant evidence document, concurrent same-idempotency-key replay, zero-diff refresh-prices approval invalidation) plus valid minors; all fixed with real-SQL regression tests, encoding regression corrected, final independent verdict PASS (`aidlc-docs/modules/crm/reviews/bmad-code-review-crm-independent.md`). Post-reset `agy` final verification PASS (`20261219-construction-final3.md`, `final4.md`; AGY-CRM-066..076 closed).
- Clean-clone verification passed from fresh clone at `5b26ea0` (build/format/Unit 37/Arch 30/API 148/web 33+lint/format/build/full Playwright 18/18 fresh DB). Docker images build and compose config is valid; runtime `docker compose up` could not start Linux containers on this workstation (Docker Desktop/WSL `Created` limitation), verify on a healthy Docker/CI host before go-live.
- Dependency checks: `dotnet list Erp.slnx package --vulnerable --include-transitive` reports no vulnerable packages; `e2e` npm audit 0 vulnerabilities; `web` npm audit reports 4 high advisories in dev-only `@abp/ng.schematics` transitive tooling (`tar`, `zod`, MCP SDK) outside shipped runtime; dependency refresh tracked as a non-blocking maintenance item with no runtime exposure.

## 5. Observability and Operations

- Core `/health`, `/health/ready` (database + dispatcher heartbeat), `/metrics` continue to cover the host; CRM actions emit standard structured logs with correlation IDs and audit rows with safe metadata.
- Runbooks under `aidlc-docs/modules/crm/operations/runbooks/`: module enablement/rollback, additive migration/backup, guarded demo data, expiry/notices, PDF/document storage, queued email/audit/cache/support.
- Recommended alerts: readiness failing > 2 min; CRM expiry job failures or no sweep heartbeat; CRM queued email dead-letter/backlog growth; repeated 5xx on CRM routes; audit verify failure; seed endpoint invoked unexpectedly (should return 403 unless explicitly enabled in test window).

## 6. UAT Scenario Coverage

| Scenario | Evidence | Status |
|---|---|---|
| Threshold exactly 100,000 vs 100,001 approval and hash-bound approval/SoD | `CrmQuotationLifecycleApiTests`, unit `CrmPolicyTests` | Passed |
| Atomic acceptance, cancellation of other versions, rollback injection, concurrency, idempotent replay | `CrmAcceptanceExpiryApiTests` (real SQL Server) | Passed |
| Lost reason/finality, Lost-vs-Accept race, director reassignment | `CrmAcceptanceExpiryApiTests`, `CrmQuotationLifecycleApiTests` | Passed |
| Expiry synchronous refusal + idempotent worker notices/dedupe | `CrmAcceptanceExpiryApiTests` | Passed |
| Dashboard exact December 2026 7/BDT 420,000/7 of 18 + Dhaka boundaries | `CrmDemoPdfApiTests` + live verification | Passed |
| PDF snapshot/hash/DRAFT watermark/Draft-to-Sent regeneration/bn-BD status | `CrmDemoPdfApiTests` | Passed |
| Queued-only email/notifications templates | `CrmDemoPdfApiTests`, `CrmAcceptanceExpiryApiTests` | Passed |
| Tenant/ownership/role 403/404 isolation and RLS 14 tables | `CrmReferenceSettingsApiTests`, `CrmArchitectureTests`, DB assertions | Passed |
| Bulk CSV/XLSX import validation/templates/cache invalidation | `CrmBulkImportDemoApiTests` | Passed |
| Guarded AcmeScenario/BulkVolume seeds/idempotency/capacity | `CrmBulkImportDemoApiTests`, `CrmDemoPdfApiTests`, fresh DB CLI seed, live verification | Passed |
| Bangla/English UI/error/PDF/formatting/BDT/Dhaka | Angular specs + Playwright en/bn-BD switch + PDF Unicode assertions | Passed |

## 7. Open / External Items

- Qualified Bangladesh legal/compliance sign-off for legal rule packs remains an external human prerequisite from the core platform; CRM does not add legal rule content.
- Production secret manager and real SMTP/provider adapter remain external bindings; capture email transport is the reference test transport.
- `web` dev-only `@abp/ng.schematics` transitive npm advisories (4 high) are accepted for this release with no shipped runtime exposure; queue dependency refresh.
- Dashboard currently loads tenant deals/quotations and filters in memory; index-backed tenant predicates are used in repositories, and a SQL-projection optimization remains a performance backlog item for very large tenants.
- First-time concurrent PDF generation relies on retry if two requests race the unique PDF record index; low-risk operational residual documented for follow-up.

BMAD agent: Winston
