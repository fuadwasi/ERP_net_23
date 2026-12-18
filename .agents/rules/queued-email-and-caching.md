---
trigger: always_on
description: >-
  Requires all outbound emails to be persisted in a database queue table and
  dispatched by a configurable 1-minute scheduled task, and mandates tenant-scoped
  in-memory caching for high-read metadata to reduce database calls.
---

# Queued Email Outbox & In-Memory Caching Rules

See `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-03 and AMD-04) for the binding detail.

## 1. Database-Queued Email (Never Direct Provider Send)
- Application use cases, domain handlers, and business modules MUST NEVER call an SMTP client or external email provider API synchronously during a user/API request. Only the infrastructure email provider adapter may reference SMTP/provider libraries; an architecture test enforces this.
- All outbound emails (invitations, recovery, MFA, notifications, approvals, HR/statutory, bulk notifications, tests and module messages) MUST be inserted into a tenant-scoped **Email Queue table** (`EmailQueueMessages`, final name per ERD) within the Unit of Work transaction alongside the triggering state change (or via the shared `ICommunicationService` contract). Enqueue returns fast/durable status and never opens SMTP.
- Each queued email record MUST capture at minimum: `Id`, `TenantId`, recipient/cc/bcc addresses, sender/reply-to, subject, rendered body or template content snapshot, template key + locale (`bn-BD`/`en`) + version, protected template data, provider configuration reference, status (`Queued`, `Processing`, `Sent`, `Failed`, `DeadLettered`, `Cancelled`, `Suppressed`), priority, `ScheduledForUtc`, `AvailableAtUtc`, `AttemptCount`, `MaxAttempts`, `NextAttemptAtUtc`, lock owner/lease expiry, last error code/masked message, `ProviderMessageId`, `IdempotencyKey`, `CorrelationId`, created/updated/sent timestamps, concurrency row version, and masked/non-secret provider response/error summary. Persist delivery attempt history (`EmailDeliveryAttempts`) and suppression/bounce state.
- "Send test email" also enqueues and shows queue status; no synchronous SMTP test.

## 2. Configurable 1-Minute Scheduled Email Dispatch Task
- A shared scheduled hosted background task/dispatcher MUST poll due `Queued` / retryable records and dispatch them through the tenant's approved SMTP/provider configuration via the provider adapter.
- The dispatch interval MUST default to **every 1 minute (60 seconds)** and MUST be **configurable** via validated configuration keys (for example `Communication:EmailQueue:Enabled`, `Communication:EmailQueue:DispatchIntervalSeconds` default `60`, `Communication:EmailQueue:BatchSize`, `Communication:EmailQueue:MaxConcurrency`, `Communication:EmailQueue:MaxAttempts`, `Communication:EmailQueue:RetryBaseDelaySeconds`, `Communication:EmailQueue:LockLeaseSeconds`, `Communication:EmailQueue:RetentionDays`) without code changes or redeployment.
- The worker MUST:
  - Validate and establish the record's `TenantId` context before resolving configuration, templates or secrets (never reuse one tenant's SMTP configuration or credentials for another tenant).
  - Retrieve SMTP passwords/OAuth tokens exclusively via `SecretReference` from the secret store at send time; never store secrets in the queue table, cache, or log them; redact credentials/sensitive content from errors.
  - Claim due rows transactionally with row-level locks/durable leases so concurrent dispatchers/app instances never double-send; honor scheduled-for, priority and per-tenant sending limits; enforce idempotency; retry transient failures with exponential backoff/jitter up to max attempts; move permanent/exhausted failures to dead-letter; support bounce/suppression, audited admin retry/cancel, attempt history, retention cleanup, metrics/heartbeat/backlog/dead-letter alerts and health/readiness.
  - Snapshot/derive the recipient locale at enqueue; render/send the matching Bangla/English template and formatting.
  - Use a dev/test mail sink/capture transport; tests prove no send on enqueue, default/overridden interval, due-only dispatch, locking/no duplicates, retries/backoff/dead-letter, tenancy isolation, admin cancel/retry/audit and architecture no-direct-SMTP.

## 3. Tenant-Scoped In-Memory Caching
- Use an `ICacheService` cache-aside abstraction implemented over `IMemoryCache` for frequent, low-churn tenant-scoped reads to eliminate redundant database queries:
  - Localization resource bundles/templates (`bn-BD`, `en`, by locale + version)
  - Platform/module manifests and navigation metadata
  - Tenant identity/domain/status lookups
  - Resolved configuration values (`Platform -> Tenant -> Branch -> Module -> User`, by scope/version)
  - Role, permission catalog, and data-scope grants per tenant membership (invalidated on role/permission/security-stamp changes; authorization decisions only with explicit versioning/short TTL)
  - Plan entitlements and enabled module manifests
  - Non-secret tenant email provider metadata/templates, currency/timezone/format lookups, organization tree lookups (versioned), static lookup lists
- **Never cache CRM deals, quotations, approvals, evidence, PDFs or other transactional/PII business records**; cache only approved low-churn reference/configuration/navigation metadata (if any), with explicit invalidation on writes.
- **Cache Isolation & Keys:** Every tenant-scoped cache key MUST include the validated `TenantId` prefix and resource namespace/version (e.g., `tenant:{tenantId}:config:{scope}:{key}:v{version}`) and global keys MUST use an explicit `platform:` prefix with no tenant-private data. Never store or return cross-tenant objects from a shared key; cached queries must preserve the DB query's tenant/filter scoping. Use canonical validated configuration keys: `Platform:Cache:Enabled`, `Platform:Cache:DefaultTtlSeconds`, `Platform:Cache:MaxEntries`, per-feature `Platform:Cache:Features:{Feature}:Enabled` / `Platform:Cache:Features:{Feature}:TtlSeconds` (Localization, Configuration, Modules, Entitlements, Permissions, EmailTemplates, Organization), plus `Platform:Jurisdiction:DefaultCountry=BD`, `Platform:Jurisdiction:DefaultCurrency=BDT`, `Platform:Jurisdiction:DefaultTimeZone=Asia/Dhaka`, `Platform:Localization:DefaultLanguage=bn-BD`, `Platform:Localization:FallbackLanguage=en`, `Platform:Localization:SupportedLanguages=bn-BD,en`.
- **Invalidation & Safety:** Every write/update/revocation (tenant suspension, role/permission edit, config version activation, localization/template publication, module entitlement toggle) MUST deterministically invalidate or version-bump affected cache keys after commit, backed by explicit bounded TTLs and size policy. Use single-flight/per-key locking, bounded cache size/eviction, failure behavior that never returns valid-looking stale/transient data, per-feature disable toggles and hit/miss/invalidation/duration metrics. Never cache raw secrets, passwords, SMTP credentials, tokens, one-time tokens, or mutable transactional state; avoid sensitive PII without policy approval. Direct `IMemoryCache` access stays in the caching implementation (architecture test). Because `IMemoryCache` is per-process, design multi-instance coherence (event-driven invalidation via outbox/event bus and/or version checks against version tokens, or a distributed cache adapter) and test cross-tenant isolation, invalidation, TTL, disabled mode, failure fallback and hit-avoids-DB-call.

## 4. Delivery & Common-Mistake Guards
- Follow `.agents/rules/delivery-hygiene-and-common-mistakes.md` and skill `erp-delivery-hygiene`.
- Keep all queued-email/caching requirement, design, QA and test-evidence documents complete and traceable (no `<...>` placeholders; all `[Answer]:` filled; `BMAD agent:` lines; update `aidlc-docs` state/audit; mandatory `agy` evidence after each BMAD batch).
- Never commit `.env`, SMTP passwords, tokens or real credentials; `.env.example` has placeholders only. Run linters/tests (`make lint`, `make test`, clean-clone check) before pushing; do not disable rules/tests. Use small typed commits with no AI co-author and keep `.gitignore` protecting local caches/reports/tool files.
