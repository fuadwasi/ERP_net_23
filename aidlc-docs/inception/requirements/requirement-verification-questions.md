# Requirement Verification Questions

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Date**: 2026-12-15
**Instructions**: Every question is answered with the letter choice selected by the Product Owner (standing instruction to execute the full pipeline, accept locked defaults and answer questions consistently with the binding amendments AMD-01 to AMD-05). No answer is blank.

## Question 1: MVP boundary and PRD scope
What delivery boundary should the PRD and first construction wave use?

A) Single minimal module (tenant CRUD only)

B) Whole Core Platform program with first delivery wave I-1 Tenant & Identity plus I-2 Organization & Authorization, foundations delivered early (Recommended)

C) Future HR/Payroll module as MVP

X) Other (please describe after [Answer]: tag below)

[Answer]: B - Whole Core Platform program, first wave I-1/I-2, foundations (caching, localization/legal framework, module contract, bulk import/export) delivered early, per D-01 and work plan.

## Question 2: Tenant isolation model
Which tenant isolation model should be implemented?

A) Shared database with TenantId, server-resolved tenant context, EF filters, SQL Server RLS and tenant-scoped cache/queue (Recommended)

B) Database per tenant only

C) Schema per tenant only

X) Other

[Answer]: A - Shared SQL Server database with defense-in-depth TenantId filtering, RLS, server-side membership validation and tenant-scoped keys/cache/queues (D-02).

## Question 3: Identity model and authentication
How should identity, membership and authentication be delivered?

A) Central User identity separate from TenantMembership, email/employee-ID login, PBKDF2 hashing, JWT + refresh sessions, MFA-ready, lockout, hashed invitation tokens (Recommended)

B) Per-tenant separate user tables with no central identity

C) External identity provider only

X) Other

[Answer]: A - Central identity with tenant memberships, secure hashing, short-lived access tokens/refresh sessions, MFA-ready flow, lockout and hashed invitations (D-03).

## Question 4: User versus employee
Should User and Employee be the same entity?

A) No - central User identity is separate from Employee/employment records; future HR owns detailed employment data (Recommended)

B) Yes - one combined table

C) Employees only, no external users

X) Other

[Answer]: A - Separate identity and employment boundaries; Core supplies stable IDs, assignments and integration events (D-04).

## Question 5: Effective dating
How should organizational, configuration and legal changes preserve history?

A) Effective-dated versioned records; never overwrite history; as-of resolution (Recommended)

B) Overwrite current values only

C) Snapshot whole database monthly

X) Other

[Answer]: A - Effective-dated, additive versions with historical resolution (D-05).

## Question 6: Authorization model
What authorization model should be enforced?

A) RBAC + resource/action permissions + 9 data scopes + ABAC + approval limits/SoD/no self-approval, server-side on every protected path (Recommended)

B) Roles only

C) UI-only menu hiding

X) Other

[Answer]: A - Full layered server-side authorization with approval authority and segregation of duties (D-06).

## Question 7: Configuration and secrets
How should scoped configuration and secrets be handled?

A) Platform → Tenant → Branch → Module → User versioned resolution with mandatory minimums, and secret references backed by a secret store/vault (Recommended)

B) Flat tenant settings and SMTP passwords in readable columns

C) Environment variables only with no tenant overrides

X) Other

[Answer]: A - Scoped versioned configuration with non-overridable platform/compliance minimums and secret references only (D-07, D-08).

## Question 8: Workflow and approvals
What workflow scope should the Core Platform own?

A) Reusable versioned workflow definitions/instances with approvals, limits, delegation, escalation and audit; modules own business data (Recommended)

B) Hardcoded approval in each module

C) No workflow in Core

X) Other

[Answer]: A - Reusable workflow engine with module contract boundary (D-09).

## Question 9: Email delivery rule
How should all outbound email be delivered?

