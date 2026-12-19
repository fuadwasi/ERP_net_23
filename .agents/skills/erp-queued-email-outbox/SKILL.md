---
name: erp-queued-email-outbox
description: >-
  Guides design, implementation, and testing of the database-queued email outbox
  and the configurable 1-minute scheduled email dispatch worker in ERP_net_23.
  Use when designing or building email notifications, tenant SMTP configuration,
  email templates, background job scheduling, or communication delivery tracking.
---

# ERP Queued Email Outbox & 1-Minute Dispatch Skill

All outbound emails in `ERP_net_23` MUST be queued in a database table and sent asynchronously by a scheduled background task running every **1 minute by default (configurable)**. Never send email directly to an SMTP/email provider inside an HTTP request or business use case. See `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-03) for the binding requirements and configuration keys; an architecture test must forbid SMTP/provider library references outside the infrastructure email adapter.

## 1. Enqueue Design (Transactional Outbox)
1. **Queue Table (`EmailQueueMessages`, final name per ERD):**
   - Store `Id`, `TenantId`, recipient addresses/display names, cc/bcc, resolved sender/reply-to, subject, rendered HTML/text body or template snapshot, `TemplateKey`, `Locale` (`bn-BD` | `en`), `TemplateVersion`, protected `TemplateData`, `ProviderConfigurationId` (or tenant default marker), `Status` (`Queued`, `Processing`, `Sent`, `Failed`, `DeadLettered`, `Cancelled`, `Suppressed`), `Priority`, `ScheduledForUtc`, `AvailableAtUtc`, `AttemptCount`, `MaxAttempts`, `NextAttemptAtUtc`, `LockOwner`, `LockedUntilUtc` (lease expiry), `LastErrorCode`, masked `LastErrorMessage`, `ProviderMessageId`, `IdempotencyKey`, `CorrelationId`, `CreatedBy`, `CreatedAtUtc`, `UpdatedAtUtc`, `SentAtUtc`, `RowVersion`.
   - Index on `(Status, ScheduledForUtc, AvailableAtUtc, NextAttemptAtUtc)` (dispatcher due-message polling) and unique `(TenantId, IdempotencyKey)` where key is present.
2. **Enqueue Within Unit of Work:**
   - Business modules call the shared communication contract `ICommunicationService` (email queue contract) which inserts the `Queued` record inside the same Unit of Work transaction as the business action (e.g., employee invitation, password reset, approval notice). Only the infrastructure email provider adapter may reference SMTP/provider libraries (architecture test).
   - Never resolve or store SMTP passwords/OAuth tokens in the queue table; enforce fast durable enqueue with no SMTP connection.

## 2. Scheduled Dispatch Task (1-Minute Default, Configurable)
1. **Configurable Interval:**
   - Configure the dispatch cadence via validated platform configuration/options using canonical keys: `Communication:EmailQueue:Enabled=true`, `Communication:EmailQueue:DispatchIntervalSeconds=60` (default 60), `Communication:EmailQueue:BatchSize`, `Communication:EmailQueue:MaxConcurrency`, `Communication:EmailQueue:MaxAttempts`, `Communication:EmailQueue:RetryBaseDelaySeconds`, `Communication:EmailQueue:LockLeaseSeconds`, `Communication:EmailQueue:RetentionDays`, overridable without code changes. (A cron `* * * * *` equivalent is acceptable if documented.)
2. **Worker Execution Flow:**
   - Claim a bounded batch of due records (`Status == Queued` or retryable `Failed` with `NextAttemptAtUtc <= utcNow`, `AvailableAtUtc <= utcNow` and `ScheduledForUtc <= utcNow`) using atomic row-lock/durable lease claiming (`LockOwner`, `LockedUntilUtc`, `RowVersion`) so parallel dispatchers/app instances never double-send.
   - For each claimed record:
     1. Establish and validate the record's `TenantId` context.
     2. Check suppression/bounce list and tenant sending limits.
     3. Resolve the tenant's active `EmailProviderConfiguration` (via tenant-scoped cache, non-secret metadata only) and fetch SMTP password/OAuth token from the secret store via `SecretReference` at send time (never log secret values).
     4. Send via the infrastructure provider adapter abstraction (`IEmailSender` / adapter), mask credentials in provider error responses, record attempt history (`EmailDeliveryAttempts`) and update status to `Sent`/`Failed` or schedule retry with exponential backoff/jitter up to `MaxAttempts` before transitioning to `DeadLettered`; support `Cancelled`/`Suppressed`.
     5. Emit audit/delivery log and monitoring metrics (queue depth, oldest pending age, dispatch heartbeat, send latency, failure/dead-letter counts).

- Provide delivery attempt history (`EmailDeliveryAttempts`), suppression/bounce state, audited admin inspect/cancel/retry, test-email enqueuing, retention cleanup, queue depth/oldest-pending/dispatch heartbeat metrics and backlog/dead-letter alerts. The queue table is the source of truth; scheduled dispatcher sends with tenant locale/template snapshot and retry/backoff.

## 3. Verification
- **Unit tests (fakes only, no real SMTP/DB/clock):** verify enqueue state, no direct/synchronous send, idempotency deduplication, default 60s and overridden interval config, due-only selection, language template selection (`bn-BD`/`en`), retry/backoff math, dead-letter transition, scheduled/priority ordering, attempt history and credential masking.
- **Integration tests (real SQL Server + dev mail sink/capture transport):** verify enqueue persists but does not send, transactional rollback prevents orphaned queued emails, concurrent dispatchers/instances avoid duplicate sends via locks/leases, tenant A's SMTP config is never used for tenant B, retry/backoff/dead-letter/admin cancel/retry audit, cleanup retention, and configurable interval settings take effect.
- **Architecture tests:** SMTP/provider SDK references only in the infrastructure email adapter; no request path/module direct send.
- **Verification gate:** after BMAD documents are generated, understand and support `agy` verification/issue resolution under `aidlc-docs/reviews/agy/` (AMD-05).

## 4. Delivery Hygiene & Common-Mistake Guards
- Follow `.agents/rules/delivery-hygiene-and-common-mistakes.md` and skill `erp-delivery-hygiene`.
- Keep email-queue/caching requirement, design, QA and build/test evidence documents complete (no `<...>` placeholders; all `[Answer]:` filled; `BMAD agent:` lines; trace named tests; update `aidlc-docs` state/audit and run `agy` after each BMAD batch).
- Run linters, tests and coverage before push; verify fresh-clone `make install && make test && make lint` and one-command Docker startup. Print coverage; never disable a linter rule or skip a failing test.
- Never commit `.env`, SMTP passwords/tokens/secrets, local AI locks/caches, course material or reports; use small typed commits with no AI co-author line. Keep methods/tests short, focused and free of copy-paste duplication; check dependency vulnerabilities before release.
