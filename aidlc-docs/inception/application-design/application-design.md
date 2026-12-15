# Application Design Consolidated Index

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)

## Components and Responsibilities

| Component / Module | Responsibilities | Primary contracts/tables |
|---|---|---|
| Tenant & Isolation | Onboarding, provisioning, lifecycle, domains, BD defaults, tenant context, RLS/query filters | Tenants, TenantDomains, TenantSubscriptions, TenantLegalDocumentRequirements |
| Identity & Membership | Central Users, PBKDF2 credentials, JWT/refresh sessions, mandatory admin MFA, recovery, invitations, memberships, employee-ID invitation | Users, UserSessions, TenantMemberships, Invitations |
| Organization & Effective Dating | Units/branches/departments/teams, positions, effective-dated assignments/transfers/reporting, as-of queries | OrganizationUnits, Positions, EmployeeOrganizationAssignments, ReportingRelationships |
| Authorization & Approval | Roles, permission catalog, role assignments/9 data scopes, ABAC, approval limits, delegations, SoD/self-approval refusal | Roles, Permissions, RolePermissions, RoleAssignments, ApprovalLimits, Delegations |
| Configuration & Secrets | Definitions, scoped resolution, versioning/effective dates, mandatory minimums, SecretReference/secret store | ConfigurationDefinitions, ConfigurationValues, ConfigurationVersions, SecretReferences |
| Communication & Email Queue | Provider metadata, localized templates, durable enqueue, hosted dispatcher default 60s configurable, attempts/retries/dead-letter/suppression/admin ops/metrics | EmailProviderConfigurations, EmailQueueMessages, EmailDeliveryAttempts, EmailSuppressions, NotificationTemplates, NotificationMessages |
| Audit & Governance | Hash-chained append-only audit, verification, retention/legal hold/export/deletion, support access grants | AuditEvents, RetentionPolicies, ExportRequests, SupportAccessGrants |
| Workflow | Versioned definitions/instances/transitions, conditional/amount routing, approvals/delegation/resubmission/audit | WorkflowDefinitions, WorkflowInstances, WorkflowTransitions |
| Documents/Numbering/Jobs | Document metadata/storage/validation/version/legal hold; concurrency-safe sequences/gap policy; tenant-aware scheduled jobs/retries/history/cancel | DocumentMetadata, NumberSequences, SequenceAllocations, ScheduledJobs, JobExecutions |
| API/Integration/Entitlements/Search/Notifications | API clients/scopes/rate limits/idempotency, webhooks queued/retry/history, entitlements, filtered Bangla search, in-app notifications | ApiClients, WebhookSubscriptions, WebhookDeliveries, FeatureEntitlements, IdempotencyRecords, NotificationMessages |
| Localization | Versioned bn-BD/en resources/templates, fallback chain, formatting/Bangla Unicode/search/fonts, publication/audit/cache invalidation | LocalizationResources, NotificationTemplates |
| Bangladesh Legal Framework | Versioned effective-dated legally reviewed rule sets, statutory calendars/holidays/templates/signoffs, minimum enforcement, HR/Payroll contracts | BangladeshLegalRuleSets, BangladeshLegalRuleVersions, StatutoryCalendars, StatutoryHolidays, StatutoryTemplates, LegalReviewSignoffs |
| Caching & Observability | ICacheService over IMemoryCache, tenant-scoped versioned keys, TTL/toggles/invalidation/single-flight/size/metrics/coherence | CacheVersionStamps |
| Module Registry & Bulk Import/Export | Manifest validation/registration/enablement; shared CSV/XLSX import/export, dry run/modes/background/error reports/expiring downloads | ModuleRegistrations, TenantModuleEnablements, ImportBatches, ImportRows, ExportRequests |

## Design Document Map

- `architecture.md`: architecture views, 19 Mermaid diagrams with text fallbacks, NFR tactics, deployment, architecture tests plan.
- `erd.md`: Mermaid `erDiagram`, table contract for all 60 tables (PK/FK/unique/index/RLS predicates) and migration parity checklist.
- `engineering-standards.md`: SOLID, repository/UoW, module boundaries, testing/coverage floors, AMD-specific rules, naming/API conventions.
- `module-contract.md`: manifest fields, registration/enable/upgrade lifecycle, contract tests.
- `bulk-import-export-design.md`: formats, limits, dry run/modes, background, errors, security/audit, exports.
- `communication-email-queue-design.md`: queue table/statuses, enqueue, dispatcher 60s default configurable, locks/leases, retries/dead-letter/suppression, admin ops, metrics/alerts, tests.
- `localization-design.md`: bn-BD/en resources/templates, fallback, formatting, Bangla Unicode/PDF/export integrity, caching, UI/Playwright/CI tests.
- `caching-design.md`: ICacheService/IMemoryCache confinement, tenant keys, candidates/TTL/invalidation, canonical keys, coherence, resilience, metrics/tests.
- `bangladesh-labor-law-design.md`: jurisdiction/legal-rule framework, versioning/effective dating, legal review, mandatory-minimum enforcement, statutory calendars/templates/numbering, HR/Payroll boundary, tests/UAT/legal sign-off.
- `api-design.md`: REST/OpenAPI conventions, error/status semantics, idempotency/correlation/locale, endpoint groups, security/versioning.
- `security-review.md`: threat model/mitigations, security controls, residual risks, verification plan.
- `adr/ADR-0001..0005`: decision records covering D-01..D-31 and AMD-01..AMD-05.

