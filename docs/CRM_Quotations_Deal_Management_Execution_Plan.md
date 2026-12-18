# CRM Quotations & Deal Management — Full Execution Plan (Draft for Review)

**Status:** DRAFT — awaiting Product Owner review and decision confirmation before any AI-DLC design or application code
**Date:** 2026-12-18
**Branch:** `feature/crm-quotations-deal-management` (created from updated `main` at `7351b3b`)
**Governing specification:** `docs/CRM_Quotations_Deal_Management_Complete.md` (Revision 0.2 governs; Appendix Z is traceability only)
**Delivery method:** AWS AI-DLC v1.0.0 rules (unchanged) + BMAD specialists + `bmad-review` + mandatory `agy` verification + real SQL Server/API/UI tests + controlled test-server deployment + bulk dummy data seeding
**Current main status:** Local `main` synced to `origin/main` at `7351b3b` (all completed ERP core/tenant work pushed). No CRM application code, migration, or schema has been created yet.

---

## 1. Executive Summary

This plan delivers the CRM Quotations & Deal Management module end to end:

1. Convert the supplied CRM specification into AI-DLC/BMAD requirement, story, design, unit and test artifacts with recorded gates and `agy` evidence.
2. Implement the module as a tenant-scoped ERP module (`crm.quotations`) integrated with the existing platform's identity, RBAC, localization, audit, email queue, PDF, numbering, caching, module registry and bulk-import foundations — unless the Product Owner selects the standalone option (see Decision D-CRM-01 below).
3. Implement all 73 mandatory functional requirements, 22 business rules, 88 acceptance tests (`AT-*`), 25 edge cases and the required UI/API/PDF/dashboard behavior.
4. Verify locally with pure unit tests, architecture tests, real SQL Server API/integration tests, Angular tests/build and Playwright E2E.
5. Deploy to the existing test server (`demo.erp.radiowavehub.com` / `erp.radiowavehub.com`), apply additive CRM migrations/seed, insert deterministic Acme scenario data plus bulk dummy data through a guarded seeding mechanism, and execute a live black-box test plan/report.
6. Merge the completed feature branch back to `main` only after test-server verification and Product Owner approval.

The specification defines two assumed product decisions that must be confirmed before Requirements/Design (D-01 deployment model and D-02 acceptance). Section 4 records proposed defaults and the recommendation for this ERP deployment.

---

## 2. Scope Baseline

### 2.1 Governing input

- Source: `docs/CRM_Quotations_Deal_Management_Complete.md`
- Revision 0.2 is authoritative; where Revision 1.0 differs, 0.2 wins.
- Currency `BDT` (`decimal(18,2)`), UTC storage, `Asia/Dhaka` business dates/months and display, Bangla (`bn-BD`) + English (`en`) first-class UI/messages/PDFs/templates.

### 2.2 Requirement counts to trace

| Area | Count | Notes |
|---|---:|---|
| Functional requirements in governing text | 99 (73 mandatory + recommended) | `FR-DEAL`, `FR-QUO`, `FR-LIFE`, `FR-APP`, `FR-EXP`, `FR-ACC`, `FR-REJ`, `FR-FIND`, `FR-DASH`, `FR-PDF`, `FR-NOT`, `FR-AUD` |
| Business rules | 22 (`BR-01`..`BR-22`) | Server/domain + DB constraints |
| Non-functional requirements | 16 (`NFR-01`..`NFR-16`) | Security, reliability, audit, performance, localization, accessibility |
| Acceptance tests | 88 (`AT-*`) | `DEAL` 11, `QUO` 14, `LIFE` 8, `APP` 12, `EXP` 8, `ACC` 12, `LOST` 4, `SEC` 7, `AUD` 3, `DASH` 6, `PDF` 3 |
| Edge cases | 25 (`E-01`..`E-25`) | Includes concurrency, stale approvals, expiry boundary, Dhaka month boundary, manual-Won attempts |
| Decisions / settings | D-01..D-11, OQ-01..OQ-11, 9 settings | Settings audited, changes never rewrite sent quotation history |

### 2.3 Explicitly out of scope (must stay absent)

