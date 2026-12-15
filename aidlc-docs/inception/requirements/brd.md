# Business Requirements Document (BRD)

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**AI-DLC Stage**: INCEPTION - Requirements Analysis
**Intent Analysis**: Greenfield delivery of the shared ERP Core Platform foundation per the knowledge document and binding amendments AMD-01 to AMD-05, with planning documents authored before code and independent `agy` verification before each gate.
**Owners**: Product Owner / Learner (acting), Business Analyst
**Sources**: `docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md`, `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (binding AMD-01 to AMD-05), `docs/ERP_Core_Platform_Work_Plan.md`, `docs/ERP_Core_Platform_Full_Execution_Pipeline.md`

## 1. Executive Summary

ERP_net_23 is a Bangladesh-focused, bilingual (Bangla `bn-BD` and English `en`), multi-tenant SaaS ERP Core Platform. It provides the shared foundation required by future ERP modules (HR, Finance, CRM, Sales, Inventory, Procurement, Fleet): tenant isolation and lifecycle, central identity and tenant memberships, organization and effective-dated assignments, layered authorization and approval authority, versioned configuration and secret references, database-queued email and notifications, workflow and approvals, audit and governance, documents, numbering, scheduled jobs, API/integration management, localization, feature entitlements, search, monitoring and data governance.

The platform is delivered as a modular monolith with explicit module manifests and contracts. Business modules plug in through contracts without editing core internals. Every outbound email is persisted to the database queue and sent by a scheduled dispatcher every 60 seconds by default (configurable); request paths never open SMTP connections. Read-heavy, low-churn tenant reference data is served through a tenant-safe in-memory cache abstraction. Bangladesh jurisdiction and labour-law compliance is a versioned, effective-dated, legally reviewed legal-rule domain that future HR/Payroll modules consume through contracts.

## 2. Business Context

Bangladesh enterprises operate multiple branches, factories, warehouses and offices, often with mixed Bangla/English workforces and statutory obligations under the Bangladesh Labour Act, 2006 (as amended) and Bangladesh Labour Rules, 2015 (as amended), minimum-wage determinations and sector-specific rules. Existing ERP foundations often hardcode rules, mix identity with employment, trust client-supplied tenant identifiers, store SMTP secrets in readable configuration, and lose historical organizational context. ERP_net_23 addresses these risks with a secure, auditable, configurable platform foundation.

## 3. Stakeholders and Roles

| Stakeholder | Interest |
|---|---|
| SaaS Platform Owner / Provider | Multi-tenant operation, onboarding, entitlements, support-access governance, release quality |
| Platform Administrator | Tenant registry, provisioning, global configuration, feature entitlements, monitoring, support access |
| Platform Support Engineer | Time-limited, audited, least-privilege tenant support access |
| Tenant Owner | Overall company administration, subscription/plan usage, legal compliance sign-off |
| Tenant Administrator | Users, roles, organization, configuration, communication, localization setup |
| HR Administrator / HR Officer | Future HR/Payroll module users consuming legal-rule, organization and identity contracts |
| Compliance / Legal Reviewer | Reviews and signs off Bangladesh labour-law rule packs and statutory templates before production |
| Localization / Translation Reviewer | Publishes Bangla and English resources and templates |
| Finance Manager / Branch Manager / Department Manager | Approval authority, data scopes, reporting |
| Employee / Worker | Own records and permitted self-service in Bangla or English |
| Auditor / External Consultant | Scoped read-only or assigned access |
| Future Module Developer | Consumes module contract, shared communication, caching, bulk import/export and legal-rule contracts |
| Product Owner / Delivery Team | Governs AI-DLC gates, BMAD documents and independent `agy` verification |

## 4. Measurable Business Objectives

| Objective | Measure |
|---|---|
| Secure tenant isolation | 100% of tenant-scoped queries, cache keys, jobs and emails carry server-validated TenantId; cross-tenant access returns 404/403 and is tested |
| Reliable identity and membership | Central identity supports multiple tenant memberships; login, MFA, recovery, invitations, session revocation and lockout tested |
| Historical organizational integrity | Effective-dated assignments/transfers preserve historical context; as-of queries tested |
| Bangladesh jurisdiction defaults | New tenants default to `BD`, `BDT`, `Asia/Dhaka`, `bn-BD`, `en`; verified by tests |
| Bilingual coverage | Every user-visible API/UI/template/export has `bn-BD` and `en` resources; missing-key check fails build/tests |
| Queued email reliability | 100% of emails persisted to queue table before dispatch; dispatcher default 60s configurable; retries/backoff/dead-letter/lock safety tested |
| Cache efficiency | Repeated reads of cached reference data avoid repository/DB calls; tenant-scoped keys, TTL, invalidation and cross-tenant isolation tested |
| Compliance readiness | Legal rule packs versioned/effective-dated/approved/audited; no tenant override below mandatory legal minimum; qualified legal sign-off required before production |
| Engineering quality | Mandatory unit tests for every business rule; architecture tests enforce layering/module/no-SMTP/cache confinement; API/domain line coverage ≥80%, console ≥65%, zero warnings/lint |
| Document governance | Every BMAD batch verified by `agy`; valid findings fixed/re-verified; gates approved with evidence |

## 5. Scope

### 5.1 In Scope (Core Platform program)

1. Tenant management, onboarding, lifecycle, subscription/entitlements, domains, platform/tenant admin separation.
2. Central identity, authentication (password hashing, MFA, recovery, invitations, sessions, rate limiting/lockout), tenant memberships, user lifecycle.
3. Organization structure (business units, branches, departments, teams, positions), effective-dated employee assignments and reporting relationships, transfers.
4. RBAC, permissions, 9 data scopes, ABAC contextual rules, approval authority, delegation, segregation of duties and self-approval refusal.
5. Configuration definitions/values/versions, scope inheritance (Platform → Tenant → Branch → Module → User), secret references, mandatory platform minimums.
6. Database-queued email, tenant provider configuration, localized templates, scheduled dispatcher (default 60s configurable), retries/backoff/dead-letter, attempts/suppressions, admin operations, metrics.
7. Audit and governance, tamper-evident audit events, retention/legal hold/export/deletion.
8. Workflow definitions/instances, approvals, delegation.
9. Documents metadata/storage boundary, number sequences, scheduled jobs/background processing.
10. API clients, OAuth2/API key authentication, webhooks, rate limits, OpenAPI.
11. Localization (Bangla/English resource dictionaries/templates, fallback, formatting, Bangla Unicode/search/PDF/export integrity).
12. Feature entitlements, module manifest/extension contract, platform/tenant admin console.
13. Bangladesh jurisdiction and labour-law framework: versioned, effective-dated, approval/legal-review-controlled legal rule sets, statutory calendars/holidays, statutory templates/registers/notices in Bangla/English, mandatory-minimum enforcement, HR/Payroll contract boundary.
14. Tenant-safe in-memory caching abstraction over `IMemoryCache`, TTL, invalidation, single-flight, size bounds, metrics, multi-instance coherence.
15. Shared bulk CSV/XLSX import/export framework: templates, streaming validation, dry run, partial success, background jobs, error reports, secure downloads, audit.
16. Search and reporting filtered by tenant/role/record scope.
17. Monitoring/operations: health/readiness, metrics, alerts, runbooks; SQL Server 2022 migrations/seeds; one-command local start; Makefile.

### 5.2 Out of Scope (initial delivery)

- Full HR/Payroll, Finance, CRM, Sales, Inventory, Procurement or Fleet business functionality (modules consume platform contracts in later initiatives; detailed Bangladesh labour-law rule execution belongs to future HR/Payroll module with qualified legal sign-off).
- Real payment gateway/billing provider integration (plans/entitlements and subscription metadata in scope; payment processing deferred).
- SMS/push provider integrations beyond extensible channel contracts (email is implemented).
- Production cloud hosting provisioning and live Bangladesh legal advice; hosting preference/data-residency design and legal review process are in scope.
- OpenSpec tooling (disabled unless Product Owner explicitly approves).

## 6. Business Requirements

Every business requirement has an owner, source and verification method.

| ID | Requirement | Priority | Owner | Source | Verification |
|---|---|---|---|---|---|
| BR-01 | Provide multi-tenant SaaS isolation with server-validated tenant context on every API, query, cache, job, email, export and audit path; never trust client-supplied tenant IDs alone. | High | Platform Architect | Knowledge §4, §17 | Security tests + architecture tests + cross-tenant 404 tests |
| BR-02 | Support tenant registration/onboarding, provisioning, subscription/plan entitlements, lifecycle states (pending, active, suspended, reactivation, retired) and configurable legal-document checklists. | High | Product Owner | Knowledge §4, §12 | API/UI tests, onboarding journey |
| BR-03 | Provide central identity separate from tenant membership, supporting one identity with multiple tenant memberships, email/employee-ID login, secure password hashing, MFA, recovery, invitations, sessions, lockout and security notifications. | High | Product Owner | Knowledge §5, §6; AMD-02 | Unit/API/UI tests |
| BR-04 | Separate User (identity) from Employee/employment record; future HR owns detailed employment data; account lifecycle reacts to HR events without deleting audit history. | High | Business Analyst | Knowledge §6 | Contract/domain tests |
| BR-05 | Provide flexible organization structure (business unit, branch/location, department, section/team, position) and effective-dated employee assignments/reporting relationships/transfers preserving historical context. | High | Product Owner | Knowledge §7 | Effective-dating/API tests |
| BR-06 | Enforce layered server-side authorization: RBAC + resource/action permissions + 9 data scopes + ABAC contextual rules + approval limits/SoD/no self-approval; hidden UI is never authorization. | High | Security Owner | Knowledge §8 | Authorization/API/architecture tests |
| BR-07 | Provide versioned, scoped configuration resolution Platform → Tenant → Branch → Module → User with mandatory platform/compliance minimums, effective dating, change history and audit. | High | Platform Architect | Knowledge §9 | Unit/API tests |
| BR-08 | Protect SMTP/provider credentials and other secrets using secret references and a secret store; never store readable secrets, never expose after save, mask logs, support rotation/revocation. | High | Security Owner | Knowledge §10, §16; AMD-03 | Security/architecture tests |
| BR-09 | Persist every outbound email to a tenant-scoped database queue table and dispatch via a scheduled background worker every 60 seconds by default (configurable), with no direct SMTP in request paths/modules; support templates, retry/backoff/jitter, dead-letter, attempts, suppression/bounce, locks/leases, idempotency, scheduled/priority delivery, audited admin retry/cancel, metrics and retention. | High | Product Owner | Knowledge §10; AMD-03; D-29 | Unit/API/integration/architecture tests |
| BR-10 | Provide workflow and approval engine with versioned definitions, conditional/amount-based routing, multi-level approval, delegation, escalation, rejection/resubmission, timeout and full audit. | Medium | Product Owner | Knowledge §11.2 | Unit/API tests |
| BR-11 | Provide tamper-evident audit and governance for security/business events with actor, tenant, action, resource, timestamp, outcome, correlation ID and change details; support retention, legal hold, export and privileged monitoring. | High | Compliance Owner | Knowledge §11.1, §16.4 | Unit/API tests; hash-chain verification |
| BR-12 | Provide secure document management metadata/storage boundary with tenant scoping, versioning, access control, validation/malware-scan hook, retention/deletion and audit. | Medium | Security Owner | Knowledge §11.4, §16 | API tests |
| BR-13 | Provide concurrency-safe configurable number sequences scoped by tenant/branch/financial year/module/document type with configurable gap policy and statutory gap-policy hooks. | Medium | Platform Architect | Knowledge §11.5; AMD-01 | Concurrency/unit tests |
| BR-14 | Provide tenant-aware scheduled/background jobs with timezone-aware scheduling, retry/dead-letter, idempotency, concurrency controls, history, cancellation and monitoring. | Medium | Platform Architect | Knowledge §11.3 | Unit/integration tests |
| BR-15 | Provide API/integration management: registered clients, scoped credentials, webhooks, rate limits/quotas, rotation, delivery history, retry/replay and audit. | Medium | Platform Architect | Knowledge §11.6 | API tests |
| BR-16 | Provide feature and entitlement management distinguishing plan entitlements, tenant-enabled modules, feature flags, trials and limits; feature flags never replace authorization. | Medium | Product Owner | Knowledge §11.8 | Unit/API tests |
| BR-17 | Provide platform and tenant administration experiences with strict boundary: tenant admin never receives platform privileges; support access is explicit, purpose-specific, time-limited, least-privileged and audited. | High | Product Owner | Knowledge §12 | UI/API tests |
| BR-18 | Provide Bangla (`bn-BD`) and English (`en`) first-class localization across UI, validation/errors, notifications, email templates, PDFs, reports and exports; user/request → tenant default → English fallback; versioned module-owned resources/templates; no hardcoded user-visible strings; Bangla Unicode/collation/fonts; locale never changes stored legal/financial meaning. | High | Product Owner | AMD-02; Knowledge §11.7, §16.5 | Localization tests, missing-key build check, Playwright both languages |
| BR-19 | Provide Bangladesh jurisdiction and labour-law legal-rule framework: versioned, effective-dated, approval/legal-review-controlled rule sets for Bangladesh Labour Act 2006, Labour Rules 2015 as amended, minimum wage and sector rules; statutory calendars/holidays/templates/registers/notices in Bangla/English; statutory numbering/gap hooks; tenant cannot undercut mandatory legal minimum; historical resolution by effective date; future HR/Payroll consumes contracts; qualified legal review sign-off required; legal content is not legal advice. | High | Compliance Owner | AMD-01; D-27 | Legal-rule unit/API tests + UAT scenario + legal sign-off record |
| BR-20 | Provide tenant-safe in-memory caching via `ICacheService` over `IMemoryCache` for read-heavy low-churn reference data with tenant-scoped versioned keys, explicit TTL, invalidation on writes/publications, single-flight, bounded size, metrics/toggles, failure fallback, no secrets cached and multi-instance coherence design. | High | Platform Architect | AMD-04; D-30 | Cache unit/API/integration/architecture tests |
| BR-21 | Provide a shared bulk CSV/XLSX import/export framework with templates, streaming validation, dry run, all-or-nothing or partial-success modes, chunked background jobs, idempotency, error reports, secure expiring downloads, audit and tenant/permission isolation. | Medium | Product Owner | Knowledge §6.3; D-24/D-25 | Bulk import/export tests |
| BR-22 | Enforce SOLID, repository-per-aggregate with Unit of Work, no `DbContext` leakage, modular monolith module manifest/contract, mandatory pure unit tests per business rule, architecture tests, coverage floors and zero warnings/lint. | High | Architecture Owner | Work Plan; D-21 to D-23 | Architecture tests, CI/build evidence |
| BR-23 | Provide extensible module manifest/extension contract so future modules register permissions, navigation, configuration, versioned Bangla/English localization, legal-policy hooks, jobs, events, migrations and entitlements without editing core internals. | Medium | Architecture Owner | Knowledge §11, §14; D-22 | Module registration contract tests |
| BR-24 | Provide independent document verification with `agy` after every BMAD batch, evidence under `aidlc-docs/reviews/agy/`, `AGY-xxx` issue log and standardized gate rule; valid findings fixed by owning specialist and re-verified; no gate approved with unresolved valid finding without documented waiver. | High | Delivery Lead / Product Owner | AMD-05; D-31 | Verification evidence, issue log, audit/state links |
| BR-25 | Provide secure, observable, resilient operations: health/readiness, metrics/alerts, audit-safe logs, backup/restore/rollback tested, SQL Server 2022 migrations/seed, one-command start, Makefile, OpenAPI at `docs/api/openapi.yaml`, no secrets in history. | High | Operations Owner | Knowledge §16; Pipeline §16 | Build/test/ops evidence |

## 7. Business Rules

- BR-RULE-01: Tenant identity is resolved from the authenticated membership (or audited support grant), never solely from request headers/payload.
- BR-RULE-02: A user identity is not an employee; termination deactivates access without deleting audit history.
- BR-RULE-03: Organizational changes are effective-dated and never overwrite history; historical transactions resolve the context applicable on their effective date.
- BR-RULE-04: Authorization is always enforced server-side on APIs, jobs, reports and exports; UI hiding is not a control.
- BR-RULE-05: A tenant setting must never undercut a mandatory Bangladesh legal minimum or platform security minimum; errors name the violated rule and version.
- BR-RULE-06: Every email is queued in the database inside the transaction and sent only by the scheduled dispatcher through the provider adapter.
- BR-RULE-07: Localization changes display only; stored dates, currency, legal values and accounting semantics are immutable by locale.
- BR-RULE-08: No secret, password, token or real SMTP credential is committed, logged, cached or stored in readable configuration; use secret references.
- BR-RULE-09: Cache keys include the validated TenantId and namespace/version for tenant data; platform-global keys use `platform:` and contain no tenant-private data; never cache secrets/tokens/mutable transactional state.
- BR-RULE-10: Legal rule packs require approval and qualified Bangladesh legal/compliance sign-off before production; rule content is not legal advice.
- BR-RULE-11: No application code, migration or solution skeleton before Application Design and Units Generation gates are approved.
- BR-RULE-12: All documents and code changes are traceable, typed commits, no AI co-author, no secrets in git history.

## 8. Risks and Assumptions

| ID | Risk / Assumption | Mitigation |
|---|---|---|
| R-01 | AI-generated legal rule content could be incorrect or incomplete | Store rule packs as data; require qualified Bangladesh legal review sign-off; legal disclaimer; no hardcoded rules |
| R-02 | Cross-tenant data leakage through queries, cache, jobs, exports or email provider | Server tenant context, EF query filters + SQL Server RLS, tenant-scoped cache keys, tenant-isolated queue/provider config, tests |
| R-03 | Email dispatch duplicates or stalls in multi-instance deployment | Row-level locks/leases, idempotency keys, heartbeat/backlog/dead-letter metrics/alerts, integration tests |
| R-04 | Process-local cache staleness in multi-instance deployment | Versioned keys, invalidation service, outbox/event invalidation design, short TTLs for authorization/config, documented staleness bound |
| R-05 | Bangla rendering/encoding issues in PDF/CSV/XLSX/UI | Unicode `nvarchar`, UTF-8 round-trip tests, Bangla-capable font/PDF strategy, Playwright both languages |
| R-06 | Scope is very large for single delivery | Prioritise foundation units U-01/U-14/U-10a and workable vertical slices; document scope boundaries and deferred items honestly |
| A-01 | .NET 10 LTS, EF Core, SQL Server 2022, Angular, Playwright are available | Verified toolchain; pinned target `net10.0` |
| A-02 | Assessment requires public repository until results and no secrets/AI co-author | Public visibility preserved; secret scanning/checks; typed commits |
| A-03 | Legal rule pack parameters are illustrative pending legal review | Marked draft/pending legal review; approval metadata fields and sign-off checklist |

## 9. Dependencies

- AWS AI-DLC v1.0.0 rules unedited at `.aidlc/aidlc-rules/`.
- BMAD method and core-tools installed in `_bmad/`.
- `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 to AMD-05) binding.
- SQL Server 2022 (Docker Compose) for integration/API tests; .NET 10 SDK; Node 20+/npm; Python 3.10+ optional workbooks; `agy` for verification.

