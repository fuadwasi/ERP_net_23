# Runbook: CRM Queued Email, Audit, Cache and Support Access

1. Email: all CRM notifications call core `ICommunicationService.EnqueueLocalizedAsync` and persist `EmailQueueMessage` rows inside the business unit of work; no CRM code sends SMTP inline. Templates `CrmApprovalRequested`, `CrmApprovalDecided`, `CrmDealWon`, `CrmExpirySoon` are seeded bn-BD/en. Use core dispatcher runbook (`email-queue-stalled-backlog-dead-letter.md`) for failed dispatches; dedupe keys prevent duplicate decision/win/expiry-soon messages.
2. Audit: every CRM mutation and system expiry appends to core hash-chained `AuditEvents` in the same transaction. Verify chain using core audit verification API/runbook; CRM deal/quotation audit feeds query by resource through the additive audit index. Never edit or delete audit rows.
3. Cache: `CrmMetadata` caches customers/products/price-lists/salespeople/settings DTOs (TTL 600s, tenant-versioned keys). Writes, demo seed and `crm-*` imports invalidate the tenant feature. Never cache deals, quotations, approvals, evidence, audit, PDFs or secrets. For stale metadata, confirm invalidation ran or bump tenant cache version via core cache runbook.
4. Support access: use core time-limited, audited support access grants with permission checks; never bypass tenant context or share credentials. Cross-tenant access returns 404 by design.
5. Monitoring: alert on CRM 5xx rate, readiness failure, queue dead-letter growth, expiry job failure, audit verify failure and unexpected demo-data seeding attempts. Capture correlation IDs from error responses for troubleshooting.

BMAD agent: Winston
