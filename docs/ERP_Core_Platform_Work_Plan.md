# ERP Core Platform & Foundation - End-to-End Delivery Work Plan

**BMAD + AWS AI-DLC work plan from document generation to production release**

| Field | Value |
|---|---|
| Date | 2026-12-15 |
| Repository | `ERP_net_23` |
| Primary input | `docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md` |
| Binding amendments | `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 to AMD-05 / D-27 to D-31) |
| Companion runbook | `docs/ERP_Core_Platform_Full_Execution_Pipeline.md` |
| Current repository state | Greenfield: requirements, amendments, work plan, execution pipeline, `AGENTS.md`, `.gitignore`, `.agents/rules/` and `.agents/skills/` exist; no `_bmad/`, no `.aidlc/`, no application code |
| BMAD modules available | `core-tools`, `method` (24 installed skills, 36 templates) |
| AI-DLC rules | AWS AI-DLC core workflow, version 1.0.0, imported unedited under `.aidlc/aidlc-rules/` |
| Independent verifier | antigravity-cli (`agy`), print mode, used after each BMAD document batch and before its gate |
| Status | Updated for Bangladesh labour-law, multilingual, queued-email, caching and `agy` verification amendments on 2026-12-15 |

This plan defines how the ERP Core Platform is taken from the knowledge document to a production release using BMAD specialists for authoring and the AWS AI-DLC workflow for stages, approvals, state and audit. The knowledge document remains the capability reference; this plan defines the delivery process and the gates.

---

## 1. Purpose and outcome

The ERP Core Platform supplies shared capabilities to every business module: tenants, identity and memberships, organization structure, authorization, configuration, communication, workflow, audit, documents, numbering, background jobs, API management, localization, entitlements, search, monitoring and data governance.

The delivery outcome is:

1. A complete, reviewed business and technical document set: BRD, PRD, SRS, personas, epics, user stories with Given/When/Then acceptance criteria, QA checkpoints, architecture with UML diagrams, ERD schema diagram, engineering standards, ADRs and API contract.
2. A traceable ticket tree with every requirement, epic, story, acceptance criterion and test linked.
3. Working software delivered unit by unit and story by story with SOLID design, repository pattern, mandatory unit tests, automated API/UI tests, coverage and lint evidence.
4. A modular platform that future business modules can extend through stable module contracts, permissions, configuration, navigation, events and migrations without changing core internals.
5. Shared bulk import/export functionality for tenant-scoped data with background processing, validation, dry run, error reporting, audit and permission enforcement.
6. A production-ready release with migrations, seeded data, configuration, secrets management, monitoring, backup and recovery, runbooks, UAT sign-off and a tagged release.
7. A Bangladesh-focused platform whose jurisdiction, calendar, statutory document and policy mechanics support Bangladesh labour-law compliance through versioned, effective-dated, legally reviewed rule packs; full Bangla and English multilingual support; database-queued email sent by a scheduled dispatcher every 1 minute by default and configurable; in-memory caching for safe, tenant-scoped avoidance of redundant database calls; and independent `agy` verification of every BMAD document batch with all valid findings resolved before gate approval.

---

## 2. Inputs and authority

| Input | Path / source | Role |
|---|---|---|
| Platform knowledge and requirements | `docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md` | Capability reference and starting requirements |
| Requirement amendments (2026-12-15) | `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` | Binding additions: Bangladesh labour-law compliance, multilingual support, queued email table with configurable 1-minute scheduled dispatcher, in-memory caching, and `agy` verification |
| AWS AI-DLC workflow | `.aidlc/aidlc-rules/aws-aidlc-rules/core-workflow.md` plus `aws-aidlc-rule-details/` | Mandatory stages, gates, state and audit |
| BMAD method | `_bmad/` installed in this repository; skills `core-tools` and `method` | Authoring roles, templates, ticket tree, review and build skills |
| Approved decisions and ADRs | `aidlc-docs/inception/application-design/adr/` | Resolves open points; overrides assumptions in this plan |
| This work plan | `docs/ERP_Core_Platform_Work_Plan.md` | Delivery process, phases, gates and checklists |

When documents disagree, the approved decision record wins over this plan, the requirement amendments (`AMD-01` to `AMD-05`, 2026-12-15) win over an unapproved assumption or older wording, and the knowledge document wins over an unapproved assumption. No BMAD artifact may contradict AMD-01 to AMD-05; they must state the requirements and trace them by ID.

The knowledge document is 57 KB and over the 50 KB BMAD sharding threshold. Run `bmad-shard-pro` on it before loading it into specialist chats so agents can navigate sections without losing context.

---

## 3. Delivery principles

1. **Plan before code.** No application code, migrations or solution skeleton before the Application Design and Units Generation gates are approved.
2. **BMAD authors, AI-DLC governs.** BMAD specialists produce the business and technical artifacts; AI-DLC stages, question files, approvals, state and audit remain the official process.
3. **One specialist per fresh chat.** Mary, John, Sally, Winston and Sofia do not run inline in each other's chats.
4. **Every decision is recorded.** The knowledge document leaves major choices open; each is written with choice, reason, consequences and approver.
5. **Tenant isolation and security are designed first.** They are not deferred to hardening.
6. **Traceability is continuous.** Every business requirement links to product requirement, software requirement, epic, story, acceptance criterion, test and release evidence.
7. **No blank answers.** Every `[Answer]:` line in every AI-DLC question file is completed and reviewed.
8. **Greenfield workspace at AI-DLC start.** The repo stays free of application code until the design and unit gates pass.
9. **Production readiness starts in design.** Environments, secrets, migrations, backups, monitoring and runbooks are designed, not bolted on at the end.
10. **State and audit are append-only and current.** `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` are updated at every stage and gate.
11. **SOLID by default.** Every module, use case, interface and infrastructure adapter is designed against SOLID principles and reviewed against them.
12. **Repository pattern with Unit of Work.** Domain and application code depend on repository abstractions; EF Core implementations live in Infrastructure; business logic is not placed in repositories or controllers.
13. **Modular for the future.** The platform is a modular monolith with explicit module contracts, isolated module data and extension points so new ERP modules can be added without editing core internals.
14. **Unit tests are mandatory.** No story or unit is complete without unit tests for its business rules, plus the API, integration and UI tests required by its acceptance criteria.
15. **Bulk import and export are shared platform capabilities.** They are designed once, permission-aware, tenant-scoped, auditable, background-safe and reusable by every module.
16. **Bangladesh jurisdiction and labour law are first-class.** The platform defaults to country `BD`, `BDT`, `Asia/Dhaka` and Bangla/English, and provides versioned, effective-dated, legally reviewed legal rule packs, statutory calendars/documents, templates and policy-evaluation contracts so workforce/HR/Payroll modules follow the labour laws of Bangladesh without hardcoded rules or later rewrites. No tenant config may undercut a mandatory Bangladesh legal minimum.
17. **Multilingual by default.** Bangla (`bn-BD`) and English (`en`) are first-class across UI, validation/errors, notifications, email templates, documents/PDFs, reports and exports; additional languages are addable through module localization resources. No user-visible string is hardcoded, and locale never changes stored legal/financial meaning.
18. **Email is queued, never sent inline.** Every email is persisted to a database queue table with tenant context; a scheduled dispatcher runs every 1 minute by default (configurable) and sends through the provider adapter. Requests and modules never open SMTP connections.
19. **Caching is explicit, tenant-safe and never hides staleness.** A cache abstraction backed by `IMemoryCache` serves read-heavy low-churn reference data with tenant-scoped keys, TTL, invalidation, metrics and tests; no secrets are cached and no cross-tenant leakage is possible, with a multi-instance coherence plan.
20. **Independent document verification is a gate prerequisite.** After BMAD generates a document batch, run antigravity-cli (`agy`) in print mode against the source requirements and amendments and log findings as `AGY-xxx`. No gate is approved with any unresolved valid finding: valid Blocking/Major findings are fixed by the owning BMAD agent and re-verified; valid Minor findings are fixed or explicitly accepted by the product owner with rationale; false positives require cited evidence; any unresolved valid finding needs a documented, evidence-backed product-owner waiver in the audit/decision log. `agy` adds verification; it does not replace `bmad-review`, AI-DLC gates or legal review.

---

## 4. Operating model: BMAD and AWS AI-DLC together

### 4.1 Stage ownership

| AI-DLC stage | BMAD specialist or skill | Primary artifacts | Gate |
|---|---|---|---|
| Workspace Detection | `bmad-project-context` for repo context | `aidlc-docs/aidlc-state.md`, `AGENTS.md` | Informational; no approval required |
| Requirements Analysis | `bmad-agent-analyst` (Mary), `bmad-agent-pm` (John) | BRD, PRD, SRS, decision register | Explicit approval after all questions answered |
| User Stories | `bmad-agent-ux-designer` (Sally) for personas, `bmad-agent-po` (Sofia) for epics and stories | Personas, epics, user stories, acceptance criteria, QA checkpoints | Story plan approved, then generated stories approved |
| Workflow Planning | AI-DLC plus `bmad-review` for plan review | `aidlc-docs/inception/plans/execution-plan.md` | Explicit approval |
| Application Design | `bmad-agent-architect` (Winston), `bmad-review` for design review | Architecture, UML diagrams, ERD, ADRs, API design, security review | Explicit design gate approval |
| Units Generation | `bmad-agent-po` (Sofia), AI-DLC unit plan | `unit-plan.md`, unit maps, ticket tree | Explicit unit gate approval |
| Construction per unit | `bmad-agent-architect` for design summaries, `bmad-build` (Amelia's delivery skill) for stories | Functional design, NFR design, infrastructure design, code, tests | Per-unit completion approval |
| Build and Test | `bmad-build`, `bmad-code-review`, `bmad-qa-generate-e2e-tests` where useful | Test suites, coverage, lint, build instructions, test report | Explicit Build and Test approval |
| Operations and production release | `bmad-agent-architect` with `production-readiness`, `bmad-retrospective` | Runbooks, readiness checklist, release evidence, retrospective | Release readiness and go-live approval |
| Cross-cutting | `bmad-shard-pro`, `bmad-review`, `bmad-party-mode`, `bmad-deep-recon`, `bmad-advanced-elicitation` | TOC/sharding, review findings, decision debates, research evidence, critique revisions | Used where the artifact warrants |
| Document verification (all BMAD batches) | antigravity-cli (`agy`) print mode, with owning BMAD specialist for fixes | `aidlc-docs/reviews/agy/` raw outputs, `issue-log.md`, re-verification evidence | Required before gate approval; valid findings resolved |

### 4.2 BMAD role rules

- **Mary - Business Analyst:** writes the BRD, business context, stakeholders, objectives, scope, business rules, risks and open questions.
- **John - Product Manager:** writes the PRD and SRS, using the `prd-program` template for the whole platform or `prd` for a single MVP initiative, and the `srs` template for software requirements.
- **Sally - UX Designer:** writes personas and admin UX/design guidance only where platform or tenant administration screens are in scope.
- **Winston - Architect:** writes architecture, UML, ERD, API design, ADRs, security review, migration plan and production-readiness documents.
- **Sofia - Product Owner:** slices the program into initiatives, epics, stories, acceptance criteria, QA checkpoints and the ticket tree; maintains traceability and the board.
- **Amelia / `bmad-build`:** implements one story per fresh chat, applies SOLID and repository/Unit of Work rules, writes mandatory unit tests with every story, and reviews evidence with `bmad-code-review` and `bmad-retrospective`.

### 4.3 AI-DLC gate discipline

- Answer every AI-DLC question in the dedicated question file using the required `[Answer]:` format.
- Record every stage approval with the approver, date and evidence in `aidlc-docs/audit.md` and `aidlc-docs/aidlc-state.md`.
- Never mark a stage complete because work was done; mark it complete only after its gate is explicitly approved.
- Keep `.aidlc/aidlc-rules/` unedited.
- Log every user input and approval, including the raw input, in the append-only audit log.
- Use the AI-DLC per-unit two-option completion pattern during Construction: Request Changes or Continue to Next Stage.

### 4.4 Independent verification with antigravity-cli (`agy`)

BMAD authoring is followed by independent verification. `agy` is on `PATH` (local install typically `$env:LOCALAPPDATA\agy\bin\agy.exe`; resolve with `Get-Command agy`) and runs non-interactively in print mode (`agy -p "<prompt>" --print-timeout 15m --output-format text`). It verifies documents; it does not author them or replace `bmad-review`, AI-DLC gates, legal review or human approval.

**Trigger:** after each BMAD document batch is produced and before its gate approval:

| Batch | Documents verified | Gate blocked until |
|---|---|---|
| Requirements | `brd.md`, `prd.md`, `srs.md`, `requirement-verification-questions.md`, `decisions.md` | Findings triaged; valid findings resolved/re-verified per gate rule |
| Stories | `personas.md`, `epics.md`, `user-stories.md`, `qa-checkpoints.md`, story plan, trace matrix | Same |
| Workflow Planning | `execution-plan.md` | Same |
| Design | `architecture.md`, `erd.md`, engineering standards, module contract, bulk design, `communication-email-queue-design.md`, `localization-design.md`, `caching-design.md`, `bangladesh-labor-law-design.md`, ADRs, API design, security review | Same |
| Units | `unit-plan.md`, ticket tree/trace closure | Same |
| Pre-release (mandatory before Build and Test / Release Readiness gates) | Production readiness, runbooks, build/test evidence, release checklist and complete inception document set | Same; rerun if documents changed after an earlier batch verification |

**Procedure:**

1. Record `agy` availability/version and the command used. If `agy` cannot run, stop and report the gate as blocked; do not silently skip verification.
2. Run `agy` from the repository root in read-only intent (do not let it modify official artifacts). The prompt lists the documents and source requirements (`ERP_Core_Platform_Foundation_Knowledge.md`, `ERP_Core_Platform_Requirement_Amendments.md`, this plan and the execution pipeline) and asks for: completeness, template placeholders, IDs/owners/verification, traceability, contradictions, missing decisions, mandatory requirements from AMD-01 to AMD-05, SOLID/repository/Unit of Work/module contract/bulk import-export/unit tests, Mermaid/ERD quality, security/privacy and missing test checkpoints. Require a findings table with `AGY-xxx` ID, severity (Blocking/Major/Minor), file/section, issue, evidence and fix, plus PASS/FAIL verdict and checks not possible.
3. Save the command, prompt and raw output under `aidlc-docs/reviews/agy/{yyyyMMdd-HHmm}-{batch}.md` (write a header with the command/prompt before appending `agy` output). Commit verification evidence with the documents.
4. Maintain `aidlc-docs/reviews/agy/issue-log.md` with Finding ID, source file, severity, document/section, issue, disposition (valid/false positive/out of scope with reason), owner BMAD specialist, fix reference, re-verified date and status. Every valid Blocking or Major finding is fixed by the owning BMAD specialist in a fresh chat, then re-verified with `agy` (targeted or full rerun) and marked Resolved. Valid Minor findings are fixed or explicitly accepted by the product owner with rationale in the log; false positives require cited evidence.
5. Standardized gate rule: no gate is approved with any unresolved valid finding. Valid Blocking/Major findings must be fixed and re-verified; valid Minor findings must be fixed or explicitly accepted by the product owner with rationale in the issue log; false positives require cited evidence; any unresolved valid finding requires a documented, evidence-backed product-owner waiver in the AI-DLC audit/decision log. Reference the verification file, issue log and re-verification evidence in `aidlc-docs/audit.md` and `aidlc-docs/aidlc-state.md`.
6. Keep `agy` logs/secrets out of prompts; do not paste real credentials, tokens or sensitive customer data.

Example command (adjust the document list per batch):

```powershell
$prompt = @'
You are an independent document verifier for ERP_net_23. Do not modify files.
Verify the listed BMAD documents against:
- docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md
- docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md
- docs/ERP_Core_Platform_Work_Plan.md
- docs/ERP_Core_Platform_Full_Execution_Pipeline.md
Check completeness, traceability, contradictions, angle-bracket placeholders, and AMD-01 to AMD-05: Bangladesh labour-law compliance via versioned effective-dated legal rule sets and Bangla/English statutory documents; Bangla and English localization; all email queued to a table and sent by a scheduled dispatcher every 1 minute by default and configurable with no direct SMTP; tenant-safe in-memory caching; SOLID, repository per aggregate + Unit of Work, module contract, bulk import/export and mandatory unit tests; AMD-05 process checks (working agy verification command/prompt/output evidence and AGY-xxx issue log per batch, owning-specialist fixes, re-verification and standardized gate rule). Return findings (AGY-xxx, severity, file/section, issue, evidence, fix), PASS/FAIL verdict and any checks not possible.
Documents: <paths>
'@
$batch = "requirements"
$out = "aidlc-docs/reviews/agy/$(Get-Date -Format yyyyMMdd-HHmm)-$batch.md"
New-Item -ItemType Directory -Force -Path (Split-Path $out) | Out-Null
$agyArgs = @("-p", $prompt, "--print-timeout", "15m", "--output-format", "text")
$header = @"
# agy verification

