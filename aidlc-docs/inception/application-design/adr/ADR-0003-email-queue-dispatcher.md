# ADR-0003: Database Email Queue and Configurable Scheduled Dispatcher

**Status**: Accepted and locked by AMD-03 (D-10, D-29)
**Date**: 2026-12-15
**Decider**: Product Owner (binding amendment AMD-03) with Winston (Architect)

## Context
Earlier knowledge wording could imply an email worker or inline provider send. AMD-03 locks a stricter rule: all email must be persisted to a database queue and dispatched by a scheduled task every 1 minute by default, configurable, with no direct SMTP in request paths/modules.

## Decision
- All email is enqueued via `ICommunicationService` into `EmailQueueMessages` inside the originating Unit of Work; no request path/module references `SmtpClient`, MailKit or provider SDKs; architecture test enforces only infrastructure email adapter can reference provider libraries.
- Queue table records tenant, recipients, sender/reply-to, subject, rendered content/template snapshot, template key/locale/version, protected template data, provider config reference, status (`Queued`, `Processing`, `Sent`, `Failed`, `DeadLettered`, `Cancelled`, `Suppressed`), priority, `ScheduledForUtc`, `AvailableAtUtc`, attempt/max attempts, next attempt, lock owner/lease expiry, last error code/masked message, provider message ID, idempotency key, correlation ID, created/updated/sent timestamps and row version.
- `EmailDeliveryAttempts` records attempt history; `EmailSuppressions` records bounce/suppression state; `EmailProviderConfigurations` stores metadata + `SecretReferenceId` only.
- Hosted scheduled dispatcher default **60 seconds**, configurable via validated `Communication:EmailQueue:*` (`Enabled`, `DispatchIntervalSeconds`, `BatchSize`, `MaxConcurrency`, `MaxAttempts`, `RetryBaseDelaySeconds`, `LockLeaseSeconds`, `RetentionDays`); interval re-read each cycle without code change; default remains 60 when unset.
- Due selection honors scheduled/priority, transactional starvation prevention and per-tenant limits; claims due rows transactionally with locks/leases (`UPDLOCK`/`READPAST`/conditional rowversion) so concurrent instances never duplicate send; dispatch idempotency enforced; tenant provider/credential isolation.
- Retries: transient failures exponential backoff + jitter up to max attempts; permanent/exhausted failures dead-letter; suppression/bounce; admin inspect/preview/cancel/retry audited and tenant/permission scoped; retention cleanup; metrics/heartbeat/queue depth/oldest pending/dead-letter alerts; health/readiness reflects worker state.
- Dev/test uses capture transport/mail sink and fake time/dispatcher override; no real SMTP in tests. Tests prove no send on enqueue, default/override interval, due-only/priority/scheduled, concurrent no duplicate, retries/backoff/dead-letter, attempts, suppression, tenant/provider isolation, limits, idempotency, admin cancel/retry audit, cleanup/retention, architecture no-SMTP.
- Templates localized bn-BD/en and versioned; enqueue snapshots recipient resolved locale/template; provider credentials retrieved only by dispatcher adapter at send time; errors/logs redacted.

## Consequences
`EmailQueueMessages` and workers are core; every module uses shared communication contract; no direct SMTP exception; queue metrics/alerts and retention required; production SMTP adapter must be configured through secret reference before go-live.

BMAD agent: Winston