A) Persist every email to database queue table; hosted scheduled dispatcher default 60 seconds configurable via Communication:EmailQueue:*; provider adapter only; no direct SMTP in requests/modules (Recommended, binding AMD-03)

B) Send inline from request paths

C) External queue service only

X) Other

[Answer]: A - Database-queued email with configurable default 60s scheduled dispatcher, locks/leases, retries/backoff/dead-letter, attempts/suppressions and audited admin operations (D-10/D-29, AMD-03).

## Question 10: Subscription and billing scope
Should billing/payment processing be built in this delivery?

A) Build plan/subscription metadata and entitlements; integrate payment collection later (Recommended)

B) Build full payment gateway integration now

C) No subscription concept

X) Other

[Answer]: A - Plans/entitlements in scope; external payment integration deferred (D-11).

## Question 11: API and integration baseline
What API baseline should be delivered?

A) REST /api/v1, OpenAPI at docs/api/openapi.yaml, JWT users + API client credentials/keys, stable error codes with localized messages, correlation IDs, idempotency keys, paging, rate limits, webhooks (Recommended)

B) GraphQL only

C) No versioned contract

X) Other

[Answer]: A - REST /api/v1 with OpenAPI and standard error/idempotency/paging conventions (D-12).

## Question 12: Localization, search and Bangladesh rules
What language and regional capability is mandatory?

A) Bangla bn-BD and English en first-class across UI, errors, notifications, email templates, PDFs, reports and exports; fallback chain; module-owned versioned resources/templates; Bangla Unicode/search/fonts; locale never changes stored meaning (Recommended, binding AMD-02)

B) English only with Bangla optional labels

C) Browser auto-translate only

X) Other

[Answer]: A - Full Bangla/English first-class localization with fallback chain, missing-key checks and Bangla rendering/search support (D-13/D-28, AMD-02).

## Question 13: Bangladesh jurisdiction and labour-law framework
What Bangladesh legal framework must the Core Platform provide?

A) Versioned, effective-dated, approval/legal-review-controlled legal rule sets covering Bangladesh Labour Act 2006, Labour Rules 2015 as amended, minimum wage and sector rules; statutory calendars/holidays/templates/registers/notices in Bangla/English; statutory numbering/gap hooks; tenant cannot undercut mandatory legal minimum; HR/Payroll consumes contracts; qualified legal review sign-off required (Recommended, binding AMD-01)

B) Hardcoded labour-law constants in core entities

C) No jurisdiction/legal framework in Core

X) Other

[Answer]: A - Full legal-rule framework and contracts as data, with approval workflow, effective-date resolution, minimum enforcement and legal sign-off (D-13/D-27, AMD-01).

## Question 14: In-memory caching
How should caching reduce unnecessary database calls?

A) ICacheService/cache-aside abstraction over IMemoryCache; tenant-scoped versioned keys; explicit TTL; invalidation on writes/publications; single-flight; bounded size; metrics/toggles; no secrets; multi-instance coherence design (Recommended, binding AMD-04)

B) No caching

C) Direct IMemoryCache everywhere with global keys

X) Other

[Answer]: A - Tenant-safe in-memory caching abstraction with invalidation, metrics, tests and coherence design (D-30, AMD-04).

## Question 15: Persistence and engineering standards
Which engineering approach is mandatory?

A) Modular monolith; SOLID; repository per aggregate root + Unit of Work; EF Core in Infrastructure only; module manifest/contract; shared bulk import/export; mandatory pure unit tests for every rule; architecture tests; coverage floors; zero warnings/lint (Recommended)

B) ActiveRecord with DbContext in controllers

C) Microservices per module

X) Other

[Answer]: A - Modular monolith with repository/UoW, module contract, shared bulk import/export and strict architecture/testing rules (D-21 to D-24).

## Question 16: Independent document verification
How should BMAD documents be verified before gates?

