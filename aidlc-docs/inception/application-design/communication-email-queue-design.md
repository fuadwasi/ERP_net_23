# Communication: Database Email Queue and Configurable Scheduled Dispatcher Design

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)
**Requirements**: BR-09, F-08..F-10, FR-COM-01..14, NFR-COM-01, D-10, D-29, AMD-03, AMD-02

## 1. Mandatory Rule

**No request path, controller, application service, module or domain handler may send email directly to SMTP/provider or reference SMTP/provider libraries.** Every email (invitations, recovery, MFA/security notifications, workflow/approval, bulk notifications, statutory/test/module messages) is first persisted to tenant-scoped `EmailQueueMessages` inside the originating Unit of Work via `ICommunicationService.EnqueueAsync`. A hosted scheduled dispatcher claims due rows transactionally with locks/leases and sends them only through an infrastructure provider adapter. The dispatcher runs **every 60 seconds by default** and the interval is **configurable**.

Architecture test scans solution source/assembly references and fails if `SmtpClient`, MailKit or provider SDKs appear outside the infrastructure email provider adapter.

## 2. Queue Table Contract (`EmailQueueMessages`)

Required columns: `Id`, `TenantId`, `ToAddress`, `ToDisplayName`, `Cc`, `Bcc`, `FromAddress`, `FromName`, `ReplyTo`, `Subject`, `HtmlBody`, `TextBody`, `TemplateKey`, `Locale`, `TemplateVersion`, `TemplateDataProtected`, `ProviderConfigurationId`, `Status`, `Priority` (higher numeric/urgent first), `ScheduledForUtc`, `AvailableAtUtc`, `AttemptCount`, `MaxAttempts`, `NextAttemptAtUtc`, `LockOwner`, `LockLeaseExpiresAtUtc`, `LastErrorCode`, `LastErrorMessageMasked`, `ProviderMessageId`, `IdempotencyKey`, `CorrelationId`, `CreatedByUserId`, `CreatedAtUtc`, `UpdatedAtUtc`, `SentAtUtc`, `RowVersion` (SQL `rowversion`).

Statuses: `Queued`, `Processing`, `Sent`, `Failed`, `DeadLettered`, `Cancelled`, `Suppressed`.

Related tables:
- `EmailDeliveryAttempts`: `EmailQueueMessageId`, `AttemptNumber`, `StartedAtUtc`, `FinishedAtUtc`, `Outcome` (`Sent`/`TransientFailure`/`PermanentFailure`/`Suppressed`), `ProviderResponseCode`, `ProviderResponseMasked`, `DurationMs`.
- `EmailSuppressions`: tenant-scoped email address + reason (`Bounce`, `Complaint`, `Manual`).
- `EmailProviderConfigurations`: tenant-scoped host/port/TLS/username/from/reply-to/limits/active/default and `SecretReferenceId` only.

## 3. Enqueue Contract (`ICommunicationService`)

1. Validate tenant context, recipients (email format, non-empty, no cross-tenant data), sender configuration/resolution, template key/locale/version and template data.
2. Resolve recipient locale snapshot: explicit request locale → user preferred language → tenant default → `en`; use `NotificationTemplates`/localization version published for that locale; render subject/html/text with validated placeholders/plurals. Queue row stores snapshot body and template key/locale/version.
3. Insert queue row in current Unit of Work transaction (business change + queue row + audit commit atomically), set status `Queued`, priority (`Transactional` > `Bulk`), `AvailableAtUtc`, optional `ScheduledForUtc`, `IdempotencyKey` (reject/return existing if duplicate), `CorrelationId`, timestamps, row version.
4. Return fast/durable `queued` status; **never open SMTP/network**. “Send test email” also enqueues a localized test message and returns queue status; it never does a synchronous SMTP test.
5. Sensitive template/body data protected at rest where marked sensitive via data-protection abstraction; errors/logs redact credentials and sensitive content; secrets never stored in queue row.

## 4. Dispatcher Configuration and Scheduling

Canonical validated keys (startup validation and interval re-read each cycle so changes apply without code change/redeploy):
- `Communication:EmailQueue:Enabled` (default true)
- `Communication:EmailQueue:DispatchIntervalSeconds` (default **60**; must be >0 and validated; if unset/absent default remains 60)
- `Communication:EmailQueue:BatchSize` (default 50)
- `Communication:EmailQueue:MaxConcurrency` (default 4)
- `Communication:EmailQueue:MaxAttempts` (default 5)
- `Communication:EmailQueue:RetryBaseDelaySeconds` (default 60)
- `Communication:EmailQueue:LockLeaseSeconds` (default 120)
- `Communication:EmailQueue:RetentionDays` (default 30)
- `Communication:EmailQueue:ProviderMode` (`Capture` in dev/test; `Smtp` adapter in production)
- `Communication:EmailQueue:FromAddress` fallback only when tenant config absent.