Invoices, payments, delivery, stock, discounts, taxes, per-line price overrides, multi-currency, customer self-service portal (D-02), payroll, lead generation, marketing, customer service, reopening Lost deals in v1, intermediate deal stages unless OQ-09 changes.

---

## 3. Current Repository Baseline and Branch Hygiene

- `main` is up to date with `origin/main` at `7351b3b` (`fix: tenant QA hardening...`).
- Feature branch `feature/crm-quotations-deal-management` is created from `main`.
- New module spec `docs/CRM_Quotations_Deal_Management_Complete.md` and this plan are committed on the feature branch; the unrelated pre-existing modification to `docs/testing/ERP_Core_Platform_BlackBox_Feature_Test_Plan.md` is left untouched.
- AI-DLC rules in `.aidlc/aidlc-rules/` are never edited.
- Existing `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` remain append-only for core history; new module artifacts will live under `aidlc-docs/modules/crm/` and CRM gate/audit entries will be appended to the root audit/state at each approved gate.
- No CRM application code, EF migration, solution skeleton or schema changes are allowed until Application Design and Units Generation gates are approved.

---

## 4. Decisions Requiring Product Owner Confirmation

### 4.1 Proposed defaults / recommendation

| Decision | Proposed default for this ERP build | Why / effect if changed |
|---|---|---|
| **D-CRM-01 / D-01 / OQ-02: deployment model** | **ERP multi-tenant module `crm.quotations`** inside `ERP_net_23`, tenant-scoped (`TenantId` on all CRM tables), reusing ERP identity, roles/ABAC, localization, audit, queued email, documents/PDF, numbering, caching and module registry. Reference masters (customers/products/price lists/salesperson profiles) are owned by CRM because ERP has no customer/product/price-list master yet; salesperson links to existing `User`/`TenantMembership`. | The module is deployed to the existing test server and must follow ERP rules. Standalone single-company/no-tenant-column option would require a different auth/DB/UI deployment and loses ERP integration. **This is the only blocking architectural choice; if you want standalone instead, the plan/design must be revised before Phase 1.** |
| **D-CRM-02 / D-02 / OQ-01: acceptance actor/evidence** | Salesperson (own) or Sales Director (any tenant deal) records acceptance with evidence type + evidence reference; optional uploaded signed copy via core Documents; channels: `SignedCopy`, `Email`, `PhoneNote`, `Other`. Customer self-service deferred. | If acceptance is Director-only or evidence type list differs, permission matrix/tests/API change. |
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

Before Phase 1 starts, please confirm:

1. **D-CRM-01:** integrate as ERP multi-tenant module inside `ERP_net_23` (recommended) — yes/no.
2. **D-CRM-02/OQ-01:** acceptance recorded by salesperson/director with evidence reference/optional uploaded file; confirm channels.
3. **OQ-03:** 15 × 24-hour validity from `SentAt`.
4. **OQ-07:** disallow own approval by default (even sole Director) or allow via audited setting.
5. **OQ-04 / OQ-08 / OQ-09 / OQ-10 / OQ-11:** confirm defaults above.
6. **Bulk dummy data volume/profile:** confirm Acme scenario + bulk volume defaults in Section 9 (or adjust counts).
7. **Test-server target/accounts:** confirm deploying to existing DEMO/DEMO2 test server with dedicated seeded CRM test accounts (Rahim salesperson, Karim salesperson, Director, CRM Admin), credentials in gitignored `CREDENTIALS.md`.

---

## 5. Target Architecture & Integration Design (Proposed)

### 5.1 Module placement and boundaries

Following existing modular monolith conventions:

