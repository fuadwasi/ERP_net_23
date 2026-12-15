# Software Requirements Specification (SRS)

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**AI-DLC Stage**: INCEPTION - Requirements Analysis
**Intent Analysis**: Comprehensive requirements baseline for a greenfield, multi-tenant, bilingual Bangladesh-focused ERP Core Platform with binding amendments AMD-01 to AMD-05, including measurable NFRs, security/resiliency baselines, full decision traceability and testable acceptance verification.
**Prepared by**: Product Manager (John)
**Sources**: `aidlc-docs/inception/requirements/brd.md`, `aidlc-docs/inception/requirements/prd.md`, `docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md`, `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 to AMD-05), `aidlc-docs/inception/requirements/decisions.md` (D-01 to D-31)

## 1. Introduction and Scope

This SRS specifies the functional and non-functional requirements for the ERP Core Platform & Foundation: a modular-monolith ASP.NET Core (.NET 10 LTS) API, EF Core, SQL Server 2022, Angular standalone console and Playwright E2E tests. Requirements carry stable IDs for traceability to BRD, PRD, epics, stories, acceptance criteria, QA checkpoints and tests. The platform defaults to Bangladesh: country `BD`, currency `BDT`, timezone `Asia/Dhaka`, languages `bn-BD` and `en`.

## 2. Definitions and Conventions

- **Tenant context**: server-resolved `TenantId` from the authenticated `TenantMembership` (or audited support grant), never trusted from client headers alone.
- **UTC storage, Dhaka display**: all timestamps stored in UTC; rendered in `Asia/Dhaka` or configured user/tenant timezone.
- **Stable error contract**: JSON error `{ "code": "STABLE_CODE", "message": "localized text", "details": [...], "correlationId": "..." }`; HTTP 400/401/403/404/409/422/423/429, 413/415 where relevant.
- **IDs**: functional requirement prefix by capability (`FR-TEN`, `FR-IDN`, `FR-USR`, `FR-ORG`, `FR-AUTH`, `FR-CFG`, `FR-COM`, `FR-WKF`, `FR-AUD`, `FR-DOC`, `FR-NUM`, `FR-JOB`, `FR-API`, `FR-LOC`, `FR-LGL`, `FR-CCH`, `FR-ENT`, `FR-SRCH`, `FR-IMP`, `FR-MOD`, `FR-OPS`, `FR-GOV`, `FR-SUP`, `FR-UI`, `FR-DAT`); non-functional (`NFR-SEC`, `NFR-PERF`, `NFR-RES`, `NFR-OBS`, `NFR-LOC`, `NFR-LGL`, `NFR-CCH`, `NFR-ENG`, `NFR-OPS`, `NFR-COM`).

## 3. System Context and Interfaces

| Interface | Description |
|---|---|
| REST API | Versioned `/api/v1/...`, JSON UTF-8, JWT Bearer for user sessions, API key/client credentials for integrations, `Accept-Language`/`X-Locale`, `X-Correlation-Id`, `Idempotency-Key`, pagination `page`/`pageSize`, OpenAPI at `docs/api/openapi.yaml` |
| Angular console | Standalone components calling API; language switcher; platform/tenant admin screens; bearer token storage; route guards; server authorization remains authoritative |
| SQL Server 2022 | EF Core migrations and seed; RLS session context; `nvarchar` Unicode; real SQL Server for integration/API tests (never EF InMemory) |
| Email provider boundary | Only infrastructure email provider adapter references SMTP/provider libraries; dev/test capture transport; configuration via `Communication:EmailQueue:*` and secret references |
| Secret store | `ISecretStore` abstraction; local dev env/user secret store; production vault adapter; DB stores only `SecretReference` metadata/masked value |
| Storage | `IDocumentStorage` abstraction; local filesystem development adapter with tenant-scoped paths; production adapter contract |
| Background workers | Hosted email dispatcher (default 60s configurable) and scheduled job runner with tenant context; health/readiness/metrics endpoints |
| Cache | `ICacheService` over `IMemoryCache`; direct `IMemoryCache` confined to caching implementation; metrics/health/ops |

## 4. Functional Requirements

### 4.1 Tenant Management (`FR-TEN`)

- FR-TEN-01: Register a tenant with unique code/name/legal name/registration details/contact/domain; duplicate code/domain returns 409.
- FR-TEN-02: Default new tenants to country `BD`, currency `BDT`, timezone `Asia/Dhaka`, default language `bn-BD`, supported languages `bn-BD,en` and status `PendingProvisioning` until activated.
- FR-TEN-03: Provision tenant atomically: initialize default configuration, legal-document checklist status (tenant/category-configurable, not one hardcoded universal list), plan/entitlements, owner invitation drafted through communication service, provisioning history entries, audit event.
- FR-TEN-04: Lifecycle transitions `PendingProvisioning → Active → Suspended → Active → Retired`; invalid transitions return 409; suspension increments tenant cache/security version and revokes/invalidates access and caches.
- FR-TEN-05: Tenant identity resolved server-side from active membership; client-supplied tenant ID must match resolved tenant or return 403/404; cross-tenant resource lookups return 404.
- FR-TEN-06: Every tenant-owned entity/table carries `TenantId`; EF global query filter and SQL Server RLS session context enforced; platform-global entities use platform namespace and contain no tenant-private data.
- FR-TEN-07: Tenant domains/subdomains mapping validated unique; domain resolution returns tenant identifier for login context.
- FR-TEN-08: Subscription plan assignment stores plan code and feature entitlements; usage/limits metadata available; payment collection integration deferred per D-11.

### 4.2 Identity and Authentication (`FR-IDN`)

- FR-IDN-01: Central identity supports unique normalized email and optional employee ID per tenant; one identity may hold multiple tenant memberships; duplicate identity detection on creation/invitation returns 409 or links existing identity per policy.
- FR-IDN-02: Passwords hashed with PBKDF2-HMAC-SHA256 (unique salt, high iteration count); plaintext never stored/logged; password policy requires minimum 8 characters (configurable stricter tenant policy within platform minimum), rejects common/breached-password entries from a maintained blocklist and requires confirmation on change/reset; violations return 422 with stable code.
- FR-IDN-03: Login accepts email or tenant employee ID; returns short-lived JWT access token and rotating refresh session token (hashed in DB); failed attempts increment lockout/throttle; locked account returns 423/401 with stable code; security events audited.
- FR-IDN-04: MFA TOTP enrollment/verification with hashed single-use recovery codes supported; MFA is ALWAYS mandatory and enforced for platform administrator and tenant owner/administrator accounts before privileged API access (tenant settings may configure MFA policy for standard user roles but can never disable mandatory admin MFA), privileged role activation checks MFA completion; MFA changes and recovery-code use audited.
- FR-IDN-05: Recovery request returns generic response (anti-enumeration); token stored hashed with expiry; confirmation resets password and revokes sessions.
- FR-IDN-06: Session list/revoke supported; suspension/disable/termination revokes sessions; refresh tokens rotate and reuse revokes family.
- FR-IDN-07: Invitations store hashed token, expiry, inviter, tenant, target role; resend invalidates old token; accept verifies identity/token/expiry, activates membership, applies initial role, audits; invite email is queued only.
- FR-IDN-08: All authentication/recovery/invitation/MFA events recorded in audit with actor/IP/correlation where available without secrets.
- FR-IDN-09: Invitation policy supports users without corporate email via employee-ID invitation metadata; unverified phone never sufficient for sensitive recovery.

### 4.3 Users, Memberships and Employee Boundary (`FR-USR`)

- FR-USR-01: User lifecycle `Invited → PendingVerification → Active ↔ TemporarilySuspended / Disabled → Active (authorized) → Terminated`; invalid transitions 409; history preserved.
- FR-USR-02: Tenant membership carries status, user, tenant, role assignments, scopes, invited/joined timestamps; removing membership does not delete central identity.
- FR-USR-03: User profile/contact details managed with validation (Bangladesh phone normalization/validation helper); user language preference persisted.
- FR-USR-04: `User` is separate from `Employee`; Core stores employee/assignment reference contracts; HR owns detailed employment data later; termination integration event deactivates memberships/sessions.
- FR-USR-05: Bulk user import supported through shared import framework with tenant/permission scope and error reporting.

### 4.4 Organization and Effective Dating (`FR-ORG`)

- FR-ORG-01: CRUD organization units of types `BusinessUnit`, `Branch`, `Department`, `Team` with parent/child hierarchy, code unique per tenant, path/tree query.
- FR-ORG-02: CRUD positions/job titles with optional grade and department association.
- FR-ORG-03: Effective-dated employee organization assignments (employee reference, org unit, position, effective from/to, approval actor); creation of new assignment on transfer closes previous open assignment as of new effective date; history never overwritten.
- FR-ORG-04: Effective-dated reporting relationships supporting primary/secondary/matrix manager types and acting/delegated flags.
- FR-ORG-05: As-of query returns employee assignment/organization context effective on a requested date; invalid overlap rejection/closure rules enforced.
- FR-ORG-06: Organization tree lookup cached tenant-scoped with version invalidation on organization writes; historical transactions can resolve original organization context.
- FR-ORG-07: Organization changes and transfers audited with actor, effective date, reason/approval reference.

### 4.5 Authorization and Approval Authority (`FR-AUTH`)

- FR-AUTH-01: Permission catalog identifies module, resource, action, optional data scope/context; seeded permissions include tenant/user/role/config/email/audit/org/legal/localization/cache/import permissions.
- FR-AUTH-02: Tenant roles bundle permissions; tenant admins may create custom roles within platform security constraints; role assignment attaches to membership; changes audited and invalidate permission cache.
- FR-AUTH-03: Nine data scopes supported: `Own`, `Assigned`, `DirectReports`, `Team`, `Department`, `Branch`, `BusinessUnit`, `AllTenant`, `Explicit`; scope filter applied to list/detail/report/export queries.
- FR-AUTH-04: ABAC contextual rules (e.g., department/branch ownership, amount cap, record state, export restriction) evaluated server-side; failures return 403 with stable code and do not leak resource existence across tenants (404).
- FR-AUTH-05: Approval limits by role/position/individual with currency/amount; delegations with effective from/to; active delegation required for delegated authority; expired delegation denied.
- FR-AUTH-06: Self-approval refused with stable code; segregation-of-duties conflicting permission pairs denied; emergency access requires reason/audit.
- FR-AUTH-07: Every protected API, background job, report and export calls server-side authorization; hidden UI never authorizes; denials audited where security-relevant.
- FR-AUTH-08: Authorization decisions use current role/permission versions; cache short TTL/invalidation on role/permission/membership changes; no stale authorization beyond approved staleness bound.

### 4.6 Configuration and Secrets (`FR-CFG`)

- FR-CFG-01: Configuration definitions declare unique key, display name/description, type, allowed values, supported scopes, default value, validation, sensitivity, approval requirement, overridable flag and mandatory-minimum flag.
- FR-CFG-02: Resolution order Platform → Tenant → Branch → Module → User; non-overridable platform/compliance minimum cannot be overridden by lower scope and returns 422 naming key/rule.
- FR-CFG-03: Changing a value creates a version with effective-from, changed-by/at, previous value, approval metadata where required; history query supported; values never silently overwrite history.
- FR-CFG-04: Each change applies effective date, audits, and invalidates affected tenant-scoped cache/config keys.
- FR-CFG-05: Secrets stored only as `SecretReference` (provider/key/name/masked hint/last-rotated) in DB; secret material kept in `ISecretStore`; API never returns secret values; logs mask; rotation/revocation supported.
- FR-CFG-06: Canonical configuration keys are validated at startup and documented in `.env.example`: `Platform:Cache:Enabled` (default true in production), `Platform:Cache:DefaultTtlSeconds`, `Platform:Cache:MaxEntries`, `Platform:Cache:Features:{Feature}:Enabled` and `Platform:Cache:Features:{Feature}:TtlSeconds` for features `Localization`, `Configuration`, `Modules`, `Entitlements`, `Permissions`, `EmailTemplates`, `Organization`; `Platform:Jurisdiction:DefaultCountry=BD`, `Platform:Jurisdiction:DefaultCurrency=BDT`, `Platform:Jurisdiction:DefaultTimeZone=Asia/Dhaka`; `Platform:Localization:DefaultLanguage=bn-BD`, `Platform:Localization:FallbackLanguage=en`, `Platform:Localization:SupportedLanguages=bn-BD,en`; `Communication:EmailQueue:Enabled`, `DispatchIntervalSeconds=60`, `BatchSize`, `MaxConcurrency`, `MaxAttempts`, `RetryBaseDelaySeconds`, `LockLeaseSeconds`, `RetentionDays`.
- FR-CFG-07: Configuration definitions include retention/legal-hold, security policy minimums, email defaults and regional formats; tenant admins can only edit allowed scopes.

### 4.7 Communication and Queued Email (`FR-COM`)

- FR-COM-01: No request path, module, controller or application service references SMTP/provider libraries or sends email inline; architecture test enforces only infrastructure email adapter references provider libraries.
- FR-COM-02: Shared communication contract `ICommunicationService.EnqueueAsync` persists `EmailQueueMessages` inside the current Unit of Work transaction with `TenantId`, recipients (to/cc/bcc address/display name), resolved sender/reply-to, subject, rendered HTML/text, template key/locale/version, protected template data, provider config ref, status, priority, `ScheduledForUtc`, `AvailableAtUtc`, attempt count, max attempts, next attempt time, lock owner/lease expiry, last error code/masked message, provider message ID, idempotency key, correlation ID, created-by/created/updated/sent timestamps and row version/concurrency token.
- FR-COM-03: Enqueue validates addresses/template/sender, resolves recipient locale snapshot (user/request → tenant default → English fallback), returns queued status; never opens SMTP; “send test email” enqueues and shows queue status.
- FR-COM-04: Queue statuses `Queued`, `Processing`, `Sent`, `Failed`, `DeadLettered`, `Cancelled`, `Suppressed`; priority and scheduled-for supported; due selection honors `AvailableAtUtc`/`ScheduledForUtc` and non-cancelled/non-terminal states; transactional/invitation/recovery messages outrank bulk/notification messages so bulk sends cannot starve them; per-tenant sending limits honored; dead-letter/retry views and actions are audited; dedicated automated tests cover the queue/dispatcher behavior in AMD-03.11.
- FR-COM-05: Hosted dispatcher runs every 60 seconds by default and configurable via validated `Communication:EmailQueue:DispatchIntervalSeconds` (and Enabled/BatchSize/MaxConcurrency/MaxAttempts/RetryBaseDelaySeconds/LockLeaseSeconds/RetentionDays) without code change; default remains 60 when unconfigured; runtime behavior documented (configuration is re-read/validated each cycle so interval changes apply without redeployment).
- FR-COM-06: Dispatcher claims due rows transactionally with row-level locks/leases so concurrent dispatchers/instances never double-send; reclaims expired leases safely; enforces idempotency keys; isolates tenants and provider configs/credentials; never uses tenant A config for tenant B.
- FR-COM-07: Provider adapter resolves secret via `SecretReference` at send time; dev/test uses capture transport (records sent messages for assertions, no network); transient errors retry with exponential backoff+jitter up to max attempts, permanent/exhausted failures move to `DeadLettered`; next attempt computed; attempts recorded in `EmailDeliveryAttempts` with attempt number, times, outcome, provider response code/masked message, duration.
- FR-COM-08: Suppression/bounce state persisted; suppressed recipients move to `Suppressed`; admin can inspect queue with tenant/permission scope, safe content preview, attempts, cancel queued/retry failed/dead-letter (audited, requeue increments handling per policy); cancellation prevents sending.
- FR-COM-09: Metrics/heartbeat: last dispatcher run, queue depth, oldest pending age, processing/sent/failed/dead-letter counts, dispatch duration; alert conditions for stalled dispatcher/backlog/dead-letter growth; health/readiness reflects worker state.
- FR-COM-10: Retention cleanup removes old terminal queue/attempt rows per RetentionDays policy while respecting audit metadata; cleanup audited/metriced.
- FR-COM-11: Notification templates versioned by `TemplateKey + Locale + Version`, Bangla/English required, placeholders/plural validated, published/retired audited and cached with invalidation; dispatcher renders/sends the locale/template snapshot captured at enqueue.
- FR-COM-12: Tenant email provider configuration stores Bring-Your-Own SMTP metadata (host/port/tls/username/from/reply-to/sending limits/active) and secret reference boundary; connection/test action enqueues test message (no synchronous SMTP); rotation/revocation supported.
- FR-COM-13: Queue content/template data protected at rest where sensitive (data-protection abstraction) and logs/errors redact credentials/sensitive content; queue APIs enforce tenant/permission checks.
- FR-COM-14: In-app `NotificationMessages` are persisted tenant-scoped with recipient, template key/locale/version, title/body snapshot, status (`Unread`/`Read`/`Archived`), link/resource reference and timestamps; read/archive APIs enforce recipient/membership authorization; channel abstraction supports SMS/push/in-app/webhook extensions with per-channel provider configuration/credentials/retry metadata (email implemented in this release, other channels extensible and documented as phased).

### 4.8 Workflow and Approval (`FR-WKF`)

- FR-WKF-01: Versioned workflow definitions with name/code/version/steps/conditions/amount limits/role or organization routing; published versions immutable; draft edits allowed.
- FR-WKF-02: Workflow instances support `Pending`, `InProgress`, `Approved`, `Rejected`, `Cancelled`, `Expired`; each transition validates current step/state, actor authority, delegation, separation of duties and self-approval refusal.
- FR-WKF-03: Conditional/amount-based routing evaluates request amount against active approval limits; multi-level steps advance on approval and stop on rejection; rejection reason required.
- FR-WKF-04: Delegation and escalation metadata, timeout/expiry handling and resubmission supported; optional simulation/dry-run returns proposed route without state change.
- FR-WKF-05: Every transition audited with actor, definition version, instance, step, decision, comment/reason, timestamp.

### 4.9 Audit and Governance (`FR-AUD`)

- FR-AUD-01: AuditEvent records actor user/membership/support grant, tenant (nullable platform), action, resource type/id, timestamp UTC, outcome, correlation ID, IP/user-agent where available, and change details (redacted for secrets/PII minimization).
- FR-AUD-02: Audit stream append-only; each event stores previous hash and hash over canonical fields (SHA-256) per stream; update/delete blocked by application service and DB permissions/architecture; verification endpoint recalculates chain per tenant/platform and reports breaks.
- FR-AUD-03: Security events (login success/failure, lockout, recovery, MFA, invitation, session revoke, role/permission/config/tenant/support access, exports/bulk operations) recorded.
- FR-AUD-04: Audit query supports platform admins (platform stream/cross-tenant with audit permission) and tenant admins (own tenant only); paging/filtering; retention/legal hold policy metadata; export audited.
- FR-AUD-05: Logs contain no passwords/tokens/secrets/unnecessary personal data; structured logging uses correlation IDs and redaction helpers.

### 4.10 Documents, Numbering, Jobs (`FR-DOC`, `FR-NUM`, `FR-JOB`)

- FR-DOC-01: Upload validates size limit, allowlisted content types/extensions, filename sanitization, permutation/checksum, malware-scan hook; tenant-scoped storage path/key; metadata persists original name, content type, size, hash, category, owner, version chain, retention/legal-hold.
- FR-DOC-02: Download/authorization enforces tenant and permission scope, returns safe `Content-Disposition`; version retrieval supported; deletion respects legal hold; audit on upload/download/delete.
- FR-NUM-01: Number sequences keyed by tenant/branch/module/document type/financial year with prefix/pattern/padding/current/next/reset; allocation is concurrency-safe; duplicates impossible under parallel requests; gap policy enforced/recorded; statutory gap hook exposed.
- FR-JOB-01: Job definitions/executions support tenant-aware one-time/recurring scheduling with timezone, retry/dead-letter, idempotency key, concurrency control, history, cancellation/rescheduling and audit; background workers never infer tenant from untrusted payload.

### 4.11 API, Integration, Entitlements, Search (`FR-API`, `FR-ENT`, `FR-SRCH`)

- FR-API-01: REST `/api/v1` routes with consistent resource/action conventions, paging envelope `{ items, page, pageSize, totalCount }`, idempotency key enforcement for commands that create side effects, correlation ID echoed/created, validation errors 422 with field details, conflicts 409, unauthorized 401, forbidden 403, not found/cross-tenant 404.
- FR-API-02: API clients registered with client ID, hashed secret/API key, scopes, active/revoked status, rotation timestamps; authentication via API key/client credentials; revoked 401; last-used tracking.
- FR-API-03: Webhook subscriptions with event types, target URL validation, signing secret reference, active flag, delivery history/retry/replay; delivery via background job (no inline long I/O).
- FR-API-04: Rate limiting/quotas per tenant/client policy enforced at API boundary; 429 with stable code.
- FR-ENT-01: Plans with feature entitlements/module flags/limits; tenant entitlement overrides/trials; module enabled only if entitled and registered; feature flag never bypasses authorization.
- FR-SRCH-01: Search endpoint filters results by tenant, permission, and data scope; never returns cross-tenant or unauthorized records; supports Bangla/English normalized matching; paging.

### 4.12 Localization (`FR-LOC`)

- FR-LOC-01: Supported baseline locales `bn-BD` and `en`; additional locales addable through localization resources/tables without schema rewrite; `bn-BD` and `en` first-class.
- FR-LOC-02: Versioned localization resources/dictionaries per module keyed by `ResourceKey + Locale + Version + Module`, with text, status (`Draft`/`Published`/`Retired`), updated-by/at, publication audit; localization scope includes UI labels, navigation, validation/error messages, API error display messages, notifications, email subject/body/formatting, PDFs, reports, exports, admin screens, help text and system-generated documents; user-entered business data is not auto-translated; missing required key in either baseline locale fails localization completeness test/build check; translation import/export is governed and audited.
- FR-LOC-03: Language resolution order: explicit request/UI locale (`Accept-Language`/`X-Locale` supported locales) → user preferred language → tenant default language → platform fallback `en`; invalid locale falls back; response includes resolved locale header; Gregorian calendar is baseline and additional business calendars are supported through configuration.
- FR-LOC-04: Error/validation responses carry stable language-neutral `code` plus localized `message` resolved for locale; no hardcoded user-visible strings in API/UI/templates; tests check key coverage and no hardcoded text.
- FR-LOC-05: Locale-aware formatting service formats dates/times in UTC storage → `Asia/Dhaka`/user timezone, numbers, currency `BDT`, optional Bangla numerals, Bangla Unicode normalization (`NFC`) and Bangla-aware collation/search normalization.
- FR-LOC-06: Email/PDF/export templates localized with placeholder/plural validation; templates never concatenate untranslated fragments; queue snapshots recipient locale/template; CSV/XLSX exports round-trip UTF-8 Bangla text; PDF rendering MUST embed/use Bangla-capable fonts, handle conjunct forms and Unicode correctly and produce readable Bangla and English documents; automated PDF text-integrity tests are mandatory (no exemption).
- FR-LOC-07: Locale never changes stored dates, amounts, legal values or accounting semantics; user/tenant language preference persists; UI switcher changes display immediately and reloads resources; Playwright checks cover key flows in Bangla and English, including layout principles compatible with right-to-left scripts where relevant.

### 4.13 Bangladesh Jurisdiction and Labour-Law Framework (`FR-LGL`)

- FR-LGL-01: Default jurisdiction for new tenants is `BD`, currency `BDT`, timezone `Asia/Dhaka`, languages `bn-BD` and `en`; jurisdiction stored as explicit versioned configuration; a tenant may configure branches with different operational calendars while the legal jurisdiction remains explicit; onboarding legal-document checklists are tenant/category-configurable, not one hardcoded universal list.
- FR-LGL-02: Legal rule sets record jurisdiction, legal source/title, effective from/to dates, version, approval/legal-review reference, status (`Draft`/`Approved`/`Retired`), rule parameters (structured JSON), localized labels/templates (bn-BD/en), created/approved/retired actors and timestamps.
- FR-LGL-03: Cover Bangladesh Labour Act, 2006 (as amended), Bangladesh Labour Rules, 2015 (as amended), minimum-wage determinations and applicable sector-specific rules (e.g., Bangladesh EPZ Labour Act, 2019) as a configurable domain: working hours/overtime, weekly/festival holidays, leave/maternity, wages/payment timing/minimum wage/deductions, employment records/registers/notices/forms, termination/separation, child-labour prohibitions, occupational safety/welfare, workers' compensation, industrial-relations/trade-union obligations. This is rule-pack coverage framing, not legal advice.
- FR-LGL-04: Draft legal rule versions require approval with qualified legal-review reference before `Approved`; changes audited; approved historical versions never overwritten; retire sets effective-to/status; historical transactions/reports resolve the version effective on their date (as-of query).
- FR-LGL-05: Tenant policy override validation checks mandatory legal minimums; an attempt to set a lower value returns 422 with error naming violated rule key and version; allowed stricter policies accepted; no hardcoded labour-law constants in core entities.
- FR-LGL-06: Versioned statutory calendars/holidays (statutory/festival/weekly rest) in Bangla/English; resolution as-of date returns applicable holidays/rest days and calendar version; statutory numbering/gap policy hooks exposed to number sequences.
- FR-LGL-07: Statutory document/register/notice templates versioned in bn-BD/en with placeholders; auditable generation/rendering metadata and localized labels.
- FR-LGL-08: HR/Payroll contract boundary: Core exposes legal-rule/calendar/template contracts and data; future HR/Payroll module consumes them without editing core internals; Core does not ship detailed payroll calculation logic.
- FR-LGL-09: Legal-rule publication/retirement/legal review changes audited; record data-residency preference (Bangladesh) and qualified legal/compliance review sign-off requirement; API responses carry not-legal-advice disclaimer where rule content returned.
- FR-LGL-10: Tests cover effective-dating resolution, approval/legal-review audit, mandatory-minimum refusal, statutory calendar resolution, numbering gap policy, Bangla/English statutory template rendering, change audit and HR/Payroll contract boundary; UAT includes Bangladesh labour-law scenario.

### 4.14 Caching (`FR-CCH`)

- FR-CCH-01: `ICacheService` cache-aside abstraction with typed get/set/remove, `GetOrCreateAsync` supporting single-flight per key, tenant-scoped cache key factory (`tenant:{tenantId}:{feature}:{key}:v{version}`, platform `platform:{feature}:{key}:v{version}`); direct `IMemoryCache` use confined to caching implementation (architecture test enforces).
- FR-CCH-02: Cache candidates include localization resources/templates, module manifests/navigation, tenant metadata/domains, resolved configuration, role/permission catalog and membership authorization data, entitlements, non-secret email provider metadata/templates, currency/timezone/format lookups, organization tree lookups and static lookups.
- FR-CCH-03: Every entry has explicit TTL from per-feature configuration (fallback default TTL) and bounded cache size (`Platform:Cache:MaxEntries`) with eviction/denial handling; toggles `Platform:Cache:Enabled` and per-feature `Platform:Cache:Features:{Feature}:Enabled`.
- FR-CCH-04: Invalidation service bumps tenant-scoped version stamps/removes affected keys on tenant lifecycle change, config write/activation, role/permission/membership change including user security-stamp changes (password/MFA/session/role/membership revocation), localization/template publication, organization write/transfer, entitlement/module change; cached values never outlive invalidation.
- FR-CCH-05: Single-flight prevents stampede for concurrent misses; failure/disabled cache never makes request fail with unhandled error and never returns valid-looking stale/transient data; cache miss falls back to repository/DB with timeout/retry policy; transient failures not cached; bounded cache size/eviction and per-feature disable toggles supported; authorization decisions cached only with explicit versioning and short TTL; multi-instance coherence via version-stamped keys/outbox invalidation or optional distributed adapter with documented staleness bound.
- FR-CCH-06: Never cache secrets, passwords, SMTP credentials, tokens, one-time tokens, active sessions or mutable transactional state; cached objects preserve tenant/filter scoping (no cross-tenant leak).
- FR-CCH-07: Emit hit/miss/eviction/invalidation/duration metrics and log summary without sensitive payloads; cache health/ops runbook; multi-instance coherence design: version-stamped keys, outbox/event invalidation contract and optional distributed adapter, documented staleness bound.
- FR-CCH-08: Unit tests cover hit avoids repository call, miss populates, TTL expiry, invalidation, disabled mode, failure fallback, single-flight, bounded size, no secrets and tenant-separated keys; integration tests against real SQL Server prove repeated query avoids DB call, invalidation updates behavior, tenant A cannot receive tenant B data, concurrent fill single-flight.

### 4.15 Module Extension and Bulk Import/Export (`FR-MOD`, `FR-IMP`)

- FR-MOD-01: Module manifest declares identity, display name, version, core compatibility range, permissions, navigation, configuration definitions, localization resource metadata (bn-BD/en required), legal-policy extension metadata where relevant, jobs, events, migrations, entitlement hooks and data ownership.
- FR-MOD-02: `IModuleRegistry` registers modules at startup without editing core switch statements; duplicate module ID returns error; module enabled per tenant entitlement; module contract tests verify registration, manifest completeness and isolation (no cross-module internal references); upgrade path runs ordered module migrations with compatibility checks; disable preserves data.
- FR-IMP-01: Shared bulk import framework supports CSV and XLSX templates per import type; streaming parse; per-row validation with row/column/field/error code/localized message; dry-run preview; modes `AllOrNothing` and `PartialSuccess`; max rows limit (10,000 default) and file-size limit (10 MB default) with 413/422 on exceed; background job when row count above threshold (500 default); per-tenant concurrency/rate limit; background import retry/dead-letter/cancellation and progress query; locale-aware text/boolean/date/number parsing.
- FR-IMP-02: Import request is idempotent by `Idempotency-Key`; authorization checked for operation/tenant/row scope; tenant isolation prevents cross-tenant rows; imports audited; progress/status query; cancellation supported; partial-success commits valid rows and records failed rows/fields in error report; all-or-nothing commits none on any validation failure.
- FR-IMP-03: Error report downloadable as localized CSV/XLSX; secure expiring export downloads; export projections tenant/permission scoped and exclude secrets/tokens and sensitive fields not explicitly allowed; malware-scan hook; retention policy for reports/exports; audit on import/export/download; expired/unauthorized download returns 404/403.
- FR-IMP-04: At least users and organization units import types are provided by Core; module can register template/mapper/validators/permission/projection using shared framework; Bangla/English templates and UTF-8 round-trip tested.

### 4.16 Governance and Operations (`FR-GOV`, `FR-OPS`)

- FR-GOV-01: After every BMAD document batch, `agy` print-mode verification is run against source requirements/amendments; command, prompt and raw output saved under `aidlc-docs/reviews/agy/{yyyyMMdd-HHmm}-{batch}.md`; `AGY-xxx` findings logged in `issue-log.md` with disposition/owner/fix/re-verify/status.
- FR-GOV-02: Standardized gate rule: no gate approved with unresolved valid finding; Blocking/Major fixed by owning specialist and re-verified; Minor fixed or PO-accepted with rationale; false positives cited; waiver documented in audit/state; `agy` never authors official artifacts/replaces bmad-review/gates/legal review; pre-release sweep mandatory before Build and Test / Release Readiness gates.
- FR-OPS-01: Health `/health`, readiness `/health/ready` reflect DB connectivity, email dispatcher heartbeat/state, cache state; metrics `/metrics` or equivalent expose queue/cache/auth counters; structured logs with correlation IDs and redaction.
- FR-OPS-02: SQL Server 2022 EF Core migrations and seed apply to clean and existing DB; seed includes Bangladesh defaults, permissions, roles, localization bn-BD/en, notification templates, email provider metadata, legal rule packs (with approval metadata/legal disclaimer), statutory calendar. Rollback/backup plan tested/documented.
- FR-OPS-03: One-command start via Docker Compose SQL Server + API + Angular development; Makefile targets `install`, `run`, `test`, `lint`; OpenAPI exported at `docs/api/openapi.yaml`; `.env.example` complete; no secrets in source/history/logs/images; `.dockerignore` next to Dockerfiles.
- FR-OPS-04: Coverage floors API/domain ≥80%, console ≥65%; zero compiler warnings and zero linter findings; linters never disabled; every acceptance criterion and edge case has a named passing test.

### 4.17 Support Access Governance (`FR-SUP`)

- FR-SUP-01: Platform support access requires an explicit `SupportAccessGrant` with requesting/approving actors, tenant, business reason, granted permissions/scope, start time, expiry time and status (`Pending`, `Active`, `Revoked`, `Expired`); tenants or authorized platform approvers per support policy approve; permanent unrestricted provider access is prohibited.
- FR-SUP-02: Active grant is validated server-side on every request alongside the support engineer identity and is time-limited and revocable; expired/revoked grants return 403; grant scope cannot exceed approved tenant/permissions; every action under a grant is audited and tagged with the grant ID.
- FR-SUP-03: Tenant administrators can review support-access history for their tenant (grants, reasons, actions, expiry/revocation); grant creation/approval/revocation and use are audited; grant never bypasses tenant data isolation tests.

### 4.18 Platform and Tenant Admin Console (`FR-UI`)

- FR-UI-01: Angular standalone console provides separate platform administration and tenant administration areas with route guards and server-backed authorization; a tenant administrator never receives platform privileges and vice versa; hidden navigation is not an authorization control.
- FR-UI-02: Console covers key journeys in Bangla and English with a persistent language switcher: sign-in/tenant selection/MFA/recovery, dashboard, tenant registry/onboarding/lifecycle, users/invitations/memberships/sessions, organization/transfers, roles/permissions/approval limits/delegation, configuration, email provider/queue (inspect/preview/cancel/retry), localization, legal rules/calendars/templates, workflow, audit, documents, numbering, jobs, API clients/webhooks, entitlements, bulk import/export, support access.
- FR-UI-03: UI displays API validation/error messages with stable code + localized text, handles 401/403/404/409/422/429 consistently, shows loading/empty/error states, and meets responsive/accessibility baseline; Playwright tests cover key flows in both Bangla and English.

### 4.19 Tenant Data Governance and Retention (`FR-DAT`)

- FR-DAT-01: Configurable retention policies per data category (audit, queue attempts, jobs, documents, exports/imports, notification messages) with legal-hold flag; records under legal hold cannot be deleted by retention/deletion processes; retention cleanup jobs audit counts/results.
- FR-DAT-02: Tenant-aware data export package request (subject to authorization/approval and audit) produces a secure expiring download containing tenant-scoped platform data in documented JSON/CSV formats; expired/unauthorized download returns 404/403; export never includes secrets/tokens.
- FR-DAT-03: Controlled deletion/tenant exit request follows lifecycle and legal-hold checks, requires authorized approval, audits actions, removes or anonymizes tenant data according to policy while preserving required audit/legal records; data-residency preference (Bangladesh) is documented in operations.

## 5. Non-Functional Requirements

| ID | Requirement | Target / Verification |
|---|---|---|
| NFR-SEC-01 | Authentication/password/MFA/recovery/session security | PBKDF2 hashing, lockout, short-lived JWT, rotating hashed refresh tokens, revocation on suspension; auth tests |
| NFR-SEC-02 | Tenant isolation defense in depth | Server tenant context + EF filters + RLS + tenant cache/queue/storage keys; cross-tenant 404 tests |
| NFR-SEC-03 | Authorization on all paths | API/jobs/reports/exports enforce RBAC/scopes/ABAC/approval limits; 401/403/404/409/422 tests |
| NFR-SEC-04 | Secret management & redaction | Secret references only; no secret in DB/log/cache/git; secrets masked in UI/errors; rotation/revocation; tests/secret scan |
| NFR-SEC-05 | Transport/upload/API hardening | Security headers: `Content-Security-Policy`, `Strict-Transport-Security` max-age ≥31536000 on HTTPS, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`; CORS allowlist, no wildcard on authenticated routes; input validation, size/MIME limits, rate limits with 429, idempotency, safe errors; security tests |
| NFR-SEC-06 | Audit tamper resistance | Hash-chained append-only events; verification test detects tamper; security event alerts and ≥90-day audit/log retention minimum (configurable longer) |
| NFR-PERF-01 | Response time | Interactive auth/reads/writes p95 ≤500ms and 95% ≤2s at baseline; reports/exports p95 ≤10s or background job with progress; bulk import/export background path; performance notes/test |
| NFR-PERF-02 | Scale baseline | ~2,000 concurrent active users design target; stateless API + SQL Server; load test guidance and measured baseline test |
| NFR-PERF-03 | Email dispatch latency | Default interval 60s; due messages p95 dispatched ≤120s; dispatch throughput ≥ configured BatchSize per cycle; configurable interval re-read without code change; dispatcher metrics/heartbeat verified |
| NFR-PERF-04 | Cache efficiency | Instrumented repeated read for configured reference data issues zero repository/DB calls after first load; ≥90% cache hit rate on repeated localized/config/org reads in benchmark; benchmark note records DB-call reduction |
| NFR-RES-01 | Availability/DR | 99.9% availability design target; RPO ≤1h, RTO ≤4h; DR strategy Warm Standby (RESILIENCY-02) with tested SQL Server full/differential/log backup+restore runbook; change management via versioned migrations, CI gates and rollout/rollback plan (RESILIENCY-03); configurable backup retention; Bangladesh hosting/data-residency preference documented |
| NFR-RES-02 | Failure resilience | Email retry/backoff/dead-letter; cache failure fallback; DB timeout/retry; health/readiness; resiliency baseline design notes |
| NFR-OBS-01 | Observability | Structured logs with ≥90-day retention, correlation IDs, metrics for queue/cache/auth/API, health/readiness, security event alerts, alerts docs; no secrets/PII in logs |
| NFR-LOC-01 | Localization completeness | bn-BD/en mandatory resources/templates; missing-key test fails; fallback chain; Bangla Unicode/collation/fonts; UTF-8 large/export/PDF integrity; Playwright both languages |
| NFR-LGL-01 | Bangladesh legal compliance | Versioned effective-dated legally reviewed rule packs; mandatory-minimum enforcement; statutory calendars/templates/numbering; audit; legal sign-off; legal disclaimer |
| NFR-CCH-01 | Cache safety | Tenant-scoped versioned keys, TTL, invalidation, single-flight, size bounds, metrics/toggles, no secrets, multi-instance coherence with staleness bound |
| NFR-ENG-01 | SOLID/layering/repository/UoW/module boundaries | Architecture tests enforce dependency direction (Domain/Application do not reference Infrastructure; API does not use DbContext), one repository interface per aggregate root (no generic `IRepository<T>` leaking `IQueryable`/EF types), Unit of Work owns use-case transaction boundaries, business logic not in repositories/controllers, module isolation, no direct SMTP/provider SDK outside email adapter, direct `IMemoryCache` confined to caching implementation, no hardcoded user-visible strings where feasible |
| NFR-ENG-02 | Testing/quality | Mandatory pure unit tests per rule/edge case named `Method_WhenCondition_ExpectOutcome` using fakes/time abstraction (no database, network, file system, SMTP or real clock); repository/RLS/job/bulk integration tests run against real SQL Server 2022, never EF InMemory; coverage ≥80% API/domain, ≥65% console; zero compiler warnings/lint; Playwright E2E |
| NFR-COM-01 | Email queue verification | Dedicated unit/integration/architecture tests prove: enqueue persists and never sends; dispatcher default 60s and overridden interval; due-only/priority/scheduled delivery; concurrent dispatchers no duplicate via locks/leases; retry/backoff/jitter/dead-letter; attempt history; suppression/bounce; idempotency; tenant/provider credential isolation; audited admin retry/cancel; queue cleanup/retention; architecture ban on SMTP/provider references outside adapter |
| NFR-ENG-03 | Performance/resilience tests | Baseline latency/throughput, bulk import/export, queue backlog/dispatch, cache hit-rate/DB-call reduction, backup/restore/DR checks documented/run |
| NFR-OPS-01 | Deployability | SQL Server 2022 migrations/seed, Docker Compose, Dockerfiles + .dockerignore, Makefile, README setup/run/test, OpenAPI committed, no secrets, tagged release |