## Core Interface Method Signatures (Condensed)

| Interface | Key methods (input → output) |
|---|---|
| `ITenantRepository` | `GetByIdAsync(Guid tenantId, CancellationToken) → Tenant?`; `ListAsync(CancellationToken) → IReadOnlyList<Tenant>`; `AddAsync(Tenant, CancellationToken) → Task` |
| `IUnitOfWork` | `SaveChangesAsync(CancellationToken) → Task<int>`; `BeginTransactionAsync(CancellationToken) → Task<ITransaction>`; `CommitAsync(CancellationToken) → Task`; `RollbackAsync(CancellationToken) → Task` |
| `IAuthorizationService` | `AuthorizeAsync(AuthorizationRequest(userId, membershipId, tenantId, permission, resourceType, resourceId, context), CancellationToken) → Task<AuthorizationDecision(allowed, code, reason)>` |
| `ICacheService` | `GetOrCreateAsync<T>(CacheKey key, Func<CancellationToken, Task<T>> loader, CachePolicy policy, CancellationToken) → Task<T>`; `RemoveAsync(string key) → Task`; `RemoveByPrefixAsync(string prefix) → Task` |
| `ICacheInvalidationService` | `InvalidateTenantAsync(Guid tenantId, string namespace, CancellationToken) → Task<long newVersion>` |
| `ICommunicationService` | `EnqueueAsync(EmailRequest(tenantId, recipients, sender, subjectOrTemplate, templateKey, locale, templateData, priority, scheduledForUtc, idempotencyKey, correlationId), CancellationToken) → Task<QueuedEmailResult(messageId, status)>` |
| `IEmailDispatcher` | `DispatchDueAsync(CancellationToken) → Task<DispatchResult(claimed, sent, retried, deadLettered)>` |
| `ISecretStore` | `SetAsync(string providerKey, string secretName, string value, CancellationToken) → Task<SecretReferenceMetadata>`; `ResolveAsync(Guid secretReferenceId, CancellationToken) → Task<string>`; `RotateAsync(Guid secretReferenceId, string newValue, CancellationToken) → Task<SecretReferenceMetadata>` |
| `ILegalRuleProvider` | `ResolveRuleAsync(string ruleKey, DateOnly asOfDate, Guid tenantId, CancellationToken) → Task<ResolvedLegalRule(ruleKey, versionId, version, effectiveFrom, effectiveTo, parameters, labels, disclaimer)>`; `ValidateTenantPolicyAsync(string ruleKey, string value, DateOnly asOfDate, Guid tenantId, CancellationToken) → Task<LegalRuleValidationResult>` |
| `IModuleRegistry` | `Register(ModuleManifest manifest) → void`; `ListAsync(CancellationToken) → Task<IReadOnlyList<ModuleManifest>>`; `ValidateAsync(ModuleManifest, CancellationToken) → Task<ModuleValidationResult>` |
| `IBulkImportFramework` | `SubmitAsync(BulkImportRequest(tenantId, importType, fileName, stream, mode, dryRun, idempotencyKey, locale), CancellationToken) → Task<ImportBatchResult>`; `GetStatusAsync(Guid batchId, CancellationToken) → Task<ImportBatchStatus>` |
| `IAuditService` | `AppendAsync(AuditEventRequest(tenantId?, actor, action, resourceType, resourceId, outcome, details, correlationId), CancellationToken) → Task<AuditEvent>`; `VerifyChainAsync(Guid? tenantId, CancellationToken) → Task<AuditChainVerificationResult>` |

## AI-DLC Artifact Mapping

- `application-design-plan.md` (AI-DLC) is fulfilled by the approved `aidlc-docs/inception/plans/execution-plan.md` plus this index's component/document maps.
- `components.md` / `component-dependency.md` are fulfilled by `application-design.md` component table and `architecture.md` component/module diagrams and architecture test plan.
- `component-methods.md` is fulfilled by the Core Interface Method Signatures table above and contracts in `api-design.md`, `module-contract.md` and focused designs.
- `services.md` is fulfilled by the component responsibilities + interaction sequences in `architecture.md` and the four focused designs.

## Implementation Mapping

| Solution area | Content |
|---|---|
| `src/Erp.Domain` | Entities/enums/value contracts; no EF/API references |
| `src/Erp.Application` | Interfaces/services (`ICacheService`, `ICommunicationService`, `ISecretStore`, `ILegalRuleProvider`, `IModuleRegistry`, `IBulkImportFramework`, repository/UoW contracts, use-case services) |
| `src/Erp.Infrastructure` | EF Core `ErpDbContext`, configurations/migrations/seed, RLS interceptor, repositories/UoW, MemoryCacheService, hosted dispatcher/jobs, capture/SMTP adapter, secret store, local storage, localizer, bulk parser, legal cache |
| `src/Erp.Api` | Minimal API endpoints `/api/v1`, auth/authorization middleware, security headers, rate limiting, error envelope, OpenAPI/health/metrics |
| `tests/Erp.UnitTests` | Pure unit tests per business rule/acceptance criteria |
| `tests/Erp.ArchitectureTests` | Layer/repository/module/no-SMTP/cache confinement/hardcoded-string checks |
| `tests/Erp.ApiTests` | Real SQL Server 2022 integration/API/RLS/queue/cache/legal/bulk tests |
| `web/` | Angular standalone admin console |
| `e2e/` | Playwright Bangla/English UI flows |

BMAD agent: Winston
