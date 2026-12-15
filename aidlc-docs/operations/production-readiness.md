# Production Readiness Package - ERP Core Platform & Foundation

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Date**: 2026-12-15
**Owner**: Winston (System Architect)
**Scope**: ASP.NET Core .NET 10 modular monolith, EF Core + SQL Server 2022 target, Angular standalone console, Playwright E2E, Bangladesh jurisdiction/labour-law legal-rule framework, Bangla/English localization, database-queued email with scheduled dispatcher, tenant-safe in-memory caching, audit/workflow/documents/numbering/jobs/integrations/modules/bulk import-export.

## 1. Environment configuration and secrets
- `.env.example` documents every required/optional setting with placeholders only. `.env` is git-ignored and not tracked (verified by `git ls-files`).
- Required production settings: `ConnectionStrings__Default` (or `ERPNET_DB_CONNECTION`), `Jwt__SigningKey`/`ERPNET_JWT_SIGNING_KEY` (>= 32 bytes), `DataProtection__Key` or derived key source for AES-GCM secret protection, `Seed__AdminEmail`/`Seed__AdminPassword` (bootstrap only; rotate immediately), `Communication__EmailQueue:*`, `Platform__Cache:*`, `Platform__Jurisdiction__*` (`BD`, `BDT`, `Asia/Dhaka`), `Platform__Localization__*` (`bn-BD`, `en`), `Storage__LocalPath` (or object storage adapter implementing `IDocumentStorage`), `RateLimit:*`.
- **Email queue validation**: `Communication:EmailQueue:DispatchIntervalSeconds` defaults to 60 when unset/invalid and uses positive configured value; `Enabled`, `BatchSize`, `MaxConcurrency`, `MaxAttempts`, `RetryBaseDelaySeconds`, `LockLeaseSeconds`, `RetentionDays`, `ProviderMode=Capture` (replace with real provider adapter in production).
- **Cache validation**: `Platform:Cache:Enabled`, `DefaultTtlSeconds`, `MaxEntries`, per-feature `Enabled`/`TtlSeconds` for Localization, Configuration, Modules, Entitlements, Permissions, EmailTemplates, Organization.
- Secrets are stored via `ISecretStore`/`SecretReference` with AES-GCM protection or external secret manager; no plaintext in source, DB config rows, logs, API responses, cache or queue. `InMemorySecretStore` is for this single-process reference deployment; production should bind an external secret manager implementation (Azure Key Vault/AWS Secrets Manager/HashiCorp Vault) behind the same interface.
- **Bangladesh hosting/data-residency decision**: recommended default is Bangladesh or a region approved by the customer's legal/data-residency policy for tenant personal and statutory data; final hosting region is an organization/legal decision to record before production go-live. Application stores timestamps in UTC, displays `Asia/Dhaka`, defaults currency `BDT` and locale `bn-BD`/`en`.

## 2. CI/CD pipeline
- `.github/workflows/ci.yml` provides:
  - backend job: `dotnet restore/build` (Release), `dotnet test` with SQL Server 2022 service container and Coverlet Cobertura coverage, format verification, vulnerable package scan, coverage artifact upload;
  - web job: `npm ci`, ESLint, Prettier `format:check`, Vitest coverage, production build, `npm audit --audit-level=high`;
  - e2e job: SQL Server 2022 service container, .NET/Node setup, Angular `npm ci`, Playwright Chromium, full Playwright flows, failure report artifact.
- Local verification used the equivalent commands directly because Docker/WSL and `make` were unavailable on the workstation. CI workflow is committed but could not be executed on GitHub from this offline/local environment.
- Release artifact: commit history on `release/erp-core-v1`; OpenAPI at `docs/api/openapi.yaml`; coverage report written under ignored `artifacts/coverage/`. Release tag `v1.0.0` and merge to `main` are created only after Build and Test / Release Readiness gate approval.