## 10. Open Decisions

All decisions D-01 to D-31 are recorded with choice, reason, consequence, status and approver in `aidlc-docs/inception/requirements/decisions.md` and in the SRS decision table. Decisions D-27 to D-31 are locked by AMD-01 to AMD-05.

## 11. Traceability Summary

- BR-01 → PRD F-01, F-02, F-25 → SRS FR-TEN, FR-UI, FR-SUP, FR-OPS, NFR-SEC.
- BR-02 → PRD F-01, F-16 → SRS FR-TEN, FR-ENT.
- BR-03 → PRD F-03, F-04 → SRS FR-IDN, FR-USR, NFR-SEC.
- BR-04 → PRD F-04, F-05 → SRS FR-USR, FR-ORG.
- BR-05 → PRD F-05 → SRS FR-ORG.
- BR-06 → PRD F-06 → SRS FR-AUTH, NFR-SEC.
- BR-07 → PRD F-07 → SRS FR-CFG, NFR-PERF.
- BR-08 → PRD F-07, F-08 → SRS FR-CFG, FR-COM, NFR-SEC.
- BR-09 → PRD F-08, F-09, F-10 → SRS FR-COM, NFR-COM, NFR-OBS, NFR-PERF, NFR-RES.
- BR-10 → PRD F-11 → SRS FR-WKF.
- BR-11 → PRD F-12 → SRS FR-AUD, FR-DAT.
- BR-12 → PRD F-13, F-23 → SRS FR-DOC, FR-IMP, FR-DAT.
- BR-13 → PRD F-14 → SRS FR-NUM.
- BR-14 → PRD F-15 → SRS FR-JOB.
- BR-15 → PRD F-15 → SRS FR-API.
- BR-16 → PRD F-02, F-16, F-26 → SRS FR-ENT, FR-SRCH.
- BR-17 → PRD F-02, F-17 → SRS FR-UI, FR-SUP, FR-AUD.
- BR-18 → PRD F-10, F-17, F-18 → SRS FR-LOC, FR-UI, NFR-LOC.
- BR-19 → PRD F-17, F-19 → SRS FR-LGL, FR-UI, NFR-LGL.
- BR-20 → PRD F-20 → SRS FR-CCH, NFR-CCH, NFR-PERF.
- BR-21 → PRD F-04, F-21, F-23 → SRS FR-USR, FR-IMP, FR-DOC, FR-DAT.
- BR-22 → PRD F-22, F-25 → SRS FR-MOD, FR-OPS, NFR-ENG, NFR-OPS.
- BR-23 → PRD F-22 → SRS FR-MOD, NFR-ENG.
- BR-24 → PRD F-24 → SRS FR-GOV.
- BR-25 → PRD F-25 → SRS FR-OPS, NFR-OPS, NFR-SEC, NFR-PERF, NFR-RES, NFR-OBS, FR-DAT, NFR-ENG.

## 12. Approval Status

Approved at the Requirements Analysis gate on 2026-12-15 by Product Owner (standing instruction) after `bmad-review` and `agy` verification closure (AGY-001..AGY-023 resolved; closure PASS in `aidlc-docs/reviews/agy/20261215-2035-requirements-closure2.md`), recorded in `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Mary