- Domain/entities/project: `src/Modules/Erp.Crm` (`Erp.Crm.csproj`)
- Application services/contracts: `src/Modules/Erp.Crm.Application`
- Infrastructure (EF model configuration, repositories, adapters, seeder): `src/Modules/Erp.Crm.Infrastructure`
- API composition: `src/Erp.Api/EndpointsCrm.cs` registered in `src/Erp.Api/ErpEndpoints.cs`; contracts in `ApiContractsCrm.cs` (or additive contract file); no controller/application reference to `DbContext`; application depends on contracts/abstractions; repository per aggregate + Unit of Work.
- Shared persistence: `ErpDbContext` via an `IErpModelConfiguration` registration in `Erp.Crm.Infrastructure`; single migration chain under `src/Erp.Infrastructure/Persistence/Migrations/`; fresh + existing test DB migrations verified.
- DI/module registration: add CRM module dependency to `ErpApiModule`, `ErpApplicationModule`, `Erp.Infrastructure` / DbMigrator as appropriate; register `ErpCrmModule`/service registrations; ensure DbMigrator sees the module configuration.
- Angular: CRM routes/components under `web/src/app` with generated/typed proxy layer, route guards and permission-filtered sidebar entries; reuse shared pager/table bar/i18n/theme/formatting.
- Tests: `tests/Erp.UnitTests/Crm*`, `tests/Erp.ArchitectureTests/Crm*`, `tests/Erp.ApiTests/Crm*`, Angular specs, `e2e/tests/crm-*.spec.ts`.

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

- Save command, full prompt and raw output under `aidlc-docs/modules/crm/reviews/agy/{yyyyMMdd-HHmm}-{batch}.md`.
- Maintain `aidlc-docs/modules/crm/reviews/agy/issue-log.md` with `AGY-CRM-xxx`, severity, file/section, issue, disposition, owner, fix reference, re-verified date/status.
- Gate rule: no unresolved valid Finding; Blocking/Major fixed and re-verified; Minor fixed or PO-accepted with rationale; false positives cited; waivers in audit.
- Append CRM state/gate entries to `aidlc-docs/modules/crm/aidlc-state.md`/`audit.md` and append CRM section to root `aidlc-docs/audit.md`/`aidlc-state.md` (append-only; do not rewrite core history).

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
- Secret scan/build artifacts: no credentials/test report committed; gitignored report patterns updated (`docs/testing/CRM_*_Test_Report*.md` or equivalent); existing `.env`/credential rules preserved.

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

- Migration applies cleanly from empty database and upgrades existing schema; seed idempotent; module registration/entitlement; localization/templates seeded; existing core suites remain green (132 API +25 unit +26 architecture baseline).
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
- `npm test -- --watch=false`, lint, format check, production build; coverage target ≥65% console (aim baseline parity).

### 8.5 Playwright E2E (local + test-server smoke)

- Bilingual (`en` and `bn-BD`) browser flows:
  1. Salesperson creates deal, creates draft quote with sofa/cushion, verifies total 63,000, price snapshot survives price list change, sends/creates version.
  2. High-value quote >100,000 -> submit -> Director approves -> salesperson sends; reject-with-comment path.
  3. Acceptance with evidence -> deal Won, other versions cancelled, dashboard updates; Lost with reason; expired acceptance refusal.
  4. Unauthorized salesperson cannot access another's deal/quote/PDF; no manual Won action.
  5. Director dashboard drill-down + PDF download.
- Test against local test stack and deployed test server URL after seed; record evidence in gitignored report.

### 8.6 Black-box live test plan/report

- Create `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md` (88 AT + edge/security/UI cases mapped to spec) and gitignored test report `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md` (ignore rule added).
- Execute live API + browser/Playwright checks on DEMO/DEMO2 test server, record case ID/status/evidence; triage real defects -> fix -> rerun local regression -> redeploy -> retest; keep report untracked per existing policy.
- Evidence includes API status/error codes, calculated totals, snapshot immutability, exact dashboard numbers, cross-tenant 404/403, concurrency/idempotency traces, PDF/hash results, UI screenshots/observations, bulk seed counts.

---

## 9. Bulk Dummy Data Plan (Test Server)

### 9.1 Dataset profiles

**Profile A — Acme Scenario (deterministic, exact spec examples):**

- Reference:
  - Customers: `Mr Hasan` (active, primary example), `Rahman Enterprise`, `Chattogram Traders`, plus inactive test customer for E-01.
  - Products: `SOFA-3S` Sofa `BDT 60,000`; `CUSHION` Cushion `BDT 1,500`; at least 8 more furniture items (dining table, chair, bed, wardrobe, etc.).
  - Price list versions: `ACME-2026` v1 (Sofa 60,000, Cushion 1,500); v2 (Sofa 65,000) to prove existing snapshots stay 60,000 and explicit refresh preview/apply.
  - Salespeople/users: Rahim (Salesperson), Karim (Salesperson), Director (SalesDirector), CRM Admin (CrmAdmin); dedicated test credentials stored only in gitignored `CREDENTIALS.md`, never committed.