## 3. Database migrations, seed, backup and rollback
- Migration `20261215155955_InitialCreate` creates all 60 domain/platform tables, constraints, indexes and SQL Server RLS policies; `DbSeeder` seeds platform permissions/roles, plans, Bangladesh jurisdiction defaults, Bangla/English localization resources/templates and baseline data.
- Empty-database apply verified by integration/E2E fixtures (real SQL Server migration + seed + RLS path). Existing-database migration upgrade/rollback path: EF migration has no down migration tested in production; rollback plan is restore-from-backup or forward-fix migration. `aidlc-docs/operations/migration-plan.md` documents this.
- Backup/restore procedure documented in `runbooks/backup-restore-and-dr.md`. A scripted local SQL Server backup/restore drill is recommended before go-live; it was not executed in this run due to workstation service permissions/time (recorded as pre-go-live operational check).

## 4. Observability, health, readiness, metrics and alerts
- `GET /health` liveness returns service identity; `GET /health/ready` checks SQL Server connectivity plus dispatcher heartbeat/queue state; `GET /metrics` returns HTTP counters, email queue metrics (claimed/sent/retried/dead-lettered/suppressed/duration/cycles) and cache counters (hit/miss/bypass/fail/eviction).
- Structured logs carry correlation ID from `X-Correlation-Id`/generated; exception handling returns stable error contract `{code,message,details,correlationId}` without stack traces/secrets. Audit details serialize safe metadata.
- Recommended production alerts (thresholds to tune per SLA): readiness failing > 2 min; email queue oldest pending > 5 min or depth > 100 or dead-letter rate > 5%/15 min; dispatcher heartbeat missing > 3x interval; job failures; import batches stuck > 30 min; cache hit rate drop > 20%/15 min or fail metric increasing; 5xx rate > 1%; 429 rate spike; failed logins/lockouts; secret rotation overdue; backup failure.
- Log retention/redaction policy documented; no secrets, tokens, passwords or raw email bodies in logs/audit details.

## 5. Security hardening
- Auth: PBKDF2-SHA256 210k iterations, lockout on repeated failures, JWT short-lived access + rotating refresh token with family revocation on reuse, mandatory MFA for platform/tenant admin/owner accounts (TOTP), MFA secret AES-GCM protected, recovery anti-enumeration with queued email and hashed one-time token, invitation tokens hashed/expiring, employee-ID invitation supported without unsafe recovery path.
- Authorization: server-side RBAC permissions, nine data scopes, ABAC/data access policies, approval limits, effective-dated delegations, segregation of duties, self-approval refusal; UI-hidden menus/feature flags never grant access. Tenant context derived from validated membership, not client header/payload; EF filters + SQL Server RLS plus explicit authorization.
- Rate limiting: global partition by authenticated user or IP, 429 with `Retry-After` and stable error body.
- Security headers/CORS: middleware sets headers; CORS allowed origins configurable; cookies/localStorage carry only token/user/tenant in console, no secrets.
- Secrets: masked in API/list responses and audit; hashed client secrets stored SHA-256 with secret returned once; role/provider/tenant/permission cache invalidation; no secret/token caching.
- Upload safety: file extension/content type allow-list; disallowed type returns 415 `FILE_TYPE_NOT_ALLOWED`; storage adapter abstraction; legal hold blocks deletion; malware scan hook extension point documented (external AV engine hook to be wired before production if required by policy).
- Legal-rule tamper evidence: hash-chained audit `verify` detects tampering; legal approvals/retirements audited; support access grants scoped/expiring/revocable/audited.
- Dependency scans run clean locally (no vulnerable NuGet/npm packages).

## 6. Production runbooks (see `runbooks/` index)
Tenant onboarding/provisioning, suspension/reactivation, SMTP/provider change and queued test email, email queue stalled/backlog/dead-letter handling and manual retry/cancel, cache clear/toggle/invalidation incident, localization publication/fallback, Bangladesh legal-rule publication/legal review/rollback, backup/restore and DR, incident response, release/rollback, module enable/upgrade, support access governance, bulk import/export recovery.

