# Execution Plan

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**AI-DLC Stage**: INCEPTION - Workflow Planning
**Approved inputs**: Requirements batch (BRD/PRD/SRS/decisions/answers), Stories batch (personas, epics, 54 stories/165 criteria, QA checkpoints, trace matrix), Work Plan, Full Execution Pipeline, binding amendments AMD-01..AMD-05

## 1. Phases and Depth

| Phase / Stage | Depth | Purpose / key outputs | Gate / evidence |
|---|---|---|---|
| Phase 0 Pre-flight | Complete | Toolchain verification including `agy` print-mode `AGY_OK`; AWS AI-DLC v1.0.0 rules imported unedited; BMAD method/core-tools installed; `AGENTS.md`, knowledge TOC, `aidlc-docs` scaffold, `.env.example`, README, `.gitignore`, first commit | Completed; `aidlc-docs/tool-report.md`, `audit.md`, `aidlc-state.md` |
| Phase 1 Branch hygiene | Complete | Release branch `release/erp-core-v1`, typed commits, no secrets/AI co-author, push to origin | Branch tracking origin |
| Phase 2/3 AI-DLC initialization | Comprehensive | Greenfield workspace detection; extension opt-ins (Security Yes, Resiliency Yes, PBT No); requirements, stories, QA and trace baseline | Workspace Detection + Requirements + Story gates approved |
| Phase 4 Requirements | Comprehensive | BRD/PRD/SRS, 22 answered questions, D-01..D-31 decisions, trace baseline v1 | Requirements gate approved; `agy` evidence AGY-001..AGY-023 closed |
| Phase 5 User Stories | Comprehensive | 15 personas, 16 epics, 54 stories/165 criteria, 165 QA checkpoints, trace matrix, plan/assessment | Story gate approved; `agy` evidence AGY-024..AGY-045 closed |
| Phase 6 Workflow Planning | Standard | This execution plan; scope waves, dependencies, quality gates, risks, open decisions | `bmad-review` + `agy` verification (`workflow-planning` batch) + Workflow Planning gate |
| Phase 7 Application Design | Comprehensive | Architecture, UML/Mermaid diagrams with text fallbacks, ERD (tables/keys/indexes/RLS/migration parity), engineering standards, module contract, bulk import/export design, focused `communication-email-queue-design.md`, `localization-design.md`, `caching-design.md`, `bangladesh-labor-law-design.md`, `api-design.md`, `security-review.md`, ADRs | Design gate approved; `agy` evidence `aidlc-docs/reviews/agy/{yyyyMMdd-HHmm}-design.md`; no application code yet |
| Phase 8 Units Generation | Standard | `unit-plan.md`, unit dependency/story map/wave plan (U-01..U-14, 54 stories mapped), construction order, trace closure | Unit gate approved; `agy` evidence `aidlc-docs/reviews/agy/{yyyyMMdd-HHmm}-units.md` |
| Phase 9 Construction per unit | Standard per unit | Functional design, NFR requirements, NFR design, infrastructure design, code-generation plan, implementation + unit/API/integration/UI tests, `bmad-code-review` evidence | Per-unit completion approval; design/plan changes re-verified with `agy` |
| Phase 10 Build and Test | Comprehensive | All suites pass (unit, architecture, API/integration on real SQL Server 2022, Angular, Playwright, security, performance); coverage floors; lint clean; OpenAPI exported; build/test instructions; mandatory pre-release `agy` sweep | Build and Test gate approved; `agy` evidence + closed issue log |
| Phase 11 Production Readiness / Release | Standard | Production readiness, runbooks, UAT scenarios, migrations/seed verification, backup/restore, monitoring/alerts, release notes, checklist, `--no-ff` merge to `main`, tag `v1.0.0`, push, post-release checks | Release readiness approved; tag published; post-release smoke checks |
| Phase 12 Handover | Lightweight | Retrospective, handover documents, next-initiative replan | Retrospective/handover evidence |

**Phase crosswalk**: this plan's phases follow the Work Plan crosswalk: plan Phases 0-1 = pipeline Phases 0-2 (pre-flight/scaffolding/branch); plan Phase 2/3 = pipeline Phase 3 (AI-DLC start); plan Phases 4-8 = pipeline Phases 4-9 (requirements, stories, workflow planning, design, units); plan Phase 9 = pipeline Phase 10 (construction); plan Phase 10 = pipeline Phase 11 (build/test); plan Phase 11 = pipeline Phases 12-13 (readiness/release); plan Phase 12 = pipeline Phase 14 (handover). Pipeline Phase 6 optional Excel companions is optional and not required unless PO requests workbooks.

