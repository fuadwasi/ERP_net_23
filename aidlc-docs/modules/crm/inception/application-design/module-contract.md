# CRM Module Contract, Permissions, API & Focused Designs (`crm.quotations`)

**Author:** Winston (System Architect, BMAD)
**Date:** 2026-12-19
**Status:** Design batch draft for `bmad-review`/`agy` verification

## 1. Module Manifest and Extension Contract

- `ModuleId = "crm.quotations"`, `DisplayName = "CRM Quotations & Deal Management"`, version `1.0.0`, core compatibility `>=1.0.0 <2.0.0`, entitlement `module:crm.quotations`, data ownership `crm.quotations`, locales `bn-BD`,`en`, migrations `["crm-0001"]`, navigation keys CRM Deals/Quotations/Approvals/Dashboard/Reference, configuration keys CRM settings, jobs `crm.expiry-sweep`/notifications, events `crm.deal.won`/`crm.quotation.sent` etc.
- Role-to-Permission matrix: `CrmSalesperson` = `crm.deals.read/create/update/mark_lost/discard` (own scope), `crm.quotations.read/manage/pdf` (own), `crm.customers.read`, `crm.products.read`, `crm.price_lists.read`, `crm.salespeople.read`, `crm.audit.read` (own); `CrmSalesDirector` = all salesperson perms tenant-wide + `crm.deals.reassign` + `crm.quotations.approve` + `crm.dashboard.director` + `crm.audit.read` tenant-wide; `CrmAdmin` = all `crm.customers/products/price_lists/salespeople.read/manage` + `crm.settings.manage` + `crm.demo_data.manage` + `imports.manage` + `crm.audit.read` (admin actions) and NO deal/quote/dashboard perms; `TenantOwner`/`TenantAdministrator` receive module governance + CRM admin/reference permissions for governance but not deal/dashboard perms unless assigned CRM sales role; `System` uses worker permissions. Permissions are registered additively in `ErpPermissionDefinitionProvider` and seeded into `Permissions`/roles in `DbSeeder`/CRM seeder.
- Permissions: `crm.customers.read/manage`, `crm.products.read/manage`, `crm.price_lists.read/manage`, `crm.salespeople.read/manage`, `crm.deals.read/create/update/reassign/mark_lost/discard`, `crm.quotations.read/manage/approve/pdf`, `crm.dashboard.director`, `crm.audit.read`, `crm.settings.manage`, `crm.demo_data.manage`.
- Module disabled: CRM routes blocked `ENTITLEMENT_REQUIRED`, data preserved; re-enable restores access. Seed idempotent in `DbSeeder`/CRM seeder.

## 2. API Surface (platform prefix `/api/app/crm`)

| Method/Route | Purpose / key rules |
|---|---|
| GET `/customers?search=`, `/products?priceList=`, `/price-lists`, `/salespeople` | Authorized reference reads |
| POST/PUT/DELETE `/admin/customers`, `/admin/products`, `/admin/price-lists`, `/admin/price-list-items`, `/admin/salespeople` | `crm.*.manage`; unique codes conflict 409; validation 422 |
| GET/PUT `/admin/settings` | Read/update 9 CRM settings with audit/history (BR-22); Admin only |
| POST `/deals`, GET `/deals?stage=&customerId=&search=&page=&pageSize=&sortBy=&sortDir=` | Create own deal; paging default 50/max 200; ownership filtered |
| GET/PATCH `/deals/{id}`, POST `/deals/{id}/mark-lost`, POST `/deals/{id}/reassign`, GET `/deals/{id}/quotations`, GET `/deals/{id}/audit` | Detail/update Open only; Lost reason; Director reassign active owner with reason; audit projection; no manual Won (`DEAL_WON_BY_ACCEPTANCE_ONLY`) |
| POST `/deals/{dealId}/quotations`, GET `/quotations/{id}` | Create/read Draft/version with lines/snapshots/approval |
| POST `/quotations/{id}/lines`, PATCH/DELETE `/quotations/{id}/lines/{lineId}` | Draft only; product+integer quantity; server snapshots/totals; client price ignored; `QUOTATION_NOT_EDITABLE` non-Draft |
| POST `/quotations/{id}/refresh-prices` | Draft only; preview diff or apply confirmed (`apply=true`) |
| POST `/quotations/{id}/submit-for-approval`, `/approve`, `/reject-approval` | > BDT 100,000 strict; hash-bound; no self-approval (`APPROVER_IS_CREATOR`); comment required reject; resubmission new record |
| POST `/quotations/{id}/send`, `/accept`, `/reject`, `/withdraw`, `/discard`, `/create-version` | Named transitions; `Idempotency-Key` on send/accept/approve; send checks lines/approval/hash/Open; accept evidence/atomic; withdraw reason; reject note; discard Draft; create version copy |
| GET `/quotations/{id}/pdf`, `/history`, `/audit` | Authorized PDF from snapshots (DRAFT watermark/hash), lifecycle history, audit |
| GET `/approvals/pending`, `/quotations/expiring?days=3` | Director pending queue; expiring soon (owned/sales scope) |
| GET `/dashboard/director?month=YYYY-MM`, `/dashboard/director/drill?metric=&month=` | Dhaka-month KPIs/drill-down; Director permission |
| POST `/admin/demo-data` | Guarded test-only `AcmeScenario`/`BulkVolume`/`Both`; requires `crm.demo_data.manage` + `Crm__DemoData__Enabled=true`, `ResetEnabled` default false; idempotent/audited/counts only |