## 7. UAT scenarios and evidence mapping
| UAT scenario | Automated evidence | Status |
|---|---|---|
| Tenant onboarding defaults to Bangladesh jurisdiction and Bangla/English | `CoreSmokeTests.TenantProvisioning_WhenApproved_DefaultsToBangladeshJurisdictionAndLocale`; `TenantProvisioning` provisioning flow | Passed |
| Employee invitation queued then delivered by dispatcher (no inline SMTP) | `TenantAuthApiTests.Invitation_WhenCreated_QueuesLocalizedEmailAndStoresHashedToken`; `EmailQueue_WhenEnqueued_PersistsRowAndNeverSendsInlineThenDispatcherSends` | Passed |
| Approval with self-approval refusal and multi-level routing | `EmailLegalLocalizationApiTests.Workflow_WhenSelfApprovalAttempted_RejectsAndMultiLevelApprovalRoutesAndAudits` | Passed |
| SMTP/provider change and queued test email with secret isolation | `EmailLegalLocalizationApiTests.EmailQueue_WhenProviderConfiguredWithSecret_DispatchesWithoutExposingSecret` | Passed (capture transport; external SMTP not used) |
| Employee transfer with preserved history | `TenantAuthApiTests.Transfer_WhenEffectiveDateSet_ClosesPreviousAndOpensNewAssignmentAndPreservesHistory` | Passed |
| Temporary support access and cross-tenant denial | `TenantAuthApiTests.SupportAccess_WhenApproved_CreatesTimeLimitedScopedGrantAndAuditAndRevocationBlocks`; tenant isolation tests | Passed |
| Bulk import dry run with localized error report and background chunking | Bulk import tests in `DocumentsBulkIntegrationsApiTests` / `CoverageApiTests` | Passed |
| Authorized export download, expiry/cross-tenant denial, audit | `DocumentsBulkIntegrationsApiTests.ExportDownload_WhenExpiredOrUnauthorized_ReturnsNotFoundOrForbiddenAndAudits` | Passed |
| Module registration and lifecycle | `DocumentsBulkIntegrationsApiTests.Module_WhenManifestValid_RegistersAndDuplicateOrMissingLocalizationRejected` | Passed |
| Bangladesh labour-law effective date/minimum refusal/statutory calendar | Legal tests in `EmailLegalLocalizationApiTests` and `PolicyTests` | Passed (framework); legal sign-off external |
| Bangla/English PDF, templates, exports and UI flows | `Pdf_WhenBanglaTextRendered_...`, localization tests, Playwright language switch/error tests | Passed |
| Cache hit/invalidation/tenant isolation/no secrets | `CacheServiceTests`, `PolicyTests`, API config/tenant lifecycle invalidation tests | Passed |
| Localized UI in browser | Playwright 4/4 tests Chromium | Passed |

## 8. Release prerequisites and open items
- **Qualified Bangladesh legal/compliance sign-off** for any production rule pack: NOT YET PROVIDED. Legal rule packs remain Draft/PendingLegalReview until a qualified legal reviewer approves with a reference. This is a mandatory external human gate and not legal advice from the delivery team.
- **External secret manager and real SMTP provider adapter**: current build uses in-memory secret store and capture email adapter for testability; production deployment must bind real implementations behind `ISecretStore` and `IEmailProviderAdapter`. The dispatcher/queue/interface behavior is verified.
- **Docker image build & compose smoke, `make` targets, CI workflow execution**: not executed on this workstation (Docker/WSL unavailable, `make` absent). Files are provided; run in CI/Docker-capable environment before go-live.
- **Pre-release `agy` verification sweep**: initial sweep `20261215-2315-prerelease-sweep.md` raised valid findings AGY-063..AGY-075; all were fixed in code/tests/docs and submitted to re-verification before release gate approval (see `issue-log.md` and Build and Test summary).
- **Backup/restore drill and production-scale load/DR test**: run in target environment before go-live.
- **Hosting/data-residency decision**: organization-specific legal decision for Bangladesh data residency; application defaults are ready.

BMAD agent: Winston