- December 2026 Dhaka-month dashboard scenario: exactly **7 Won deals**, total **BDT 420,000**, **7 accepted of 18 sent** quotations in December, plus:
  - one deal won at 30 Nov 2026 23:30 UTC (= 1 Dec 2026 Asia/Dhaka, counted Dec),
  - one quotation sent in November and accepted in December (counted accepted in Dec, not sent in Dec),
  - 18 sent in Dec across statuses (accepted/rejected/expired/withdrawn/cancelled/sent), Draft/Pending/Approved/Rejected approval states, one quote exactly 100,000 no approval, one 100,001/120,000 requires approval,
  - Lost deals with each LostReasonCode including Other text, Open deals with Drafts and outstanding pipeline.
- This profile must support all 9 detailed scenarios in spec C.5 and all AT tests without ad hoc data creation where possible.

**Profile B — Bulk Volume (UI/paging/performance/volume smoke):**

- Targets (configurable): 100–120 customers (active/inactive mix), 50 products, 4 price-list versions, 20–25 salesperson users mapped to DEMO/DEMO2, 500 deals (Open/Won/Lost mix), ~900 quotation versions across all statuses/approval states, ~2,500 lines, ~150 approval records, ~100 evidence records, ~2,500 audit events.
- Use prior months (e.g., Jul–Nov 2026) plus a separate tenant/profile so the exact December dashboard scenario remains verifiable; include enough current-month Open/Sent/Pending items to exercise UI filters without changing exact December AT-DASH numbers if profile loaded on DEMO. Alternative: load BulkVolume on DEMO2 and run cross-tenant isolation + UI/performance checks on both tenants.
- Generate through CRM domain/application services in batches (not raw SQL bypassing rules), preserving price snapshots, hashes, lifecycle statuses, approvals, audit trail; deterministic seed keys/idempotent re-run.

### 9.2 Insertion mechanism

- Implement `CrmDemoDataSeeder` (application/infrastructure service) with idempotent deterministic keys and profiles `AcmeScenario` and `BulkVolume`.
- Automatic idempotent seeding on startup for test/demo tenant(s) when `Seed:DemoTenant=true` and `Seed:CrmDemo=true` (environment/test-server config only; no automatic bulk volume in production).
- Guarded operational endpoint for test server: `POST /api/app/crm/admin/demo-data` with body `{ profile: "AcmeScenario" | "BulkVolume" | "Both", tenantId?/tenant context from session, reset?: false }`; requires authenticated tenant CRM Admin with `crm.demo_data.manage`; enabled only when `Crm:DemoData:Enabled=true` (set in test-server env, default false); audited, idempotent by seed keys, returns counts and summary; `reset` disabled by default/production (destructive reset requires explicit env flag and backup).
- Optional equivalent CLI path in `Erp.DbMigrator` (`--crm-demo-seed DEMO AcmeScenario|BulkVolume`) for automated deployment scripts; primary test-server path can use the guarded endpoint with existing DEMO admin credentials/seeded CRM admin after deploy.
- Verification after seed: API list counts/paging; dashboard exact Acme numbers; price snapshot immutability; at least one pending approval/expired/withdrawn/cancelled state; audit verify; PDF generation; no duplicate rows on second seed; cross-tenant hidden.
- No real personal data; synthetic Acme/Bangladesh demo names; no secrets in seed code or logs.

---

## 10. Test-Server Deployment & Verification Runbook (Post-Gates)

**Test environment baseline:** existing live deployment at `https://erp.radiowavehub.com` (Platform), `https://demo.erp.radiowavehub.com` (DEMO), `https://demo1.erp.radiowavehub.com` (DEMO2); service `erp-core-api.service`; deployment backup convention `/opt/erp-backups/abp-full-<YYYYMMDDHHMMSS>`; existing deploy helpers in local temp (`deploy_abp_full.py`, `erp_ssh_run.py`, `sftp_put.py`) and gitignored `CREDENTIALS.md` for test credentials. Exact prod/test values are never printed/committed.

