# Runbook: Email Queue Stalled, Backlog or Dead-Letter

**Signals**: `/health/ready` dispatch interval/heartbeat stale, queue depth/oldest pending rising, `/metrics` dispatch cycles not increasing, dead-letter count rising.
1. Inspect queue: `GET /api/v1/email-queue?status=Queued|Processing|DeadLettered|Suppressed`; inspect one message `GET /api/v1/email-queue/{id}` and attempts `GET /{id}/attempts` (error codes are masked/safe, no secrets).
2. Check configuration: `Communication:EmailQueue:Enabled`, `DispatchIntervalSeconds` (default 60, positive), `BatchSize`, `MaxAttempts`, `RetryBaseDelaySeconds`, `LockLeaseSeconds`, `RetentionDays`; check DB connectivity via `/health/ready`.
3. If messages stuck in Processing: leases expire after `LockLeaseSeconds`; next cycle reclaims (`UPDLOCK, READPAST`). Do not manually edit status without audit.
4. Dead-lettered messages: fix root cause (provider/credential/recipient/suppression), then requeue via `POST /api/v1/email-queue/{id}/retry` (audited). If message should not send, cancel via `POST /api/v1/email-queue/{id}/cancel` (audited).
5. Suppressed recipients: review suppression entries; remove only with business approval (suppression list has add; use DB/admin procedure and audit for removal).
6. Backlog throughput: increase dispatcher interval/decrease? Prefer increasing `BatchSize` cautiously or add instances (claim SQL is safe multi-instance); monitor provider rate limits; never bypass queue or send inline.
7. Retention: terminal rows older than `RetentionDays` cleaned by dispatcher; archive/export audit/queue evidence before destructive cleanup if policy requires retention.

BMAD agent: Winston