## 6. Data Requirements (Conceptual Entity Set)

The ERD (Winston, `aidlc-docs/inception/application-design/erd.md`) is authoritative for tables/columns/constraints/indexes/RLS. Required conceptual entities include: Tenants, TenantSubscriptions, TenantDomains, Users (identity), UserCredentials, UserSessions, TenantMemberships, Invitations, OrganizationUnits, Positions, EmployeeOrganizationAssignments, ReportingRelationships, Roles, Permissions, RoleAssignments, DataAccessPolicies, Delegations, ApprovalLimits, ConfigurationDefinitions, ConfigurationValues, ConfigurationVersions, SecretReferences, EmailProviderConfigurations, EmailQueueMessages, EmailDeliveryAttempts, EmailSuppressions, NotificationTemplates, NotificationMessages, WorkflowDefinitions, WorkflowInstances, AuditEvents, ScheduledJobs, JobExecutions, DocumentMetadata, NumberSequences, ApiClients, WebhookSubscriptions, FeatureEntitlements, Plans, ModuleRegistrations, ImportBatches, ImportRows, ExportRequests, BangladeshLegalRuleSets, BangladeshLegalRuleVersions, StatutoryCalendars, StatutoryHolidays, StatutoryTemplates, LocalizationResources, CacheVersionStamps, SupportAccessGrants, LegalReviewSignoffs. All tenant-owned tables include `TenantId`; cache versioning fields support invalidation; email queue/attempts and legal effective-date lookups have supporting indexes; RLS noted for tenant tables.