### 10.1 Pre-deployment checklist

- All gates P0–P7 approved with `agy` issue log closed or documented waivers.
- All local suites green on final code: API tests (fresh real SQL Server), Unit, Architecture, Angular tests/lint/build, Playwright E2E; OpenAPI regenerated; coverage floors met; secret scan clean.
- Migration reviewed: additive new tables/constraints/indexes/RLS only; no unrelated change to existing core tables except permission/module/config/localization seed additions; rollback/backup plan ready.
- Feature branch clean, all tests committed; no reports/credentials/unrelated plan modifications staged; `git status` verified.
- Test-server backup verified writable.

### 10.2 Deploy steps

1. Build production artifacts:
   - `dotnet publish src/Erp.Api/Erp.Api.csproj -c Release -r linux-x64 --self-contained false -o <stage>/api-linux`
   - `npm run build` in `web/` -> copy `web/dist/web/browser/*` to `<stage>/web-dist`
   - package `api-linux` + `web-dist` into update tar.
2. Upload tar + deploy helper to test server via existing SFTP/SSH pattern.
3. Run deploy script: stop `erp-core-api.service`, backup existing `/opt/erp-core/api` and `/opt/erp-core/web` to `/opt/erp-backups/abp-full-<stamp>`, extract new artifacts, chown/chmod, start service.
4. Verify `/health` + `/health/ready` ready (`database:true`, dispatcher fresh, `lastError:null`) on all 3 domains and HTTPS root/API metadata.
5. Migration/seed runs via API startup `InitializeErpDatabaseAsync` (or explicit `Erp.DbMigrator` job): apply new CRM migration, idempotent seed of module manifest `crm.quotations`, CRM permissions/roles, settings/config definitions, localization bn-BD/en resources and email templates, DEMO/DEMO2 module enablement/entitlements and CRM test users. Verify module visible/enabled and no regression on existing data.
6. Seed dummy data (Section 9): run guarded `POST /api/app/crm/admin/demo-data` (or DbMigrator CLI) with `AcmeScenario` for DEMO and `BulkVolume` for DEMO2/DEMO as approved; verify counts/dashboard/idempotent second run.
7. Run smoke/API/UI verification:
   - Login as seeded Salesperson/Director/CRM Admin on DEMO (and DEMO2 cross-tenant check); verify permission-filtered menu/crm routes, en/bn switch, BDT/Dhaka formatting.
   - Execute live black-box plan against `demo.erp.radiowavehub.com` + `demo1` isolation; record in gitignored report; verify exact AT-DASH scenario and snapshot/PDF/hash/approval/acceptance/concurrency/idempotency via API and browser.
8. If valid defects found: fix on `feature/crm-quotations-deal-management`, rerun full local regression, redeploy with new backup stamp, retest failed cases and regression sweep; update report.

### 10.3 Rollback / recovery

- Application rollback: stop service, restore `/opt/erp-core/api` + `/opt/erp-core/web` from pre-deploy backup `/opt/erp-backups/abp-full-<stamp>`, start service, verify `/health/ready`.
- Database: additive migration and seeded test data only; restore DB backup if migration issue; preserve prior DB backup taken with deployment backup; document any down-migration constraints (SQL Server tables retained if rollback app before DB restore).
- Feature flag: disabling `module:crm.quotations` entitlement/module hides/blocks CRM routes without deleting data; guarded demo seed endpoint can be turned off via `Crm:DemoData:Enabled=false`.

### 10.4 Merge to main / release

- Only after PO accepts test-server verification and report: merge `feature/crm-quotations-deal-management` to `main` with `--no-ff` (after re-sync/PR review), rerun regression on merged head, push `main`, optional tag e.g. `crm-v1.0.0`; update `docs/architecture/ERP_Core_Platform_Implemented_Features_Knowledge.md`, OpenAPI, README/ops docs, module AI-DLC state/audit/retrospective. Do not commit gitignored test reports or credentials.

---

## 11. Risks and Mitigations