Hosted worker is an ASP.NET Core `BackgroundService` using periodic timer with configured interval; it records heartbeat (`LastRunAtUtc`, `IsRunning`, `LastOutcome`) exposed on `/health/ready` and metrics. Batch processing loads due rows only: `Status == Queued` or expired `Processing` lease, `AvailableAtUtc <= now`, `ScheduledForUtc is null or <= now`, `Cancelled/Suppressed/Sent/DeadLettered` excluded; ordered by priority descending then scheduled/created; respects `BatchSize`, `MaxConcurrency`, per-tenant sending limits, and transactional/priority starvation prevention.

## 5. Safe Concurrent Claiming and Idempotency

- Claim one due row per transaction using SQL Server row-level lock semantics (`UPDLOCK`, `READPAST`, `ROWLOCK`) or equivalent atomic conditional update: set `Status = Processing`, `LockOwner = {instanceId}:{guid}`, `LockLeaseExpiresAtUtc = now + LockLeaseSeconds`, increment attempt count/update timestamps, guarded by `RowVersion`/status condition.
- Concurrent dispatchers/instances cannot claim the same row twice; expired `Processing` leases can be reclaimed safely (attempt count guarded by MaxAttempts).
- Dispatch idempotency: before send check `IdempotencyKey` + terminal `Sent` state; after provider acceptance persist `ProviderMessageId`/Sent with same transaction semantics; a crash after provider accept but before DB update is mitigated by provider idempotency key/metadata and duplicate protection policy; tests prove no duplicate sends across concurrent dispatchers.
- Tenant isolation: claim/load row includes TenantId; dispatcher sets `ITenantContext`/SQL session context from the row's validated tenant before resolving tenant provider config/secret/template; never reuse tenant A's provider/credentials for tenant B; per-tenant sending limits defer only that tenant's rows.
- Secret retrieval: provider adapter resolves `EmailProviderConfiguration.SecretReferenceId` via `ISecretStore` at send time only; credentials live only in secret store; masked errors/logs.

## 6. Retry, Backoff, Dead-Letter, Suppression and Admin Operations

- Provider adapter classifies errors: transient (timeout/5xx/rate limit/temporary auth) retries with exponential backoff `base * 2^(attempt-1) + jitter` capped, respecting `RetryBaseDelaySeconds` and `NextAttemptAtUtc`, up to `MaxAttempts` (effective max = min(config default, row MaxAttempts where set)); permanent errors (invalid recipient/domain, hard bounce, policy denial) dead-letter/fail fast.
- Exhausted attempts or permanent failure -> `DeadLettered` (or `Failed` recorded before dead-letter transitions) with `LastErrorCode` and masked message; increment dead-letter metric, alert flag.
- Bounce/suppression: suppressed address -> `Suppressed`; no provider call; admin can add/list suppressions; manual retry audited.
- Admin queue APIs (permission `communication.email.queue.read/manage`, tenant-scoped): list/filter by status/priority/dates, safe content preview (masked/sanitized, no secrets), attempt history, cancel only non-terminal Queued/Scheduled rows, manual retry DeadLettered/Failed with reset/next attempt, and suppression management; every action audited; cross-tenant returns 404.
- Queue cleanup worker (hosted or job): deletes terminal rows (Sent/Cancelled/Suppressed/DeadLettered) older than `RetentionDays` per tenant policy, retains audit metadata/counts, respects legal hold where applicable.

## 7. Observability, Health and Alerts

- Metrics: queue depth by status, due queued count, oldest pending age, processing count, sent/failed/dead-letter counts, retry counts, dispatch batch duration, dispatch cycles, last heartbeat age, provider errors (masked).
- Health `/health/ready`: DB connectivity plus dispatcher enabled/heartbeat not stale (configured threshold, e.g., 3× interval). Metrics endpoint `/metrics` exposes counters/list gauges without secrets/recipient content.
- Alerts (documented thresholds/config): dispatcher stalled/heartbeat stale, backlog/oldest pending over threshold, dead-letter growth, repeated provider auth failures. Runbook documents inspect/requeue/cancel/provider secret rotation.

## 8. Development/Test and Automated Verification

- `CaptureEmailProviderAdapter`: records sent messages in memory/log-free capture store for tests/dev; no SMTP/network. Only infrastructure adapter references provider; production SMTP adapter reads secret reference at send time.
- Unit tests (pure fakes/time abstraction): enqueue validation/locale snapshot/no send; dispatcher option defaults 60s and override; due/priority/scheduled selection; backoff/jitter; dead-letter; suppression; admin cancel/retry state transitions; idempotency; credentials never logged/cached.
- Integration tests (real SQL Server 2022 + hosted/test dispatcher + capture transport): enqueue persists row and capture count 0; request returns queued; default 60s and config override 15s applied; due-only/priority/scheduled; two concurrent dispatchers claim once/send once; transient retry attempts/backoff; exhausted dead-letter + attempts; provider/tenant credential isolation; per-tenant limits; admin cancel/retry audit; suppression; cleanup/retention; `/health/ready`/metrics reflect heartbeat/backlog.
- Architecture test: no SMTP/provider libraries outside approved adapter; all modules use `ICommunicationService`/queue.

BMAD agent: Winston