All routes validate auth/tenant/entitlement/permission/ownership; client tenant IDs untrusted; errors `{code,message,details,correlationId}` with 401/403/404/422/409 stable codes; idempotency scoped `(TenantId, Key, OperationScope, ActorUserId)` 30 days; paging default 50 max 200; server totals only.

## 3. State, Concurrency, Expiry, Idempotency

- Named actions only; transition matrix exactly per spec section 9.2 (Draft/Draft approvals/Sent/Accepted/Rejected/Expired/Withdrawn/Cancelled); Draft editable only; Sent/final immutable; versions sequential never reused; discard Draft -> Cancelled DiscardedDraft; Sent withdraw with reason; reject with note; rejection/resubmission keeps old approval rows.
- Content hash deterministic over sorted line snapshots/quantities/prices/line totals/total/currency/version; any Draft line edit recalculates hash and invalidates approved/rejected/pending approval (`APPROVAL_STALE`/resubmit); threshold strict total > 100000; send requires Open deal, lines, approval NotRequired or Approved matching current hash.
- Validity: `ValidUntilUtc = SentAtUtc.AddHours(15*24)`; acceptance sync check `now >= ValidUntilUtc` -> `QUOTATION_EXPIRED`; mandatory hosted `CrmExpiryJob` (registered BackgroundService + callable service method) transitions Sent -> Expired idempotently and queues 3-day notices with dedupe; settings changes don't alter history.
- Acceptance: require Sent/unexpired/Open/no accepted version/evidence; transaction locks deal row (`UPDLOCK`/`ROWLOCK` via SQL raw query/transaction), updates quotation Accepted + evidence fields, deal Won + WonQuotationId, other Draft/Sent versions -> Cancelled (AcceptedOtherVersion; keep Expired Expired), writes audit in same transaction; failure rolls back; concurrent accepts serialize, loser 409 DEAL_ALREADY_CLOSED; concurrent Lost uses same deal lock and first commit wins; Lost final (`REOPEN_NOT_ALLOWED`).
- Idempotency: record key/operation/actor/request hash/status/response in `CrmIdempotencyKeys`, 30-day expiry; same key+hash returns stored response/status; same key different request hash -> 409 IDEMPOTENCY_KEY_REUSED; cleanup expired; send/accept/approve replay no duplicate actions/audit/email/win.

## 4. Audit, Notifications, PDF, Caching

- Audit: core `IAuditService.AppendAsync` in same UoW/transaction for every create/update/action/decision/transition; `System` actor for expiry; details include before/after, correlation ID, evidence/channel/approval/comment; CRM `/audit`/`history` project core events; no update/delete endpoints.
- Notifications/email: in-app `NotificationMessage` + `ICommunicationService.EnqueueAsync/EnqueueLocalizedAsync` for approval requested/decided, deal Won, expiry soon (3 days); templates keys `CrmApprovalRequested`, `CrmApprovalDecided`, `CrmDealWon`, `CrmExpirySoon` bn-BD/en seeded; dedupe keys; existing 60s configurable dispatcher handles retries/dead-letter; no direct SMTP/provider in CRM; architecture test verifies.
- PDF: render deterministic printable quotation from stored line snapshots + deal/customer/version/dates/validity/terms settings using core PDF renderer or built-in renderer; Draft watermark `DRAFT`; store PDF/doc content hash; regeneration verified; authorized owner/Director; cross-owner 404.
- Cache: `ICacheService` tenant-scoped keys/version/TTL for safe reference/settings/navigation metadata only; explicit invalidation on reference/settings writes; never cache deals/quotations/approvals/evidence/PDF/PII/secrets; metrics/isolation tests; direct IMemoryCache confined to cache implementation.

## 5. Localization, Bulk/Demo, UI & Test Design
See `localization-design.md`, `bulk-demo-data-design.md`, `ui-design.md`, `security-review.md`, `test-architecture.md`, and ADRs in `adr/`.

BMAD agent: Winston