| Risk | Mitigation |
|---|---|
| Standalone spec vs ERP multi-tenant mismatch (D-01) | Confirm D-CRM-01 before Phase 1; design under Section 4.4 multi-tenant alternative if chosen; trace deviations in decision register/design |
| Price/approval integrity broken by lifecycle edits | Snapshot prices, content hash, immutable Sent records, server-only totals, domain/DB constraints, named tests |
| Concurrency/race acceptance/Lost/send | DB deal/quotation row locks, filtered unique accepted index, rowversion, atomic UoW, injected failure rollback tests, concurrency SQL tests |
| Idempotency/duplicate email/notification/win | 30-day scoped idempotency, outbox-only email, unique keys, acceptance transaction/idempotency tests |
| Tenant leakage/ownership mistakes | TenantId + EF filters + SQL RLS + API ownership 404 + route-by-route tests | 
| Expiry/month timezone boundary bugs | UTC storage + Dhaka conversion helper, synchronous expiry acceptance check, idempotent expiry worker, fixed-clock tests, boundary tests |
| UI/dashboard inconsistencies or untranslated strings | Shared i18n bn-BD/en resources, lint/architecture tests for hardcoded strings, Playwright bilingual, format tests |
| Bulk dummy data polluting exact scenarios | Deterministic seed profiles, prior months/separate tenant for bulk, idempotent keys, guarded test-only endpoint/flag, reset disabled by default |
| Deployment regression to core platform | Additive migration/seed, backup/rollback script, full existing core regression suites before/after deploy, module disable switch |
| BMAD/agy gate timing | One specialist per fresh chat; after each batch review+`agy` issue log closure; pre-release sweep; block gates on unresolved valid findings |
| Scope creep (invoices/payments/discounts/taxes) | Explicit out-of-scope list in requirements/design/DoD/tests; reject additions unless PO changes scope |

---

## 12. Definition of Done (Module Acceptance)

- All 73 mandatory FRs implemented and mapped to named tests; recommended items either implemented or explicitly documented/deferred with PO approval; all 22 BRs, 16 NFRs, 25 edge cases covered.
- All 88 `AT-*` tests pass; all existing core suites remain green; architecture/security/localization/RLS/idempotency/concurrency/PDF/audit tests pass; coverage floors and zero build/lint errors.
- Manual Won impossible on every route; Sent records immutable; prices survive price-list changes/PDFs; expired cannot be accepted even if job late; acceptance/Lost/send atomic/idempotent/concurrency-safe; dashboard exact definitions and seed scenario; audit append-only with correlation.
- Angular CRM screens complete in `bn-BD` and `en`, responsive/keyboard usable, permission-filtered, no hardcoded strings; Playwright E2E flows pass.
- Deployed to test server with backup/rollback evidence; CRM module registered/enabled; Acme scenario + bulk dummy data seeded idempotently; live black-box plan/report complete (report gitignored); no secrets/credentials/test reports in git.
- All AI-DLC/BMAD gates approved with `agy` evidence and issue log closed/waivered; OpenAPI/implemented knowledge/ops docs updated; feature branch merged to `main` only after acceptance.

---

## 13. Approval Needed to Start Phase 1

Please review and reply with approval / changes to:

1. **Architecture choice D-CRM-01:** proceed as ERP multi-tenant module `crm.quotations` inside this repository/test server (recommended) — yes/no.
2. **Acceptance/evidence D-CRM-02 / OQ-01** and **OQ-03/OQ-04/OQ-06/OQ-07/OQ-08/OQ-09/OQ-10/OQ-11** defaults in Section 4.
3. **Bulk dummy data profiles/counts** in Section 9 (Acme exact scenario + BulkVolume volume; DEMO vs DEMO2 placement).
4. **Test-server scope:** deploy to existing DEMO/DEMO2 test environment and create dedicated seeded CRM test users/roles; confirm if any separate test server/domain is preferred.
5. **Plan approval:** approve this execution plan so Phase 0/1 can start with AI-DLC module workspace creation, BMAD Requirements specialist (Mary/John), and `agy` verification. No application code or migration will start before Application Design and Units Generation gates are approved.

**Next action after your approval:** move to P1 Requirements Analysis with designated BMAD specialists per fresh chat, create module AI-DLC state/audit and requirement batch, then run `bmad-review` + `agy` closure before the Requirements gate.
