# Application Architecture

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**AI-DLC Stage**: INCEPTION - Application Design
**Sources**: approved BRD/PRD/SRS/stories/decisions, AMD-01..AMD-05, `aidlc-docs/inception/plans/execution-plan.md`
**Author**: Winston (Architect)

## 1. Architectural Style and Principles

ERP_net_23 is a **modular monolith** built with ASP.NET Core on .NET 10 LTS, EF Core, SQL Server 2022, an Angular standalone console and Playwright E2E tests. It follows SOLID across module, use-case, interface and adapter levels; Dependency Inversion points from Infrastructure and API inward to Domain/Application abstractions; each module owns its aggregate roots/repositories, and business modules integrate through the Module Manifest and Extension Contract (no edits to core switch statements or another module's internals).

Required capabilities are separated into core modules: Tenant & Isolation, Identity & Membership, Organization & Effective Dating, Authorization & Approval Authority, Configuration & Secrets, Communication & Queued Email, Audit & Governance/Support Access, Workflow, Documents/Numbering/Jobs, API/Integration/Entitlements/Search/Notifications, Localization, Bangladesh Jurisdiction & Labour-Law Framework, Caching & Observability, Module Registry and Bulk Import/Export. Future HR, CRM, Finance, Sales, Inventory, Procurement and Fleet modules register through the manifest/contract and consume platform services.

## 2. System Context and Component View

```mermaid
flowchart TD
    Browser["Angular Admin Console (bn-BD/en)"] --> API["ASP.NET Core API /api/v1"]
    Integration["API Clients / Webhooks"] --> API
    API --> Auth["Identity, Membership, Authorization"]
    API --> Core["Tenant, Organization, Config, Workflow"]
    API --> Comm["Communication Service (enqueue only)"]
    API --> Legal["Bangladesh Legal-Rule Framework"]
    API --> Cache["ICacheService"]
    API --> Bulk["Bulk Import/Export"]
    API --> Docs["Documents / Numbering / Jobs"]
    Auth --> DB[(SQL Server 2022 + RLS)]
    Core --> DB
    Comm --> Queue["EmailQueueMessages / Attempts"]
    Queue --> Dispatcher["Hosted Email Dispatcher (60s default)"]
    Dispatcher --> Adapter["Email Provider Adapter (capture/SMTP)"]
    Adapter --> Secret["ISecretStore (SecretReference only)"]
    Legal --> DB
    Cache --> Memory["IMemoryCache (confined implementation)"]
    Docs --> Storage["IDocumentStorage (tenant-scoped)"]
    Bulk --> Jobs["Hosted Job Runner"]
    Jobs --> DB
    Audit["Hash-Chained Audit Service"] --> DB
    Core --> Audit
    Auth --> Audit
    Comm --> Audit
```

**Text fallback**: The Angular console and external API clients call the ASP.NET Core `/api/v1` API. The API delegates to application services for identity/membership/authorization, tenant/organization/configuration/workflow, communication, legal rules, caching, documents/numbering/jobs and bulk import/export. All tenant data is stored in SQL Server 2022 with EF Core query filters and RLS. Emails are written to `EmailQueueMessages`; the hosted dispatcher (60 seconds default, configurable) sends them only through the provider adapter using `SecretReference` lookups; capture transport is used in development/test. Cache entries live in IMemoryCache through `ICacheService`; direct IMemoryCache is confined to the caching implementation. Document bytes use `IDocumentStorage` with tenant-scoped keys. Audit events are hash-chained in the database.

## 3. Module Boundary and Extension Contract

```mermaid
flowchart LR
    subgraph CorePlatform["Core Platform Modules"]
        Tenant["Tenant & Isolation"]
        Identity["Identity & Access"]
        Config["Configuration & Secrets"]
        Comm["Communication & Queue"]
        Shared["Audit / Workflow / Docs / Jobs / Localization / Legal"]
    end
    subgraph Extension["Module Extension Contract"]
        Manifest["Module Manifest (identity, version, compatibility)"]
        Hooks["Permissions, Navigation, Config, Localization, Legal-Policy Hooks, Jobs, Events, Migrations, Entitlements"]
    end
    Manifest --> Hooks
    Hooks --> Tenant
    Hooks --> Identity
    Hooks --> Config
    Hooks --> Comm
    Hooks --> Shared
    Future["Future ERP Modules (HR, Finance, CRM, Inventory, Fleet)"] --> Manifest
```

**Text fallback**: A new module supplies a manifest declaring module ID, display name, version, compatibility range, permissions, navigation, configuration definitions, versioned bn-BD/en localization metadata, legal-policy metadata where relevant, jobs, events, migrations and entitlement hooks. `IModuleRegistry` validates required fields (including Bangla and English resources), registers the module without editing core switch statements, and gates access by tenant entitlement plus authorization. Modules never access another module's `DbContext` or internals; cross-module calls use contracts/events. Core provides contracts for legal rules, calendars, templates, communication, cache and bulk import/export.

## 4. Layering, SOLID and Repository / Unit of Work

- **Domain (`Erp.Domain`)**: entities, value objects, enums and domain rules with no EF Core/Infrastructure/API references.
- **Application (`Erp.Application`)**: use cases/services, repository and Unit of Work interfaces, `ITenantContext`, `ICacheService`, `ICommunicationService`, `ISecretStore`, `ILegalRuleProvider`, `IModuleRegistry`, `IBulkImportFramework`, DTOs and authorization/policy evaluators. Depends on Domain only.
- **Infrastructure (`Erp.Infrastructure`)**: EF Core `ErpDbContext`, entity configurations/migrations/seed, SQL Server RLS session interceptor, repository implementations, Unit of Work, `MemoryCacheService` over `IMemoryCache`, hosted email dispatcher/job runner, capture/SMTP provider adapter, secret store, document storage, localizer, bulk parser. Depends on Application and Domain.
- **API (`Erp.Api`)**: minimal API endpoint modules/controllers, authentication/authorization middleware, exception-to-error-contract mapping, validation, correlation ID and security headers. Depends on Application abstractions, never `DbContext`; composition root in `Program.cs` wires Infrastructure.
- **Web (`web/`)**: Angular standalone components/pages, route guards, language switcher and API client.
- **Tests**: xUnit unit (pure fakes), architecture tests (dependency direction/reflection/file scans), API/integration tests against real SQL Server 2022 (WebApplicationFactory), Angular unit tests, Playwright E2E.

```mermaid
classDiagram
    class TenantRepository {
        +GetByIdAsync(Guid id)
        +ListAsync()
        +AddAsync(Tenant tenant)
    }
    class IUnitOfWork {
        +TenantRepository Tenants
        +SaveChangesAsync()
        +BeginTransactionAsync()
        +CommitAsync()
        +RollbackAsync()
    }
    class ErpDbContext {
        +DbSet~Tenant~ Tenants
        +SaveChangesAsync()
    }
    class TenantService {
        -ITenantRepository _tenants
        -IUnitOfWork _uow
        +ProvisionAsync()
        +SuspendAsync()
    }
    TenantService --> ITenantRepository
    TenantService --> IUnitOfWork
    IUnitOfWork --> ITenantRepository
    TenantRepository ..|> ITenantRepository
    TenantRepository --> ErpDbContext
```

**Text fallback**: Domain/Application define `ITenantRepository` and `IUnitOfWork`. `TenantService` depends only on those interfaces. Infrastructure implements `ITenantRepository` and `IUnitOfWork` using `ErpDbContext`; one repository exists per aggregate root with explicit methods (no generic `IRepository<T>` leaking `IQueryable` or EF types). Business rules remain in domain/application services; repositories only persist/query. Unit of Work owns use-case transaction boundaries; `DbContext` never appears in API controllers/endpoints, domain entities or application services.

## 5. Tenancy, Identity and Security Architecture

- **Tenant context**: JWT contains user ID, active membership/tenant ID, session ID and platform-admin flag; middleware validates session and active membership, resolves tenant server-side, loads support grant if used, and sets `ITenantContext`. Client-supplied tenant IDs/headers are validated against resolved context and rejected on mismatch; cross-tenant resource lookups return 404.
- **Defense in depth**: every tenant table has `TenantId`, EF Core global query filter and SQL Server Row-Level Security using session context (`sp_set_session_context`) set per connection/transaction. Bulk operations, background workers, queue rows, cache keys, audit and exports all require tenant context; platform operations use explicit platform admin scope with audited actions.
- **Identity**: central `Users` (email, employee ID optional, PBKDF2-HMAC-SHA256 password hash, lockout, MFA TOTP secret protected and hashed recovery codes, security stamp) separate from `TenantMemberships`. Employees are referenced by stable employee reference; detailed HR data is a future module. Sessions store hashed rotating refresh tokens with expiry/revocation/reuse detection. Invitations and recovery tokens are hashed single-use with expiry; emails are queued.
- **Authorization**: RBAC roles bundle module/resource/action permissions; `RoleAssignments` attach role + one of 9 data scopes (`Own`, `Assigned`, `DirectReports`, `Team`, `Department`, `Branch`, `BusinessUnit`, `AllTenant`, `Explicit`) + optional org unit; ABAC evaluator checks contextual attributes (org ownership, record state, amount/export restrictions); approval limits and delegations are effective-dated; self-approval and SoD conflicts denied. Every API/job/report/export invokes server-side authorization.
- **Secrets**: only `SecretReferences` stored in DB (provider key, masked hint, version, rotation/revocation metadata). `ISecretStore` holds material (local env/in-memory dev store in API process; production vault adapter contract). Secrets never appear in responses/logs/cache/queue rows/audit details.
- **Support access**: explicit `SupportAccessGrant` (purpose, scope permissions, start/expiry, approver, status) with grant ID audit tagging; expired/revoked grants return 403; tenant admins can review history.
- **Security headers/CORS**: CSP, HSTS (HTTPS max-age ≥31536000), nosniff, X-Frame-Options DENY, Referrer-Policy, allowlist CORS (no wildcard on authenticated routes), rate limiting (429 + Retry-After), correlation IDs.

```mermaid
sequenceDiagram
    actor Admin
    participant API
    participant Auth
    participant Org
    participant Cfg
    participant Comm
    participant DB
    Admin->>API: POST /tenants with company details
    API->>DB: Insert Tenant PendingProvisioning + domain + audit
    Admin->>API: POST /tenants/{id}/provision (plan)
    API->>Auth: Create owner user + invitation token hash
    API->>Cfg: Seed BD/BDT/Asia/Dhaka/bn-BD/en config versions
    API->>Comm: Enqueue localized owner invitation
    Comm->>DB: Insert EmailQueueMessages Queued (no SMTP)
    API->>DB: Tenant Active, provisioning history, audit
    API-->>Admin: Tenant provisioned; invitation queued
```

**Text fallback (tenant onboarding)**: Platform admin registers company/tenant and domain; provisioning creates owner identity/invitation, seeds Bangladesh defaults and configuration versions, assigns plan/entitlement, enqueues localized invitation email in the queue (no inline SMTP), marks tenant Active, writes provisioning history and audit event; invitation is later delivered by scheduled dispatcher.

```mermaid
sequenceDiagram
    actor User
    participant UI as Console
    participant API
    participant Auth
    participant Membership
    User->>UI: Email/employee ID + password + optional MFA
    UI->>API: POST /auth/login
    API->>Auth: Verify hash, lockout, MFA, issue access JWT + hashed refresh session
    Auth-->>UI: Tokens + user profile
    UI->>API: GET /auth/memberships (Bearer)
    API->>Membership: List active memberships for user
    Membership-->>UI: Tenants list
    User->>UI: Select tenant B
    UI->>API: POST /auth/session/tenant with tenant B
    API->>Membership: Validate active membership + support grant
    Membership-->>UI: Scoped access token/context for tenant B
```

**Text fallback (login/membership selection)**: User authenticates centrally; API verifies PBKDF2 hash, lockout and mandatory MFA for admins, issues short-lived JWT and hashed rotating refresh session. Memberships listing returns authorized tenants; selecting a tenant validates active membership server-side and issues tenant-scoped context; no tenant data is returned before membership resolution.

```mermaid
sequenceDiagram
    participant Endpoint
    participant Authz
    participant Cache
    participant DB
    Endpoint->>Authz: Authorize(permission, resource, tenant context)
    Authz->>Cache: Load roles/permissions/policy version
    alt cache hit
        Cache-->>Authz: cached catalog
    else miss
        Authz->>DB: Load membership roles/scopes/policies
        DB-->>Cache: populate versioned entry
    end
    Authz->>Authz: Evaluate RBAC + data scope + ABAC + approval/SoD
    Authz-->>Endpoint: Allow or Deny(code)
    Endpoint->>DB: Execute scoped operation only if Allow
```

**Text fallback (authorization)**: Every protected operation invokes `IAuthorizationService.AuthorizeAsync` with permission, resource attributes and tenant context. Roles/permissions/policy data load via tenant-scoped cache with versioned invalidation; RBAC, nine data scopes, ABAC conditions and approval limits/SoD/self-approval rules are evaluated server-side; deny returns stable 403/404 code and is audited; execution occurs only on allow.

## 6. Organization and Effective Dating

`OrganizationUnits` (BusinessUnit/Branch/Department/Team) hold parent links and codes unique per tenant; `Positions` reference optional org unit; `EmployeeOrganizationAssignments` and `ReportingRelationships` carry EffectiveFrom/EffectiveTo date and never overwrite history. Transfer closes the open assignment as of the day before the new effective date and opens a new assignment; overlaps are rejected 409. As-of queries resolve context on a requested date so historical transactions retain organizational meaning.

```mermaid
sequenceDiagram
    actor HR
    participant API
    participant Org
    participant Cache
    participant DB
    HR->>API: POST /org/transfers employee, target branch, effective 2026-07-01
    API->>Org: Validate unit/position, overlap, approval
    Org->>DB: Close previous assignment EffectiveTo 2026-06-30
    Org->>DB: Insert new assignment EffectiveFrom 2026-07-01 (reason/approver)
    Org->>Cache: Invalidate tenant organization version
    Org->>DB: Audit transfer
    API-->>HR: Transfer applied; historical as-of preserved
```

**Text fallback (transfer)**: HR submits a transfer with target organization/position and effective date; service validates unit/position, overlap and approval. Previous open assignment is closed on the day before the effective date, a new assignment is inserted from the effective date with approver/reason, organization cache is invalidated, audit is appended, and as-of queries before/after the date retain the correct historical context.

```mermaid
stateDiagram-v2
    [*] --> Invited
    Invited --> PendingVerification
    PendingVerification --> Active: verify identity
    PendingVerification --> InvitationExpired: expiry
    InvitationExpired --> Invited: resend
    Active --> TemporarilySuspended: security/admin action
    TemporarilySuspended --> Active: reinstated
    Active --> Disabled: access removed
    Disabled --> Active: authorized reactivation
    Active --> Terminated: membership/account terminated
    TemporarilySuspended --> Terminated: termination
    Disabled --> Terminated: final closure
```

**Text fallback (user lifecycle)**: Invited users verify identity to become Active; expiry returns to Invited on resend. Active users can be temporarily suspended and reinstated, disabled and reactivated, or terminated from Active/Suspended/Disabled. Suspension/disable/termination revokes sessions and invalidates authorization cache; identities/audit are preserved rather than deleted.

## 7. Configuration, Communication, Email Queue and Dispatcher

Configuration resolution order is Platform → Tenant → Branch → Module → User. Definitions declare type/allowed scopes/default/validation/sensitivity/overridable; mandatory platform/compliance minimums cannot be overridden. Values are versioned with effective-from/to; writes audit and bump tenant cache versions. `Communication:EmailQueue:*` and `Platform:Cache:*` canonical keys are validated at startup and re-read for interval changes.

`ICommunicationService.EnqueueAsync` validates recipients/template/sender, resolves locale snapshot and inserts `EmailQueueMessages` inside the current Unit of Work with full queue metadata (status Queued, priority, ScheduledForUtc, AvailableAtUtc, AttemptCount, MaxAttempts, NextAttemptAtUtc, locks/lease, idempotency, correlation, template key/locale/version, protected data, timestamp/rowversion). Request paths and modules never reference SMTP/provider libraries. The hosted dispatcher runs every 60 seconds by default; interval is configurable via `Communication:EmailQueue:DispatchIntervalSeconds`; it polls due rows, claims with transactional row locks/leases, respects priority/scheduled/per-tenant limits, resolves tenant provider config and secret ref via adapter, renders localized snapshot, sends via capture transport (dev/test) or SMTP adapter, records `EmailDeliveryAttempts`, and transitions to Sent/Failed/DeadLettered/Suppressed. Retries use exponential backoff+jitter up to MaxAttempts; exhausted/permanent errors dead-letter with alerts; admin inspect/preview/cancel/retry routes are audited and tenant/permission scoped; retention cleanup removes old terminal rows; dispatcher heartbeat/queue depth/oldest pending/dead-letter metrics drive health/readiness and alerts.

```mermaid
sequenceDiagram
    participant Module
    participant Comm
    participant UoW
    participant DB
    participant Dispatcher
    participant Adapter
    Module->>UoW: Begin use-case transaction
    Module->>Comm: EnqueueAsync(template, recipient, data)
    Comm->>Comm: Validate, resolve recipient locale snapshot, render content
    Comm->>UoW: Add EmailQueueMessages row Queued
    UoW->>DB: Commit business change + queue row atomically
    Comm-->>Module: Queued (no SMTP opened)
    loop every 60s default/configurable
        Dispatcher->>DB: Claim due rows with lock/lease
        Dispatcher->>Adapter: Send via tenant provider config + SecretReference
        Adapter->>DB: Record attempt/result, idempotency, update status/next attempt
    end
```

**Text fallback (queued email delivery)**: Module use case calls shared communication service inside its Unit of Work. Service validates and renders localized snapshot, inserts a Queued `EmailQueueMessages` row with metadata/idempotency/correlation and returns queued status without opening SMTP. Scheduled dispatcher (60s default, configurable) claims due rows transactionally with locks/leases, sends through provider adapter using tenant secret reference, records attempt/provider response/masked errors and updates Sent/Failed/DeadLettered/Suppressed with retry/backoff.

```mermaid
stateDiagram-v2
    [*] --> Queued
    Queued --> Processing: claim lock/lease
    Processing --> Sent: provider accepts
    Processing --> Queued: transient failure and attempts remain (backoff)
    Processing --> Failed: permanent failure recorded
    Failed --> Queued: admin retry
    Failed --> DeadLettered: exhausted/permanent
    Queued --> Cancelled: admin cancel
    Queued --> Suppressed: suppression/bounce
    DeadLettered --> Queued: admin retry
    Processing --> Queued: lease expired requeue
```

**Text fallback (dispatcher state/retry)**: A due Queued row is claimed into Processing with a lease. Successful provider acceptance transitions to Sent. Transient errors return to Queued with exponential backoff/jitter until attempts remain; permanent errors become Failed/DeadLettered; exhausted attempts become DeadLettered. Expired leases requeue to Queued. Authorized admins can cancel Queued rows or retry Failed/DeadLettered rows (audited). Suppression/bounce transitions to Suppressed. Terminal rows follow retention cleanup.

## 8. Audit, Workflow, Documents, Numbering and Jobs

- **Audit**: append-only `AuditEvents` per tenant/platform stream with previous hash and SHA-256 event hash over canonical fields; query scoped tenant/platform; verify recomputes chain and reports tampered sequence; no update/delete operations exposed. Retention policies/legal hold govern deletion/export; tenant export and deletion requests are authorized, audited and expiring download tokens are hashed.
- **Workflow**: versioned `WorkflowDefinitions` (steps, conditions, amount thresholds, role/org routing) and `WorkflowInstances` with transitions (`Pending/InProgress/Approved/Rejected/Cancelled/Expired`) in `WorkflowTransitions`. Evaluates amount/conditions, multi-level approval, active delegation, approval limits, SoD/self-approval refusal and audits every transition; dry-run simulation supported.
- **Documents**: metadata/version chain in `DocumentMetadata`, tenant-scoped storage keys via `IDocumentStorage`, allowlisted MIME/extensions, size limits, malware-scan hook, hash/sha256, secure download, retention/legal hold and audit; history retained.
- **Numbering**: `NumberSequences` scoped tenant/branch/financial year/module/document type with pattern/padding/prefix, rowversion/row lock concurrency and explicit `AllowGaps`/`NoGaps` policy; `SequenceAllocations` audit allocation; statutory gap hooks exposed to legal framework.
- **Jobs**: `ScheduledJobs`/`JobExecutions` carry tenant context, timezone/Asia/Dhaka schedule, retry/dead-letter, idempotency key, history, cancellation/reschedule and audit; background worker never infers tenant from untrusted payload.

## 9. Localization, Bangladesh Legal Framework and Caching

- **Localization**: `LocalizationResources` keyed by module+key+locale+version with Draft/Published/Retired states and publication audit; `NotificationTemplates` versioned by template key+locale+version; baseline `bn-BD` and `en` required; missing-key completeness test fails build/tests when baseline keys absent; fallback explicit request/UI locale → user preference → tenant default → `en`; formatting via `ILocaleFormatter` for UTC→Asia/Dhaka/user timezone, BDT, optional Bangla numerals, Bangla Unicode normalization/collation/search and UTF-8 CSV/XLSX/PDF rendering (PDF uses embedded Bangla-capable font strategy and automated text-integrity tests). Stored values never change meaning by locale.
- **Bangladesh legal framework**: `BangladeshLegalRuleSets`/`Versions` store jurisdiction, legal source/title, effective from/to, version, legal-review reference, approval state (Draft/PendingLegalReview/Approved/Retired), parameters JSON and bn-BD/en labels/templates; approval requires legal review reference; approved versions never overwritten; as-of resolution returns version effective on date; tenant policy validation refuses below mandatory minimum with 422 naming rule key/version; `StatutoryCalendars`/`Holidays` and `StatutoryTemplates` support statutory/festival/weekly-rest days and registers/notices/templates in Bangla/English; `LegalReviewSignoffs` records qualified reviewer sign-off; responses carry not-legal-advice disclaimer; HR/Payroll modules consume `ILegalRuleProvider` contracts without core payroll logic.

```mermaid
sequenceDiagram
    participant Reviewer
    participant Legal
    participant DB
    participant Cache
    Reviewer->>Legal: Create Draft rule version (jurisdiction BD, source, dates, params, bn/en labels)
    Legal->>DB: Save Draft + audit
    Reviewer->>Legal: Approve version with legal review reference LR-001
    Legal->>Legal: Validate reference; set status Approved, approvedBy/At, retire previous as-of date
    Legal->>DB: Save Approved immutable version + audit
    Legal->>Cache: Invalidate legal-rule/tenant version
    participant Consumer
    Consumer->>Legal: Resolve(ruleKey, asOfDate)
    Legal->>DB: Select Approved version effective on date
    Legal-->>Consumer: Versioned parameters + labels + disclaimer
```

**Text fallback (Bangladesh rule approval/resolution)**: Compliance/Legal Reviewer creates a Draft rule version with jurisdiction, legal source, effective dates, parameters and localized bn-BD/en labels; approval requires a legal-review reference and records approver/time, retiring prior versions as of effective date and appending audit. Consumers resolve by rule key and as-of date to the approved version effective that date; tenant settings below mandatory minimum are rejected naming rule/version; legal responses include disclaimer.

- **Caching**: `ICacheService` cache-aside over `IMemoryCache` implemented only in `MemoryCacheService`; key policy scopes tenant keys `tenant:{tenantId}:{feature}:{key}:v{version}` and platform keys `platform:{feature}:{key}:v{version}`. Candidate data: localization resources/templates, module manifests/navigation, tenant metadata/domains, resolved config, entitlements, permission catalog/role data, non-secret email provider metadata/templates, formatting lookups, organization tree, static lookups. Explicit per-feature TTL/toggles (`Platform:Cache:Features:{Feature}:Enabled`/`TtlSeconds`) plus `Enabled`, `DefaultTtlSeconds`, `MaxEntries` and jurisdiction/localization keys. Invalidation service bumps `CacheVersionStamps` and clears affected keys on tenant lifecycle/config/role-permission/security-stamp/localization publication/org/entitlement changes. Single-flight per-key loading prevents stampedes; bounded size evicts/denies; failures fall back to repository without caching failures; never cache secrets/tokens/transactional state; emits hit/miss/eviction/invalidation/duration metrics with no sensitive payloads. Multi-instance coherence uses version-stamp keys + outbox/event invalidation or optional distributed adapter, with documented staleness bound (short TTL for authorization/config).

```mermaid
sequenceDiagram
    participant Service
    participant Cache as ICacheService
    participant Store as IMemoryCache
    participant Repo as Repository/DB
    Service->>Cache: GetOrCreate(tenant-key, loader)
    Cache->>Store: TryGet
    alt hit
        Store-->>Service: cached value
    else miss
        Cache->>Cache: single-flight lock per key
        Cache->>Repo: load with tenant filter
        Repo-->>Cache: value
        Cache->>Store: set value with TTL/size policy
        Cache-->>Service: value
    end
    Note over Service,Store: Write/publication calls invalidation service, bumps version stamp
```

**Text fallback (cache-aside)**: Application service asks `ICacheService` for a tenant-scoped versioned key. On hit, IMemoryCache returns value with no repository/DB call. On miss, single-flight ensures one loader runs against tenant-filtered repository/DB, result is stored with explicit TTL/size policy and returned. Writes/publications bump tenant version stamps and invalidate affected entries so subsequent reads reload; failures are not cached; secrets/tokens are never cacheable.

## 10. Bulk Import/Export and API/Integration

Bulk framework (`U-12`) is shared: module registers import type with CSV/XLSX template, row mapper, validators, permissions and export projection. Upload validates file type/size (10 MB default, 10,000 rows), optional dry run validates all rows without commit, modes AllOrNothing/PartialSuccess, idempotency key prevents duplicate batch, background job for >500 rows, progress/status query, cancellation, row/column/field localized error report (CSV/XLSX), audit and expiring authorized downloads. Core provides `users` and `organization-units` import types.

API/integration includes versioned REST `/api/v1`, OpenAPI committed at `docs/api/openapi.yaml`, paging envelope, stable error codes with localized messages, correlation IDs, idempotency records, API clients (hashed secrets/scopes/rotation), webhooks (queued delivery/retry/history/replay), entitlements/plan limits, feature flags never bypassing authorization, tenant/permission-filtered Bangla/English search and persisted in-app notifications.

```mermaid
sequenceDiagram
    actor Admin
    participant API
    participant Bulk
    participant DB
    participant Worker
    Admin->>API: Upload CSV/XLSX template (dryRun=true/false, mode, Idempotency-Key)
    API->>Bulk: Validate template/type/size/authorization
    Bulk->>DB: Create ImportBatch (idempotent)
    Bulk->>Bulk: Stream parse/validate rows
    alt dryRun
        Bulk-->>Admin: Preview counts + error report (no commit)
    else rows > 500
        Bulk->>Worker: Enqueue background import job
        Worker->>DB: Process chunks; commit valid according to mode
        Admin->>API: Status/error report download
    else small import
        Bulk->>DB: Commit according to mode; write row errors
        Bulk-->>Admin: Result summary + error report link
    end
```

**Text fallback (bulk import)**: Admin uploads CSV/XLSX template with optional dry run and mode plus idempotency key. Framework validates type/size/authorization, streams rows, records row validation errors with stable codes/localized messages and commits according to AllOrNothing or PartialSuccess. Large batches (>500 rows) run in background with status/cancellation; error report is available as localized CSV/XLSX download; audit records all actions.

```mermaid
sequenceDiagram
    actor Admin
    participant API
    participant Export
    participant DB
    participant Storage
    Admin->>API: POST /exports (type, format)
    API->>Export: Authorize tenant/permission/data scope
    Export->>DB: Project scoped data (exclude secrets)
    Export->>Storage: Write tenant-scoped file
    Export->>DB: Save ExportRequest + hashed download token + expiry
    API-->>Admin: export id + secure download token
    Admin->>API: GET /exports/{id}/download?token=...
    API->>Export: Validate token hash, expiry, tenant, permission
    Export-->>Admin: File with safe disposition; audit download
```

**Text fallback (bulk export)**: Authorized admin requests export; service projects tenant/permission-scoped non-secret data, stores file under tenant-scoped key, persists `ExportRequest` with hashed expiring download token, and returns secure link. Download validates token hash, expiry, tenant and permission; expired/unauthorized returns 404/403; download/creation audited.

## 11. NFR Tactics and Deployment

- **Performance**: p95 interactive ≤500ms/95% ≤2s; reports/exports p95 ≤10s or background; baseline ~2,000 concurrent active users; cache hit ≥90% for repeated reference reads; email dispatcher default 60s with due-message p95 ≤120s; asynchronous background processing for queue, jobs, imports/exports and webhooks.
- **Resilience/availability**: 99.9% design target; Warm Standby DR strategy (RESILIENCY-02) with SQL Server full/differential/log backup + tested restore runbook (RPO ≤1h, RTO ≤4h); versioned EF Core migrations/CI gates with rollout/rollback plan (RESILIENCY-03); retries/backoff/dead-letter for email/jobs/webhooks; cache failure fallback; health/readiness; Bangladesh hosting/data-residency preference recorded.
- **Security baseline**: PBKDF2, MFA mandatory admins, short-lived JWT/rotating refresh, lockout/rate limit, security headers/CORS allowlist, secret references/vault boundary, input validation/upload allowlist, audit hash chain, ≥90-day log retention/security alerts, no secrets in logs/git/history.
- **Observability**: structured logs with correlation ID/redaction, `/health`, `/health/ready` (DB + dispatcher heartbeat/state), `/metrics` (queue/cache/auth/API counters), alerts for stalled dispatcher/dead-letter/backlog/security events.
- **Deployment**: Docker Compose `mssql` SQL Server 2022 + API + Angular dev/static container; Dockerfiles with `.dockerignore`; Makefile `install`, `run`, `test`, `lint`; EF Core migrations/seed on SQL Server 2022; OpenAPI at `docs/api/openapi.yaml`.

```mermaid
flowchart TD
    Dev["Developer / CI"] --> Build["dotnet build + npm build"]
    Build --> Tests["Unit + Architecture + API(real SQL Server 2022) + Angular + Playwright"]
    Tests --> Gates["Lint + Format + Coverage + Secret Scan + Missing-Key Check"]
    Gates --> Migrate["EF Core Migrations + Seed on SQL Server 2022"]
    Migrate --> Deploy["Docker Compose: mssql + api + web"]
    Deploy --> Health["/health /health/ready /metrics"]
    Health --> Monitor["Alerts: queue heartbeat/backlog/dead-letter, cache, security"]
    Monitor --> Backup["Backup/Restore/DR Runbook (Warm Standby target)"]
    Backup --> Release["Merge --no-ff to main, tag v1.0.0, push"]
```

**Text fallback (deployment)**: Developer/CI builds .NET API and Angular web, runs unit/architecture/API integration against real SQL Server 2022 + Angular/Playwright tests, enforces lint/format/coverage/secret-scan/missing-key checks, applies EF Core migrations/seed to SQL Server 2022, deploys `mssql` + `api` + `web` via Docker Compose, monitors health/readiness/metrics and alerts, maintains backup/restore/Warm Standby DR runbook, then merges release branch `--no-ff` to `main`, tags `v1.0.0` and pushes after all gates approve.

### 11.1 Workload Criticality, Dependencies and Resilience Controls (RESILIENCY-01 / RESILIENCY-10)

| Workload / capability | Criticality | Business impact if unavailable | Dependencies | Resilience controls |
|---|---|---|---|---|
| Identity/auth/membership/authorization API + SQL Server | Critical | No user can sign in, administer tenants or perform authorized operations | SQL Server 2022, JWT signing key, secret store | Warm Standby target, DB backup/restore, health/readiness, connection retry/timeouts, circuit breaker for external calls |
| Tenant isolation and RLS/query filters | Critical | Cross-tenant exposure or outage of all tenant operations | SQL Server 2022 | Defense in depth, integration/RLS tests, fail closed |
| Email queue + scheduled dispatcher | High | Invitations/recovery/notifications delayed; core business still works | SQL Server 2022, secret store, provider adapter | 60s default/configurable dispatcher, locks/leases, retries/backoff/dead-letter, heartbeat/health, capture transport in dev/test |
| Organization/effective dating and legal-rule framework | High | HR/organization and compliance decisions wrong or unavailable | SQL Server 2022, caching | Versioned immutable history, as-of resolution, legal-review approval, cache invalidation, audit |
| Cache (`ICacheService`/`IMemoryCache`) | High (performance enabler) | Degraded latency/DB load, not data loss if bypassed | SQL Server 2022 fallback | Failure fallback, bounded size, single-flight, per-feature disable, version checks, no secrets |
| Bulk import/export and background jobs | Medium | Bulk operations delayed; interactive paths still work | SQL Server 2022, storage, job runner | Idempotency, background queues, retry/cancel, expiring downloads, limits |
| Documents/numbering/workflow/audit | High for audit/workflow, Medium for documents | Approval/statutory records or audit unavailable | SQL Server 2022, storage | Hash-chained audit, storage checksum, concurrency-safe numbering, transaction/UoW |
| Angular console | Medium | UI unavailable; APIs remain available | API | Stateless static build, health check, retry/error states |

**External-call resilience**: SQL Server connections use configurable command timeout and retry-on-transient (`EnableRetryOnFailure`/bounded retry policy); SMTP/provider adapter calls have socket/operation timeout, transient error classification and circuit-breaker/backoff semantics; secret store/vault calls time out fast and never block on indefinite network; storage calls bounded/time-limited; all external calls run through adapters so circuit-breaker/retry policies can be applied without leaking provider types into application/domain. Health checks and alerting cover DB connectivity, dispatcher heartbeat/stalled queue/backlog/dead-letter, certificate/secret failures and cache anomalies.

### 11.2 Extension Compliance Summary (Security Baseline and Resiliency Baseline)

Security Baseline and Resiliency Baseline are enabled extension rules (see `aidlc-state.md`).

| Security rule | Status | Rationale / evidence |
|---|---|---|
| SECURITY-01 Encryption at rest & TLS 1.2+ in transit | Compliant (design) | SQL Server 2022 TDE/volume encryption and encrypted backups; `IDocumentStorage` encryption at rest; `MfaSecretProtected`/`TemplateDataProtected` protected data; cache never holds secrets; TLS 1.2+ enforced for HTTPS, SQL connections (`Encrypt=True`, TLS 1.2+) and SMTP TLS; secret store encryption. Production infrastructure must verify TDE/backup/volume encryption settings. |
| SECURITY-02..03 Input validation, output encoding, injection prevention | Compliant (design) | EF parameterization, DTO validation, Angular escaping/CSP, allowlists; tests planned. |
| SECURITY-04 Security headers | Compliant (design) | CSP, HSTS >=31536000, nosniff, X-Frame-Options DENY, Referrer-Policy; header tests. |
| SECURITY-05 Authentication/session security | Compliant (design) | PBKDF2, lockout, JWT/refresh rotation, hashed tokens, mandatory admin MFA. |
| SECURITY-06..09 Authorization, secrets, error handling, logging | Compliant (design) | Server-side authz, SecretReference/vault, safe error envelope, redacted structured logs/no secrets. |
| SECURITY-10 Dependency & supply chain | Compliant (design) | SBOM generation (`dotnet list package`/CycloneDX-compatible inventory), dependency vulnerability scans, pinned container base image tags/digests (no `:latest`), `.dockerignore`, secret scan; CI evidence at Build/Test and Release. |
| SECURITY-11..15 Auditing, data protection, retention, alerting, backup/recovery | Compliant (design) | Hash-chained audit, legal hold/retention, >=90-day log retention, security alerts, backup/restore/Warm Standby runbook, Bangladesh residency preference. |
| (N/A at this stage) | Deferred to Infrastructure Design/Construction | Runtime TDE/certificate configuration, CI scanner outputs, SBOM artifact, load/security test evidence; recorded in Infrastructure Design and Production Readiness. |

| Resiliency rule | Status | Rationale / evidence |
|---|---|---|
| RESILIENCY-01 Workload criticality & dependencies | Compliant | Table in §11.1 classifies workloads/impact/dependencies. |
| RESILIENCY-02 DR strategy | Compliant (design) | Warm Standby target with SQL Server backup/restore runbook; RPO <=1h, RTO <=4h; verified in production readiness. |
| RESILIENCY-03 Change management | Compliant | Versioned EF Core migrations, CI quality gates, rollout/rollback plan and change approval log. |
| RESILIENCY-04..09 Availability, backup, monitoring, incident response, capacity | Compliant (design) | Health/readiness/metrics/alerts, queue/cache observability, backup/restore, capacity baseline 2000 concurrent users, incident runbooks. |
| RESILIENCY-10 Dependency failure handling | Compliant (design) | Timeouts/retry/circuit-breaker/backoff for external calls and dispatcher; cache failure fallback. |
| RESILIENCY-11..15 Continuous improvement, game days, learning | Partially N/A in assessment | Operational cadence and retrospectives documented; production DR/game-day execution deferred to Operations Phase; recorded in readiness. |

### 11.3 Additional Required UML Diagrams

```mermaid
sequenceDiagram
    participant Admin
    participant API
    participant Config
    participant Cache
    participant Audit
    participant DB
    Admin->>API: PUT /config/values (key, scope, value, effective date)
    API->>Config: Validate definition, allowed scope, mandatory minimum
    Config->>DB: Insert ConfigurationValues + ConfigurationVersions (previous/new)
    Config->>Cache: Bump tenant config version / invalidate affected keys
    Config->>Audit: Append configuration change audit
    Config-->>Admin: New version + effective date
```

**Text fallback (configuration change)**: Admin submits scoped configuration value/effective date. Service validates definition, allowed scope and non-overridable mandatory minimums, writes a new `ConfigurationValues` row and `ConfigurationVersions` history entry, bumps tenant config cache version/removes affected keys, appends audit and returns the new version.

```mermaid
sequenceDiagram
    participant Caller
    participant Loc
    participant Cache
    participant DB
    participant Formatter
    Caller->>Loc: Resolve(key, locale, tenant/user)
    Loc->>Loc: Resolve locale: request -> user -> tenant default -> en
    Loc->>Cache: Get tenant-scoped localization key/version
    alt miss
        Loc->>DB: Load Published LocalizationResources/NotificationTemplates
        Loc->>Cache: Populate with TTL
    end
    Loc->>Formatter: Format placeholders/plurals/locale values
    Formatter-->>Caller: Localized text/value or stable code + fallback message
```

**Text fallback (localization resolution/template/cache invalidation)**: Localization service resolves locale through explicit request/UI locale, user preference, tenant default and English fallback. It reads a tenant-scoped versioned cache key for published resources/templates; on miss it loads Published rows from SQL Server and populates cache with TTL. Formatter validates placeholders/plurals and formats values; publication/retirement of a resource/template bumps localization version/invalidates cache keys and audits the change.

```mermaid
stateDiagram-v2
    [*] --> PendingProvisioning
    PendingProvisioning --> Active: provision with defaults/plan
    Active --> Suspended: suspend (revoke sessions/invalidate cache)
    Suspended --> Active: reactivate
    Active --> Retired: retire
    Suspended --> Retired: retire
    Retired --> [*]
```

**Text fallback (tenant lifecycle)**: New tenant begins PendingProvisioning; provisioning initializes BD/BDT/Asia/Dhaka/bn-BD/en defaults, plan/entitlements, owner invitation and history, moving to Active. Active tenants can be Suspended (sessions revoked, caches invalidated) and reactivated, or Retired from Active/Suspended; invalid transitions return 409. Retired tenants preserve history for authorized platform admin.

```mermaid
classDiagram
    class Tenant {
        +Guid Id
        +string Code
        +string Status
        +string Country
        +string Currency
        +string TimeZone
    }
    class User {
        +Guid Id
        +string Email
        +string PasswordHash
        +string PreferredLanguage
    }
    class TenantMembership {
        +Guid Id
        +Guid TenantId
        +Guid UserId
        +string Status
    }
    class OrganizationUnit {
        +Guid Id
        +Guid TenantId
        +string Type
        +string Code
        +Guid? ParentId
    }
    class EmployeeOrganizationAssignment {
        +Guid Id
        +Guid TenantId
        +string EmployeeReference
        +DateOnly EffectiveFrom
        +DateOnly? EffectiveTo
    }
    class RoleAssignment {
        +Guid MembershipId
        +Guid RoleId
        +string DataScope
    }
    class EmailQueueMessage {
        +Guid Id
        +Guid TenantId
        +string Status
        +string Priority
        +int AttemptCount
        +int MaxAttempts
    }
    class LegalRuleVersion {
        +Guid Id
        +string Version
        +DateOnly EffectiveFrom
        +string Status
        +string LegalReviewReference
    }
    Tenant "1" --> "*" TenantMembership
    User "1" --> "*" TenantMembership
    Tenant "1" --> "*" OrganizationUnit
    OrganizationUnit "1" --> "*" EmployeeOrganizationAssignment
    TenantMembership "1" --> "*" RoleAssignment
    Tenant "1" --> "*" EmailQueueMessage
    Tenant "1" --> "*" LegalRuleVersion
```

**Text fallback (domain classes)**: Tenant owns memberships, organization units, email queue messages, roles, configuration, legal rule versions and audit; User is central identity holding memberships; TenantMembership receives RoleAssignments and approval limits/delegations; OrganizationUnit parents children and owns effective-dated EmployeeOrganizationAssignments; EmailQueueMessage tracks status/attempts/locks; LegalRuleVersion tracks version/effective dates/legal-review/status.

## 12. Deployment View and Technology Choices

| Layer | Technology | Notes |
|---|---|---|
| API | ASP.NET Core .NET 10 LTS | Minimal APIs, JWT bearer, rate limiting, security headers, OpenAPI |
| Application/Domain | C# class libraries | SOLID, interfaces/use cases, no EF/API references |
| Infrastructure | EF Core 10 + SQL Server 2022 | migrations, global query filters, RLS session context, repositories/UoW, hosted workers |
| Console | Angular standalone + RxJS | route guards, language switcher, admin screens |
| Tests | xUnit, WebApplicationFactory, real SQL Server 2022, Playwright | unit pure; architecture reflection/file scans |
| Database | SQL Server 2022 in Docker Compose | `nvarchar`, RLS, rowversion on queue/sequences |
| Cache | `IMemoryCache` via `ICacheService` | direct usage confined to caching implementation |
| Email | DB queue + hosted dispatcher + capture/SMTP adapter | 60s default configurable; no direct SMTP elsewhere |
| Secrets | `ISecretStore` + `SecretReference` | dev env/in-memory store; production vault adapter |

## 13. Architecture Tests Plan

Architecture tests (xUnit) assert: Domain/Application reference no Infrastructure/API/EF Core; API types do not depend on `ErpDbContext`; repository implementations live in Infrastructure; application services depend on repository/UoW interfaces; no generic `IRepository<T>` leaking `IQueryable`; only caching implementation references `IMemoryCache`; only infrastructure email adapter references `SmtpClient`/MailKit/provider libraries; module contract manifest validation; no hardcoded user-visible strings in UI/API source where feasible; all unit tests use fakes/time abstraction and do not instantiate DB/SMTP/network/file systems.

BMAD agent: Winston
