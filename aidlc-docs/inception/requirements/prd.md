# Product Requirements Document (PRD)

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Template**: Program PRD (whole platform, initiative structure I-1 to I-6)
**Version**: 1.0
**Date**: 2026-12-15
**AI-DLC Stage**: INCEPTION - Requirements Analysis
**Intent Analysis**: Product requirements for the whole Core Platform foundation, delivering waves I-1/I-2 first with cross-cutting AMD-01 to AMD-05 foundations designed from the start and executable in this release.
**Product Owner**: Learner / Product Owner (standing instruction)
**Sources**: `aidlc-docs/inception/requirements/brd.md`, `docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md`, `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 to AMD-05), `docs/ERP_Core_Platform_Work_Plan.md`

## 1. Product Vision

ERP_net_23 is the shared, secure, bilingual and legally aware foundation for a Bangladesh-focused multi-tenant SaaS ERP suite. Platform and tenant administrators configure tenants, identities, organization structure, authorization, settings, communication, workflow, audit, documents, numbering, jobs, integrations, localization, entitlements and legal-rule packs once, and every current or future ERP module consumes those capabilities through stable contracts.

The product differentiates on: strict server-side tenant isolation; a central identity with per-tenant memberships; a true User-vs-Employee boundary; effective-dated organizational and legal history; layered authorization; database-queued email with a configurable 1-minute scheduled dispatcher and no direct SMTP; tenant-safe in-memory caching; first-class Bangla (`bn-BD`) and English (`en`); and versioned, effective-dated, legally reviewed Bangladesh labour-law rule packs with statutory calendars/templates and mandatory-minimum enforcement.

## 2. Roles

| Role | Primary goals |
|---|---|
| Platform administrator | Register/provision tenants, manage plans/entitlements, global configuration, platform audit, support-access governance |
| Platform support engineer | Diagnose issues through explicit, time-limited, audited support grants |
| Tenant owner | Own company profile, organization, users, roles, settings, subscription usage and compliance sign-off |
| Tenant administrator | Manage users/invitations/memberships, organization, roles/permissions, configuration, communication, localization, exports |
| HR administrator / HR officer | Configure organization/employee foundations and later consume Bangladesh legal-rule and statutory template contracts |
| Compliance / legal reviewer | Review, approve and retire versioned Bangladesh labour-law rule packs and statutory templates; record legal review sign-off |
| Localization reviewer | Maintain and publish Bangla/English versioned resources and email/PDF templates; verify missing keys |
| Finance / branch / department manager | Approve within approval limits and data scope; view reports/exports |
| Employee / worker | Authenticate, view/act on own permitted records in preferred language |
| Auditor / external consultant | Scoped read-only or assigned functions with time limits |
| Module developer | Register modules through the manifest/contract and consume shared services |

## 3. Capability Map and Initiatives

| Initiative | Capability group | Key features |
|---|---|---|
| I-1 Tenant & Identity Foundation | Tenant lifecycle, central identity, authentication, memberships, invitations, sessions, user lifecycle | F-01, F-03, F-04 |
| I-2 Organization & Authorization | Organization structure, effective-dated assignments/transfers, RBAC/permissions/data scopes/ABAC/approvals/delegation | F-05, F-06 |
| I-3 Configuration & Communications | Versioned scoped configuration, secrets, tenant SMTP/provider configuration, database email queue, configurable scheduled dispatcher, localized templates/notifications | F-07, F-08, F-09, F-10 |
| I-4 Shared Platform Services | Workflow/approval, audit/governance, documents, number sequences, scheduled jobs, API/integration management, search and reporting | F-11, F-12, F-13, F-14, F-15, F-26 |
| I-5 Localization, Bangladesh Jurisdiction, Entitlements & Administration | Bangla/English localization, Bangladesh jurisdiction/legal-rule framework, statutory calendars/templates, entitlements, platform/tenant admin console, support access governance, caching, monitoring/data governance, verification governance, production readiness | F-02, F-16, F-17, F-18, F-19, F-20, F-24, F-25 |
| I-6 Bulk Import/Export & Module Extensibility | Shared bulk import/export framework, secure exports/reports, module manifest/extension contract and enablement/upgrade path | F-21, F-22, F-23 |

## 4. Features

| ID | Feature | Description | Priority | Owner | Verification | Trace |
|---|---|---|---|---|---|---|
| F-01 | Tenant registry and onboarding | Register tenant application with company/legal details and configurable legal-document checklist; approve, provision with `BD`/`BDT`/`Asia/Dhaka`/`bn-BD`/`en` defaults, assign plan/entitlements, create owner invitation, activate/suspend/reactivate/retire, provision history. | High | Product Owner | API/UI tests, onboarding journey | BR-01, BR-02 |
| F-02 | Platform vs tenant administration | Separate platform admin and tenant admin boundaries; tenant admin never gets platform privileges; platform dashboard, tenant registry, plans, global configuration, platform audit, support access grants. | High | Product Owner | API/UI/authorization tests | BR-01, BR-16, BR-17 |
| F-03 | Central identity and authentication | Central `User` with email/employee-ID login, hashed passwords, lockout/throttle, JWT access + refresh session, MFA TOTP enrollment/verification, recovery request/confirm, security notifications, session view/revoke, audit of login/recovery/MFA events. | High | Product Owner | Unit/API/UI tests | BR-03 |
| F-04 | Memberships, invitations and user lifecycle | Multiple tenant memberships per identity; invitation create/resend/accept/expire; membership roles/scopes; suspend/disable/reactivate/terminate access without deleting identity or audit history; bulk import of users. | High | Product Owner | Unit/API/UI tests | BR-03, BR-04, BR-21 |
| F-05 | Organization and effective dating | Business units, branches/locations, departments, sections/teams, positions; employee assignment records (identity/employee ref, org unit, position) with effective start/end; effective-dated reporting relationships; transfer closes previous assignment and opens new one; as-of historical queries; organization tree. | High | Product Owner | Effective-dating/API tests | BR-04, BR-05 |
| F-06 | Layered authorization and approval authority | Roles, permission catalog (module/resource/action), role assignments, 9 data scopes (Own, Assigned, DirectReports, Team, Department, Branch, BusinessUnit, AllTenant, Explicit), ABAC contextual policies, approval limits (role/position/individual), delegations with effective dates, self-approval refusal, SoD, server-side authorization on API/jobs/exports. | High | Security Owner | Authorization/API/architecture tests | BR-06 |
| F-07 | Configuration and secret management | Configuration definitions (type/allowed scopes/default/validation/sensitivity/overridable), resolved effective value Platform → Tenant → Branch → Module → User, versioned values with effective dates, mandatory platform minimum enforcement, secret references and secret metadata; tenant SMTP metadata; cache invalidation on change; audit. | High | Platform Architect | Unit/API tests, secret scan | BR-07, BR-08 |
| F-08 | Email provider configuration and queued email | Tenant email provider configs using secret references, default sender, transactional/bulk policy, test-email action enqueues only; all emails written to database queue table inside UoW with tenant/recipient/sender/subject/rendered content/template key/locale/version/status/priority/schedule/attempts/locks/idempotency/correlation/row-version; delivery attempt history and suppressions; admin queue view, content preview, retry/cancel; queue metrics/heartbeat. | High | Product Owner | Unit/API/integration/architecture tests | BR-08, BR-09 |
| F-09 | Scheduled dispatcher (60s default, configurable) | Hosted background dispatcher reads due queue rows, claims with transactional locks/leases, dispatches only through provider adapter (capture transport in dev/test), default interval 60 seconds configurable via validated `Communication:EmailQueue:*`, batch/concurrency, scheduled/priority, exponential backoff+jitter, dead-letter, retention cleanup, alerts for stalled/backlog/dead-letter, health/readiness integration. | High | Platform Architect | Unit/API/integration tests, metrics checks | BR-09 |
| F-10 | Localized notification and email templates | Versioned templates keyed by key + locale + version with Bangla/English content, placeholder/plural validation, locale snapshot at enqueue, fallback chain, publication audit and cache invalidation. | High | Product Owner | Localization/template tests | BR-09, BR-18 |
| F-11 | Workflow and approvals | Versioned workflow definitions with steps/conditions/amount limits/role or org routing; instances with state transitions, approvals/rejections/resubmission, delegation, escalation/reminder metadata, timeouts, simulation/dry-run, transition audit; self-approval refusal. | Medium | Product Owner | Unit/API tests | BR-10 |
| F-12 | Audit and governance | Append-only hash-chained audit stream for security and business events with actor/tenant/action/resource/timestamp/outcome/correlation/change details; audit query by tenant/platform; chain verification; retention policy/legal hold metadata; no secrets. | High | Compliance Owner | Unit/API tests, hash-chain verification | BR-11 |
| F-13 | Document management | Tenant-scoped document metadata, version chain, categorization, links to business records, allowlisted upload validation and size limits, malware-scan hook, secure authorized download, retention/legal hold, audit. | Medium | Security Owner | API tests | BR-12 |
| F-14 | Number sequences | Configurable sequences by tenant/branch/financial year/module/document type with prefix/format/padding/next value, reset policy, gap policy (`AllowGaps`/`NoGaps`), concurrency-safe allocation and statutory gap hook. | Medium | Platform Architect | Concurrency/unit tests | BR-13 |
| F-15 | Scheduled jobs and API/integration | Job definitions/executions with tenant context, schedule/timezone, retry/dead-letter/idempotency/cancellation/history; API clients with hashed keys/scopes/rotation, webhook subscriptions with delivery history/replay, rate-limit metadata, OpenAPI. | Medium | Platform Architect | Unit/API/integration tests | BR-14, BR-15 |
| F-16 | Entitlements | Plans, plan entitlements, tenant entitlements/module enablement, feature flags, trials/limits; feature flags never replace authorization. | Medium | Product Owner | Unit/API tests | BR-02, BR-16 |
| F-17 | Platform and tenant admin console | Angular standalone console with platform and tenant areas: login, language switcher, dashboard, tenant registry/onboarding, users/invitations, organization/transfers, roles/permissions, configuration, email queue/provider, workflow, audit, documents, numbering, jobs, API clients, entitlements, localization, legal rules, bulk import/export; responsive and Bangla/English. | High | Product Owner | Playwright UI tests both languages | BR-17, BR-18, BR-19 |
| F-18 | Bangla (`bn-BD`) and English (`en`) localization | Module-owned versioned resource dictionaries and templates; API Accept-Language/user preference/tenant default/English fallback; stable error codes + localized messages; Bangla Unicode normalization/collation/search/fonts; optional Bangla numerals; locale-aware date/number/currency (BDT/Asia/Dhaka); UTF-8 CSV/XLSX/PDF round-trip; missing-key test/build check; no hardcoded user-visible strings. | High | Product Owner | Localization tests, missing-key check, Playwright both languages | BR-18 |
| F-19 | Bangladesh jurisdiction and labour-law framework | Jurisdiction defaults; legal rule sets with jurisdiction, legal source/title, effective from/to, version, approval/legal-review reference, status (Draft/Approved/Retired), rule parameters (JSON), localized labels/templates; approval workflow; effective-date resolution and historical queries; tenant override validation refusing below mandatory minimum with rule/version error; statutory calendars/holidays (weekend/festival) in Bangla/English; statutory document/register/notice templates; statutory numbering/gap hooks; HR/Payroll contract boundary; legal sign-off record and disclaimer. | High | Compliance Owner | Legal-rule unit/API tests, UAT scenario, legal sign-off record | BR-19 |
| F-20 | Tenant-safe in-memory caching | `ICacheService` cache-aside abstraction over `IMemoryCache`; tenant-scoped versioned keys and platform namespace; per-feature toggles/TTLs from canonical config; invalidation service; single-flight; bounded size/eviction; failure fallback; hit/miss/eviction/invalidation metrics; architecture rule confining direct `IMemoryCache`; multi-instance coherence design. | High | Platform Architect | Cache unit/API/integration/architecture tests | BR-20 |
| F-21 | Shared bulk import/export | CSV/XLSX templates; streaming parse/validate; dry run preview; all-or-nothing or partial-success; background job for large files; row/field error report; idempotency; cancellation; expiring authorized export download; audit; localized templates/exports UTF-8; module registers template/mapper/validators/projection. | Medium | Product Owner | Bulk import/export tests | BR-21 |
| F-22 | Module manifest and extension contract | Module registration with identity/version/compatibility, permissions, navigation, configuration definitions, versioned bn-BD/en localization, legal-policy metadata, jobs/events, migrations, entitlement hooks, data ownership; enable/disable/upgrade with contract tests; no core edits. | Medium | Architecture Owner | Module contract tests | BR-22, BR-23 |
| F-23 | Bulk operations and reporting exports | CSV/XLSX export requests with secure download tokens, expiry, permission/tenant scope, audit and retention; paging/filtering conventions. | Medium | Product Owner | API/export tests | BR-12, BR-21 |
| F-24 | Independent document verification governance | `agy` print-mode verification after each BMAD batch with evidence files, `AGY-xxx` issue log, owning-specialist fixes, re-verification and standardized gate rule; pre-release sweep; no gate with unresolved valid finding without documented waiver. | High | Delivery Lead / Product Owner | Verification evidence, issue log, audit/state links | BR-24 |
| F-25 | Production readiness and operations | Health/readiness, structured logs/metrics/alerts, queue/cache metrics, migrations/seed on SQL Server 2022, backup/restore/rollback, runbooks, UAT, OpenAPI, `.env.example`, one-command start/Makefile, security scanning, release tag. | High | Operations Owner | Build/test/ops evidence | BR-01, BR-22, BR-25 |
| F-26 | Search and reporting | Tenant/role/record-filtered search and reporting projections; Bangla/English normalized matching; paging; exports; never returns cross-tenant or unauthorized records. | Medium | Platform Architect | Search/API tests | BR-16 |

## 5. User Journeys

### J-01 New Bangladesh company subscribes
1. Applicant registers company/legal details and configurable legal document checklist via platform onboarding.
2. Platform admin reviews, approves, assigns plan/entitlements and provisions tenant with `BD`, `BDT`, `Asia/Dhaka`, `bn-BD`, `en` defaults and versioned config.
3. Owner invitation is persisted to the email queue (no inline SMTP); scheduled dispatcher delivers it.
4. Owner accepts invitation, selects/creates organization units, invites users and configures settings; all changes audited.

### J-02 Multi-tenant consultant signs in
1. Consultant authenticates once with central identity.
2. Platform returns available memberships; consultant selects active tenant.
3. Server establishes tenant context from membership; roles/permissions/scopes resolved; the same identity in another tenant gets separate data/cache/queue/audit.

### J-03 Invitation and queued email delivery
1. HR/tenant admin issues invitation; communication service resolves tenant provider/template/locale and inserts `EmailQueueMessages` inside the transaction.
2. Request returns queued status; no SMTP connection is opened.
3. Dispatcher runs every 60s by default (configurable), claims due row via lock/lease, renders localized template, invokes provider adapter (capture in dev/test), records attempt and sent status; retries transient failures with backoff+jitter; dead-letters exhausted attempts.
4. Authorized admin inspects queue/content preview, cancels or retries audited; metrics heartbeat/alerts visible.

### J-04 Employee transfer with history
1. HR/admin proposes transfer with target org unit/position and effective date; approval policy checked.
2. Previous assignment closes on effective date and new assignment opens; both retained.
3. As-of queries return previous context before effective date and new context on/after; historical transactions not reassigned; audit recorded.

### J-05 Tenant changes SMTP provider and sends queued test email
1. Tenant admin updates provider metadata and submits new secret through secret-store boundary (only secret reference stored).
2. “Send test email” enqueues a localized test message and returns queue status.
3. Dispatcher resolves tenant-specific secret reference, sends through adapter, records attempt/status; credential values never returned/logged/cached.

### J-06 Bangladesh legal rule pack publication and resolution
1. Compliance user creates Draft legal rule set/version with jurisdiction BD, legal source, effective dates, rule parameters and Bangla/English labels/templates.
2. Review/approval records legal-review reference and approver; status Approved; previous version may be retired as of effective date; changes audited.
3. Caller resolves rule as-of date; tenant policy attempt below mandatory legal minimum is rejected with error naming rule and version; future HR/Payroll consumes contract; legal disclaimer displayed.

### J-07 Bulk employee/user import
1. Admin downloads localized CSV/XLSX template; uploads file with optional dry run and mode.
2. Framework validates fields/permissions/tenant scope, shows row/field errors for dry run.
3. Valid import creates background job when over threshold; progress and error report available; partial success commits valid rows and reports failures, all-or-nothing commits none; audit recorded.
4. Export download uses expiring authorized token; audit recorded.

### J-08 Bangla/English experience
1. Tenant default language is `bn-BD`; user selects `en` display preference; API receives `Accept-Language`/user preference and resolves with tenant default and English fallback.
2. Validation/errors show stable code plus localized message; dates/numbers/currency format for locale/Asia/Dhaka/BDT; stored values unchanged.
3. Email snapshot uses recipient resolved locale at enqueue.

### J-09 Platform support access
1. Support request records business reason, tenant, scope and time window.
2. Authorized approver grants time-limited grant; actions audited; grant expires/revoked; tenant can review access history.

## 6. Platform and Tenant Admin Screen Inventory

### Platform Administration
- Sign in / MFA / recovery / tenant selection
- Platform dashboard (tenant counts, queue/cache/health signals)
- Tenant registry, onboarding applications, provisioning/lifecycle, plans/entitlements, usage
- Platform users/administrators, platform roles/permissions
- Global configuration
- Feature/entitlement management
- Infrastructure/service monitoring (health, queue heartbeat/backlog, cache metrics)
- Platform audit logs
- Support access governance (grants, approval, revocation, history)

### Tenant Administration
- Company dashboard and profile/legal information
- Organization: business units, branches/locations, departments, teams, positions, reporting hierarchy, employee assignments and transfers (effective-dated)
- Users & access: users, invitations, memberships, account security/MFA, active sessions, role assignments
- Roles & permissions: roles, permission matrix, data access policies, approval limits, delegation
- Configuration: general settings, regional/language settings, numbering & sequences, module settings, security policies
- Communication: SMTP provider metadata + secret reference, email templates, email queue (status, preview, retry/cancel, attempts), test email (queued)
- Localization resources (bn-BD/en) and publication
- Bangladesh compliance: legal rule sets/versions/effective dates/approval/legal review, statutory calendars/holidays, statutory templates
- Workflow & automation (definitions/instances/approvals)
- Integration & API management (clients/webhooks)
- Document management, scheduled tasks, bulk import/export (with job progress/error reports/downloads)
- Audit & activity logs, data retention & export

## 7. Release Phases

| Phase | Scope |
|---|---|
| Wave 1 (I-1 + I-2) | U-01 Tenant/isolation/defaults; U-14 caching foundation; U-10a localization + Bangladesh legal-rule foundation; U-02 identity/memberships; U-03 organization/effective dating; U-04 authorization; U-05 configuration/secrets; U-13 admin console screens delivered incrementally alongside each enabled unit |
| Wave 2 (I-3 + I-4) | U-06 email queue/dispatcher/templates; U-07 audit/governance; U-08 workflow/approval/delegation; U-09 documents/numbering/jobs; U-10b API/integrations/entitlements/extensions; U-13 screens for these units |
| Wave 3 (I-5 + I-6) | Remaining localization/legal-governance/admin/monitoring/data-governance experiences; U-11 module manifest; U-12 bulk import/export; U-13 final admin console completion; production readiness |
| Release | SQL Server migrations/seed, full suites, coverage/lint/security/performance, pre-release `agy` sweep, `--no-ff` merge to `main`, tag `v1.0.0`, push, smoke checks |

## 8. Success Measures

- All AI-DLC gates recorded with approver/date/evidence; all `agy` batches verified and issue log closed or waivers documented.
- Every acceptance criterion mapped to a named passing test; unit coverage floors met; architecture tests enforce layering/module boundaries/no-direct-SMTP/direct-cache confinement.
- Cross-tenant access blocked and tested; all email queued; dispatcher default 60s configurable; cache hits avoid DB calls.
- Bangla/English resource completeness verified; missing keys fail tests; legal-rule effective dating/minimum enforcement verified; qualified legal review checklist present (sign-off recorded before production release; illustrative rule parameters flagged as pending qualified review in this assessment build).
- `make install`, `make run`, `make test`, `make lint` work; OpenAPI committed; one-command SQL Server start; no secrets in history.

## 9. Traceability to Business Requirements

| BR | PRD Features |
|---|---|
| BR-01 | F-01, F-02, F-25 |
| BR-02 | F-01, F-16 |
| BR-03 | F-03, F-04 |
| BR-04 | F-04, F-05 |
| BR-05 | F-05 |
| BR-06 | F-06 |
| BR-07 | F-07 |
| BR-08 | F-07, F-08 |
| BR-09 | F-08, F-09, F-10 |
| BR-10 | F-11 |
| BR-11 | F-12 |
| BR-12 | F-13, F-23 |
| BR-13 | F-14 |
| BR-14 | F-15 |
| BR-15 | F-15 |
| BR-16 | F-02, F-16, F-26 |
| BR-17 | F-02, F-17 |
| BR-18 | F-10, F-17, F-18 |
| BR-19 | F-17, F-19 |
| BR-20 | F-20 |
| BR-21 | F-04, F-21, F-23 |
| BR-22 | F-22, F-25 |
| BR-23 | F-22 |
| BR-24 | F-24 |
| BR-25 | F-25 |

## 10. Open Points and Assumptions

- Qualified Bangladesh legal review sign-off is a production-release prerequisite; seeded legal rule packs in the assessment build start in `Draft`/`PendingLegalReview` with a not-legal-advice notice. Automated tests use isolated synthetic test fixtures to exercise `Draft → Approved → Retired` transitions and legal-review metadata; no unreviewed seed rule is shipped as Approved. This implementation is not legal advice.
- Payment gateway integration and detailed HR/Payroll rule execution are deferred to later modules as recorded in D-11 and AMD-01.
- No angle-bracket placeholders remain; all decisions D-01 to D-31 and `agy` findings are tracked in their registers.

## 11. Approval Status

Approved at the Requirements Analysis gate on 2026-12-15 by Product Owner (standing instruction) after `bmad-review` and `agy` verification closure (AGY-001..AGY-023 resolved; closure PASS in `aidlc-docs/reviews/agy/20261215-2035-requirements-closure2.md`), recorded in `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: John