## 2. Initiative and Unit Sequence

First delivery wave: **I-1 Tenant & Identity** and **I-2 Organization & Authorization**, with cross-cutting foundations delivered early. I-6 (module contract and bulk import/export) is designed in parallel but implemented after core tenant, authorization, job and document foundations.

| Order | Unit | Scope | Stories | Depends on |
|---|---|---|---|---|
| 1 | U-01 Tenant and isolation | Tenant model/onboarding/lifecycle/domains/subscriptions, server tenant context, EF query filters + SQL Server RLS, `BD`/`BDT`/`Asia/Dhaka`/`bn-BD`/`en` defaults contract, tenant-scoped cache key context | US-001..US-004 | Foundation/solution scaffolding approved by design/unit gates |
| 2 | U-14 In-memory caching foundation | `ICacheService` cache-aside over `IMemoryCache`, tenant-scoped versioned keys, TTL/toggles, invalidation, single-flight, bounded size, metrics, failure fallback, no secrets, direct-cache confinement, multi-instance coherence | US-005..US-008, US-050 | U-01 |
| 3 | U-10a Localization and Bangladesh legal-rule foundation | Versioned bn-BD/en resources/templates, fallback chain, error localizations, formatting/Bangla numerals/PDF/export integrity, missing-key tests; versioned effective-dated legal rule sets/approval/legal review/mandatory-minimum enforcement/statutory calendars/templates/numbering hooks/HR-Payroll contract/disclaimer; Playwright/localization support | US-009..US-015, US-052 | U-01, U-14 |
| 4 | U-02 Identity, authentication and memberships | Central User, PBKDF2, JWT/refresh sessions, lockout, mandatory admin MFA/recovery, invitations via queue, memberships/lifecycle, employee-ID invitation support | US-016..US-019 | U-01, U-10a (localized templates), U-14 |
| 5 | U-03 Organization and effective dating | Organization units/positions, effective-dated assignments/transfers/reporting, as-of queries, org cache invalidation | US-020..US-022 | U-01, U-02, U-14 |
| 6 | U-04 Authorization and approval authority | Roles/permissions/9 data scopes/ABAC, approval limits, delegation, SoD/self-approval refusal, server-side enforcement, 401/403/404/422 semantics | US-023..US-025 | U-01, U-02, U-03 |
| 7 | U-05 Configuration and secrets | Scoped versioned config resolution, mandatory minimums, history/audit/cache invalidation, SecretReference/secret store/rotation/masking, tenant SMTP metadata | US-026..US-028 | U-01, U-14 |
| 8 | U-06 Communication and email queue dispatcher | Email queue table/enqueue/no inline SMTP, provider adapter/capture transport, dispatcher default 60s configurable, locks/leases/due/priority/scheduled, retries/backoff/jitter/dead-letter/attempts, suppression, admin ops, metrics/retention, provider credential isolation/limits/idempotency/alerts, localized templates | US-029..US-032, US-051 | U-01, U-05, U-10a, U-14 |
| 9 | U-07 Audit, governance and support access | Hash-chained append-only audit/query/verify, retention/legal hold/export/deletion, support access grants/expiry/revocation/tenant history | US-033, US-034, US-048 | U-01, U-02 |
| 10 | U-08 Workflow and approval | Versioned workflow definitions/instances, amount/conditional routing, multi-level approvals, delegation, rejection/resubmission, self-approval refusal, audit | US-035 | U-03, U-04, U-06 |
| 11 | U-09 Documents, numbering and jobs | Tenant-scoped documents/upload validation/malware hook/secure download/version/legal hold; concurrency-safe number sequences/gap policy/statutory hook; tenant-aware scheduled jobs/retry/history/cancel | US-036..US-038 | U-01, U-07 |
| 12 | U-10b API, integrations, entitlements, search, notifications and governance ops | REST/OpenAPI, API clients/scopes/rate limit/idempotency/correlation, webhooks, entitlements, tenant/scope-filtered Bangla search, in-app notifications, plan usage/limits, engineering guardrails architecture tests, security headers/CORS/log retention/performance baseline, `agy` governance and production operations | US-039..US-041, US-046, US-047, US-049, US-053, US-054 | U-01..U-10a, U-14 |
| 13 | U-11 Module extension framework | Module manifest/registry/contract tests/enable-disable-upgrade/no core edits | US-042 | U-01, U-04, U-10b |
| 14 | U-12 Bulk import/export framework | CSV/XLSX templates, validation, dry run, AllOrNothing/PartialSuccess, background jobs, error report, idempotency, cancellation, secure expiring export downloads, audit, localization UTF-8, users/org import types | US-043, US-044 (plus US-054 bulk user import AC) | U-01, U-04, U-09, U-10b |
| 15 | U-13 Platform and tenant admin console | Angular standalone console with separate platform/tenant areas, route guards, Bangla/English switcher, key screens for all units, localized errors, Playwright bilingual flows | US-045 | API endpoints from earlier units; delivered incrementally alongside units |
| Cross | U-10b governance/ops stories | Independent `agy` verification/issue log evidence, migrations/seed/health/readiness/metrics/one-command start/OpenAPI | US-046, US-047, US-049, US-053 | All units; executed continuously and at release |