Data governance: timestamps stored in UTC; `nvarchar` Unicode for Bangla; retention/legal-hold metadata; audit records append-only; secrets excluded from DB content (only references/metadata).

## 7. Decision Table (D-01 to D-31)

Full choice, reason, consequence and approver are recorded in `aidlc-docs/inception/requirements/decisions.md`; this table is the SRS decision record required by the pipeline.

| Decision | Choice summary | Status |
|---|---|---|
| D-01 | Whole Core Platform program PRD; first wave I-1/I-2 with foundations delivered early | PO-selected pending Requirements gate |
| D-02 | Shared SQL Server DB with TenantId, EF filters, SQL Server RLS and tenant-scoped cache/queue/storage | PO-selected pending Requirements gate |
| D-03 | Central identity separate from membership; PBKDF2, JWT+refresh, MFA, lockout, hashed invitations | PO-selected pending Requirements gate |
| D-04 | User separate from Employee; future HR owns detailed employment data | PO-selected pending Requirements gate |
| D-05 | Effective-dated additive history; as-of resolution; never overwrite | PO-selected pending Requirements gate |
| D-06 | RBAC + permissions + 9 scopes + ABAC + approval limits/SoD/no self-approval server-side | PO-selected pending Requirements gate |
| D-07 | Platform → Tenant → Branch → Module → User versioned configuration with non-overridable minimums | PO-selected pending Requirements gate |
| D-08 | SecretReference only; secret store/vault; no secrets in DB/logs/cache/git; Bangladesh data residency preference | PO-selected pending Requirements gate |
| D-09 | Reusable versioned workflow engine with approvals/delegation/escalation/audit; modules own data | PO-selected pending Requirements gate |
| D-10 | DB-queued email + 60s configurable scheduled dispatcher + provider adapter only; no direct SMTP | Locked by AMD-03 |
| D-11 | Plans/subscriptions/entitlements built; payment integration deferred | PO-selected pending Requirements gate |
| D-12 | REST /api/v1, OpenAPI, JWT users, API clients/keys, idempotency, correlation, paging, rate limits | PO-selected pending Requirements gate |
| D-13 | bn-BD/en first-class localization, Bangladesh legal rules/calendars, filtered search | Locked by AMD-01/AMD-02 |
| D-14 | Measurable NFRs: p95 ≤500ms/95% ≤2s, 2000 users, 99.9%/RPO 1h/RTO 4h Warm Standby, cache hit ≥90%, coverage floors | PO-selected pending Requirements gate |
| D-15 | Retention policies, legal hold, tenant export, controlled deletion, audit | PO-selected pending Requirements gate |
| D-16 | Support grants explicit/purpose-specific/time-limited/least-privilege/audited/revocable | PO-selected pending Requirements gate |
| D-17 | Hash-chained append-only audit; chain verification | PO-selected pending Requirements gate |
| D-18 | Upload allowlist/size/malware-scan hook/tenant storage/authorization/retention | PO-selected pending Requirements gate |
| D-19 | Concurrency-safe sequences; AllowGaps/NoGaps policy; statutory gap hook | PO-selected pending Requirements gate |
| D-20 | Public repo until results; typed commits; no AI co-author/secrets; v1.0.0 release gate | PO-selected pending Requirements gate |
| D-21 | Repository per aggregate + Unit of Work; EF Core in Infrastructure only; no DbContext leakage | PO-selected pending Requirements gate |
| D-22 | Module manifest/extension contract with permissions/navigation/localization/legal/jobs/events/migrations/entitlements | PO-selected pending Requirements gate |
| D-23 | SOLID and architecture tests; mandatory pure unit tests; coverage floors; zero warnings/lint | PO-selected pending Requirements gate |
| D-24 | CSV/XLSX bulk import/export; dry run; AllOrNothing/PartialSuccess; 10,000 row limit; 500 background threshold | PO-selected pending Requirements gate |
| D-25 | Bulk import/export idempotency, authorization, malware scan, expiring exports, audit, retention | PO-selected pending Requirements gate |
| D-26 | Module entitlement, manifest/migrations/compatibility/contract tests, upgrade path | PO-selected pending Requirements gate |
| D-27 | Bangladesh labour-law/jurisdiction framework, versioned effective-dated legally reviewed rule packs, statutory calendars/templates/numbering, mandatory minimum, HR/Payroll contracts, legal review sign-off | Locked by AMD-01 |
| D-28 | Bangla/English localization architecture/resource governance, fallback, validation, Bangla rendering, missing-key checks | Locked by AMD-02 |
| D-29 | Database email queue, configurable 60s dispatcher, locks/retries/dead-letter/admin ops/no direct SMTP | Locked by AMD-03 |
| D-30 | Tenant-safe ICacheService over IMemoryCache, versioned keys, TTL/invalidation/single-flight/metrics/coherence | Locked by AMD-04 |
| D-31 | `agy` verification per BMAD batch, issue log, fix/re-verify, standardized gate rule/waivers | Locked by AMD-05 |