A) antigravity-cli (agy) print-mode verification after each batch; save command/prompt/output under aidlc-docs/reviews/agy/; log AGY-xxx findings; valid findings fixed by owning specialist and re-verified; standardized gate rule; no gate with unresolved valid finding unless documented PO waiver (Recommended, binding AMD-05)

B) Self-review only

C) Skip verification for minor docs

X) Other

[Answer]: A - Mandatory agy verification per batch with evidence and issue log (D-31, AMD-05).

## Question 17: Security Baseline extension
Should security extension rules be enforced for this project?

A) Yes - enforce all SECURITY rules as blocking constraints (Recommended for production-grade applications)

B) No - skip all SECURITY rules

X) Other (please describe after [Answer]: tag below)

[Answer]: A - Security Baseline enabled as blocking design constraints for this production-grade multi-tenant ERP (recorded in aidlc-state.md).

## Question 18: Resiliency Baseline extension
Should the resiliency baseline be applied to this project?

A) Yes - apply the resiliency baseline as directional best practices and design-time guidance (Recommended for business-critical workloads)

B) No - skip the resiliency baseline

X) Other (please describe after [Answer]: tag below)

[Answer]: A - Resiliency Baseline enabled for production readiness (backups/DR, queue retries, cache failure behavior, observability) (recorded in aidlc-state.md).

## Question 19: Property-Based Testing extension
Should property-based testing (PBT) rules be enforced for this project?

A) Yes - enforce all PBT rules as blocking constraints

B) Partial - enforce PBT rules only for pure functions and serialization round-trips

C) No - skip all PBT rules (suitable for example-based assessed delivery with named tests)

X) Other (please describe after [Answer]: tag below)

[Answer]: C - Property-Based Testing deferred; named xUnit example-based tests cover every business rule, edge case and acceptance criterion per assessment (recorded in aidlc-state.md).

## Question 20: Repository visibility and release
What release and repository practice should be followed?

A) Keep repository public until assessment results are released; typed commits; no AI co-author; no secrets in history; release tag v1.0.0 approved at final release gate (Recommended)

B) Make repository private now

C) Squash/rewrite history at release

X) Other

[Answer]: A - Public repository until results, typed commits, no secrets/AI co-author, final --no-ff merge and v1.0.0 tag at release gate (D-20).


## Question 21: Resiliency DR strategy (RESILIENCY-02)
Which disaster recovery strategy should apply to the ERP Core Platform production deployment?

A) Backup & Restore - regular SQL Server full/differential/log backups with documented restore runbook, lowest cost, RPO/RTO dependent on backup schedule

B) Pilot Light - minimal standby infrastructure, data replicated, application scaled up on disaster

C) Warm Standby - scaled-down but fully functional standby deployment receiving replicated data, scale up on disaster (Recommended: aligns with 99.9% availability, RPO ≤1h, RTO ≤4h targets and single-region Bangladesh hosting preference)

D) Multi-site Active/Active - full active/active across regions, highest cost/complexity

X) Other (please describe after [Answer]: tag below)

[Answer]: C - Warm Standby is the primary DR strategy target with tested SQL Server backup/restore (full, differential, log) runbook and documented RPO ≤1h / RTO ≤4h validation; the assessment build verifies backup/restore instructions against SQL Server 2022.

## Question 22: Resiliency change management (RESILIENCY-03)
How should production changes, migrations, rollouts and rollback be managed?

A) Versioned EF Core migrations, CI/CD quality gates (build, unit, architecture, API/integration, localization missing-key, coverage, lint, secret scan, migration check), documented rollout/rollback plan and change approval log; no direct production edits (Recommended)

B) Manual ad-hoc deployment directly to production

C) Feature flags only with no migration discipline

X) Other (please describe after [Answer]: tag below)

[Answer]: A - Versioned migrations and pipeline gates with documented rollout/rollback procedures, release checklist, and audited change approval; make install, make run, make test, make lint form the reproducible change gate.


BMAD agent: John (question file maintained by Product Manager from AI-DLC and BMAD sources)