## 3. Workstreams

### 3.1 Bulk import/export and module extension
Shared framework (U-12) is the only bulk data path for modules: CSV/XLSX templates, streaming validation, dry run, explicit modes, 500-row background threshold, 10,000-row/10 MB limits, idempotency, row/field localized error reports, cancellation/retry, expiring authorized downloads, malware-scan hook, audit. Module contract (U-11) registers identity/version/compatibility, permissions, navigation, configuration definitions, versioned bn-BD/en localization, legal-policy metadata, jobs/events, migrations and entitlement hooks; contract tests prove a module registers without core switch edits.

### 3.2 Bangladesh jurisdiction and labour-law compliance (AMD-01)
Core provides versioned, effective-dated, approval/legal-review-controlled rule sets (Bangladesh Labour Act 2006, Labour Rules 2015 as amended, minimum wage and sector rules framing), statutory calendars/holidays, statutory templates/registers/notices in bn-BD/en, statutory numbering/gap hooks, mandatory-minimum enforcement naming rule/version, audit, HR/Payroll contracts, qualified legal review sign-off requirement and not-legal-advice disclaimer. The Bangladesh hosting/data-residency preference is recorded in design and verified in production readiness. The mandatory Bangladesh labour-law UAT scenario (`US-052` / `FR-LGL-10`) is executed at Release Readiness. No hardcoded labour-law constants; tenant cannot undercut mandatory minimum. Detailed HR/Payroll logic is deferred to a future module.

### 3.3 Bangla/English localization (AMD-02)
Module-owned versioned bn-BD/en resource dictionaries/templates, resolution explicit request/UI locale → user preference → tenant default → English fallback, stable error code + localized message, Bangla Unicode normalization/collation/search/fonts, optional Bangla numerals, BDT/Asia/Dhaka formatting, plural/placeholder validation, missing-key tests/build check, UTF-8 CSV/XLSX and PDF Bangla rendering (mandatory font embedding/text-integrity tests), no hardcoded user-visible strings, locale never changes stored meaning, Playwright bilingual flows.

### 3.4 Database email queue and scheduled dispatcher (AMD-03)
All email persisted to `EmailQueueMessages` inside the UoW; request paths/modules never reference SMTP/provider libraries. Hosted dispatcher default 60 seconds configurable via validated `Communication:EmailQueue:*`, due/priority/scheduled delivery, transactional claim locks/leases across instances, tenant/provider credential isolation, per-tenant limits, idempotency, retry/backoff/jitter/dead-letter, `EmailDeliveryAttempts`, suppressions, audited admin inspect/cancel/retry, retention cleanup, queue depth/oldest/heartbeat/dead-letter metrics/alerts and health/readiness. Dev/test capture transport; architecture test enforces provider SDK/SMTP confinement.

### 3.5 Tenant-safe in-memory caching (AMD-04)
`ICacheService` cache-aside over `IMemoryCache` with tenant-scoped versioned keys (`tenant:{tenantId}:{feature}:{key}:v{version}`) and platform namespace, canonical `Platform:Cache:*` plus jurisdiction/localization keys, explicit per-feature TTL/toggles, invalidation on tenant/config/role/permission/security-stamp/translation/template/org/entitlement changes, single-flight, bounded size, failure fallback, metrics, never cache secrets/tokens/transactional state, direct `IMemoryCache` confined to caching implementation, multi-instance coherence via version stamps/outbox invalidation or optional distributed adapter with documented staleness bound.

