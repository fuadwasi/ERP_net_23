# CRM Audit, Notifications/Email, PDF & Caching Design

**Author:** Winston (System Architect, BMAD)  **Date:** 2026-12-19
**Status:** Design batch draft for `bmad-review`/`agy` verification

## Audit
- All CRM creates/updates/actions/decisions/transitions call `IAuditService.AppendAsync` in same UoW/transaction (core hash-chained append-only AuditEvents); actor user ID or System; action names e.g. `crm.deal.create`, `crm.deal.update`, `crm.deal.lost`, `crm.deal.reassign`, `crm.quotation.create`, `crm.quotation.line.edit`, `crm.quotation.approve.requested/approved/rejected`, `crm.quotation.send`, `crm.quotation.accept`, `crm.quotation.reject/withdraw/discard/expire`, `crm.deal.won`, `crm.quotation.cancel`.
- Details JSON includes before/after material fields, evidence type/ref/channel, approval comment/hash, correlation ID; `IAuditService` receives current correlation ID via `ITenantContext`/audit service. No CRM audit mutation/deletion endpoints; `/api/app/crm/.../audit` and `/history` use the additive resource-filtered audit query (not capped general ListAsync) filtered by tenant/resource/ownership. AT-AUD-01..03 verified.

## Notifications & Queued Email
- Events: approval requested (notify Director), approval decided (notify Salesperson), deal Won (notify owner/Director), expiry approaching; in-app `NotificationMessage` via existing repository/service, plus email queued by `ICommunicationService.EnqueueAsync/EnqueueLocalizedAsync` into `EmailQueueMessages` in same transaction/UoW; no SMTP/provider code in CRM/API/Application (architecture test). Existing 60s configurable dispatcher (`Communication:EmailQueue:DispatchIntervalSeconds=60`) handles due/priority/retry/backoff/dead-letter/suppression; templates `CrmApprovalRequested`, `CrmApprovalDecided`, `CrmDealWon`, `CrmExpirySoon` seeded bn-BD/en versions with placeholders validated. Dedupe via `CrmNoticeLog` unique `(TenantId,DedupeKey)` + email idempotency keys; recipient locale resolved/snapshotted; no real external email in test env.

## PDF
- `GET /api/app/crm/quotations/{id}/pdf`: authorized owner/Director (cross-owner/tenant 404); builds from stored quotation/line/deal/customer snapshots only, never current price list; includes company name (tenant/legal name), deal reference, version, dates, validity date, customer, lines/qty/unit prices/totals, currency BDT, configured `Crm:Quotation:PdfTermsText`, localized labels bn-BD/en, Bangla fonts/Unicode; Draft PDF contains `DRAFT` watermark and cannot be sent; stores generated PDF bytes/content hash/document reference (`CrmQuotationPdf`) or metadata; regeneration from snapshots produces same hash; PDF generation audited/authorized; evidence/document download authorized.

## Caching
- `ICacheService` calls use feature `CrmMetadata` + unprefixed key with tenant-scoped versioning applied by the core cache service; cache only low-churn safe metadata: reference active price lists/products/settings/navigation/manifest with explicit TTL (e.g. 300s) and/or version bump; invalidate/version-bump on CRM admin reference/settings writes; never cache deals/quotations/approvals/evidence/PDF/customer PII/secrets/tokens/mutable state; no direct IMemoryCache outside cache implementation (architecture test); metrics hit/miss/invalidation and tenant isolation tests; failure/disabled behavior safe.

## 4. Audit, Notifications, PDF & Caching Refinements
- Audit projection uses additive resource-filtered audit query (by `ResourceType`/`ResourceId`/tenant with index `(TenantId, ResourceType, ResourceId, OccurredAtUtc)`), not capped general `ListAsync`.
- PDF uses dedicated `ICrmPdfRenderer` QuestPDF table layout (Bangla font `NotoSansBengali-Regular.ttf`, DRAFT watermark, fixed metadata timestamp from quotation data for deterministic hash) and stores PDF/content hash.
- Cache calls `ICacheService.GetOrCreateAsync(tenantId, "CrmMetadata", key, loader, policy)` with unprefixed key; register `CrmMetadata` feature TTL/default; core auto-prefixes tenant/version.
- Notifications use `INotificationMessageRepository` inside CRM UoW (not `IntegrationService.CreateNotificationAsync` which saves immediately) plus `ICommunicationService` queue; dedupe keys/notice log prevent duplicates.
- Expired idempotency key rows are overwritten/upserted on same unique key scope after expiry.
- Bulk import registers four `IBulkImportTypeHandler` implementations (`crm-customers`, `crm-products`, `crm-price-list-items`, `crm-salespeople`) with shared `IBulkImportFramework`; validation/dry-run/error report/UTF-8/idempotency handled through handlers.

BMAD agent: Winston