## 8. Acceptance, Verification and Traceability

- Requirements trace: BRD BR-01..BR-25 → PRD F-01..F-26 → SRS FR groups and NFRs → epics/stories/acceptance criteria/QA checkpoints → named tests (`Method_WhenCondition_ExpectOutcome`).
- Every BMAD batch is independently verified with `agy` per AMD-05; findings closed in `aidlc-docs/reviews/agy/issue-log.md` before its gate.
- Verification commands: `dotnet build`, `dotnet test`, `npm test -- --watch=false --coverage`, `npm run lint`, `npx playwright test`, `make test`, `make lint`; integration/API tests run against real SQL Server 2022 via Docker Compose.
- Legal verification: qualified Bangladesh legal/compliance review sign-off required before production for rule packs; rule content is not legal advice; assessment seed values flagged appropriately.

## 9. Assumptions and Open Points

- Payment gateway integration and detailed HR/Payroll execution are deferred per D-11 and AMD-01 contract boundary.
- Bangla-capable PDF rendering with embedded fonts, conjunct/Unicode handling and automated PDF text-integrity verification is mandatory per AMD-02; no exemption applies.
- Extension opt-ins: Security Baseline = Yes, Resiliency Baseline = Yes, Property-Based Testing = No (reasons in `aidlc-state.md`).
- Seeded legal rule packs start in `Draft`/`PendingLegalReview` with a not-legal-advice notice; tests use isolated synthetic fixtures to verify approval/legal-review transitions.