### 3.6 Independent `agy` verification (AMD-05)
Mandatory after every BMAD batch before its gate. Evidence under `aidlc-docs/reviews/agy/{yyyyMMdd-HHmm}-{batch}.md` with command, full prompt and raw output; every finding logged as `AGY-xxx` in `aidlc-docs/reviews/agy/issue-log.md` with disposition, owner, fix reference, re-verified date and status. Valid Blocking/Major fixed by owning specialist and re-verified; Minor fixed or PO-accepted with rationale; false positives cited; waivers documented in audit/state. No gate approved with unresolved valid finding; pre-release sweep before Build/Test and Release Readiness gates.

## 4. Quality Gates and Test Strategy

| Gate/Area | Criteria / test strategy |
|---|---|
| Per BMAD batch | `bmad-review` then `agy` verification; issue log closed or documented waiver; evidence linked in state/audit |
| Application Design gate | All required design docs/ADRs/diagrams present with text fallbacks; ERD migration parity checklist; focused AMD designs; no application code |
| Units gate | Unit plan and trace closure; every story belongs to one unit; exit criteria/dependencies approved |
| Unit tests | xUnit pure unit tests named `Method_WhenCondition_ExpectOutcome` with fakes/time abstraction; no database/network/file system/SMTP/real clock; every business rule and acceptance edge case covered |
| Architecture tests | Dependency direction (Domain/Application independent of Infrastructure; no DbContext leakage); repository per aggregate + Unit of Work; module isolation; no SMTP/provider SDK outside email adapter; direct `IMemoryCache` confined; no hardcoded user-visible strings where feasible |
| API/integration | WebApplicationFactory tests against real SQL Server 2022 (Docker Compose), never EF InMemory; migrations/seed, RLS, tenant isolation 404, 401/403/409/422/423/429, idempotency, localization, queue dispatcher/enqueue/locks/retry/dead-letter/provider isolation/admin ops, cache DB-call avoidance/invalidation/cross-tenant, legal-rule effective dating/minimum refusal, bulk import/export, export authorization |
| UI | Angular unit tests + Playwright E2E key admin/tenant flows in Bangla and English, language preference persistence, queue/config/legal/bulk screens, route guards |
| Security/performance | Secret scanning/no secret in history; headers/CORS/rate limits/MFA/lockout; coverage floors API/domain ≥80%, console ≥65%; zero compiler warnings/lint; queue/cache/API metrics; backup/restore/DR runbook and baseline performance notes |
| Release | `make install`, `make run`, `make test`, `make lint`; OpenAPI at `docs/api/openapi.yaml`; pre-release `agy` sweep; Bangladesh labour-law UAT scenario and data-residency verification recorded; release checklist; `--no-ff` merge + tag `v1.0.0` |

## 5. Risks and Mitigations

| Risk | Mitigation |
|---|---|
| Scope breadth (54 stories, full platform) | Deliver in dependency order; keep working vertical slices; honestly document deferred out-of-scope (payment gateway, detailed HR/Payroll execution) |
| Cross-tenant leakage via queries/cache/jobs/exports/email credentials | Defense in depth: server context, EF filters, SQL Server RLS, tenant-scoped keys, provider isolation, dedicated tests |
| Email duplicate sends/stalls or inline SMTP | Queue-only architecture, locks/leases, idempotency, architecture test, dispatcher metrics/alerts, integration tests |
| Cache staleness/multi-instance coherence | Versioned keys, explicit invalidation, short TTL for security, failure fallback, version-check/coherence tests |
| Bangla PDF/export/UI rendering issues | Unicode `nvarchar`, UTF-8 round-trip tests, font-embedding PDF contract test, Playwright bilingual flows |
| Legal content inaccuracy or unreviewed publication | Rule packs as data, Draft/PendingLegalReview seed, legal review sign-off requirement, disclaimer, synthetic tests for approval transitions; qualified legal review required before production |
| `agy` findings recurring/closure mismatch | Fix blockers/majors with owning specialist; keep issue log/summary/evidence consistent; final closure run before gate |
| Technology/tooling availability | .NET 10 SDK/runtime installed, Node/npm, Docker SQL Server 2022, agy verified; Makefile one-command targets |