## Command
agy -p "<verification prompt below>" --print-timeout 15m --output-format text

## Prompt
$prompt

## Output
"@
Set-Content -Path $out -Value $header -Encoding UTF8
$result = & agy @agyArgs 2>&1
Add-Content -Path $out -Value ($result | Out-String) -Encoding UTF8
$result
```

---

## 5. Proposed platform baseline

The knowledge document does not mandate a technology stack. The following baseline is a proposal to be confirmed in the SRS and ADRs during the Requirements and Application Design gates. It follows the document's recommendation of a modular monolith where practical and clear module/service boundaries.

| Area | Proposed baseline | Notes / decision |
|---|---|---|
| Architecture | Modular monolith with explicit Core Platform modules and business modules; SOLID at module, use-case, interface and adapter level; service contracts between modules | Confirmed in ADR; do not introduce microservices without a measured need |
| Engineering principles | SOLID across every layer; small focused interfaces; dependency inversion toward domain and application abstractions; architecture tests enforce module boundaries and dependency direction | Recorded in engineering standards and checked in code review |
| Persistence | Repository pattern per aggregate root with Unit of Work; EF Core implementations in Infrastructure; query projections/specifications for reads; no business logic in repositories and no DbContext leakage into API or domain | Aggregate boundaries and repository interfaces confirmed in ADR |
| Module system | Modular monolith with a module manifest and contract: module identity, permissions, navigation, configuration definitions, versioned localization resources (Bangla/English required), legal-policy extension metadata where relevant, background jobs, events, migrations and entitlement hooks; no direct access to another module's internals | Future ERP modules plug in without editing core internals |
| Bulk import/export | Shared CSV/XLSX import/export framework: downloadable templates, streaming parsing, validation, dry-run preview, chunked background jobs, progress, error report, idempotency, tenant and permission scoping, audit and secure export download | Shared capability used by users, employees, organisations, configuration and later ERP modules |
| Backend | ASP.NET Core on a supported .NET LTS version, EF Core | Confirm exact .NET version in SRS and ADR |
| Database | SQL Server 2022 with versioned EF Core migrations | Tenant isolation model (shared with TenantId and RLS, database per tenant, or hybrid) is an open decision |
| Web console | Angular standalone components | Platform administration, tenant administration and business module shells |
| API contract | REST with OpenAPI committed at `docs/api/openapi.yaml` | Versioning and error contract defined in SRS and API design |
| Tests | xUnit unit tests mandatory for every story; repository/integration tests against real SQL Server; WebApplicationFactory API tests; Playwright UI tests; architecture tests for SOLID/module boundaries | Unit tests never hit a database or network; no InMemory substitute for tenant/RLS tests |
| Async processing | Transactional outbox and hosted background worker; service/database queue abstraction for scale | Workflow jobs, communication dispatch, numbering, imports, exports and scheduled tasks use the shared worker |
| Documents and files | Storage abstraction; local filesystem for development; production storage chosen in ADR | Malware scanning, validation, chunking and retention are part of the production design |
| Secrets | Secret manager or vault in production; environment/user secrets locally; never readable config tables or repository | Secret reference pattern from the knowledge document |
| Communication | Shared communication service only; tenant SMTP configuration; templates in Bangla and English; development mail sink; **all emails persisted to a database queue table** and sent by a **scheduled dispatcher every 1 minute by default (configurable)** via a provider adapter; no direct SMTP from request paths or modules | See AMD-03 and section 5.7; SMS, push and in-app channels are phased unless included in the MVP decision |
| Jurisdiction and labour law | Bangladesh default jurisdiction (`BD`, `BDT`, `Asia/Dhaka`); versioned, effective-dated, legally reviewed legal rule packs and statutory calendars/templates; HR/Payroll modules consume platform contracts | See AMD-01 and section 5.5; no hardcoded labour-law rules; no tenant setting below a mandatory Bangladesh legal minimum |
| Localization | Bangla (`bn-BD`) and English (`en`) first-class across UI, validation/errors, notifications, email templates, PDFs, exports and reports; user language preference over tenant default over English fallback; module-owned versioned localization resources; formatting/locale-aware and Unicode-safe | See AMD-02 and section 5.6; no hardcoded user-visible strings; locale never changes stored legal/financial meaning |
| Caching | In-memory cache-aside abstraction backed by `IMemoryCache` for read-heavy low-churn reference data; tenant-scoped versioned keys, explicit TTL, invalidation service, single-flight, metrics, config toggles; multi-instance coherence plan; never cache secrets | See AMD-04 and section 5.8; architecture tests confine direct cache usage; no cross-tenant keys |
| Observability | Structured logs, health endpoints, metrics, audit events, correlation IDs | No secrets or unnecessary personal data in logs; include email queue depth/oldest-pending/dispatch heartbeat, cache hit/miss/invalidation and localization/legal-rule coverage signals |
| Document verification | antigravity-cli (`agy`) print-mode verification after every BMAD document batch; findings logged as `AGY-xxx`; valid findings fixed by owning BMAD specialist and re-verified before gates | See AMD-05 and section 4.4; evidence under `aidlc-docs/reviews/agy/` |
| Local runtime | Docker Compose for SQL Server and supporting services; one-command start | Production orchestration chosen in Infrastructure Design |
| Hosting and continuity | Production target to be confirmed; 99.9% availability, RPO 1 hour and RTO 4 hours are baseline targets | Validate through architecture, infrastructure design and operational testing |
| CI/CD | Build, test, coverage, lint, architecture tests, dependency and secret scans; migration checks; image build | Pipeline design in Infrastructure Design and Production Readiness |

Stack decisions are not made in this work plan. They are recorded in the SRS and ADRs and approved at the corresponding gate.

### 5.1 SOLID and repository pattern standards

These standards are mandatory for every unit and reviewed in code review and architecture tests:

- **Single Responsibility:** one module owns one capability; one use case or command handler performs one business operation; controllers and minimal API endpoints only translate HTTP to application calls; repositories persist aggregates and do not contain business decisions.
- **Open/Closed:** new ERP modules extend the platform through module contracts and extension points (permissions, navigation, configuration, events, jobs, translations, migrations) rather than by editing core switch statements or core entities.
- **Liskov Substitution:** every implementation of an interface (repository, email provider, secret store, storage provider, job scheduler, tenant resolver, workflow condition) honours the same contract and is exercised by contract tests.
- **Interface Segregation:** define small, purpose-specific interfaces for each consumer; avoid one large service interface and avoid a generic repository that exposes querying, business logic and persistence in one type.
- **Dependency Inversion:** Domain and Application define repository and service interfaces; Infrastructure implements them; dependency direction points inward. API depends on Application, never directly on Infrastructure internals.

Repository pattern rules:

- One repository interface per aggregate root, defined near the Domain or Application layer and implemented with EF Core in Infrastructure.
- Unit of Work coordinates transactions across repositories; the transaction boundary belongs to the use case, not to a controller or repository.
- Repositories return domain aggregates or explicit read models; complex list screens use query projections or read services instead of returning tracked entities.
- No `DbContext` in controllers, domain entities or application services; no business rules inside repository methods; no generic repository that leaks LINQ or EF types.
- Repository and Unit of Work implementations are covered by integration tests against real SQL Server; application use cases are unit tested with in-memory/fake repository implementations.
- Architecture tests enforce dependency direction (Domain does not reference Infrastructure; API does not reference Infrastructure directly; modules do not reference another module's internals).

### 5.2 Modular platform and extension contract

The platform must support adding a new ERP module later without rewriting the Core Platform. Each module is a vertical slice with an explicit manifest and contract.

| Extension point | Requirement |
|---|---|
| Module manifest | Module code, display name, version, dependencies, minimum platform version, enabled/disabled state |
| Permissions and roles | Module contributes permission definitions (module, resource, action) and default role templates; tenant roles can be granted module permissions |
| Navigation and UI | Module contributes navigation entries, route prefixes, menu metadata and localization keys for platform and tenant administration |
| Configuration | Module declares configuration definitions, allowed scopes, defaults, validation and sensitivity |
| Data ownership | Module owns its tables, migrations and repository implementations; cross-module reads use published contracts or integration events, never another module's DbContext |
| Events and jobs | Module publishes domain/integration events and registers background jobs through the shared job contract |
| Communication | Module requests messages through the shared communication service (enqueued to the database email queue table) and supplies localized template keys/data with Bangla/English resources; it does not create its own SMTP client or send inline. The platform scheduled dispatcher sends every 1 minute by default (configurable) |
| Documents and numbering | Module uses shared document metadata/storage and number-sequence services |
| API | Module routes use an agreed prefix and versioning policy; OpenAPI includes module endpoints |
| Entitlements | Module capabilities are gated by plan entitlement and tenant enablement, not by feature flags alone |
| Migrations | Each module contributes versioned migrations and has an enable/upgrade path that is tested on an existing database |
| Tests | Each module ships unit tests, repository/API integration tests, architecture boundary tests and contract tests for its extension points |

A module boundary is real only when it is enforced by tests and review. The plan requires architecture tests in CI, a module manifest review at the design gate, and a contract test for every extension point.

### 5.3 Bulk import and export capability

Bulk import and export are a shared Core Platform capability, not a per-screen feature. Every module uses the same framework and is responsible only for its entity mapping, validation and permission declarations.

| Capability | Requirement |
|---|---|
| Formats | CSV and XLSX first; downloadable template per module and locale; encoding and Bangla/English text round-trip as UTF-8 |
| Preview and validation | Validate before writing: required fields, type/format/locale rules, duplicates, referential integrity, tenant scope, authorization and business rules; return row and field errors with row numbers and original values |
| Dry run | Optional validation-only run that writes no business rows and produces the same error report |
| Modes | Explicit all-or-nothing mode for small files and partial-success mode for bulk files, with a clear report of accepted and rejected rows; never silently drop rows |
| Processing | Streaming parsing; files above a threshold are chunked and processed by the shared background worker; progress, attempt count, retry and cancellation are visible |
| Idempotency | Import batch identity and optional client key prevent duplicate application when a job is retried; each row records its outcome |
| Tenant and permissions | Import/export runs inside one validated tenant context; tenant and organizational scope are re-checked for every row; platform administrators use an explicit audited tenant switch; cross-tenant identifiers are rejected with 404-style non-disclosure |
| Export | Export current filtered lists or full module data with the caller's permissions and data scope; CSV/XLSX first; large exports are generated asynchronously |
| Security and files | Uploaded files are scanned/validated and stored tenant-scoped; export downloads require authorization, expire, are logged and are never public URLs; secrets and sensitive fields are excluded or masked by policy |
| Audit | Import batch, row counts, accepted/rejected/error counts, file metadata, actor, tenant, requested scope and export download are audited; do not log full sensitive rows |
| Limits and resilience | Configurable file size, row count, concurrency and rate limits; retry/backoff for transient failures; dead-letter visible; disk/memory safeguards; operational alerts |
| Domain examples | Users and invitations; organization units and reporting relationships; roles and permission assignments; configuration values; employee/organization assignments; future HR, Finance, CRM and Inventory records |
| Tests | Unit tests for validators and mappers; integration tests for large files, partial failures, duplicate rows, tenant violations, authorization, background retry, cancellation, idempotency and audit; performance test for representative bulk volumes |

### 5.4 Mandatory unit testing policy

- Unit tests are written for every story and every business rule before or with the implementation; a story without unit tests is not complete.
- Unit tests cover domain entities, value objects, eligibility-like rules, policy decisions, state transitions, validation, mapping, repository-facing use cases with fakes, template renderers, configuration resolution, effective-dating calculations and authorization decisions.
- Unit tests do not call a database, network, file system, SMTP server or clock; time, tenant context and external services are injected abstractions.
- Test names follow `Method_WhenCondition_ExpectOutcome`; every acceptance criterion and edge case has a named test in the story and QA checkpoint.
- Repository implementations, EF query filters, row-level security, migrations, transaction behavior, background jobs and bulk import/export pipelines are covered by integration tests against real SQL Server in addition to unit tests.
- Coverage floors apply per part: API/domain at least 80 percent line coverage and console at least 65 percent, unless a stricter project floor is approved.
- Architecture tests enforce SOLID dependency direction, module isolation and repository/Unit of Work usage; `bmad-code-review` rejects stories without tests or with boundary violations.

### 5.5 Bangladesh labour-law compliance and jurisdiction framework

See AMD-01 for the binding requirements. Design implications for the platform:

- Add explicit jurisdiction/locale defaults to tenant provisioning: country `BD`, currency `BDT`, timezone `Asia/Dhaka`, languages `bn-BD` and `en`; tenant and branch can define operational calendars while the legal jurisdiction remains explicit and versioned.
- Model legal rule sets/policy packs as versioned, effective-dated, approval-controlled records (legal source/title, version, effective from/to, approval/legal-review reference, status, parameters, localized labels/templates). Historical calculations, documents and reports resolve the rule version effective on their date; nothing overwrites history.
- Provide statutory calendar resolution (weekly rest days, Bangladesh statutory/festival holidays, branch operational calendars), statutory number-sequence/gap policy hooks, secure document storage/retention/legal hold, localized Bangla/English statutory templates and auditable policy evaluation contracts.
- Define the boundary: Core Platform supplies jurisdiction metadata, versioned rule storage/approval, calendars, templates/localization, documents, numbering, audit and policy contracts; future HR/Payroll modules implement the detailed Bangladesh Labour Act 2006 / Labour Rules 2015 (as amended) and sector-specific rules on top of those contracts without editing core internals.
- Requirements and design must cover the legal baseline areas listed in AMD-01 (working hours/overtime, holidays, leave/maternity, wages/minimum wage/deductions, registers/notices/forms, termination, child-labour prohibition, safety/welfare, workers' compensation, industrial relations). Legal claims must cite sources and require qualified Bangladesh legal review sign-off before production; do not treat generated rule content as legal advice.
- Add tests for effective dating, minimum-rule enforcement, statutory calendar, numbering gap policy, localized statutory template rendering, audit of legal-rule changes and UAT with a Bangladesh labour-law scenario.

### 5.6 Multilanguage and localization architecture

See AMD-02. Design requirements:

- Bangla (`bn-BD`) and English (`en`) are first-class, extensible to additional languages through module localization resources; language resolution is user preference (or request locale) -> tenant default -> English fallback, without changing stored dates, amounts, legal values or accounting rules.
- Localize UI, navigation, validation/error messages (stable error codes with localized message), notifications, email templates (subject/body/formatting), PDFs, exports, reports, admin screens, help and system documents; never hardcode user-visible strings. User-entered business data is not auto-translated.
- Templates are keyed by `TemplateKey + Locale + Version`, versioned/auditable, validated for placeholders/plurals, and support Bangla/English; email queue snapshots recipient locale and rendered content or template locale so dispatch matches the recipient.
- Resource dictionaries are module-owned and versioned, registered through the module manifest, import/export governed, cached by locale/resource version and invalidated on publication. Missing required-locale keys fail build/tests; CI checks no hardcoded strings.
- Locale-aware formatting: UTC storage with `Asia/Dhaka` default display, BDT currency, configurable number/date/time formats, optional Bangla numerals, Unicode normalization, Bangla-aware collation/search, Bangla-capable fonts/embedding for PDFs and UTF-8 round-trip for CSV/XLSX exports.
- Tests cover both languages, fallback chain, missing keys, placeholder/plural errors, formatting, Bangla search, template/PDF/export text integrity and Playwright key flows in both languages.

### 5.7 Database-queued email and configurable scheduled dispatcher

See AMD-03. No code path may send email directly to SMTP/provider. The flow is:

`use case/module -> shared communication service -> INSERT EmailQueueMessages row (tenant, recipients, sender, template/locale/content, status, schedule, attempt metadata, idempotency, correlation) -> scheduled dispatcher (default every 60s, configurable) claims due rows with locks/leases -> loads tenant provider config + secret reference -> provider adapter sends -> records attempt/delivery result -> retry/backoff/dead-letter/suppressed as needed`.

Mandatory design details:

- Queue table (`EmailQueueMessages`, final name per ERD) is the source of truth for all email: invitations, recovery, MFA, notifications, approval/workflow, HR/statutory, bulk notifications, tests and module messages. Include statuses, priority, `ScheduledForUtc`, attempts/max attempts, next-attempt time, lock owner/lease expiry, last error, provider message ID, idempotency key, correlation ID, created/sent timestamps and row version; sensitive body/data protected at rest.
- Delivery history table (`EmailDeliveryAttempts` or equivalent) records each attempt's outcome/provider response/duration; suppression/bounce state supported.
- Dispatcher is a hosted scheduled background task (e.g. `BackgroundService` + `PeriodicTimer` or approved scheduler) with canonical configuration keys `Communication:EmailQueue:Enabled`, `Communication:EmailQueue:DispatchIntervalSeconds` (default `60`), `Communication:EmailQueue:BatchSize`, `Communication:EmailQueue:MaxConcurrency`, `Communication:EmailQueue:MaxAttempts`, `Communication:EmailQueue:RetryBaseDelaySeconds`, `Communication:EmailQueue:LockLeaseSeconds`, `Communication:EmailQueue:RetentionDays`; configuration is validated and changing the interval requires no code change. Default remains 60 seconds when unset.
- Concurrency-safe claiming (row-level locks/leases, `UPDLOCK`/`READPAST` or application lock) prevents duplicate sends across app instances; tenant isolation is preserved per message/provider credential/limits; idempotency keys prevent duplicate send on retry; transient failures use exponential backoff with jitter; permanent/exhausted failures dead-letter with alerts; authorized admins can inspect, cancel or retry (audited).
- Enqueue is fast and transactional with the business action/outbox where needed; never opens SMTP; "send test email" enqueues and displays queue status; provider/secrets only accessed by the dispatcher adapter; credentials redacted from logs/errors.
- Admin UI shows queue/delivery history per permission scope; observability exposes queue depth, oldest pending age, processing, sent/failed/dead-letter, dispatch duration, last run and heartbeat; alerts for dispatcher stall/dead-letter/backlog; health/readiness reflects worker health.
- Architecture tests forbid SMTP/provider SDK references outside the infrastructure email adapter (except approved interfaces); development/test use a mail sink/capture transport; tests cover default/overridden interval, no send on enqueue, due-only dispatch, locking/no duplicates, retries/backoff/dead-letter, tenancy isolation, scheduled/priority, cancellation/manual retry and cleanup/retention.

### 5.8 In-memory caching strategy

See AMD-04. Caching goals and rules:

- Use a cache-aside abstraction (`ICacheService` plus cache-key/policy factory) implemented in Infrastructure with ASP.NET Core `IMemoryCache`; direct `IMemoryCache` usage confined to that implementation by architecture tests. Design allows an optional distributed cache later without changing callers.
- Every tenant-scoped key includes tenant identity + resource namespace + version (e.g. `tenant:{tenantId}:config:{scope}:{key}:v{version}`); platform-global keys are separately namespaced and contain no tenant-private data. Cached results must apply identical tenant/filter scoping to the DB query.
- Priority candidates: localization resource dictionaries/templates (locale + version), module manifests/navigation metadata, configuration definitions/resolved values (scope + version), feature entitlements/plan metadata, permission catalog/role definitions (invalidate on role/permission/security-stamp changes), email templates/provider metadata (non-secret), currency/timezone/format lookups, organization tree lookups keyed by version and static lookup lists. Never cache secrets, credentials, one-time tokens or mutable transactional state whose staleness causes wrong business decisions; authorization decisions only with explicit versioning/invalidation and short TTL.
- Every entry has explicit TTL and size policy; writes/publications/config/role/tenant-lifecycle changes invalidate affected entries via a reusable invalidation service, with version-stamp keys enabling tenant-scoped invalidation without flushing other tenants. Because `IMemoryCache` is per-process, design multi-instance coherence (event-driven invalidation via shared outbox/event bus and/or cheap version checks against version tokens, or optional distributed cache) and document the approved staleness bound.
- Single-flight lock per key prevents stampedes; transient failures are not cached as valid data; cache size bounded; per-feature disable/toggles during incidents; cache misses must not cause unhandled failures or unbounded DB calls.
- Canonical configuration keys `Platform:Cache:Enabled` (default true in production), `Platform:Cache:DefaultTtlSeconds`, `Platform:Cache:MaxEntries`, per-feature `Platform:Cache:Features:{Feature}:Enabled` and `Platform:Cache:Features:{Feature}:TtlSeconds` (Localization, Configuration, Modules, Entitlements, Permissions, EmailTemplates, Organization), plus `Platform:Jurisdiction:DefaultCountry=BD`, `Platform:Jurisdiction:DefaultCurrency=BDT`, `Platform:Jurisdiction:DefaultTimeZone=Asia/Dhaka`, `Platform:Localization:DefaultLanguage=bn-BD`, `Platform:Localization:FallbackLanguage=en`, `Platform:Localization:SupportedLanguages=bn-BD,en`; metrics hit/miss/eviction/invalidation/duration; logs never contain cached secrets/sensitive payloads.
- Tests: hit avoids repository call, miss populates, TTL expiry, invalidation on write, disabled mode, failure fallback, tenant-separated keys, concurrent single-flight; integration tests with real SQL Server instrument repeated query to show first-load DB call then cache hit, invalidation changes result, tenant A never sees tenant B data; performance note quantifies reduced unwanted DB calls. Add ADR, architecture/NFR design, `.env.example` keys, runbook notes.

---

## 6. Program decomposition

The knowledge document describes a platform large enough to be a **program** with several coupled initiatives. BMAD's method routing recommends a program PRD plus an enterprise architecture spine, then slicing by initiative.

| Initiative | Scope | Why separate |
|---|---|---|
| I-1 Tenant and Identity Foundation | Tenant model, tenant context, isolation, central identity, authentication, tenant memberships, invitations, sessions, login policy | Every tenant-aware service depends on this |
| I-2 Organization and Authorization | Organization units, positions, reporting hierarchy, effective-dated assignments, roles, permissions, data scopes, ABAC, approval authority, delegation | Depends on tenant and identity; controls access to every module |
| I-3 Configuration and Communications | Configuration definitions/values/versions, secrets references, tenant SMTP/provider configuration, templates, **database email queue table with configurable scheduled dispatcher (default every 1 minute)**, retries/backoff, delivery attempts/tracking, suppression/bounce, admin queue operations | Safe tenant-specific operation and invitation/notification delivery with no inline SMTP |
| I-4 Shared Platform Services | Audit and governance, workflow and approval engine, scheduled jobs (including configurable email dispatcher), documents, number sequences, API and integration management, search | Reusable services that business modules consume |
| I-5 Localization, Bangladesh Jurisdiction, Entitlements and Administration | Bangla/English and extensible localization resources, timezone, currency, formats and Bangla search; **Bangladesh jurisdiction and labour-law framework** (versioned effective-dated legal rule packs, statutory calendars/templates, legal-review approval); feature/entitlement management; platform and tenant administration experiences; support access governance; monitoring; data governance | Completes the foundation and its operating model for Bangladesh-focused, multilingual tenants |
| I-6 Bulk Import/Export and Module Extensibility | Shared import/export framework (CSV/XLSX templates, validation, dry run, chunked jobs, error reports, audit, secure downloads); module manifest and extension contract (localization resources, permissions, config, jobs, events, migrations); module enablement and upgrade path; architecture tests | Makes the platform reusable by future ERP modules and gives every module a governed bulk data path |

Recommended first delivery wave: **I-1 and I-2**. They establish the tenant boundary, identity, membership, organization and authorization model that every later initiative and every business module depends on.

**I-6 is designed in parallel with I-1 and I-2, and delivered after the core tenant, authorization, job and document services exist.** Its module contract must be agreed before any business module is added, and its bulk import/export framework must be the only bulk data path used by later modules.

**Cross-cutting amendment requirements are designed from the start and are not deferred:** Bangladesh jurisdiction/labour-law framework (AMD-01, foundation in I-5 with HR/Payroll consumers later), Bangla/English localization architecture (AMD-02, foundation in I-5 and module resources in I-6), queued email plus scheduled dispatcher (AMD-03, I-3/I-4), in-memory caching foundation (AMD-04, delivered early and used by I-1 onward), and `agy` verification of every BMAD document batch (AMD-05, process gate).

**Bangladesh labour-law boundary:** the Core Platform provides jurisdiction configuration, versioned/effective-dated/approved legal rule sets, statutory calendars, localized statutory templates and documents, statutory numbering hooks, audit, effective-dating contracts and policy-evaluation contracts. Any future HR/Payroll/workforce module must implement the applicable Bangladesh Labour Act 2006, Bangladesh Labour Rules 2015 (as amended), minimum-wage and sector-specific obligations through those contracts, with qualified Bangladesh legal review sign-off before production. The Core Platform itself must not hardcode one universal labour-law checklist or rule set.

The knowledge document's own 10-step delivery sequence is the dependency guide for construction order:

1. Tenant model, tenant context and isolation
2. Identity, authentication and memberships
3. User lifecycle and organization structure
4. Roles, permissions and data scopes
5. Configuration and secret management
6. Email, notifications and templates
7. Audit and governance
8. Workflow, approval and delegation
9. Documents, numbering and scheduled jobs
10. API, integrations, localization and feature entitlements

This plan extends the knowledge document sequence with one platform workstream:

11. Bulk import/export framework and the module extension contract, delivered after the tenant, authorization, background job and document foundations exist, and before the first business module is added.

---

## 7. End-to-end phase plan

> **Phase crosswalk:** this work plan uses ten delivery phases (Phase 0-10). The companion `docs/ERP_Core_Platform_Full_Execution_Pipeline.md` expands the same work into 14 runbook phases. Mapping: Work Plan Phase 0 = Pipeline Phase 0-2 (pre-flight/scaffolding), Phase 1 = Pipeline Phase 3 (start AI-DLC), Phase 2-4 = Pipeline Phase 4-7 (requirements/stories/workflow), Phase 5 = Pipeline Phase 8 (design), Phase 6 = Pipeline Phase 9 (units), Phase 7 = Pipeline Phase 10 (construction), Phase 8 = Pipeline Phase 11 (build/test), Phase 9 = Pipeline Phase 12-13 (readiness/release), Phase 10 = Pipeline Phase 14 (handover). Both documents require the same AI-DLC gates and `agy` verification.

### Phase 0 - Pre-flight and repository setup

**Goal:** prepare a clean, governed greenfield repository without application code.

| Step | Work | Output |
|---|---|---|
| 0.1 | Confirm repository state: requirements knowledge document, requirement amendments, work plan and execution pipeline under `docs/`; existing `AGENTS.md`, `.gitignore`, `.agents/rules/` and `.agents/skills/`; no application code, no `_bmad/`, no `.aidlc/` | Recorded workspace state |
| 0.1a | Confirm amendments `AMD-01` to `AMD-05` are present at `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` and referenced by every specialist prompt | Amendment baseline acknowledged |
| 0.2 | Import the AWS AI-DLC rules tree unedited into `.aidlc/aidlc-rules/`; verify `VERSION` and `core-workflow.md`; never edit rules | Rules present and tracked |
| 0.3 | Invoke the `bmad` skill and run setup for this repository; install `method` and `core-tools`; verify `_bmad/` and available skills | `_bmad/` installed in `ERP_net_23` |
| 0.4 | Run `bmad-project-context` to refresh/verify the existing lean `AGENTS.md` describing the repository, rules, commands and pitfalls; ensure it references the binding amendments and includes Bangladesh jurisdiction/labour-law, Bangla/English localization, queued email + 1-minute configurable dispatcher, in-memory caching, and `agy` verification after BMAD document batches | Updated `AGENTS.md` |
| 0.5 | Run `bmad-shard-pro` on the 57 KB knowledge document or add a line-indexed TOC so specialist chats can read sections without context loss; also make the amendments file discoverable from the index | Navigable knowledge document or shard index |
| 0.6 | Create the checker-facing tree: `aidlc-docs/inception/requirements`, `application-design`, `plans`, `construction`, `operations`, plus `aidlc-docs/reviews/agy/`; seed `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` in AI-DLC format | Document scaffold and state/audit files |
| 0.7 | Create `.env.example` with placeholders only including canonical keys `Communication__EmailQueue__Enabled`, `Communication__EmailQueue__DispatchIntervalSeconds=60`, `Communication__EmailQueue__BatchSize`, `Communication__EmailQueue__MaxConcurrency`, `Communication__EmailQueue__MaxAttempts`, `Communication__EmailQueue__RetryBaseDelaySeconds`, `Communication__EmailQueue__LockLeaseSeconds`, `Communication__EmailQueue__RetentionDays`, `Platform__Cache__Enabled`, `Platform__Cache__DefaultTtlSeconds`, `Platform__Cache__MaxEntries`, `Platform__Cache__Features__{Feature}__Enabled`, `Platform__Cache__Features__{Feature}__TtlSeconds`, `Platform__Jurisdiction__DefaultCountry=BD`, `Platform__Jurisdiction__DefaultCurrency=BDT`, `Platform__Jurisdiction__DefaultTimeZone=Asia/Dhaka`, `Platform__Localization__DefaultLanguage=bn-BD`, `Platform__Localization__FallbackLanguage=en`, `Platform__Localization__SupportedLanguages=bn-BD,en`, and data-protection keys. Verify existing `.gitignore` keeps `.agents/rules/` and `.agents/skills/` tracked while ignoring `.agents/.skill-lock.json`, `.agents/*.log`, `.opencode/`, `skills-lock.json`, `_bmad-output/`, `.aidlc/*` except `.aidlc/aidlc-rules/`, secrets, build output and caches; add starter README; confirm no secret is present | Hygiene files |
| 0.8 | Verify local tools: .NET SDK, Node, npm, Docker or SQL Server, Python for companion workbooks, Make or documented equivalent, and `agy` availability/version (test one print-mode prompt); record the `agy` executable/command | Tool report including `agy` evidence |
| 0.9 | Define traceability ID conventions and document path rules; record them in state or context | Traceability convention |

**Exit:** rules present and unedited, BMAD installed, AI-DLC state and audit created, no application code, tool gaps recorded.

### Phase 1 - AI-DLC initialization and Workspace Detection

**Goal:** start AI-DLC correctly and classify the workspace.

| Step | Work | Output |
|---|---|---|
| 1.1 | Start the AI-DLC run with the project brief and the knowledge document reference; display the welcome message once | Audit entry and run start |
| 1.2 | Run Workspace Detection: confirm greenfield, no existing code, no reverse engineering needed; record workspace root | `aidlc-docs/aidlc-state.md` workspace state |
| 1.3 | Assess complexity and requirements depth: comprehensive, because this is a multi-tenant enterprise platform | Depth decision recorded |
| 1.4 | Present the extension opt-in questions for Security Baseline, Resiliency Baseline and Property-Based Testing; record the Product Owner's yes/no decisions and reasons in `aidlc-state.md` | Extension configuration table |
| 1.5 | Confirm the initial decision gates: who approves requirements, stories, workflow, design, units and release | Gate ownership table |

**Exit:** AI-DLC initialization complete; next stage is Requirements Analysis. No application code.

### Phase 2 - Requirements, BRD, PRD and SRS

**Goal:** convert the knowledge document into a complete, numbered, traceable and testable requirements baseline.

| Step | Work | Output |
|---|---|---|
| 2.1 | Invoke `bmad-agent-analyst` (Mary) in a fresh chat with the knowledge document (or its shards), the requirement amendments and the `brd` template. Produce `aidlc-docs/inception/requirements/brd.md`: business context, stakeholders, measurable objectives, scope in/out, business requirements with IDs, business rules, risks, assumptions, dependencies and open decisions. Include business requirements for future-module extensibility, bulk import/export, Bangladesh jurisdiction and labour-law compliance (statutory risk, legal review, commercial market fit), Bangla/English multilingual market requirement, reliable queued communication, and operational efficiency via caching | BRD |
| 2.2 | Invoke `bmad-agent-pm` (John) in a fresh chat with the BRD, knowledge document and amendments. Use `prd-program` for the whole platform (recommended), or `prd` if the Product Owner chooses a single MVP initiative. Produce `aidlc-docs/inception/requirements/prd.md`: product vision, roles, capability map, initiatives, features with IDs, journeys, high-level admin screens, bulk import/export journeys and screens, module enablement experience, Bangladesh jurisdiction/labour-law and Bangla/English localization journeys, email queue admin/visibility journeys, release phases, success measures and traceability to the BRD | PRD |
| 2.3 | Continue with John (or a separate SRS chat as BMAD routing requires) using the `srs` template. Produce `aidlc-docs/inception/requirements/srs.md`: functional requirements, non-functional requirements with measurable targets, interfaces, data requirements, security and privacy, tenancy, configuration, communication, workflow, jobs, documents, numbering, API, localization, jurisdiction/labour-law compliance (`FR-LGL-xx`), entitlements, verification methods and decisions with choice and reason. Include explicit requirements for SOLID design, repository pattern with Unit of Work, modular module contracts, mandatory unit tests, architecture tests, bulk import/export, AMD-01 to AMD-04 details (versioned effective-dated legal rule packs, Bangla/English localization, database email queue + scheduled dispatcher every 1 minute by default and configurable with no direct SMTP, tenant-safe in-memory caching with TTL/invalidation) and the `agy` verification process (`AMD-05`) | SRS |
| 2.4 | Create the AI-DLC requirements question file `aidlc-docs/inception/requirements/requirement-verification-questions.md` for any open point. Answer every `[Answer]:` line; a blank answer is missing work; include explicit answers for AMD-01 to AMD-05 | Answered question file |
| 2.5 | Resolve the open decisions listed in section 10. Create `aidlc-docs/inception/requirements/decisions.md`, record each decision as a row there and in the SRS table, and seed an ADR where architectural (including D-27 to D-31 locked by AMD-01 to AMD-05) | Decision register (`decisions.md`) and ADR seeds |
| 2.6 | Run `bmad-review` on BRD, PRD and SRS (parallel independent review lenses) and fix all blocking findings; then run the mandatory `agy` verification (section 4.4 / AMD-05) on the requirements batch, log findings in `aidlc-docs/reviews/agy/issue-log.md`, resolve every valid finding per the standardized gate rule with the owning BMAD specialist and re-verify before the gate; optionally run `bmad-party-mode` for contested decisions | BMAD review + `agy` verification evidence and resolved issue log |
| 2.7 | Build the traceability baseline: business requirement to product requirement to functional and non-functional requirement; verify every requirement has an ID, statement, priority, verification and owner | Trace matrix v1 |
| 2.8 | Optionally generate Excel companions from the Markdown tables with one committed converter script so Markdown and workbooks cannot drift | Companion workbooks |
| 2.9 | Present the requirements summary and obtain explicit Requirements Analysis approval; record the approver, date and evidence in `aidlc-state.md` and `audit.md` | Requirements gate approved |

**Exit:** BRD, PRD and SRS reviewed, `agy`-verified and approved; every AI-DLC answer complete; decisions recorded; no unresolved valid review or `agy` findings (Blocking/Major fixed and re-verified; Minor fixed or explicitly Product Owner accepted with rationale; false positives cited; waivers documented); all amendment requirements traced.

### Phase 3 - Personas, epics, user stories, acceptance criteria and QA checkpoints

**Goal:** turn the approved requirements into delivery slices with testable acceptance criteria.

| Step | Work | Output |
|---|---|---|
| 3.1 | Create the story assessment and story generation plan in `aidlc-docs/inception/plans/`; present plan options and questions; obtain explicit story-plan approval | Story assessment and plan |
| 3.2 | Invoke `bmad-agent-ux-designer` (Sally) in a fresh chat for `personas.md` where admin or employee user experiences are in scope: tenant owner, tenant administrator, platform administrator, support engineer, HR administrator, auditor, consultant, employee and other roles from the knowledge document. Include goals, pains and key journeys | Personas |
| 3.3 | Invoke `bmad-agent-po` (Sofia) in a fresh chat to write `aidlc-docs/inception/requirements/epics.md`. Create epics mapped to initiatives, features and requirement IDs; include acceptance outcomes, dependencies and risks. Cover all MVP capabilities and clearly mark deferred capabilities | Epics |
| 3.4 | With Sofia, write `aidlc-docs/inception/requirements/user-stories.md`: vertical stories in persona/action/value form; every story has at least three Given/When/Then acceptance criteria covering the happy path and at least one refusal or edge case. Cover tenant isolation, secret protection, configuration resolution, effective dating, authorization scopes, workflow approvals, queued delivery + retry/dispatcher schedule, module registration/enablement, bulk import/export (validation, dry run, partial failure, error report, authorization, background processing), Bangladesh jurisdiction/labour-law rule packs and statutory calendars/documents, Bangla/English localization of UI/notifications/documents/exports, in-memory cache hit/invalidation/tenant isolation, and all approved decisions (AMD-01 to AMD-05) | User stories with acceptance criteria |
| 3.5 | With Sofia, write `aidlc-docs/inception/requirements/qa-checkpoints.md`: turn each acceptance criterion into a regression checkpoint with a named test following `Method_WhenCondition_ExpectOutcome`; include tenant isolation, authorization, secret masking, configuration precedence, effective dating, approval limits, queued email persisted-not-sent inline, dispatcher default 60s/configurable interval, retry/backoff/dead-letter/no-duplicate claim, bounce/suppression, Bangla/English localization and fallback, Bangla search/PDF/export integrity, labour-law effective dating/minimum-rule enforcement/statutory calendar/numbering/audit, cache hit avoiding DB call/invalidation/TTL/tenant-key isolation/no secrets cached, concurrency, module boundary, SOLID dependency direction, repository/Unit of Work and bulk import/export checkpoints | QA checkpoints |
| 3.6 | Build the story trace matrix: BRD to PRD to SRS to epic to story to acceptance criterion to QA checkpoint to planned test; confirm every graded or required capability and AMD-01 to AMD-05 requirement is covered | Trace matrix v2 |
| 3.7 | Run `bmad-review` on personas, epics, stories and QA and resolve findings; run mandatory `agy` verification on the Stories batch, save command/prompt/output evidence under `aidlc-docs/reviews/agy/`, resolve every valid `AGY-xxx` finding per the standardized gate rule with the owning BMAD specialist and re-verify; present generated stories and obtain explicit approval | Story gate approved |

**Exit:** personas, epics, stories, acceptance criteria and QA checkpoints approved after `agy` verification; every acceptance criterion has a named test; every epic maps to requirements. Epics cover bulk import/export, the module extension contract, Bangladesh labour-law/jurisdiction compliance, multilingual localization, queued email dispatch and in-memory caching; every AMD-01 to AMD-05 requirement is traced.

### Phase 4 - Workflow Planning gate

**Goal:** produce the AI-DLC execution plan before design begins.

| Step | Work | Output |
|---|---|---|
| 4.1 | Load requirements, stories, QA checkpoints and the proposed program decomposition | Context loaded |
| 4.2 | Write `aidlc-docs/inception/plans/execution-plan.md`: phases to execute, depth per phase, initiative and unit sequence, dependencies, quality gates (including mandatory `agy` verification per document batch), risks, MVP boundary, timeline and success criteria; include the Bangladesh labour-law, localization, email-queue dispatcher and caching workstreams, a Mermaid workflow visualization and text fallback | Execution plan |
| 4.3 | Run `bmad-review` on the execution plan; resolve findings; run `agy` verification on the Workflow Planning batch (`execution-plan.md`), resolve valid findings per the gate rule and re-verify | Reviewed and `agy`-verified plan |
| 4.4 | Present the plan and obtain explicit Workflow Planning approval; record approver, date and evidence | Workflow Planning gate approved |

**Exit:** execution plan approved; next stage is Application Design.

### Phase 5 - Application Design, UML, ERD and ADRs

**Goal:** produce the complete design baseline before any code is written.

| Step | Work | Output |
|---|---|---|
| 5.1 | Invoke `bmad-agent-architect` (Winston) in a fresh chat with the PRD, SRS, stories, decisions and amendments. Use `arch-enterprise` for the program architecture or `arch-spine` for the MVP initiative, plus `solution-design` where useful. Produce `aidlc-docs/inception/application-design/architecture.md`: context, component and module views, module manifest and extension contract, SOLID dependency rules, repository and Unit of Work boundaries, bulk import/export pipeline, tenancy and security architecture, communication (database email queue + scheduled dispatcher), workflow, jobs, audit, document, numbering, configuration, integration, localization, Bangladesh jurisdiction/labour-law framework, email queue and caching views; NFR tactics; deployment view. Also produce focused designs `communication-email-queue-design.md`, `localization-design.md`, `caching-design.md` and `bangladesh-labor-law-design.md` | Architecture and focused design documents |
| 5.2 | Produce UML diagrams in Mermaid with a short text fallback under every diagram: system context and component flowchart; module boundary and extension-point diagram; repository/Unit of Work class diagram; tenant onboarding sequence; login and tenant-membership selection sequence; authorization decision sequence; employee/user lifecycle state diagram; effective-dated transfer sequence; configuration change sequence; tenant SMTP delivery sequence showing enqueue-to-queue-table then scheduled dispatcher every 60s default/configurable -> provider adapter -> attempt/result; email queue dispatcher state/flow (Queued -> Processing -> Sent/Failed/DeadLettered; lock/lease; retry/backoff); localization resource/template resolution and caching sequence; cache-aside sequence with tenant-scoped key, hit/miss, populate and invalidation; Bangladesh legal rule resolution/effective-date sequence; bulk import job sequence (upload, validate, dry run, preview, commit, error report, retry); bulk export sequence (request, authorize, generate, expire, download); tenant lifecycle state diagram; domain class diagram; deployment flowchart | UML diagram set |
| 5.3 | Produce `aidlc-docs/inception/application-design/erd.md`: Mermaid `erDiagram` plus table contract, primary keys, foreign keys, unique constraints, indexes, row-level security and migration parity checklist. Cover tenants, subscriptions, domains, identities, credentials, sessions, memberships, invitations, organization units, positions, employee organization assignments, reporting relationships, roles, permissions, role assignments, data access policies, delegations, approval limits, configuration definitions/values/versions, secret references, email provider configurations, **email queue messages and email delivery attempts/suppressions**, **localization resources/template translations**, notification templates/messages, workflow definitions/instances, audit events, scheduled jobs, job executions, document metadata, number sequences, API clients, feature entitlements, module registrations/manifests, import batches, import rows/errors, export requests, **Bangladesh jurisdiction/legal rule sets and effective-dated policy metadata, statutory calendars/holidays** and versioning/invalidation fields needed for caching | ERD schema diagram |
| 5.4 | Write component definitions, methods, services, dependencies and a consolidated application-design document if the AI-DLC and BMAD templates require them. Include the module contract document (including localization resources and legal-policy extension points), engineering standards for SOLID, repository pattern, Unit of Work, mandatory unit testing, no-direct-SMTP rule, localization no-hardcoded-strings rule and caching abstraction/dependency rules | Component, service and standards design |
| 5.5 | Write API design: resource and action conventions, versioning, authentication and tenant context, error contract with stable codes + localized messages, `Accept-Language`/locale resolution, paging, idempotency, correlation IDs, email queue enqueue/status/admin retry endpoints, localization resource endpoints if applicable and OpenAPI strategy; use `api-design` template | API design and OpenAPI contract plan |
| 5.6 | Run `security-review` and threat modelling: tenant isolation, authentication, MFA/recovery, authorization, secret handling, support access, SMTP/queue content/credentials, cache isolation and no-secret caching, legal-rule tamper resistance, localization template injection, document upload, bulk import file handling and export download authorization, audit tamper resistance and injection risks | Security review |
| 5.7 | Write ADRs with `decision-record` for every decision in section 10, especially tenant isolation, identity and membership model, user versus employee boundary, effective dating, authorization model, configuration model, secret storage, workflow scope, communication channels, hosting and continuity, SOLID/repository pattern, module extension contract, bulk import/export format/mode/limits, unit test enforcement, **Bangladesh labour-law legal-rule framework (D-27), multilingual localization strategy (D-28), database email queue + scheduled dispatcher (D-29), in-memory caching strategy and multi-instance coherence (D-30) and `agy` verification process (D-31)** | ADR set |
| 5.8 | Check ERD against planned migrations table by table; check every architecture diagram's text fallback; verify architecture tests are planned for dependency direction, module isolation, repository/Unit of Work usage, no direct SMTP outside infrastructure adapter and direct `IMemoryCache` usage confined to caching implementation; verify traceability from SRS (including `FR-LGL`, `FR-LOC`, `FR-COM`, `FR-CCH`) to components and data model; verify AMD-01 to AMD-04 requirements are fully represented | Design parity check |
| 5.9 | Run `bmad-review` on architecture, UML, ERD, API design, security review, engineering standards, focused designs and ADRs; resolve blocking findings; run mandatory `agy` verification on the Design batch, save command/prompt/output evidence under `aidlc-docs/reviews/agy/`, resolve every valid `AGY-xxx` finding per the standardized gate rule with Winston and re-verify; present the design and obtain explicit Application Design approval | Design gate approved |

**Exit:** architecture, UML diagrams, ERD, engineering standards, module contract, bulk import/export design, ADRs, API design and security review approved; no application code yet.

### Phase 6 - Units Generation and ticket tree

**Goal:** slice the approved design into an ordered, traceable unit and story plan.

| Step | Work | Output |
|---|---|---|
| 6.1 | Invoke `bmad-agent-po` (Sofia) in a fresh chat with the approved PRD, stories, architecture and ERD. Slice the program into initiatives, epics, stories and acceptance criteria in the ticket tree. Mark the first delivery wave (I-1 and I-2) | Ticket tree and board |
| 6.2 | Write AI-DLC unit plan `aidlc-docs/inception/plans/unit-plan.md` and unit artifacts: unit of work, dependencies, story map and wave plan | Unit plan and unit maps |
| 6.3 | Define unit exit criteria, test ownership, integration points and rollout order. Suggested units: U-01 Tenant and isolation (including tenant-scoped cache key context and core jurisdiction/locale defaults contract `BD`/`BDT`/`Asia/Dhaka`/`bn-BD`/`en`); U-02 Identity, authentication and membership; U-03 Organization and effective dating; U-04 Authorization and approval authority; U-05 Configuration and secrets; U-06 Communication, database email queue, scheduled dispatcher and localized templates; U-07 Audit and governance; U-08 Workflow and approval; U-09 Documents, numbering and scheduled jobs; U-10a Localization foundation (module-owned versioned `bn-BD`/`en` resource dictionaries/templates, request/user -> tenant default -> English fallback, template locale/version validation, resource caching) and Bangladesh jurisdiction/labour-law foundation (versioned effective-dated legal-rule metadata/approval, statutory calendar/template/numbering hooks, contracts) — delivered early before U-06 consumes localized templates; U-10b API, integrations, entitlements and remaining localization/legal-governance extensions; U-11 Module extension framework and module manifest; U-12 Bulk import/export framework; U-13 Platform and tenant admin console units where in scope; U-14 In-memory caching foundation and observability (tenant-scoped versioned keys, invalidation, metrics, multi-instance coherence, delivered early after U-01). Keep Bangladesh labour-law policy-pack content/rules scoped as a future HR/Payroll module consumer unless the approved MVP includes HR; the Core Platform U-10a unit provides the legal-rule framework, calendars, templates, documents and contracts | Unit definitions |
| 6.4 | Run `bmad-review` or Sofia's trace validation; run mandatory `agy` verification on the Units batch (`unit-plan.md`, ticket tree/trace closure), resolve valid findings per the standardized gate rule and re-verify; obtain explicit Units Generation approval and record approver, date and evidence | Unit gate approved |
| 6.5 | Confirm the construction start: U-01 tenant model, isolation, tenant-scoped cache key context and jurisdiction/locale defaults contract first; then U-14 in-memory caching foundation/observability; then U-10a localization and Bangladesh jurisdiction/labour-law foundation before U-06 consumes localized templates; then identity and membership (U-02), organization (U-03), authorization (U-04), configuration (U-05), communication/email queue dispatcher (U-06), audit (U-07), workflow (U-08), documents/jobs (U-09); then U-10b API/integrations/entitlements extensions; module contract U-11 and bulk import/export U-12 follow once the tenant, authorization, job and document foundations exist; U-13 admin console units are delivered incrementally alongside enabled units where in scope | Construction start authorization |

**Exit:** unit plan approved; ticket tree established; every story belongs to a unit and every unit has dependencies and exit criteria. The plan includes units for the module extension contract and the shared bulk import/export framework.

### Phase 7 - Construction, per unit

**Goal:** build each unit end to end with design, code, tests and traceability.

For each unit in 6.3, run the AI-DLC per-unit loop:

| Step | Work | Output |
|---|---|---|
| 7.1 | Functional Design for the unit: data model, business rules, state transitions, validation, authorization, error contract and acceptance criteria mapping | `aidlc-docs/construction/{unit}/functional-design/` |
| 7.2 | NFR Requirements for the unit: latency, throughput, security, audit, retention, localization, accessibility and test targets | `aidlc-docs/construction/{unit}/nfr-requirements/` |
| 7.3 | NFR Design for the unit: in-memory caching with tenant-safe keys/TTL/invalidation/metrics/multi-instance coherence, indexing, concurrency, retry, idempotency, secrets and observability tactics; for communication, queue dispatcher default 60s/configurable interval, lock/lease and backoff; for localization/legal, resource/template versioning and caching | `aidlc-docs/construction/{unit}/nfr-design/` |
| 7.4 | Infrastructure Design for the unit: database schema and migration (including queue/legal/localization/caching version tables as relevant), storage, secrets, worker, email queue dispatcher, deployment and configuration (including `Communication:EmailQueue:*` and `Platform:Cache:*` keys) | `aidlc-docs/construction/{unit}/infrastructure-design/` |
| 7.5 | Code Generation Part 1: write the unit code-generation plan with steps, files, repository interfaces, Unit of Work boundaries, module contracts, localization resources, caching usage, tests and acceptance links; obtain explicit approval | `aidlc-docs/construction/plans/{unit}-code-generation-plan.md` |
| 7.6 | Code Generation Part 2: implement one story per fresh chat with `bmad-build`; apply SOLID and repository/Unit of Work rules; enforce no direct SMTP, localization resources for all user-visible strings, legal-rule effective-dating/minimum enforcement and tenant-safe cache usage; write mandatory unit tests for every business rule plus API, integration and security tests with the story; update traceability; run `bmad-code-review` against SOLID, boundaries and test completeness | Code, tests, review evidence |
| 7.7 | Run the unit test suite, API suite, UI tests where applicable, architecture tests, localization tests, queued-email dispatcher/integration tests, cache isolation/invalidation tests, coverage and linters; record results; present Request Changes or Continue to Next Stage; update `aidlc-state.md` and `audit.md`; re-run `agy` on any changed design/plan artifact before gate approval | Unit completion evidence including `agy` re-verification where applicable |

**Engineering standards for every unit:**

- The unit's functional design names its aggregates, repository interfaces, Unit of Work boundaries, module contract contributions and extension points.
- Domain and Application layers do not reference Infrastructure; repositories are interfaces owned by the inner layers and implemented with EF Core in Infrastructure.
- Each new module registers through the module manifest contract; it does not edit core switch statements, core entities or another module's internals.
- Every business rule in the unit's stories has unit tests with fakes and no database/network access; repository, EF filter, transaction and background job behavior has integration tests against real SQL Server.
- Bulk import/export used by a module is implemented through the shared framework; the module supplies only its template, row mapper, validators, permissions and entity/export projection.
- All email goes through the shared communication service into the queue table; no module or request handler references SMTP/provider libraries; the scheduled dispatcher owns provider access, locale/template snapshot, retry/backoff and delivery attempts.
- All user-visible strings come from module-owned, versioned localization resources with Bangla and English keys; validation/error messages use stable codes + localized messages; templates/documents/exports are localized and tested.
- Bangladesh jurisdiction/labour-law data is versioned, effective-dated, approval-controlled legal rule metadata; no hardcoded labour-law constants; tenant configuration cannot undercut mandatory legal minimums; statutory calendars/templates/numbering/audit are supported.
- Caching uses the `ICacheService` abstraction with tenant-scoped versioned keys, explicit TTL, invalidation on writes and no secrets; direct `IMemoryCache` access stays in the caching implementation; metrics and tests evidence cache behavior.
- The code-generation plan includes an architecture-test step for dependency direction, module isolation, repository/Unit of Work usage, direct-SMTP prohibition and direct-cache prohibition.

**Construction order:** follow the input document's 10-step sequence and the unit dependencies. Do not start a unit until its dependency units and its design artifacts are approved. The module extension contract and the bulk import/export framework are built once and consumed by every later module. Deliver the caching foundation and tenant-scoped cache context early; deliver the email queue table and scheduled dispatcher as part of the communication unit; deliver localization and the Bangladesh legal-rule framework as part of the shared/locale unit; keep future HR/Payroll labour-law rule execution behind module contracts.

**Exit:** all approved units built, each with code, tests, review evidence and a recorded completion approval; AMD-01 to AMD-04 behaviors evidenced by tests; BMAD documents and changed plans verified with `agy` and issue log closed.

### Phase 8 - Build and Test

**Goal:** prove the platform meets requirements, NFRs and security expectations.

| Step | Work | Output |
|---|---|---|
| 8.1 | Build all solution projects and the Angular console; record build instructions | `aidlc-docs/construction/build-and-test/build-instructions.md` |
| 8.2 | Run mandatory unit tests for domain rules: tenant isolation, authentication, membership, effective dating, authorization scopes, approval limits, configuration resolution, template rendering/localization fallback/placeholders, numbering concurrency, job idempotency, workflow transitions, SOLID-facing use cases, bulk import validators/mappers, queued email dispatcher schedule/settings/retry/backoff/status transitions/no inline SMTP, localization resource/template/formatting rules, Bangladesh labour-law rule effective dating/minimum enforcement/statutory calendar/numbering logic, and cache hit/miss/TTL/invalidation/disabled/tenant-key isolation/single-flight. Unit tests use fakes and never touch a database, network, file system, SMTP or real clock | `unit-test-instructions.md` and focused test evidence (`email-queue-tests.md`, `localization-tests.md`, `bangladesh-labor-law-tests.md`, `caching-tests.md`) |
| 8.3 | Run API and integration tests against real SQL Server: good and bad input, 401, 403, 404, 409, 422, locale selection, tenant isolation, RLS, migrations, seed, email queue persistence with no send on enqueue, dispatcher default 60-second/configurable interval, due-only dispatch, lock/lease no-duplicate across concurrent dispatchers, retry/backoff/dead-letter, scheduled/priority, suppression/bounce, attempt history, provider failure and retry/queue capture, repository implementations, Unit of Work transactions, module contract registration, bulk import batches, partial failures, error reports, export authorization, Bangla/English resource/template/PDF/export integrity, legal-rule versioning/effective-date/approval audit, and cache DB-call avoidance/invalidation/tenant isolation against real SQL Server | `integration-test-instructions.md` |
| 8.4 | Run Playwright UI tests for platform and tenant administration, invitations, user lifecycle, organization, roles and permissions, configuration, communication settings, email queue/status admin screens and bulk import/export screens; test key flows in both Bangla and English (including language switch and persisted preference); include keyboard, accessibility and phone-layout checks | UI test evidence |
| 8.5 | Run performance and resilience checks against the baselines (about 2,000 simultaneous active users; 95 percent of requests under 2 seconds refined by operation type; 99.9 percent availability target; RPO 1 hour; RTO 4 hours) including representative bulk import/export, queue backlog/dispatch throughput, and cache hit-rate/database-call reduction evidence | `performance-test-instructions.md` |
| 8.6 | Run security scans and tests: dependency vulnerabilities, secret scanning, authentication and MFA controls, authorization by API, secret masking, template injection, queue content/credential protection, cache cross-tenant/secret checks, legal-rule tamper/audit controls, upload safety, import file validation/malware handling, export download expiry and support access limits | Security evidence |
| 8.7 | Enforce coverage floors and lint: API/domain line coverage at least 80 percent, console coverage at least 65 percent; `dotnet format --verify-no-changes`, Angular lint and Prettier checks; zero warnings and zero findings | Coverage and lint report |
| 8.8 | Run architecture tests and design checks: dependency direction (Domain and Application independent of Infrastructure), module isolation (no direct reference to another module's internals), repository/Unit of Work usage, direct-SMTP prohibition outside the email provider adapter, direct-`IMemoryCache` prohibition outside caching implementation, no hardcoded user-visible strings check where feasible, module manifest validation and extension-point contract tests. Verify every acceptance criterion has a passing named test and traceability is complete; run `bmad-review` on test evidence | `build-and-test-summary.md`, architecture test report and trace closure |
| 8.9 | Run mandatory pre-release `agy` verification sweep on the complete BMAD document set and release evidence (rerun if any document changed since an earlier batch), resolve valid findings per the standardized gate rule and re-verify; ensure issue log is closed; present Build and Test results and obtain explicit approval | `agy` verification evidence, closed issue log and Build and Test gate approved |

**Exit:** all suites pass; unit tests exist for every story and business rule; repository/integration tests pass against real SQL Server; architecture tests prove SOLID dependency direction, module isolation, no direct SMTP and cache confinement; bulk import/export, localization, Bangladesh labour-law and cache tests pass; email queue persists all messages and dispatcher runs at configurable 60-second default with no duplicates; coverage floors met; lint clean; security and performance evidence recorded; every acceptance criterion has a named passing test; `agy` verification evidence and issue log closed.

### Phase 9 - Production readiness and release

**Goal:** release the platform safely with operational, security and recovery controls.

| Step | Work | Output |
|---|---|---|
| 9.1 | Invoke `bmad-agent-architect` with the `production-readiness` template and the `migration-plan` where required. Complete the production readiness checklist | Production readiness report |
| 9.2 | Define environments (development, test, staging, production), configuration per environment (including `Communication:EmailQueue:DispatchIntervalSeconds` default 60 and `Platform:Cache:*` with validated values), secrets manager, tenant SMTP, storage and mail sink; confirm Bangladesh hosting/data-residency and locale deployment defaults | Environment and configuration plan |
| 9.3 | Build CI/CD: restore, build, unit/API/UI tests, coverage, lint, architecture tests (including no-direct-SMTP and cache confinement), localization missing-key check, dependency and secret scans, migration check, container images and release artifact tagging | Pipeline |
| 9.4 | Prepare database migrations and seed: apply to an empty database and an existing database; verify seed includes Bangla/English localization resources, Bangladesh jurisdiction defaults and email/legal-rule schema; test backup, restore and rollback; verify tenant-aware RLS and constraints; record rollout order | Migration and rollback plan |
| 9.5 | Implement observability and operations: structured logs without secrets or unnecessary personal data, health endpoints, metrics, alerting, job failure monitoring, email queue dispatcher heartbeat/queue depth/oldest pending/delivery failure/dead-letter alerts, cache hit/miss/eviction/invalidation metrics, localization coverage and legal-rule version/approval audit; audit review and support access audit; add import/export queue depth, failure and progress alerts | Monitoring and runbooks |
| 9.6 | Complete security hardening: HTTPS, headers, rate limits, MFA/recovery policy, secret rotation, privileged-account controls, dependency patching, queue content/credential protection, cache cross-tenant/secret checks, legal-rule tamper evidence, file upload controls, import file validation/malware handling, export download expiry and vulnerability assessment | Security sign-off |
| 9.7 | Prepare operations runbooks: tenant onboarding, provisioning, suspension/reactivation, SMTP change, email queue dispatcher stalled/backlog/dead-letter handling and manual retry/cancel, cache clear/toggle/invalidation incident steps, localization resource/template publication and fallback, Bangladesh legal rule publication/legal review/rollback, backups, restore, incident response, secret rotation, release and rollback; bulk import recovery, stalled job handling, export retention and module enable/upgrade | `aidlc-docs/operations/` runbooks |
| 9.8 | Run UAT with the agreed scenarios: new tenant onboarding in Bangla/English, employee join and invitation queued then delivered by scheduled dispatcher (no direct SMTP), branch approval with self-approval refusal, SMTP change with secret handling and test email queued/delivered, employee transfer with historical integrity, temporary support access, cross-tenant denial, bulk import with validation/dry run/error report/partial failure and authorized export download, Bangla/English email/PDF/export verification, Bangladesh labour-law rule effective-date/minimum/statutory-calendar scenario, and cache hit/invalidation behavior; obtain qualified Bangladesh legal/compliance sign-off for legal rule packs | UAT sign-off and legal sign-off |
| 9.9 | Run `bmad-retrospective` for completed epics; address follow-ups; prepare release notes and the go-live checklist | Retrospective and release notes |
| 9.10 | Confirm the mandatory pre-release `agy` verification sweep on the complete BMAD document set and release evidence is complete (rerun if any document changed since the last sweep); resolve valid findings per the gate rule and re-verify. Obtain explicit release readiness approval; tag the release; deploy to production; run post-release verification (health, readiness, tenant onboarding smoke, sign-in, local-email queue dispatch smoke with no direct send, Bangla/English smoke, cache smoke, legal-rule check, audit write, backup check, module manifest check, import/export smoke); monitor; roll back if a release criterion fails | Production release and post-release report with final `agy` evidence |

**Exit:** production release approved and live; monitoring, backup and runbooks verified; release tagged; module registration and bulk import/export operations verified; Bangladesh labour-law legal review, Bangla/English localization, queued email dispatcher, cache behavior and `agy` verification evidence verified; handover complete.

### Phase 10 - Handover, continuous improvement and support

| Step | Work | Output |
|---|---|---|
| 10.1 | Hand over architecture, ADRs, ERD, runbooks, support access governance and operational ownership | Handover pack |
| 10.2 | Schedule access reviews, dependency updates, backup restore tests, DR exercises, secret rotation and retention reviews | Operations calendar |
| 10.3 | Use `bmad-retrospective` and `bmad-agent-po` to replan the next initiative based on release evidence | Next-wave plan |

---

## 8. Document deliverables and ownership

| Document | BMAD specialist / skill | Template | AI-DLC stage | Path | Gate |
|---|---|---|---|---|---|
| BRD | Mary (`bmad-agent-analyst`) | `brd` | Requirements Analysis | `aidlc-docs/inception/requirements/brd.md` | Requirements |
| PRD | John (`bmad-agent-pm`) | `prd-program` (or `prd`) | Requirements Analysis | `aidlc-docs/inception/requirements/prd.md` | Requirements |
| SRS | John (`bmad-agent-pm`) | `srs` | Requirements Analysis | `aidlc-docs/inception/requirements/srs.md` | Requirements |
| Requirements question file | AI-DLC with BMAD inputs | AI-DLC question format | Requirements Analysis | `aidlc-docs/inception/requirements/requirement-verification-questions.md` | Requirements |
| Decision register | John / Winston | `decision-record` | Requirements and Design | `aidlc-docs/inception/requirements/decisions.md` and ADRs | Requirements / Design |
| Personas | Sally (`bmad-agent-ux-designer`) | UX/persona guidance | User Stories | `aidlc-docs/inception/requirements/personas.md` | Stories |
| Epics | Sofia (`bmad-agent-po`) | Ticket tree / epic | User Stories | `aidlc-docs/inception/requirements/epics.md` | Stories |
| User stories and acceptance criteria | Sofia (`bmad-agent-po`) | Story and AC | User Stories | `aidlc-docs/inception/requirements/user-stories.md` | Stories |
| QA checkpoints | Sofia (`bmad-agent-po`) | QA checkpoint | User Stories | `aidlc-docs/inception/requirements/qa-checkpoints.md` | Stories |
| Story assessment and plan | Sofia / AI-DLC | AI-DLC plan | User Stories | `aidlc-docs/inception/plans/user-stories-assessment.md`, `story-generation-plan.md` | Stories |
| Execution plan | AI-DLC, reviewed with `bmad-review` | AI-DLC execution plan | Workflow Planning | `aidlc-docs/inception/plans/execution-plan.md` | Workflow Planning |
| Architecture | Winston (`bmad-agent-architect`) | `arch-enterprise` or `arch-spine`, `solution-design` | Application Design | `aidlc-docs/inception/application-design/architecture.md` | Design |
| Engineering standards | Winston (`bmad-agent-architect`) | Solution design / standards | Application Design | `aidlc-docs/inception/application-design/engineering-standards.md` (SOLID, repository, Unit of Work, unit testing, no direct SMTP, localization, legal-rule effective-dating/minimum enforcement, cache rules) | Design |
| Module extension contract | Winston with Sofia | Architecture / module manifest | Application Design | `aidlc-docs/inception/application-design/module-contract.md` | Design |
| Bulk import/export design | Winston with Sofia | Solution design | Application Design | `aidlc-docs/inception/application-design/bulk-import-export-design.md` | Design |
| Email queue and dispatcher design | Winston (`bmad-agent-architect`) | Solution design / sequence diagram | Application Design | `aidlc-docs/inception/application-design/communication-email-queue-design.md` | Design |
| Localization design | Winston (`bmad-agent-architect`) | Solution design / architecture | Application Design | `aidlc-docs/inception/application-design/localization-design.md` | Design |
| Caching design | Winston (`bmad-agent-architect`) | Solution design / NFR design | Application Design | `aidlc-docs/inception/application-design/caching-design.md` | Design |
| Bangladesh labour-law compliance design | Winston (`bmad-agent-architect`) | Solution design / decision record | Application Design | `aidlc-docs/inception/application-design/bangladesh-labor-law-design.md` | Design |
| `agy` verification evidence and issue log | antigravity-cli (`agy`) plus owning BMAD specialists | Print-mode verification output + issue log | Every BMAD document batch before gate | `aidlc-docs/reviews/agy/` (`issue-log.md`, dated outputs) | Every document gate |
| UML diagrams | Winston | Architecture diagrams | Application Design | Included in `architecture.md`, with Mermaid and text fallback | Design |
| ERD schema diagram | Winston | ERD | Application Design | `aidlc-docs/inception/application-design/erd.md` | Design |
| ADRs | Winston | `decision-record` | Application Design | `aidlc-docs/inception/application-design/adr/` | Design |
| API design and OpenAPI | Winston | `api-design` | Application Design / Construction | `aidlc-docs/inception/application-design/api-design.md`, `docs/api/openapi.yaml` | Design and Build |
| Security review | Winston | `security-review` | Application Design / Build and Test | `aidlc-docs/inception/application-design/security-review.md` | Design and Build |
| Unit plan and unit maps | Sofia and AI-DLC | Unit plan | Units Generation | `aidlc-docs/inception/plans/unit-plan.md`, unit maps | Units |
| Code generation plans | AI-DLC with `bmad-build` | Per-unit plan | Construction | `aidlc-docs/construction/plans/{unit}-code-generation-plan.md` | Per unit |
| Build and test instructions | AI-DLC, `bmad-build` | AI-DLC build-and-test | Build and Test | `aidlc-docs/construction/build-and-test/` | Build and Test |
| Architecture and design tests | `bmad-build` with review | Architecture test suite | Build and Test | `tests/architecture/` plus `aidlc-docs/construction/build-and-test/architecture-test-instructions.md` | Build and Test |
| Bulk import/export test evidence | `bmad-build` | Test plan and report | Build and Test | `aidlc-docs/construction/build-and-test/bulk-import-export-tests.md` | Build and Test |
| Production readiness | Winston | `production-readiness` | Operations readiness | `aidlc-docs/operations/production-readiness.md` | Release |
| Operations runbooks | Winston with delivery team | Runbook | Operations readiness | `aidlc-docs/operations/` | Release |
| Traceability matrix | Sofia (`bmad-agent-po`) | Trace matrix | Continuous | `aidlc-docs/inception/plans/trace-matrix.md` | Every gate |

Recommended convention: every business and design document records the authoring BMAD specialist or skill in its header (for example, `BMAD agent: Mary`) and the AI-DLC stage that produced it.

---

## 9. Traceability and ID conventions

| Artifact | ID format | Example |
|---|---|---|
| Business requirement | `BR-xx` | `BR-03` |
| Product feature | `F-xx` or `PRD-xx` | `F-12` |
| Functional requirement | `FR-<AREA>-xx` | `FR-TEN-04`, `FR-MOD-01` (module contract), `FR-IEX-01` (bulk import/export), `FR-LGL-01` (Bangladesh labour-law/jurisdiction), `FR-LOC-01` (localization), `FR-COM-01` (queued email), `FR-CCH-01` (caching) |
| Non-functional requirement | `NFR-xx` or `NFR-<AREA>-xx` | `NFR-07`, `NFR-LGL-01`, `NFR-LOC-01`, `NFR-COM-01`, `NFR-CCH-01` |
| Requirement amendment | `AMD-xx` | `AMD-01` to `AMD-05` |
| `agy` verification finding | `AGY-xxx` | `AGY-001` |
| Epic | `EP-xx` | `EP-04` |
| User story | `US-xx` | `US-18` |
| Acceptance criterion | Nested under story, numbered | `US-18 AC-2` |
| QA checkpoint | `QA-xxx` | `QA-042` |
| Decision | `D-xx` / `ADR-xx` | `D-05`, `ADR-003` |
| Test | `Method_WhenCondition_ExpectOutcome` | `Eligibility_WhenDocumentExpiresTodayDhaka_IsValid` style |

The trace matrix has one row per user story and columns for business requirement, PRD feature, SRS functional and non-functional requirements, epic, QA checkpoints, planned test names, architecture component, ERD table or entity, unit and release phase. Every story must map upward to a requirement and downward to at least one named test.

---

## 10. Open decisions register

These decisions must be answered before the phase shown. The recommendation column is a starting position for BMAD discussion, not a final choice.

| ID | Decision | Needed by | Recommendation / notes |
|---|---|---|---|
| D-01 | MVP boundary: whole platform or first wave I-1 and I-2 | Requirements Analysis (PRD) | Program PRD for the whole platform, first delivery wave I-1 and I-2 |
| D-02 | Tenant isolation: shared database with tenant column and row-level security, database per tenant, or hybrid | Requirements Analysis and Architecture | Shared SQL Server with `TenantId`, EF filter, RLS and tenant-aware cache/jobs/storage; revisit for enterprise tenants |
| D-03 | Identity and tenant membership: central identity, login by email or employee ID, tenant selection, invitation flow | Requirements Analysis | Central identity with tenant memberships; explicit active-tenant selection; invitation-based activation |
| D-04 | User versus employee ownership: platform owns identity/membership; HR owns employment data; who owns organization assignment | Requirements Analysis and Architecture | Platform owns user, membership and organization identifiers; HR owns employee details; `EmployeeOrganizationAssignment` references both |
| D-05 | Effective dating: temporal tables, history tables, bitemporal queries and as-of rules | Architecture | Database-enforced history with as-of query services; never overwrite historical assignments |
| D-06 | Authorization model: RBAC, permissions, data scopes, ABAC and approval authority | Requirements Analysis and Architecture | RBAC plus resource/action permissions plus data scopes plus contextual rules; server-side enforcement |
| D-07 | Configuration model: scope inheritance, validation, versioning, approval, cache invalidation | Requirements Analysis and Architecture | Platform, tenant, branch, module, user levels with declared scope, versioning and non-overridable platform minimums |
| D-08 | Secret storage, hosting and data residency | Requirements Analysis and Architecture | Secret manager in production; environment/user secrets locally; hosting choice confirmed with Bangladesh preference, legal/data-residency review and resilience targets; queue content/credentials and cache secrets protected |
| D-09 | Workflow engine scope: definition format, versioning, approval levels, delegation, escalation, simulation | Requirements Analysis and Architecture | Start with a versioned definition and approval/delegation engine for core approvals; defer advanced simulation if needed |
| D-10 | Communication scope: SMTP first; SMS, push and in-app channels | Requirements Analysis and PRD | SMTP and email templates in the first wave, delivered **only** through the database email queue and configurable scheduled dispatcher (AMD-03/D-29: default every 1 minute, configurable; no direct SMTP; retries/attempts/dead-letter/admin queue); Bangla/English templates; other channels phased by entitlement |
| D-11 | Subscription and billing: build or integrate | Requirements Analysis and PRD | Integrate or defer billing; the core platform needs entitlements and plan metadata, not a full billing engine in the first wave |
| D-12 | API and integration scope: OAuth clients, webhooks, API keys, rate limits | Requirements Analysis and PRD | Secure API client and webhook foundation; defer marketplace-style integrations |
| D-13 | Localization and search depth: Bangla collation, business calendars, permission-filtered indexing | Requirements Analysis and Architecture | **AMD-02:** Bangla (`bn-BD`) and English (`en`) first-class and extensible; tenant default + user preference + fallback; Bangla/English UI, notifications, templates, PDFs, reports, exports; BST/BDT defaults; optional Bangla numerals; Unicode normalization, Bangla-aware collation/search, Bangla fonts; resource dictionaries cached with invalidation; confirm index technology |
| D-14 | NFR targets: availability, latency by operation, throughput, RPO, RTO, scale | Requirements Analysis and SRS | Baseline 99.9 percent availability, 95 percent of requests under 2 seconds refined by operation, RPO 1 hour, RTO 4 hours, about 2,000 concurrent users; add cache hit-rate/database-call reduction and email queue dispatch latency/throughput targets |
| D-15 | Data governance: retention periods, legal hold, export format, deletion and portability | Requirements Analysis and Operations | Define per data class before build; tenant export as structured package; deletion with legal hold override |
| D-16 | Support access governance: who approves, time limits, scope, audit | Requirements Analysis and Architecture | Explicit tenant-approved, purpose-specific, time-limited, least-privilege, audited and revocable support access |
| D-17 | Audit tamper resistance: append-only permissions, hash chain, WORM or external retention | Architecture | Append-only database permissions and immutable export to retention storage; no update or delete API |
| D-18 | Document upload safety: allowed types, size limits, malware scanning, storage isolation | Architecture | Scan before availability, tenant-scoped storage, configurable size/type limits |
| D-19 | Number sequence policy: allowed gaps and statutory rules | Architecture | Tenant/branch/financial-year scoped sequences with concurrency-safe allocation; gap policy per document type and versioned statutory rule metadata |
| D-20 | Repository visibility and release access model | Phase 0 and release | Confirm team policy before publishing any repository or artifact |
| D-21 | Persistence pattern: repository per aggregate plus Unit of Work with EF Core in Infrastructure | Architecture | Repository interfaces in Domain/Application; EF Core implementations in Infrastructure; no DbContext leakage, no generic repository and no business logic in repositories |
| D-22 | Module extension contract: manifest fields, extension points, data ownership, migrations, permissions, navigation, jobs and events | Requirements Analysis and Architecture | Module manifest plus contracts; module owns its tables and migrations; no direct access to another module's internals; enforced by architecture tests |
| D-23 | Engineering enforcement: SOLID rules, architecture tests and mandatory unit test policy | Architecture and Build and Test | Architecture tests for dependency direction and module isolation; unit tests mandatory per story; repository/Unit of Work integration tests; coverage floors |
| D-24 | Bulk import/export formats, modes and limits: CSV/XLSX, all-or-nothing vs partial success, file and row limits, background threshold | Requirements Analysis and Architecture | CSV/XLSX templates first; explicit mode per import; streaming and chunked jobs; configurable limits; clear accepted/rejected report |
| D-25 | Bulk import/export security and operations: templates, dry run, idempotency, error report, malware scan, export expiry, audit, retention | Requirements Analysis and Architecture | Dry run and validation before write; idempotent batches; row/field error report; tenant/permission checks; expiring authorized downloads; full audit |
| D-26 | Future module enablement and upgrade path: entitlement, module migrations, compatibility checks and contract tests | Architecture and Release | Each module has version, dependencies, minimum platform version, migration and contract tests; enablement is entitlement-aware and audited |
| D-27 | Bangladesh jurisdiction and labour-law compliance framework and legal rule pack ownership | Requirements Analysis and Architecture (locked by AMD-01) | Default `BD`, `BDT`, `Asia/Dhaka`, `bn-BD`/`en`; versioned effective-dated legally reviewed rule packs covering Bangladesh Labour Act 2006, Labour Rules 2015 as amended, minimum wage and sector-specific obligations; statutory calendars/templates/numbering/documents; framework in Core Platform, detailed HR/Payroll rule execution in future module via contracts; qualified Bangladesh legal review before production; no hardcoded rules and no tenant setting below legal minimum |
| D-28 | Multilanguage architecture and resource governance | Requirements Analysis and Architecture (locked by AMD-02) | Bangla and English first-class, additional languages extensible; module-owned versioned localization resources; language resolution user/request -> tenant default -> English; localized UI/validation/notifications/emails/PDFs/reports/exports; Bangla fonts/Unicode/search; missing-key CI checks; locale never changes stored legal/financial meaning |
| D-29 | Email delivery queue, scheduled dispatcher interval and operations | Requirements Analysis and Architecture (locked by AMD-03) | All email rows persisted in `EmailQueueMessages` (or ERD-approved table) with tenant/recipient/content/locale/status/schedule/attempts/lock/idempotency metadata; no direct SMTP from request paths/modules; hosted scheduled dispatcher default every 60 seconds, configurable via validated `Communication:EmailQueue:DispatchIntervalSeconds`; batch/concurrency/retry/backoff/dead-letter/suppression/admin retry; attempt history; multi-instance safe claiming; queue observability and alerts |
| D-30 | In-memory caching strategy, key scoping and multi-instance coherence | Requirements Analysis and Architecture (locked by AMD-04) | `ICacheService` abstraction + tenant-scoped versioned keys over `IMemoryCache`; cache read-heavy low-churn reference data (localization/templates, manifests, config, entitlements, permission catalog, non-secret email metadata, org tree, lookups); explicit TTL/invalidation/single-flight/metrics/toggles; never cache secrets/tokens/mutable transactional state; direct cache use confined by architecture tests; multi-instance coherence via versioned keys/outbox events or optional distributed adapter |
| D-31 | Independent document verification gate using antigravity-cli (`agy`) | Process, every document batch before gate (locked by AMD-05) | Run `agy` print mode after BMAD generates each document batch (including Workflow Planning `execution-plan.md`) and run a mandatory pre-release sweep before Build and Test / Release Readiness; save command/prompt/output + issue log under `aidlc-docs/reviews/agy/`; log `AGY-xxx` findings; standardized gate rule: no gate approved with any unresolved valid finding (Blocking/Major fixed by owning specialist and re-verified; Minor fixed or explicitly product-owner accepted with rationale; false positives cited; waivers documented); `agy` does not replace BMAD review, AI-DLC gates or legal review |

---

## 11. Quality gates and definition of done

### 11.1 Document gate (Requirements and Stories)

- BRD, PRD and SRS reviewed by `bmad-review`; blocking findings closed.
- Every AI-DLC `[Answer]:` line complete; no blank answers.
- Every requirement has an ID, priority, statement, verification and owner.
- Every decision has choice, reason, consequence and approver.
- Every epic maps to requirements; every story maps to an epic and has at least three Given/When/Then criteria.
- Every acceptance criterion has a named test in the QA checkpoints.
- Trace matrix complete and consistent.
- Every business and design document records its BMAD author and AI-DLC stage.
- No template placeholder remains in documents.
- Amendment requirements AMD-01 to AMD-05 are explicitly traceable: `FR-LGL`, `FR-LOC`, `FR-COM`, `FR-CCH`, and `agy` evidence.
- Mandatory `agy` verification output (including command/prompt) and `aidlc-docs/reviews/agy/issue-log.md` are present for the document batch; every valid finding is resolved per the standardized gate rule (Blocking/Major fixed and re-verified; Minor fixed or explicitly product-owner accepted with rationale; false positives cited; any waiver documented) and changes were re-verified.

### 11.2 Design gate

- Architecture, UML diagrams, ERD, engineering standards, module contract, bulk import/export design, ADRs, API design and security review are complete and reviewed.
- Every architecture diagram has a text fallback; Mermaid syntax is valid.
- ERD is the schema truth and matches planned migrations table by table, including module registration, import/export tables and repository-owned aggregate boundaries.
- Tenant isolation, identity/membership, user versus employee boundary, effective dating, authorization, configuration, secrets, workflow, communication, SOLID/repository pattern, module extension contract, bulk import/export and release architecture are decided.
- Architecture tests are planned for dependency direction, module isolation, repository/Unit of Work usage, no direct SMTP outside the email adapter and direct `IMemoryCache` confinement.
- Focused designs cover the database email queue table + scheduled dispatcher (default 60s configurable, locks/retries/dead-letter/admin/observability), Bangla/English localization (resources/templates/PDF/exports/fallback/caching), in-memory caching (tenant-safe keys/TTL/invalidation/single-flight/multi-instance coherence/no secrets) and Bangladesh jurisdiction/labour-law compliance (versioned effective-dated legal rule sets, statutory calendars/documents/templates/numbering, legal review, HR/Payroll contract boundary).
- ERD includes queue/delivery-attempt/legal-rule/statutory-calendar/localization tables and version columns required for effective dating/caching.
- Design batch passed mandatory `agy` verification and every valid finding is resolved/re-verified per the standardized gate rule (issue log closed or waivers documented).
- No application code exists before this gate.

### 11.3 Unit gate

- Unit plan approved; each unit has scope, dependencies, inputs, outputs, exit criteria and requirement/story mapping.
- Ticket tree and board are populated and traceable; units cover email queue/dispatcher, localization, Bangladesh legal-rule framework and caching foundation.
- Construction order is approved.
- Workflow Planning (`execution-plan.md`) and Units (`unit-plan.md`, ticket tree/trace closure) batches passed mandatory `agy` verification and every valid finding is resolved/re-verified per the standardized gate rule.

### 11.4 Construction gate, per unit

- Functional design, NFR requirements, NFR design and infrastructure design summaries are current; the design names aggregates, repository interfaces, Unit of Work boundaries and module contract contributions.
- Code-generation plan is approved before code is written and includes SOLID, repository and unit test steps.
- Every story has code, mandatory unit tests, API/integration/UI tests as applicable and review evidence; acceptance criteria are verified.
- SOLID and dependency direction are respected; no DbContext leakage; no business logic in repositories; no direct access to another module's internals.
- No direct SMTP/provider call outside the infrastructure email adapter; every email is queued in the database table; dispatcher uses validated configurable interval with 60-second default and safe claiming/retries/attempts.
- All user-visible strings are localized in Bangla and English resources/templates; legal rule metadata is versioned/effective-dated/approved; caching uses the cache abstraction with tenant-scoped keys/invalidation and no secrets.
- Unit tests, API tests, UI tests where applicable, architecture tests, localization/legal/queue/cache tests, coverage and lint pass.
- Traceability is updated; `aidlc-state.md` and `audit.md` are current; changed design/plan documents are `agy`-verified and valid findings resolved.

### 11.5 Build and Test gate

- All unit, API, integration, UI, architecture, security and performance suites pass.
- Unit tests exist for every story and every business rule; unit tests do not touch a database, network, file system, SMTP or real clock.
- Repository implementations, EF query filters, RLS, Unit of Work transactions and background job behavior are tested against real SQL Server.
- Architecture tests prove dependency direction, module isolation, module manifest validity, repository/Unit of Work usage, no direct SMTP outside the provider adapter and direct `IMemoryCache` confinement; SOLID findings are closed.
- Bulk import/export tests cover validation, dry run, partial failure, duplicates, tenant violations, authorization, background retry, cancellation, idempotency, error report, secure download expiry and audit.
- Email queue tests prove persistence-not-sending on enqueue, dispatcher default 60-second/configurable interval, due-only dispatch, lock/lease no-duplicate across instances, retries/backoff/dead-letter, scheduled/priority, suppression/bounce, attempt history, admin cancel/retry, retention cleanup and cross-tenant isolation.
- Localization tests prove Bangla and English UI/resources, fallback chain, missing-key detection, plural/placeholder validation, formatting, Bangla search, email/PDF/export text integrity and Playwright flows in both languages.
- Bangladesh labour-law tests prove versioned effective-dated rule sets, approval/audit, minimum-rule enforcement, statutory calendar, statutory numbering gap policy and Bangla/English statutory template rendering; qualified legal/compliance sign-off is recorded.
- Cache tests prove hit avoids repository/database call, miss populates, TTL expiry, invalidation on write, disabled mode, failure fallback, tenant-key isolation, single-flight fill, no secrets cached and metrics; multi-instance coherence plan is documented/tested as designed.
- API line coverage at least 80 percent; console coverage at least 65 percent, or approved project-specific floors.
- Zero compiler warnings and zero linter findings; formatters clean.
- No known high or critical vulnerabilities in dependencies; lock files committed.
- Every acceptance criterion and edge case has a passing named test.
- Build instructions, test instructions, architecture-test instructions, bulk import/export test evidence, localization/legal/email-queue/caching test evidence, performance instructions and summary are written and reviewed.
- Mandatory pre-release `agy` verification sweep completed for the full BMAD document set and release evidence (rerun if any document changed since an earlier batch); every valid finding resolved per the gate rule and issue log closed (waivers documented if any).
- Explicit approval recorded.

### 11.6 Production readiness and release gate

- Production readiness report complete; architecture, security and operations sign-off recorded.
- Environment configuration, secret manager, tenant SMTP, storage, queue and worker verified, including `Communication:EmailQueue:DispatchIntervalSeconds` (default 60, validated) and `Platform:Cache:*` settings.
- Migrations apply to an empty and an existing database; seed includes Bangla/English localization resources and Bangladesh jurisdiction defaults; backup, restore and rollback tested; module registration and module migration/upgrade path tested.
- Health, readiness, metrics, alerts, structured logs and audit review verified; no secrets or unnecessary personal data in logs; import/export queue, failure and progress alerts verified; email dispatcher heartbeat/queue-depth/oldest-pending/dead-letter alerts and cache hit/miss/invalidation metrics verified.
- Bulk import/export operational controls verified: limits, background chunking, retry, cancellation, error report retention, export expiry, malware scanning and audit.
- Email delivery controls verified: all messages queued in database table, no inline SMTP, scheduled dispatcher default 1 minute configurable, retries/backoff/dead-letter, manual retry/cancel audited, attempt history, queue retention and monitoring.
- Localization controls verified: Bangla and English complete for required scopes, missing-key CI check, resource/template publication and cache invalidation, Bangla PDF/export rendering, user/tenant language resolution.
- Bangladesh labour-law/Jurisdiction controls verified: versioned effective-dated legal rule sets, legal review/approval sign-off, statutory calendar/templates/numbering, no tenant override below legal minimum, audit/tamper evidence.
- Caching controls verified: tenant-safe keys, TTL/invalidation, no secrets cached, disable/toggle runbook, multi-instance coherence behavior, hit/miss metrics and measured reduction in unwanted DB calls.
- UAT scenarios passed: tenant onboarding (Bangla/English), employee join and invitation queued then delivered by dispatcher, branch approval with self-approval refusal, SMTP change with secret handling and queued test email, employee transfer with historical integrity, temporary support access, cross-tenant denial, bulk import with validation/dry run/partial failure and authorized export download, Bangladesh labour-law statutory scenario, Bangla/English document/export scenario and cache invalidation scenario.
- Mandatory pre-release `agy` verification sweep completed for the complete BMAD document set and release evidence (rerun if any document changed since an earlier batch); every valid finding resolved per the standardized gate rule; issue log closed (waivers documented if any).
- Release notes, rollback plan, support access process and data retention/export process ready; `agy` verification evidence and issue log closed for all document batches.
- Release tagged; post-release smoke checks pass (including local email queue dispatch no-direct-send smoke, Bangla/English smoke, cache smoke, legal-rule check); monitoring stable; module manifest and extension-point checks pass.
- `bmad-retrospective` completed and follow-ups assigned.

---

## 12. BMAD execution protocol and prompts

Use fresh chats per specialist as BMAD requires. Record the results in the AI-DLC artifacts and update state and audit at every gate.

| When | Invocation | Purpose |
|---|---|---|
| Phase 0 | Verify antigravity-cli with `agy -p "Reply with exactly: AGY_OK" --output-format text`; record executable, version/availability and log under `aidlc-docs/` or tool report | Independent verifier readiness; if unavailable mark gates blocked and report |
| Phase 0 | Invoke the `bmad` skill and run setup for `ERP_net_23`, installing `method` and `core-tools` | Repository BMAD setup |
| Phase 0 | Invoke `bmad-project-context` | Refresh/verify existing lean `AGENTS.md` |
| Phase 0 | Invoke `bmad-shard-pro` on `ERP_Core_Platform_Foundation_Knowledge.md` | Line-indexed TOC or shards for 57 KB document |
| Phase 2 | Invoke `bmad-agent-analyst` (Mary) in a fresh chat with the BRD template, knowledge document and requirement amendments | BRD including Bangladesh jurisdiction/labour-law, localization, queued email and caching business requirements |
| Phase 2 | Invoke `bmad-agent-pm` (John) in a fresh chat with `prd-program` (or `prd`), the BRD, knowledge document and amendments | PRD including labour-law, localization, email-queue and caching journeys/features |
| Phase 2 | Invoke `bmad-agent-pm` (John) with the `srs` template, the PRD, BRD, knowledge document and amendments | SRS with FR-LGL/FR-LOC/FR-COM/FR-CCH, `agy` verification process and decisions |
| Phase 2 and Design | Invoke `bmad-review` on the BRD, PRD, SRS and architecture | Independent review findings |
| After every BMAD batch (before gate) | Run `agy -p <verification prompt> --print-timeout 15m --output-format text` from repo root; save command/prompt/raw output under `aidlc-docs/reviews/agy/`; log findings in `aidlc-docs/reviews/agy/issue-log.md`; resolve every valid finding per gate rule with owning BMAD specialist and re-run `agy` | Independent `agy` verification, `AGY-xxx` issue log, re-verification evidence |
| Phase 2 or Design | Invoke `bmad-party-mode` or `bmad-advanced-elicitation` for contested decisions | Multi-persona decision debate or named critique revision |
| Phase 3 | Invoke `bmad-agent-ux-designer` (Sally) in a fresh chat for personas and admin UX where UI is in scope | Personas and UX guidance |
| Phase 3 | Invoke `bmad-agent-po` (Sofia) in a fresh chat for epics, user stories with acceptance criteria, QA checkpoints and the trace matrix | Delivery slices |
| Phase 5 | Invoke `bmad-agent-architect` (Winston) in a fresh chat with `arch-enterprise` or `arch-spine`, `solution-design`, `decision-record`, `api-design` and `security-review`; add engineering standards, module contract, bulk import/export design, email-queue design, localization design, caching design and Bangladesh labour-law compliance design | Architecture, UML, ERD, engineering standards, module contract, bulk I/E, email-queue, localization, caching and labour-law designs, ADRs, API, security |
| Phase 6 | Invoke `bmad-agent-po` (Sofia) to slice the ticket tree and unit plan, including module extension, bulk import/export, Bangladesh legal-rule framework, localization, email-queue dispatcher and caching units, and validate traceability | Units and ticket tree |
| Phase 7 | For each story, open a fresh chat with `bmad-build`; instruct it to apply SOLID, repository/Unit of Work rules, module contracts, no-direct-SMTP, localization resources, legal-rule handling, safe caching and mandatory unit tests; use `bmad-code-review` afterwards to reject missing tests or boundary violations | Implementation and review |
| Phase 8 | Use `bmad-qa-generate-e2e-tests` where the existing harness needs additional API or UI coverage; include import/export, module contract, Bangla/English localization, labour-law, email queue dispatcher and caching flows | E2E and API test coverage for working features |
| Phase 9 | Invoke `bmad-agent-architect` with `production-readiness` and `migration-plan`; use `bmad-retrospective` per completed epic; verify module enable/upgrade, bulk import/export, labour-law/sign-off, localization, email queue dispatcher and caching runbooks | Readiness, release and closure |
| Continuous | Use `bmad-deep-recon` for cited standards or vendor research; `bmad-review` before gates; `bmad-shard-pro` for any large document | Supporting quality and evidence |

Rules for prompts:

- Give the specialist the approved upstream artifacts and the sharded knowledge document; do not ask it to invent decisions that belong to an earlier gate.
- Ask for explicit open questions and decision records rather than silent assumptions.
- Ask the specialist to state traceability IDs in its output.
- Ask the architect to cite SOLID, repository/Unit of Work, module boundary, no-direct-SMTP, localization, cache and legal-rule decisions in the design and ADRs.
- Ask the PO to create stories and acceptance criteria for bulk import/export (validation, dry run, partial failure, error reports, authorization, background processing), module registration/enablement, Bangladesh labour-law/jurisdiction compliance, Bangla/English localization, email queue + scheduled dispatcher and caching.
- Give every BMAD specialist the requirement amendments `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` and instruct them that AMD-01 to AMD-05 are binding and must be traced by ID; forbid direct SMTP, hardcoded user-visible strings, hardcoded labour-law rules, tokens/secrets in cache and bypassing the `agy` verification gate.
- Ask `bmad-build` to write unit tests for every business rule before or with the implementation, and ask `bmad-code-review` to verify SOLID, repository usage, module isolation, no direct SMTP, localization coverage, legal-rule handling, cache safety and test completeness.
- After every BMAD document batch, run `agy` verification per section 4.4 / AMD-05, record findings as `AGY-xxx` in `aidlc-docs/reviews/agy/issue-log.md`, resolve every valid finding per the standardized gate rule with the owning specialist and re-verify before gate approval.
- Bring unresolved decisions back to the decision register and the AI-DLC question file.
- Do not run multiple specialists inline in one chat; hand off artifacts by file path.

---

## 13. AI-DLC state and audit protocol

`aidlc-docs/aidlc-state.md` tracks:

- Project information and project type (greenfield).
- Workspace state and code-free status.
- Extension configuration decisions.
- Stage progress for INCEPTION, CONSTRUCTION and OPERATIONS.
- Inception artifacts table and approval gates.
- Locked decisions list.
- Next step and approver pending.

`aidlc-docs/audit.md` is append-only and records for every event:

- Timestamp in ISO 8601.
- Stage and context.
- The complete raw user input, never summarized.
- The AI response or action taken.
- Approval prompts and approval responses with the approver.

Question files use the AI-DLC format with lettered options, an Other option and an `[Answer]:` line. No blank answer is acceptable.

The AI-DLC stage checkboxes stay unchecked until the corresponding gate is explicitly approved. The project does not create application code, migrations or solution skeleton files before the Application Design and Units Generation gates pass.

---

## 14. Indicative milestones

| Milestone | Scope | Exit evidence |
|---|---|---|
| M0 - Repository ready | Phase 0 and Phase 1 | Rules and BMAD installed, `agy` availability/readiness recorded, AGENTS.md, state/audit, tool report, sharded knowledge document, amendments referenced |
| M1 - Requirements baseline | Phase 2 | BRD, PRD, SRS, decisions and question file approved; BMAD review and `agy` verification findings closed/resolved; trace matrix v1; AMD-01 to AMD-05 traced |
| M2 - Stories and plan | Phase 3 and Phase 4 | Personas, epics, stories with AC (including module, bulk import/export, labour-law, localization, email-queue and caching stories), QA checkpoints, execution plan approved; `agy` verification closed; trace matrix v2 |
| M3 - Design baseline | Phase 5 | Architecture, UML, ERD, engineering standards, module contract, bulk import/export design, email-queue, localization, caching, Bangladesh labour-law designs, ADRs, API design, security review approved; `agy` verification closed; design gate recorded |
| M4 - Units and first build wave | Phase 6 and first units of Phase 7 | Unit plan, ticket tree, I-1 and I-2 units built, tested and approved; module/bulk/compliance/localization/queue/caching units scheduled; `agy` verification of Units batch closed |
| M5 - Remaining units | Phase 7 | All approved units built, tested and recorded, including module extension framework, shared bulk import/export framework, Bangladesh legal-rule framework, localization and email queue dispatcher/caching foundation |
| M6 - Build and Test gate | Phase 8 | All suites, unit tests, architecture tests, bulk import/export, localization, legal-rule, email-queue dispatcher and caching tests, coverage, lint, security and performance evidence approved; pre-release `agy` sweep closed |
| M7 - Production release | Phase 9 | Readiness report, UAT (including import/export, localization, labour-law, queue and module checks), legal sign-off, pipeline, migrations, backups, monitoring, runbooks, release tag and post-release verification |
| M8 - Handover and retrospective | Phase 10 | Handover pack (including localization/legal/queue/cache runbooks and `agy` evidence), retro actions, operations calendar and next-wave plan |

Durations are set after the Requirements and Units gates, once scope, team capacity and the MVP boundary are agreed.

---

## 15. Release and production checklist

- [ ] BRD, PRD and SRS approved; all decisions recorded; all AI-DLC questions answered.
- [ ] Personas, epics, stories and acceptance criteria approved; every criterion has a named test.
- [ ] Execution plan (Workflow Planning batch `agy`-verified), architecture, UML, ERD, engineering standards, module contract, bulk import/export design, email-queue/localization/caching/Bangladesh-labour-law designs, ADRs, API design and security review approved.
- [ ] Every BMAD document batch has `agy` verification evidence and a closed or waiver-documented `AGY-xxx` issue log; re-verification evidence attached.
- [ ] ERD matches migrations table by table, including module registration, import/export, email queue/delivery attempts, localization resources, legal rule sets/statutory calendars and cache-version fields.
- [ ] Unit plan and ticket tree approved; all units complete with recorded approvals, including module extension framework, bulk import/export, legal-rule framework, localization, email queue dispatcher and caching.
- [ ] Code-generation plans approved before code; all stories implemented and reviewed against SOLID, repository/Unit of Work and module boundaries.
- [ ] Every story has mandatory unit tests for its business rules; unit tests do not touch a database, network, file system, SMTP or real clock.
- [ ] Repository implementations, EF query filters, RLS, Unit of Work transactions and background job behavior tested against real SQL Server.
- [ ] Architecture tests prove dependency direction, module isolation, module manifest validity, repository/Unit of Work usage, no direct SMTP outside the email provider adapter and direct `IMemoryCache` confinement.
- [ ] All unit, API, integration, UI, architecture, bulk import/export, localization, labour-law, email-queue, caching, security and performance tests pass.
- [ ] Bulk import/export verified: templates, validation, dry run, partial failure, duplicates, tenant checks, authorization, error reports, retries, cancellation, idempotency, secure export expiry and audit.
- [ ] Module enable/upgrade path and contract tests verified; a new module can register without editing core internals.
- [ ] API coverage and console coverage meet the agreed floors; linters and formatters clean.
- [ ] No known high or critical dependency vulnerabilities; lock files committed.
- [ ] Tenant isolation verified: EF filter, RLS, cache, jobs, storage, search, reports, exports and background workers.
- [ ] Authentication, MFA/recovery, session revocation, lockout and privileged-account controls verified.
- [ ] Authorization verified on every API and background path, not only in the UI.
- [ ] Secrets only in the secret manager; no secrets in source, logs, images or history; rotation tested.
- [ ] Email queue verified: every email persisted to the database queue table (no inline SMTP), scheduled dispatcher default 60-second/configurable interval, locks/no duplicates, retries/backoff/dead-letter, attempts, suppression/bounce, admin retry/cancel audited, queue retention and monitoring.
- [ ] Bangla/English localization verified: complete resources/templates, fallback chain, no hardcoded user-visible strings, Bangla search/fonts/PDF/export integrity, missing-key CI check, localized notifications/emails and Playwright flows in both languages.
- [ ] Bangladesh jurisdiction/labour-law verified: versioned effective-dated legally reviewed rule sets, statutory calendars/documents/templates/numbering, no tenant override below mandatory legal minimum, audit and qualified legal/compliance sign-off.
- [ ] In-memory caching verified: tenant-scoped keys, hit avoids unwanted DB calls, TTL/invalidation, single-flight, no secrets cached, disabled/toggle behavior, metrics, multi-instance coherence plan and tests.
- [ ] Effective dating and historical integrity verified on transfers, legal rules and reporting.
- [ ] Configuration versioning, rollback, cache invalidation and non-overridable platform minimums verified.
- [ ] Audit append-only, tamper-resistant and retained per policy.
- [ ] Migrations tested on empty and existing databases; backup, restore and rollback tested.
- [ ] Monitoring, alerts, health checks and job failure visibility in place (including email dispatcher heartbeat/backlog/dead-letter and cache metrics).
- [ ] UAT scenarios signed off; support access process tested; data export and retention process ready; legal/localization/queue/cache scenarios included.
- [ ] Release tagged; deployment complete; post-release smoke checks pass; monitoring stable.
- [ ] Retrospective completed; handover pack delivered.

---

## 16. Risks and mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| Scope is too large for the first release | Late delivery and shallow quality | Program PRD plus first wave I-1 and I-2; defer non-MVP capabilities by entitlement |
| Tenant isolation model decided late | Rework across data, cache, storage, jobs and reports | Decision D-02 and security review in Requirements and Design before code |
| Effective dating and historical integrity are underestimated | Wrong historical reports and approvals | Decision D-05, temporal schema in ERD, dedicated tests and design prototype |
| Authorization is reduced to roles only | Record-level and contextual leaks | RBAC plus permissions plus data scopes plus ABAC plus approval authority tests |
| Secrets or SMTP credentials leak | Security incident and compliance failure | Secret references only, vault in production, masking, rotation and history scan |
| Workflow engine scope expands | Delivery delay | Versioned approval engine for core workflows first; defer advanced simulation and integrations |
| Knowledge document is too broad for agent context | Lost detail and inconsistent outputs | `bmad-shard-pro` and section-indexed handoffs; approved decisions as source of truth |
| Gates are bypassed under delivery pressure | Plan-before-code and traceability fail | AI-DLC state and audit updated at every gate; explicit approvals; no code before design gate |
| NFR targets are not measurable per operation | Weak performance and DR evidence | Refine targets in SRS; performance and DR test instructions in Build and Test |
| Data retention, export and legal hold are unspecified | Compliance and exit risk | Decision D-15 before build; operations runbook before release |
| Repository pattern becomes a leaky generic abstraction | Business logic in queries, hard testing, coupled infrastructure | Repository per aggregate, Unit of Work, read projections, architecture review and repository integration tests |
| SOLID and unit tests are skipped under delivery pressure | Rigid modules and regressions | Mandatory unit test gate per story, SOLID review in `bmad-code-review`, architecture tests and coverage floors |
| Future modules become coupled to core internals | Platform cannot be extended cleanly | Module manifest and contract, module-owned data and migrations, architecture tests and contract tests |
| Bulk import exhausts memory, database or worker capacity | Outages and failed imports | Streaming/chunking, configurable row/file/concurrency limits, background worker, retry/backoff, progress and alerts |
| Bulk import/export crosses tenants or leaks sensitive fields | Data breach | Validated tenant context per row and job, permission and scope re-check, export authorization, field policy and audit |
| Import errors are opaque or partial writes are silent | Corrupt business data | Dry run, row/field error report, explicit all-or-nothing or partial-success mode, batch audit and idempotency |
| Bangladesh labour-law rules are hardcoded, outdated or unapproved | Legal non-compliance, penalties, wrong employee entitlements and statutory reports | Versioned effective-dated legal rule packs with legal review sign-off, mandatory-minimum validation, statutory calendar/template/numbering hooks, effective-dating tests and legal-rule change audit; legal disclaimer in docs |
| Bangla/English localization is incomplete or drifts | Users cannot use the system reliably in Bangla; statutory documents invalid | Module-owned versioned resources/templates, missing-key CI/build failure, locale fallback, both-language acceptance tests, Playwright checks, font/Unicode verification and translation governance |
| Email is sent inline or dispatcher misses/stalls/duplicates | Lost notifications, duplicate sends, blocked requests, provider outage impact | Database queue table as source of truth, no direct SMTP by architecture test, scheduled dispatcher default 60s configurable with lock/lease, retry/backoff/dead-letter, attempt history, queue monitoring/alerts and queue operations runbook |
| In-memory cache leaks across tenants, serves stale data or caches secrets | Data breach, wrong authorization/configuration/legal decisions, compliance failure | Tenant-scoped versioned keys, no secrets, explicit invalidation on writes, short TTLs where appropriate, cache abstraction/tests including cross-tenant isolation and single-flight, multi-instance coherence design, metrics and disable toggle |
| `agy` verification is skipped or findings are ignored | Document defects reach gates and code, inconsistent traceability or missing mandatory requirements | Mandatory `agy` run after every BMAD batch and mandatory pre-release sweep; dated evidence (command/prompt/output) and `AGY-xxx` issue log; owning agent fixes and re-verification; standardized gate rule: no gate approved with any unresolved valid finding (Blocking/Major fixed/re-verified; Minor fixed or explicitly product-owner accepted; false positives cited; waivers documented) |
| Legal claims in generated rules/documents are mistaken for legal advice | Wrong compliance posture | Require cited sources and qualified Bangladesh legal review sign-off; keep legal policy content configurable and versioned; mark documents as not legal advice |

---

## 17. Approval

| Gate | Approver | Date | Status |
|---|---|---|---|
| This work plan | Product owner / delivery lead | | Pending |
| Requirements Analysis | | | Pending |
| User Stories | | | Pending |
| Workflow Planning | | | Pending |
| Application Design | | | Pending |
| Units Generation | | | Pending |
| Build and Test | | | Pending |
| Production release | | | Pending |

---

**End of work plan.**