## 10. Requirement Metadata Matrix (Priority, Owner, Verification, Trace)

Every FR and NFR below carries priority, owner, verification method and upward trace to PRD feature (F-xx), business requirement (BR-xx) and amendment (AMD-xx). Detailed acceptance criteria and tests are elaborated in stories and QA checkpoints.

| Requirement | Priority | Owner | Verification | Trace |
|---|---|---|---|---|
| FR-TEN-01..08 | High | Platform Architect | Tenant/API/RLS/UI tests | F-01, F-02, BR-01, BR-02 |
| FR-IDN-01..09 | High | Security Owner | Auth/unit/API/UI tests | F-03, BR-03, AMD-02 |
| FR-USR-01..05 | High | Product Owner | Lifecycle/API/bulk tests | F-04, F-05, BR-03, BR-04, BR-21 |
| FR-ORG-01..07 | High | Product Owner | Effective-dating/API/cache tests | F-05, BR-04, BR-05, AMD-04 |
| FR-AUTH-01..08 | High | Security Owner | Authorization/ABAC/API/architecture tests | F-06, BR-06 |
| FR-CFG-01..07 | High | Platform Architect | Unit/API/config-cache/secret tests | F-07, F-08, BR-07, BR-08, AMD-03, AMD-04 |
| FR-COM-01..14 | High | Product Owner | Queue unit/integration/architecture/UI tests | F-08, F-09, F-10, BR-08, BR-09, AMD-02, AMD-03 |
| FR-WKF-01..05 | Medium | Product Owner | Workflow unit/API/audit tests | F-11, BR-10 |
| FR-AUD-01..05 | High | Compliance Owner | Audit unit/API/hash-chain/security tests | F-12, F-02, F-17, BR-11, BR-17 |
| FR-DOC-01..02 | Medium | Security Owner | Upload/download/authorization tests | F-13, F-23, BR-12, BR-21 |
| FR-NUM-01 | Medium | Platform Architect | Concurrency/unit/API tests | F-14, BR-13, AMD-01 |
| FR-JOB-01 | Medium | Platform Architect | Job unit/integration tests | F-15, BR-14 |
| FR-API-01..04 | Medium | Platform Architect | API/OpenAPI/rate-limit/auth tests | F-15, BR-15 |
| FR-ENT-01 | Medium | Product Owner | Entitlement/authorization tests | F-16, BR-02, BR-16 |
| FR-SRCH-01 | Medium | Platform Architect | Search/tenant/permission tests | F-26, BR-16 |
| FR-LOC-01..07 | High | Product Owner | Localization/missing-key/Playwright/PDF/export tests | F-10, F-17, F-18, BR-18, AMD-02 |
| FR-LGL-01..10 | High | Compliance Owner | Legal-rule unit/API/UAT/legal sign-off | F-17, F-19, BR-19, AMD-01 |
| FR-CCH-01..08 | High | Platform Architect | Cache unit/integration/architecture tests | F-20, BR-20, AMD-04 |
| FR-MOD-01..02 | Medium | Architecture Owner | Module manifest/contract/isolation tests | F-22, BR-22, BR-23 |
| FR-IMP-01..04 | Medium | Product Owner | Bulk import/export/security/audit tests | F-21, F-23, BR-21, BR-12 |
| FR-GOV-01..02 | High | Delivery Lead / PO | `agy` evidence, issue-log and gate audit checks | F-24, BR-24, AMD-05 |
| FR-OPS-01..04 | High | Operations Owner | Health/metrics/CI/coverage/lint tests | F-25, BR-01, BR-22, BR-25 |
| FR-SUP-01..03 | High | Security Owner | Support-grant authorization/expiry/audit tests | F-02, F-17, BR-17, BR-01 |
| FR-UI-01..03 | High | Product Owner | Playwright Bangla/English/authorization tests | F-17, F-02, BR-01, BR-17, BR-18, BR-19 |
| FR-DAT-01..03 | High | Compliance Owner | Retention/legal-hold/export/deletion tests | F-12, F-13, F-17, F-23, BR-11, BR-12, BR-21, BR-25, AMD-01 |
| NFR-SEC-01..06 | High | Security Owner | Security/auth/architecture/secret-scan tests | F-02, F-03, F-06, F-07, BR-01, BR-03, BR-06, BR-08, BR-25 |
| NFR-PERF-01..04 | High | Platform Architect | Performance/cache/queue benchmark tests | F-07, F-08, F-09, F-20, BR-07, BR-09, BR-20, BR-25, AMD-03, AMD-04 |
| NFR-RES-01..02 | High | Operations Owner | Backup/restore/DR/retry/health evidence | F-08, F-09, F-25, BR-09, BR-25 |
| NFR-OBS-01 | High | Operations Owner | Metrics/health/log-redaction/alerts checks | F-08, F-09, F-25, BR-09, BR-25 |
| NFR-LOC-01 | High | Product Owner | Completeness/missing-key/Bangla rendering/Playwright tests | F-17, F-18, BR-18, AMD-02 |
| NFR-LGL-01 | High | Compliance Owner | Legal-rule tests/UAT/sign-off/audit | F-19, BR-19, AMD-01 |
| NFR-CCH-01 | High | Platform Architect | Cache isolation/TTL/invalidation/coherence tests | F-20, BR-20, AMD-04 |
| NFR-ENG-01..03 | High | Architecture Owner | Architecture tests/CI/coverage/lint/performance evidence | F-22, F-25, BR-22, BR-23, BR-25, AMD-05 |
| NFR-COM-01 | High | Product Owner | Queue dispatcher unit/integration/architecture tests | F-08, F-09, BR-09, AMD-03 |
| NFR-OPS-01 | High | Operations Owner | Compose/Makefile/migrations/OpenAPI/release evidence | F-25, BR-22, BR-25 |

## 11. Approval Status

Approved at the Requirements Analysis gate on 2026-12-15 by Product Owner (standing instruction) after `bmad-review` and `agy` verification closure (AGY-001..AGY-023 resolved; closure PASS in `aidlc-docs/reviews/agy/20261215-2035-requirements-closure2.md`), recorded in `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: John