## 6. Open Decisions and Owners

D-01..D-31 are recorded in `aidlc-docs/inception/requirements/decisions.md` and SRS §7; D-27..D-31 are locked by AMD-01..AMD-05. No unresolved blocking decision remains. Details deliberately left to design/construction: exact table structure/column order in ERD (Winston), final table names, OpenAPI route naming details, Angular component styling, seed synthetic rule parameter values (must remain Draft/PendingLegalReview). Owners are Winston (design/ERD/security/API/ADRs), Sofia (stories/units/trace), Mary/John (requirements clarifications), Delivery Lead/PO (gate approvals/waivers).

## 7. Workflow Visualization

```mermaid
flowchart TD
    P0["Phase 0: Pre-flight + scaffold"] --> P1["Phase 1: Release branch hygiene"]
    P1 --> RA["Requirements Analysis: BRD/PRD/SRS + agy verify"]
    RA --> UG1["Requirements gate"]
    UG1 --> ST["User Stories: personas/epics/54 stories/QA/trace + agy verify"]
    ST --> UG2["Story gate"]
    UG2 --> WP["Workflow Planning: execution-plan.md + agy verify"]
    WP --> UG3["Workflow Planning gate"]
    UG3 --> DS["Application Design: architecture/ERD/designs/ADRs/security + agy verify"]
    DS --> UG4["Application Design gate"]
    UG4 --> UN["Units Generation: unit-plan/ticket tree + agy verify"]
    UN --> UG5["Units gate"]
    UG5 --> CON["Construction per unit: design -> code-gen plan -> build -> tests -> code review"]
    CON --> BT["Build and Test: unit/architecture/API/UI/security/perf + pre-release agy sweep"]
    BT --> UG6["Build and Test gate"]
    UG6 --> PR["Production Readiness: runbooks/UAT/backup/monitoring + pre-release sweep"]
    PR --> UG7["Release Readiness gate"]
    UG7 --> REL["Release: merge --no-ff to main, tag v1.0.0, push, smoke checks"]
    REL --> HO["Handover + retrospective"]
```

**Text fallback**: Phase 0 pre-flight and scaffold → Phase 1 release branch hygiene → Requirements Analysis (BRD/PRD/SRS + agy verification) → Requirements gate → User Stories (personas/epics/54 stories/QA/trace + agy verification) → Story gate → Workflow Planning (this plan + agy verification) → Workflow Planning gate → Application Design (architecture/ERD/focused designs/ADRs/security + agy verification) → Application Design gate → Units Generation (unit plan/ticket tree + agy verification) → Units gate → Construction per unit (functional/NFR/infrastructure designs → code-generation plan → implementation/tests → code review) → Build and Test (all suites, coverage/lint, pre-release agy sweep) → Build and Test gate → Production Readiness (runbooks/UAT/backup/monitoring/pre-release sweep) → Release Readiness gate → Release (merge --no-ff, tag v1.0.0, push, smoke checks) → Handover/retrospective.

## 8. Success Criteria

- All AI-DLC stages have recorded approvals, current state/audit, and `agy` evidence with issue log closed or documented waivers.
- Complete design baseline (architecture, UML with text fallbacks, ERD migration parity, engineering standards, module contract, bulk design, four focused AMD designs, ADRs, API design, security review) and unit plan approved before any application code.
- Working SQL Server 2022-backed API + Angular console + Playwright E2E with all 54 stories' business rules and acceptance criteria mapped to named passing tests, coverage floors met, zero warnings/lint, architecture tests enforcing SOLID/repository/UoW/module/no-SMTP/cache confinement.
- Demonstrated AMD-01..AMD-05 behaviors by tests/evidence: legal-rule effective dating/mandatory-minimum refusal/statutory templates; bn-BD/en localization/PDF/export integrity; DB email queue + 60s configurable dispatcher/no direct SMTP; tenant-safe caching hit/no-DB/invalidation/isolation; independent `agy` verification closure and gate rule.
- Release cleanly merged to `main`, tagged `v1.0.0`, pushed, with post-release smoke checks, README/Makefile/OpenAPI/runbooks complete and no secrets in history.

BMAD agent: John (plan co-authored with delivery lead; workflow planning under AI-DLC)
