# Full Execution Pipeline - CRM Quotations & Deal Management Module (AI-DLC + BMAD + ERP_net_23)

> **Status:** Working delivery runbook, updated 2026-12-19 — **Branch:** `feature/crm-quotations-module`
> **IMPORTANT:** This is an internal execution runbook, not a product requirement document. Archive working docs outside the repository before public release if the release policy forbids extra working docs.
> **Companion execution plan:** `docs/CRM_Quotations_Deal_Management_Execution_Plan.md` (v1.1 — scope, architecture, units, bulk dummy data, test-server runbook, DoD)
> **BMAD prompts:** complete copy-paste prompts for every BMAD step are collected in **Section 25 (Prompt Appendix)**; the AI-DLC start prompt is in **Section 9**; mandatory `agy` verification prompt is in **Section 3.3**.
> **Primary requirement input:** `docs/CRM_Quotations_Deal_Management_Complete.md` (Revision 0.2 governs; Appendix Z is traceability history only)
> **Existing platform baseline:** completed ERP Core Platform on `main` at `91d4b9c` plus later branch commits; verify exact branch HEAD in Phase 0. This is a **brownfield module extension**, not a greenfield build.
> **Binding platform policies:** `AGENTS.md`, `.agents/rules/` (architecture/security, Bangladesh compliance/i18n, queued email/caching, delivery hygiene), `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 to AMD-05), `.aidlc/aidlc-rules/` v1.0.0 (unedited), `_bmad/`.
> **Common-mistake prevention input:** `docs/hr-common-mistakes.md` (local course-review input — **do not commit this source/course material or transcripts/question papers to a public repository**). Its lessons are encoded in `.agents/rules/delivery-hygiene-and-common-mistakes.md`, `.agents/skills/erp-delivery-hygiene/SKILL.md`, the updated project rules/skills and `AGENTS.md`, and are embedded throughout this runbook.

---

## 1. Purpose and How to Use This Runbook

This is the end-to-end runbook for adding the **CRM Quotations & Deal Management module** (`crm.quotations`) as a tenant-scoped module of the existing `ERP_net_23` platform and delivering it through:

- **AWS AI-DLC v1.0.0** lifecycle stages, question files, approval gates, append-only `aidlc-docs/` state and audit.
- **BMAD** specialists (Mary, John, Sally, Sofia, Winston, Amelia/`bmad-build`, plus `bmad-code-review`, `bmad-review`, `bmad-qa-generate-e2e-tests`, `bmad-retrospective`) writing BRD/PRD/SRS, personas/epics/stories/QA, architecture/ERD/ADRs/API/security, units, code, review and release evidence.
- **Mandatory `agy` print-mode verification** after every BMAD document batch, with saved command/prompt/output evidence and an `AGY-CRM-xxx` issue log; no gate is approved with unresolved valid findings.
- **Real-engineering quality gates:** pure unit tests, architecture tests, real SQL Server API/integration tests, Angular tests/lint/build, Playwright bilingual E2E, dependency/security scans, clean-clone reproducibility and one-command startup.
- **Controlled test-server deployment** to the existing test server (`erp.radiowavehub.com`, `demo.erp.radiowavehub.com`, `demo1.erp.radiowavehub.com`), additive migration/seed, guarded idempotent bulk dummy data (`DEMO` = Acme scenario, `DEMO2` = BulkVolume), live black-box verification and rollback-ready backups.
- **Release** to `main` only after test-server acceptance and Product Owner approval.

### 1.1 Relationship to existing documents

| Document | Role |
|---|---|
| `docs/CRM_Quotations_Deal_Management_Complete.md` | Source requirements. Revision 0.2 governs. `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` and platform rules also constrain integration. |
| `docs/CRM_Quotations_Deal_Management_Execution_Plan.md` | Approved-scope execution plan: decisions, target architecture, unit breakdown, test/bulk-data plan, deployment runbook and DoD. |
| `docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md` (this file) | Step-by-step phase runbook: prompts, commands, gates, evidence, BMAD/AI-DLC sequencing and mistake-prevention checks. |
| `docs/ERP_Core_Platform_Full_Execution_Pipeline.md` | Completed core platform runbook; reference for established platform rules and worked prompts (does not replace CRM-specific artifacts). |
| `AGENTS.md`, `.agents/rules/`, `.agents/skills/` | Active project rules/skills automatically followed by developers/agents. |
| `docs/hr-common-mistakes.md` | Local review input used to update rules/skills/AGENTS; keep untracked/outside public repo where policy requires. |

### 1.2 Hard platform and CRM constraints (never bypass)

- **No feature code, EF migration, solution/project skeleton or schema change before CRM AI-DLC Application Design and Units Generation gates are approved.**
- **Confirmed D-CRM-01:** CRM is a **tenant-scoped ERP module** `crm.quotations` inside `ERP_net_23` (not the spec's original standalone single-company assumption). Every CRM entity/table has `TenantId`, EF query filter and strict SQL Server RLS filter/block predicates; cross-tenant access returns 404.
- **Modular monolith:** CRM follows existing module patterns (`src/Modules/Erp.Crm*`, ABP module classes, shared `ErpDbContext`, `IErpModelConfiguration`, migration chain, `DbSeeder` manifest/permissions/roles/settings/templates, `ErpApiModule`, Angular routes/navigation); no `DbContext` in API/Application/Domain; repository per aggregate + Unit of Work; no cross-module internal references; module manifest/entitlement `module:crm.quotations`.
- **Security:** server-side auth on all routes; RBAC/resource permissions/data scopes/ABAC/SoD; ownership failures return 404 (anti-enumeration), role failures 403, validation 422 with field details, conflicts 409 with stable codes; idempotency keys on send/accept/approve; audit in the same transaction; no secrets in source/logs/reports/history.
- **CRM integrity:** server-computed totals; unit price snapshots never change; sent quotes immutable; version numbers never reused; high-value approval strictly above BDT 100,000 bound to content hash with separation of duties (no self-approval by default); 15×24h validity with synchronous expiry check plus idempotent expiry job/notices; acceptance/deal Won/cancellation of other quotes is one atomic transaction under deal lock; manual Won impossible; Lost requires reason and is final; Dhaka calendar-month dashboard definitions (`7` won, `BDT 420,000`, `7` accepted of `18` sent in seed December); PDF generated from snapshots with DRAFT watermark and stored content hash; core hash-chained append-only `AuditEvents` (no mutable CRM audit table).
- **Platform conventions:** SQL Server 2022 real DB for integration tests (never EF InMemory); UTC storage with `Asia/Dhaka` display/business months; Bangla `bn-BD` and English `en` first-class across UI/errors/notifications/templates/PDF/exports with no hardcoded user-visible strings and BDT lakh formatting; **all email queued in `EmailQueueMessages` with 60-second default configurable dispatcher and no direct SMTP outside the email adapter**; tenant-scoped versioned in-memory cache (`ICacheService` over `IMemoryCache`, never cache CRM deals/quotations/secrets); shared bulk import/export framework for CRM reference data; configuration/settings audited and never rewrite sent-quote history.
- **Out of scope (must stay absent):** invoices, payments, delivery, stock, discounts, taxes, per-line price overrides, multi-currency, customer self-service portal, payroll, lead generation, marketing, customer service, reopening Lost deals in v1, intermediate deal stages unless OQ-09 changes.
- **Delivery hygiene (from `docs/hr-common-mistakes.md`):** complete planning/AI-DLC artifacts with no `<...>` placeholders, all `[Answer]:` filled, Given/When/Then acceptance criteria, `BMAD agent:` line on business/design docs; current state/audit trail; small typed commits (`docs:`, `feat:`, `fix:`, `test:`, `chore:`, `refactor:`); **no AI co-author lines**; strict `.gitignore` and no course material/transcripts/tool locks/memory files; no secrets anywhere in git history; run linters/tests/coverage before push; verify a clean clone with `make install && make test && make lint` and one-command `docker compose up`; check vulnerable dependencies; short focused methods/tests, no copy-paste/risky code; never disable linter rules or skip tests.
- `agy` verifies; it never authors official artifacts or replaces `bmad-review`, AI-DLC gates, human review or legal review. OpenSpec is not approved/enabled; do not run it unless the Product Owner explicitly approves.

---

## 2. Locked Defaults and Decisions

| Decision | Locked/default value |
|---|---|
| Branch | `feature/crm-quotations-module` created from `main` at `91d4b9c` (working branch includes CRM spec, execution plan v1.1, this runbook and delivery-hygiene updates). Never commit feature work directly to `main`. |
| Merge/tag | `--no-ff` merge to `main` only after test-server acceptance + Product Owner approval; optional tag `crm-v1.0.0` after release gate. |
| Database | SQL Server 2022 (`ErpNet_Test`/real test instance for integration/API tests; existing live test server DB only through controlled deployment). Never EF InMemory. |
| Runtime stack | ASP.NET Core .NET 10, EF Core, Angular standalone, Playwright, xUnit, ABP module pipeline as already present. |
| Architecture | D-CRM-01 **confirmed**: ERP multi-tenant module `crm.quotations`; local CRM reference tables (`CrmCustomers`, `CrmProducts`, `CrmPriceLists`, `CrmPriceListItems`, `CrmSalespeople`) because ERP has no customer/product/price-list master yet; salespeople link to existing `User`/`TenantMembership`, no duplicate credentials. |
| Module identity | Module ID `crm.quotations`; entitlement `module:crm.quotations`; roles `CrmSalesperson`, `CrmSalesDirector`, `CrmAdmin`; permissions per execution plan (reference/admin, deals, quotations, dashboard, audit, settings, demo-data). |
| Requirement counts | 99 FRs (73 MANDATORY + 26 RECOMMENDED), 22 BRs, 16 NFRs, 88 `AT-*` acceptance tests, 25 edge cases, 9 settings, spec decisions D-01..D-11 / OQ-01..OQ-11. |
| Decision status | D-CRM-01 confirmed by user directive 2026-12-18. Remaining confirmations recorded at plan review: D-CRM-02/OQ-01 acceptance actor/channels; OQ-03 15×24h validity; OQ-04 Director all tenant deals; OQ-05 integer quantity; OQ-06 PDF terms text; OQ-07 no self-approval default (optional audited setting if sole Director policy approved); OQ-08 Draft discard; OQ-09 stages Open/Won/Lost only; OQ-10 BDT only; OQ-11 platform-aligned performance target. Spec D-01 standalone assumption is superseded. |
| Currency/time | `BDT` `decimal(18,2)` stored; display `৳` with lakh grouping (`1,00,000`), optional Bangla numerals per locale; all instants UTC; business dates/months/expiry display in `Asia/Dhaka`. |
| Languages | Bangla `bn-BD` and English `en` first-class for CRM UI/messages/notifications/templates/PDF; user/request -> tenant default -> English fallback; module-owned versioned resources. |
| Audit | Core hash-chained append-only `AuditEvents` as system of record; CRM `/audit` endpoints project actor/system, UTC, action, before/after and correlation ID. No mutable CRM audit table. |
| Idempotency | Send/accept/approve accept `Idempotency-Key`; same key+same request replays original result, different request returns `409 IDEMPOTENCY_KEY_REUSED`; 30-day lifetime (use CRM-scoped table if core 24-hour `IdempotencyRecords` cannot represent required scope/lifetime). |
| Email/cache | Email always queued via `ICommunicationService.EnqueueAsync/EnqueueLocalizedAsync` in the same UoW; existing dispatcher default 60s configurable; cache only safe low-churn reference/config/navigation data via `ICacheService`, never CRM deals/quotes/approvals/secrets. |
| Bulk/demo data | `AcmeScenario` on DEMO (exact Dec 2026 dashboard scenario), `BulkVolume` on DEMO2; guarded `POST /api/app/crm/admin/demo-data` and optional `Erp.DbMigrator --crm-demo-seed`; `Crm__DemoData__Enabled=true` test-server-only (default false), `ResetEnabled=false`; synthetic data only; credentials only in gitignored `CREDENTIALS.md`. |
| Test server | Existing live test environment: Platform `https://erp.radiowavehub.com`, DEMO `https://demo.erp.radiowavehub.com`, DEMO2 `https://demo1.erp.radiowavehub.com`; systemd `erp-core-api.service` on `127.0.0.1:5080`; app dirs `/opt/erp-core/api` and `/opt/erp-core/web`; backups `/opt/erp-backups/abp-full-<YYYYMMDDHHMMSS>`; local temp deploy helpers pattern; exact server/DB secrets never printed/committed. |
| Reports/credentials | Test report `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md` gitignored via `docs/testing/CRM_*_Test_Report*.md`; test plan tracked; `CREDENTIALS.md` gitignored; no reports/secrets in commits. |
| AI-DLC rules | `.aidlc/aidlc-rules/VERSION = 1.0.0`, imported unedited; BMAD installed in `_bmad/`. Extensions from root state apply (Security Baseline = Yes, Resiliency Baseline = Yes, Property-Based Testing = No); record/confirm in module state. |
| `agy` verification | Mandatory print-mode verification after each BMAD batch: `agy -p "verification prompt" --print-timeout 15m --output-format text`; evidence under `aidlc-docs/modules/crm/reviews/agy/`; issue log `issue-log.md` with `AGY-CRM-xxx`; root `aidlc-docs` state/audit appended at gates. |
| Delivery hygiene | `.agents/rules/delivery-hygiene-and-common-mistakes.md`, `.agents/skills/erp-delivery-hygiene/SKILL.md`, updated rules/skills and `AGENTS.md`; clean-clone checks and typed commits with no AI co-author. |

If any row changes, update this table, the execution plan, decisions register and module audit before continuing later phases.

---

## 3. Skills, Agents, Rules and Permission

### 3.1 BMAD and project skills used in this pipeline

| Skill/rule | Purpose in CRM delivery |
|---|---|
| `bmad` | Repository setup/status/help; BMAD module configuration (already installed under `_bmad/`). |
| `bmad-project-context` | Refresh/verify `AGENTS.md` repository context when the codebase changes (preserve durable delivery-hygiene section). |
| `bmad-agent-analyst` (Mary) | CRM BRD and business discovery mapped to spec 0.2 plus ERP module context. |
| `bmad-agent-pm` (John) | CRM PRD, SRS, requirement questions/decisions and workflow-planning formalization. |
| `bmad-agent-ux-designer` (Sally) | CRM personas and screen/accessibility/interaction guidance (deal list, deal detail, quotation editor/detail, approvals queue, director dashboard, reference admin). |
| `bmad-agent-po` (Sofia) | Epics, user stories with Given/When/Then acceptance criteria mapped to 88 `AT-*` + 25 edge cases, QA checkpoints, trace matrix, ticket tree, unit plan. |
| `bmad-agent-architect` (Winston) | Architecture/integration with ERP/ABP, ERD/migration parity, module contract, API design, state machine/concurrency/idempotency design, PDF/email/cache/audit design, security review, ADRs, production readiness. |
| `bmad-build` (Amelia) | Implement one approved CRM story/unit per fresh chat with tests, docs/state updates. |
| `bmad-code-review` | Independent review of story/branch/PR against SOLID, repository/UoW, module boundary, tests and acceptance criteria. |
| `bmad-qa-generate-e2e-tests` | Add API/E2E tests for working CRM features using repo harness (Playwright/real SQL Server). |
| `bmad-review` | Independent review lenses on CRM BRD/PRD/SRS/stories/design/plans/test evidence. |
| `bmad-party-mode` / `bmad-advanced-elicitation` | Optional contested-decision debate or named critique revision (e.g. acceptance/approval policy ambiguity). |
| `bmad-deep-recon` | Optional cited research for standards/vendor/CIP/legal or framework gaps. |
| `bmad-retrospective` | Completed-module retrospective before closure. |
| `erp-bangladesh-compliance` | Project skill: Bangla/English localization, BDT/Asia/Dhaka/BD defaults, legal-rule discipline; CRM uses BDT/Dhaka and bilingual output. |
| `erp-queued-email-outbox` | Project skill: transactional email outbox/60s configurable dispatcher; CRM approval/deal-won/expiry notices must queue only. |
| `erp-tenant-memory-cache` | Project skill: tenant-scoped cache keys/TTL/invalidation/no secrets; CRM caches only safe metadata, never deals/quotes/approvals. |
| `erp-delivery-hygiene` | Project skill: common-mistake prevention checklist for docs, commits, clean clone, lint/tests, hand-in files. |
| Project rules | `.agents/rules/architecture-and-security.md`, `bangladesh-compliance-and-i18n.md`, `queued-email-and-caching.md`, `delivery-hygiene-and-common-mistakes.md` (always on). |

**BMAD rule:** one specialist per fresh chat. Hand off upstream artifacts by exact file path; do not have one specialist silently write another specialist's document. Keep the `BMAD agent:` line on every business/design document.

### 3.2 Optional OpenSpec track (permission needed)

OpenSpec is **not enabled** for this project. Do not run any `openspec` command. If the Product Owner later wants it for the CRM data model, ask explicitly, then use it only as an input to Winston's CRM ERD/design and never as a bypass of AI-DLC gates.

### 3.3 Mandatory `agy` verification process

`agy` is an independent verifier, not an author. Resolve with `Get-Command agy`; local path is typically `$env:LOCALAPPDATA\agy\bin\agy.exe`. In Phase 0 confirm `agy -p "Reply with exactly: AGY_OK" --output-format text` returns `AGY_OK`. If unavailable, mark verification gates blocked and report; never skip.

**Required CRM batches and timing:**

| When | Documents/artifacts verified | Gate blocked until |
|---|---|---|
| After CRM Requirements batch, before Requirements gate | `aidlc-docs/modules/crm/inception/requirements/{brd,prd,srs,requirement-verification-questions,decisions,trace-matrix-v1}.md` | All findings triaged/resolved/re-verified per gate rule |
| After CRM Stories batch, before Story gate | `personas.md`, `epics.md`, `user-stories.md`, `qa-checkpoints.md`, story generation plan/assessment, trace matrix | Same |
| After CRM Workflow Planning batch, before Workflow Planning gate | `aidlc-docs/modules/crm/inception/plans/execution-plan.md` (aligned with this runbook/execution plan) | Same |
| After CRM Design batch, before Application Design gate | Architecture/integration, ERD + migration parity checklist, module contract/manifest, API/OpenAPI design, state/concurrency/idempotency, bulk/demo-data design, localization, queued-email, caching, audit, security review, ADRs, test architecture | Same |
| After CRM Units batch, before Units Generation gate | Unit plan, ticket tree, unit/story→test trace closure | Same |
| Before Build and Test / Release Readiness / Test-server acceptance | Complete CRM BMAD artifact set, build/test evidence (unit/arch/API/Angular/Playwright/coverage/clean-clone), migration/deploy/bulk-data evidence, release checklist | Same; rerun if docs/plans changed after prior verification |

**Procedure:**

1. Use the read-only verification prompt in Section 24.2 (adapted with CRM source paths, execution plan, platform baseline and exact batch list).
2. Save the command, full prompt and raw output under `aidlc-docs/modules/crm/reviews/agy/YYYYMMDD-HHmm-{batch}.md` (create parent dir; record date/commit/branch in header).
3. Log every finding in `aidlc-docs/modules/crm/reviews/agy/issue-log.md` with columns: `Finding ID` (`AGY-CRM-001`...), source verification file, severity (`Blocking`/`Major`/`Minor`), document/section, issue summary, disposition (`valid`/`false positive`/`out of scope` + cited evidence), owner BMAD specialist, fix reference, re-verified date/evidence, status.
4. Fix valid findings with the owning specialist in a fresh chat using the verification output and issue row; re-run targeted or full `agy` verification; change status to `Resolved` only with evidence.
5. **Gate rule:** no gate with unresolved valid findings. Blocking/Major fixed and re-verified; Minor fixed or explicitly PO-accepted with rationale in issue log/decision record; false positives require cited evidence; any unresolved valid finding needs documented evidence-backed PO waiver in audit/decision log. `agy` findings never bypass AI-DLC questions, BMAD review or human/legal review.
6. Append CRM evidence/status links to `aidlc-docs/modules/crm/aidlc-state.md` and `aidlc-docs/modules/crm/audit.md`; append CRM gate summary to root `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` (append-only; never rewrite core history).

**Example CRM verification command (PowerShell):**

```powershell
$prompt = @'
You are an independent document verifier for ERP_net_23 CRM module (crm.quotations). Do not modify any files.
Verify the listed CRM BMAD documents against:
- docs/CRM_Quotations_Deal_Management_Complete.md (Revision 0.2 governs; Appendix Z traceability only)
- docs/CRM_Quotations_Deal_Management_Execution_Plan.md
- docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md
- AGENTS.md, .agents/rules/*.md
- docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (AMD-01 to AMD-05) and existing platform architecture/design artifacts under aidlc-docs/inception/application-design/
Check: all 99 FRs (73 mandatory + 26 recommended), 22 BRs, 16 NFRs, 88 AT tests, 25 edge cases, 9 settings, D-01..D-11/OQ-01..OQ-11 decisions and D-CRM-01 ERP multi-tenant module deviation; traceability, contradictions, missing owners/tests, angle-bracket placeholders, Given/When/Then criteria, BMAD agent authorship lines, tenant/RLS/ownership 404/403/422/409 rules, snapshot/immutability/hash approvals, expiry/boundary, atomic acceptance/Lost/idempotency/concurrency, dashboard definitions, PDF snapshots/hash/watermark, queued-only email, tenant-safe cache, bilingual bn-BD/en + BDT/Dhaka, audit append-only, bulk/demo data guards, test-server deploy/rollback/test plan, and common-mistake safeguards (AI-DLC trail, clean-clone, lint/tests, small typed commits/no AI co-author, no secrets/course material, complete docs).
Return a findings table with AGY-CRM-xxx, severity (Blocking/Major/Minor), file/section, issue, evidence, recommended fix; then PASS/FAIL verdict and any checks not possible.
Documents to verify:
<list actual CRM batch document paths>
'@
$batch = "requirements"
$out = "aidlc-docs/modules/crm/reviews/agy/$(Get-Date -Format yyyyMMdd-HHmm)-$batch.md"
New-Item -ItemType Directory -Force -Path (Split-Path $out) | Out-Null
$args = @("-p", $prompt, "--print-timeout", "15m", "--output-format", "text")
$header = @"
# CRM agy verification - $batch

## Command
agy -p "<verification prompt below>" --print-timeout 15m --output-format text

## Prompt
$prompt

## Output
"@
Set-Content -Path $out -Value $header -Encoding UTF8
$result = & agy @args 2>&1
Add-Content -Path $out -Value ($result | Out-String) -Encoding UTF8
$result
```

Never paste credentials/secrets into prompts or evidence files.

---

## 4. Current Development Baseline (What Has Been Done Till Now)

This section anchors CRM work in the actual repository and deployed test environment. Verify exact state in Phase 0 before starting.

### 4.1 Platform and delivery baseline

- **Repository:** `ERP_net_23` on branch `feature/crm-quotations-module` (created from `main` at `91d4b9c`; later branch commits include CRM spec/plan and documentation updates; use `git log --oneline -10` in Phase 0).
- **Completed ERP Core Platform:** multi-tenant, Bangladesh-focused modular monolith with ASP.NET Core .NET 10, EF Core, SQL Server 2022, Angular standalone console, Playwright E2E and xUnit test projects; production build and test-server deployment already operational.
- **Existing modules/areas:** Tenant, Identity (central `User`/`TenantMembership`, MFA, sessions, invitations, recovery), Organization (effective-dated assignments/reporting lines, employee workspace), Authorization (RBAC, permissions, data scopes, ABAC/approval limits/delegation), Configuration/secrets, Communication (database email queue + 60s configurable dispatcher, providers, suppressions), Audit (hash-chained append-only `AuditEvents`), Workflow, Documents/PDF (Bangla-capable), Numbering/Jobs, Integrations/API clients/webhooks, Localization (bn-BD/en), Legal (Bangladesh jurisdiction/versioned rule sets), Platform admin (tenants/plans/modules/config/support/audit/monitoring), Operations/Bulk Import-Export, Caching (`ICacheService` over `IMemoryCache`), Module Registry/Entitlements, Support Access.
- **Recently completed fixes carried into baseline:** multi-tenant switcher (`/connect/memberships` user-scoped global access after tenant selection), full Bangla DOM localization + dictionary, validation error overlay fix, mobile/responsive header and table wrapping, user profile/employee workspace and self-service, legal multi-holiday/PDF preview, email/provider/suppression management, bulk batch history/search/sorting, platform support/paging. Core test counts verified before CRM work: **API 134/134, Unit 25/25, Architecture 26/26, Angular 25/25**, Angular production build succeeded.
- **Live test server baseline:** Platform `https://erp.radiowavehub.com`, DEMO `https://demo.erp.radiowavehub.com`, DEMO2 `https://demo1.erp.radiowavehub.com`; latest prior deployment backup `/opt/erp-backups/abp-full-20261218223831`; live bundle `main-VFABAO75.js`; `/health/ready` 200 `ready` on all three domains with `lastError=null`. Test server has existing DEMO/DEMO2 data; target users/credentials only in gitignored `CREDENTIALS.md`.
- **CRM artifacts present:** `docs/CRM_Quotations_Deal_Management_Complete.md` (Revision 0.2), `docs/CRM_Quotations_Deal_Management_Execution_Plan.md` (v1.1), this `docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md`; no CRM application code, migration or CRM AI-DLC module artifacts yet. The spec's D-01 standalone assumption is superseded by confirmed D-CRM-01 ERP multi-tenant module.
- **Delivery-hygiene updates made for this pipeline:** `AGENTS.md` updated with current baseline and durable common-mistake prevention; new `.agents/rules/delivery-hygiene-and-common-mistakes.md`; new `.agents/skills/erp-delivery-hygiene/SKILL.md`; existing rules/skills updated to reference and enforce hygiene. `docs/hr-common-mistakes.md` is local source input (untracked/working material; do not commit course material to public repo).
- **Existing root AI-DLC artifacts:** `aidlc-docs/aidlc-state.md`, `aidlc-docs/audit.md`, `aidlc-docs/inception/{requirements,application-design,plans}`, `aidlc-docs/construction/...`, `aidlc-docs/operations/...`, `aidlc-docs/reviews/agy/...` document completed core platform work; treat as read-only evidence/reference. Module work will create `aidlc-docs/modules/crm/...` and append root entries at gates.

### 4.2 Implementation anchors to follow

| Concern | Existing anchor/reference pattern |
|---|---|
| Module projects | `src/Modules/Erp.Legal*` (domain `Erp.Legal`, `Erp.Legal.Application`, `Erp.Legal.Infrastructure`), also Organization/Authorization/Operations; new CRM module creates equivalent `Erp.Crm*` projects and ABP module classes. |
| Persistence/model | `src/Erp.Infrastructure/Persistence/ErpDbContext.cs`, `IErpModelConfiguration` pattern (e.g. `LegalModelConfiguration`), migrations in `src/Erp.Infrastructure/Persistence/Migrations/`, RLS migration pattern (`EnsurePlatformTenantRls`), UTC converters and query filters. |
| Module wiring/DI | `src/Erp.Infrastructure/ErpInfrastructureModule.cs`, `src/Erp.Api/ErpApiModule.cs`, module-specific `ConfigureServices`/singleton `IErpModelConfiguration`, `Erp.slnx` project references. |
| API composition/support | `src/Erp.Api/ErpEndpoints.cs` and `Endpoints*.cs`, `ApiContracts.cs`, `ApiSupport.cs` (tenant context, auth/permission helpers, error mapping, idempotency helpers), `ApiDefinitionBuilder.cs`, `QueryPagingMiddleware.cs`. |
| Contracts/errors/auth | `src/Erp.Application.Contracts/{ErpPermissions.cs,Errors.cs,Abstractions.cs,Repositories.cs,Policies.cs,TenantContext.cs}`. |
| Seed/manifest | `src/Erp.Infrastructure/Persistence/DbSeeder.cs`, `DbSeeder.DemoData.cs`, `DbSeeder.ErrorLocalization.cs`, `DbSeeder.PlatformExtras.cs`; `ModuleRegistry`, `ModuleRegistration`, `TenantModuleEnablement`, `FeatureEntitlements`; core templates for email/notifications. |
| Localization/PDF/email/cache | Existing `LocalizationResources`/i18n mechanisms, `IPdfRenderer`/Documents module, `ICommunicationService`/`EmailQueueMessages` dispatcher, `ICacheService`. |
| Angular console | `web/src/app/app.routes.ts`, `erp-route.provider.ts`, `admin-layout.component.ts`, `admin-section.component.ts`, `api.service.ts`, `paged-api.service.ts`, `i18n.service.ts`, `table-bar.component.ts`, `pager.component.ts`, styles/theme. |
| Tests/build/deploy | `tests/Erp.UnitTests`, `tests/Erp.ArchitectureTests`, `tests/Erp.ApiTests` (real SQL fixture `ApiTestFixture` with test DB seat-cap handling), `web` Vitest specs, `e2e/tests`, `Erp.slnx`, `Makefile`, `.github/workflows/ci.yml`, `coverlet.runsettings`, `docker-compose.yml`. |
| Existing docs | `aidlc-docs/inception/application-design/*` (architecture, ERD, engineering standards, module contract, bulk/email/localization/caching/legal designs, ADRs, API, security), `docs/architecture/ERP_Core_Platform_Implemented_Features_Knowledge.md`, `docs/api/openapi.yaml`, `README.md`. |

### 4.3 Known live/repository cautions to respect

- Shared test database `ErpNet_Test` accumulates data across repeated runs; existing test fixture raises DEMO/Standard seat cap in test DB only for test stability. CRM tests must remain isolated/idempotent and not depend on accumulated live-like data; use fresh/unique keys and cleanup temporary rows. Never weaken production seat checks to accommodate tests.
- Earlier test/live issues (already fixed in baseline) show the value of real SQL tests + real browser checks: validation error overlay, mobile header overlap, missing Event Logs nav, platform localization keys, suspended-tenant login, multi-tenant switcher RLS context. CRM tests must cover equivalent regressions (error overlay not blocking, responsive screens, no hardcoded labels, tenant switching with CRM data).
- Live deployments used local temp helpers that stop `erp-core-api.service`, backup `/opt/erp-core/api` + `/opt/erp-core/web` to `/opt/erp-backups/abp-full-<stamp>`, extract update tar, chown/chmod, start and poll `/health/ready`. SQL database backup is separate and mandatory before CRM migration.
- Never print/commit server credentials, connection strings, SMTP passwords or tokens; use `CREDENTIALS.md` (gitignored) and server-side config/secret references only.

---

## 5. Common-Mistake Prevention Embedded in the SDLC

`docs/hr-common-mistakes.md` lists recurring review failures. They are prevented here and enforced by `.agents/rules/delivery-hygiene-and-common-mistakes.md`, `.agents/skills/erp-delivery-hygiene/SKILL.md`, `AGENTS.md` and the updated project rules/skills. Every CRM phase runs the relevant checks:

| Common mistake from review | Mandatory prevention in CRM delivery | Evidence/check |
|---|---|---|
| Unfinished planning documents; missing files; stories without Given/When/Then; empty question files; leftover `<project name>`; missing `BMAD agent:` line; missing Excel copies | Complete each AI-DLC/BMAD artifact in order; fill all `[Answer]:`; use Given/When/Then with named tests; no `<...>` placeholders; add `BMAD agent: Name`; keep Excel converter/copies where required | Section 10-15 docs, trace matrix, `bmad-review`, `agy`, pre-release doc check |
| Thin AI-DLC trail; audit has only a few lines; code large vs no questions | Update module/root `aidlc-state.md` and `audit.md` from first CRM prompt and after every stage/gate; record decisions, questions, verification and approvals | Phase 0 state/audit; every phase exit record; `agy` evidence log |
| Commits too big or untyped | Small coherent typed commits (`docs:`, `feat:`, `fix:`, `test:`, `chore:`, `refactor:`); commit tests with behavior; commit per story/unit | `git log --format='%h %s' -20`, diff review |
| AI tool named as co-author in commits | Human/user is author; inspect `git log -1 --format=%B` and remove any AI `Co-Authored-By:` line before pushing | Pre-push commit-message check |
| `.gitignore` changed/replaced; agent files/course material/transcripts/question paper committed | Keep `.gitignore` protecting secrets/build/AI locks/caches/reports; keep `.agents/rules`, `.agents/skills`, `.aidlc/aidlc-rules`, `_bmad` tracked; never commit `docs/hr-common-mistakes.md` source/course material, transcripts, `_bmad-output`, `skills-lock.json`, `.agents/.skill-lock.json`, `.agents/*.log`, memory-bank or `.opencode`; stage explicit paths | `git status --short`, `git ls-files` spot check, `.gitignore` review |
| Linters not run before pushing | Run `make lint` / `dotnet format --verify-no-changes` / Angular lint/format / e2e lint before every push; auto-fix first; never disable rules | Zero lint output; CI lint job |
| Tests only work on learner's laptop | `make install` installs dependencies + Playwright browser; tests use `.env.example`/documented defaults and start/health-check SQL Server; no hand-started DB or hidden `.env`; pin SDK in `global.json`/public NuGet; fresh-clone `make install && make test` with coverage | Clean-clone log; Makefile/README/CI; coverage report |
| App does not start with one command | `docker compose up` starts database/API/web with health checks/readiness; verify from clean clone; fix compose/Makefile not workflow | Clean-clone `docker compose up` + `/health/ready` |
| Secrets in git history | No secrets/.env/real credentials ever committed; use `.env.example` placeholders and `SecretReference`/test env; check before commit; if leaked rotate + owner cleans history | `git ls-files`/history spot check; secret scan; no credentials in reports/logs |
| Missing/incomplete hand-in files; ERD inside SRS; no Docker files | Keep `SUBMISSION.md` where required, `README.md` exact setup/usage/test, `docs/api/openapi.yaml`, `.env.example`, Dockerfile per component, `docker-compose.yml`, migrations/seed, architecture & ERD under required design folder | Release checklist Section 21/22 |
| Unsafe libraries/risky code/copy-paste/long functions/tests | `dotnet list Erp.slnx package --vulnerable --include-transitive`, `npm audit --audit-level=high`; refactor shared helpers; keep functions/tests short/single-purpose; review dangerous patterns | Review/dependency scan; code review checklist |

**Additional phase guardrails:** never commit `docs/testing/CRM_*_Test_Report*.md`, `CREDENTIALS.md`, `.env`, local deploy scripts/credentials, session recording transcripts, question papers/course review docs, or temporary build/coverage folders. Keep `AGENTS.md` durable delivery-hygiene section after BMAD context refresh. For any failed clean-clone/lint/test, fix the repository (Makefile/README/compose/CI/example env/tests), not a personal laptop workaround.

---

## 6. Phase 0 - Pre-flight and CRM Module Workspace Setup

### 6.1 Verify tools

```powershell
git --version
dotnet --version
node --version
npm --version
docker --version
python --version
agy --version
agy -p "Reply with exactly: AGY_OK" --output-format text
```

Expected: git, .NET 10 SDK, Node 20+ (repo currently Node 26/22-compatible), npm, Docker with SQL Server-capable Linux containers or reachable SQL Server 2022, Python 3.10+, and `agy` returning `AGY_OK` in print mode. Record resolved `agy` path/version in `aidlc-docs/modules/crm/tool-report.md` (or module state). Also check `global.json`/SDK pin and public package sources (Phase 0 hygiene task if missing/broken).

### 6.2 Confirm repository, branch and inputs

```powershell
Set-Location (git rev-parse --show-toplevel)
git status --short
git branch --show-current
git log --oneline -10
git switch feature/crm-quotations-module
Test-Path "docs\CRM_Quotations_Deal_Management_Complete.md"
Test-Path "docs\CRM_Quotations_Deal_Management_Execution_Plan.md"
Test-Path "docs\CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md"
Test-Path "AGENTS.md"
Test-Path ".gitignore"
Test-Path ".aidlc\aidlc-rules\aws-aidlc-rules\core-workflow.md"
Get-Content ".aidlc\aidlc-rules\VERSION"
Test-Path "_bmad"
Test-Path "src\Erp.Api\Erp.Api.csproj"
Test-Path "web\src\app\app.routes.ts"
Test-Path ".agents\rules\delivery-hygiene-and-common-mistakes.md"
Test-Path ".agents\skills\erp-delivery-hygiene\SKILL.md"
```

Expected: branch `feature/crm-quotations-module`; CRM spec/plan/runbook and AGENTS/rules/skills present; AI-DLC rules `VERSION = 1.0.0` and BMAD `_bmad`/`_bmad-output` present; `.env`, `CREDENTIALS.md` and `docs/hr-common-mistakes.md` are local input/ignored/untracked appropriately (do not commit secrets/course material/reports). Preserve any unrelated modified file (`docs/testing/ERP_Core_Platform_BlackBox_Feature_Test_Plan.md` etc.) untouched.

### 6.3 Verify baseline build/test/lint and clean-clone readiness

Run baseline checks before CRM design begins; fix only hygiene/config gaps in Phase 0, no CRM feature code yet:

```powershell
dotnet build Erp.slnx -c Release
dotnet test tests/Erp.UnitTests/Erp.UnitTests.csproj
dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj
dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj
cd web
npm ci
npm test -- --watch=false --coverage
npm run lint
npm run format:check
npm run build
cd ..\e2e
npm ci
npx playwright install chromium
npx playwright test
```

Record baseline counts/evidence in module state/build-test notes; expected baseline (before CRM code) is API `134/134`, Unit `25/25`, Architecture `26/26`, Angular `25/25`, build success. Also run `make lint`/`make test` if GNU make available; verify clean-clone readiness per `.agents/rules/delivery-hygiene-and-common-mistakes.md`. If `make install`/clean-clone needs fixes (for example Playwright browser install in `make install`, `global.json`, SQL Server test startup/env example), make those small typed `chore:` changes in Phase 0 with tests/lint evidence before CRM construction, and record them.

### 6.4 Create CRM module AI-DLC workspace and state/audit

After plan review approval (or while setting up the approved runbook), create:

```text
aidlc-docs/modules/crm/
  aidlc-state.md
  audit.md
  tool-report.md
  inception/
    requirements/
    application-design/
    application-design/adr/
    plans/
  construction/
    plans/
    build-and-test/
    u-crm-01/
      functional-design/
      nfr-requirements/
      nfr-design/
      infrastructure-design/
    u-crm-02/ ... u-crm-07/ (same structure as units are started)
  operations/
    runbooks/
  reviews/
    agy/
      README.md
      issue-log.md
```

Seed module state with: project/module info; branch/commit; inherited extension config (Security = Yes, Resiliency = Yes, Property-Based Testing = No; confirm/record); stage progress checkboxes; links to CRM spec/execution plan/pipeline and root AI-DLC artifacts; decisions (D-CRM-01 confirmed, remaining plan-review confirmations); tool availability/version/`agy` path; next step. Seed module audit with raw user request/directive and plan-approval decision. Append a CRM section to root `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` (append-only; never rewrite existing core history). Seed `reviews/agy/README.md` and `issue-log.md` using root columns/format (`AGY-CRM-xxx`). Record/confirm conventions: docs in `docs/` are working material; official artifacts under `aidlc-docs/modules/crm/`; no placeholders; `BMAD agent:` lines.

### 6.5 Update ignore rules for CRM reports and verify hygiene

Add/extend `.gitignore` (if not already) with `docs/testing/CRM_*_Test_Report*.md` before generating any CRM test report; keep `CREDENTIALS.md`, `.env*` except example, build/coverage outputs and local tool state ignored. Do **not** add `docs/hr-common-mistakes.md` to public repo; keep it local/untracked or move/archive outside repo per policy. Confirm `.agents/rules/` and `.agents/skills/` remain tracked (`git ls-files .agents/rules .agents/skills`). Commit Phase 0/docs/rule baseline with a small typed message, e.g. `docs: add CRM full execution pipeline and delivery hygiene rules` / separate `chore:` for Makefile/config if changed; stage explicit paths. Before commit inspect `git status` and `git log -1 --format=%B` after commit for no AI co-author.

### 6.6 Phase 0 exit

- Tools verified including `agy` `AGY_OK`; baseline build/tests recorded; clean-clone/Makefile/one-command-start gaps addressed or tracked as blocking hygiene task.
- CRM branch/inputs/rules present; no CRM feature/migration code.
- Module AI-DLC workspace, state/audit, issue log initialized; root audit/state appended at gate if gate recorded.
- `.gitignore` protects CRM reports/credentials; no secrets/course material staged; commits typed/no AI co-author.
- **Gate:** Plan review/approval and any required decisions recorded; P1 can start only after Product Owner approval.

---

## 7. Phase 1 - Branch and Git Hygiene (CRM Work)

Rules applying to every CRM commit/push:

- Work only on `feature/crm-quotations-module`; keep `main` untouched until release gate. Sync with `origin/main` only when needed at integration points; never force-push or rewrite shared history.
- One coherent step per commit with typed prefix: `docs:`, `feat:`, `fix:`, `test:`, `chore:`, `refactor:`. Examples: `docs: add CRM requirements`, `docs: add CRM stories`, `feat: add CRM deal aggregate and migration`, `test: cover CRM quotation snapshots`, `chore: verify clean clone make targets`.
- Never commit: `.env`, secrets/passwords/tokens/SMTP credentials, real connection strings, `CREDENTIALS.md`, generated test reports (`docs/testing/CRM_*_Test_Report*.md`), local deploy scripts with host/credentials, course material/transcripts/question papers (`docs/hr-common-mistakes.md`), `_bmad-output/`, `skills-lock.json`, `.agents/.skill-lock.json`, `.agents/*.log`, `.opencode/`, `memory-bank/`, `bin/`, `obj/`, `node_modules/`, `dist/`, coverage/artifacts, Playwright reports/test-results.
- Do commit: `docs/CRM_Quotations_Deal_Management_*`, `aidlc-docs/modules/crm/**`, updated root `aidlc-docs` append entries, `.agents/rules/`, `.agents/skills/`, `AGENTS.md`, `.gitignore` legitimate updates, CRM source/tests/migrations, updated OpenAPI/README/ops docs.
- Before every commit: `git status --short`; stage explicit paths (never blind `git add .`); check staged diff; `git diff --cached --check`; ensure no AI `Co-Authored-By:` line; run relevant lint/tests; update state/audit/trace for completed step.
- Never use `--no-verify` to skip hooks; if a hook fails, fix the issue.
- Never commit a test/plan document with placeholders/incomplete sections merely to pass a gate; complete docs first and re-run `bmad-review`/`agy` if changed.

**Exit:** clean branch with typed commits, no secrets/stray/course/tool files staged, `.gitignore` intact, documentation updates included.

---

## 8. Phase 2 - AI-DLC and BMAD Scaffolding Checks (CRM Module)

Confirm:

```powershell
Test-Path ".aidlc\aidlc-rules\aws-aidlc-rules\core-workflow.md"
Get-Content ".aidlc\aidlc-rules\VERSION"
Test-Path "_bmad"
Test-Path "aidlc-docs\aidlc-state.md"
Test-Path "aidlc-docs\audit.md"
Test-Path "aidlc-docs\modules\crm\aidlc-state.md"
Test-Path "aidlc-docs\modules\crm\audit.md"
Test-Path "aidlc-docs\modules\crm\reviews\agy\issue-log.md"
Test-Path "docs\CRM_Quotations_Deal_Management_Complete.md"
Test-Path "docs\CRM_Quotations_Deal_Management_Execution_Plan.md"
Test-Path "docs\CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md"
# Ensure no CRM application code/migration exists before P4/P5 gates
git grep -n "Erp.Crm\|crm.quotations\|CrmDeal" -- src web tests || $true
```

Expected: AI-DLC v1.0.0 rules, BMAD, root and CRM state/audit/reviews present; source contains no CRM implementation before gates (spec/plan/runbook/docs references are fine). Confirm extension configuration inherited from root (Security Baseline Yes, Resiliency Baseline Yes, Property-Based Testing No) and record in module state; if the Product Owner changes this, record answer/reason before design/construction. Confirm root architecture/design artifacts and implemented-features knowledge are available as read-only baseline for the brownfield module design.

**Exit:** AI-DLC/BMAD scaffolding and workspace verified, baseline docs/state/audit current, no CRM feature code.

---

## 9. Phase 3 - Start AI-DLC for the CRM Module (Brownfield Module Extension)

Open a fresh session in `ERP_net_23` and start with this prompt. Do not start implementation; this begins AI-DLC Inception for the CRM module on top of the completed platform.

```text
Using AI-DLC, extend the existing ERP_net_23 ERP Core Platform by adding the
CRM Quotations & Deal Management module (module id crm.quotations) as a
tenant-scoped module of the existing ERP. This is a brownfield module extension,
not a greenfield project.

Read first (in order):
- docs/CRM_Quotations_Deal_Management_Complete.md (Revision 0.2 governs; Appendix Z traceability only)
- docs/CRM_Quotations_Deal_Management_Execution_Plan.md (v1.1)
- docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md (this runbook)
- AGENTS.md, .agents/rules/*.md, .agents/skills/*/SKILL.md
- docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (AMD-01..AMD-05)
- aidlc-docs/aidlc-state.md, aidlc-docs/audit.md and existing completed platform design artifacts under aidlc-docs/inception/application-design/
- docs/architecture/ERP_Core_Platform_Implemented_Features_Knowledge.md

Context: existing ERP Core Platform on branch feature/crm-quotations-module
(from main at 91d4b9c) with working modules under src/Modules/Erp.*, shared
ErpDbContext/migrations/DbSeeder, Erp.Api endpoints, Angular console, real
SQL Server/xUnit/Playwright tests and deployed test server. No CRM code,
EF migration or CRM schema exists yet. D-CRM-01 is confirmed by the Product
Owner: CRM is a multi-tenant ERP module (not the spec's standalone D-01
assumption). Remaining decisions must be confirmed/recorded per the plan.

Run AI-DLC Inception for the CRM module: Workspace/context assessment using
existing platform artifacts (no unnecessary full reverse engineering),
Requirements Analysis, User Stories, Workflow Planning, Application Design and
Units Generation before any feature code. Write CRM artifacts under
aidlc-docs/modules/crm/ and append root audit/state entries at each gate.
Use one BMAD specialist per fresh chat and hand off artifacts by file path.
Every business/design document ends with its BMAD agent line; no placeholders;
every [Answer]: answered; Given/When/Then criteria with named tests.

Hard constraints:
- CRM is a tenant-scoped module crm.quotations: every CRM table has TenantId with
  EF query filter + strict SQL Server RLS; cross-tenant access returns 404;
  module manifest/entitlement module:crm.quotations; permissions/roles for
  Salesperson, Sales Director and CRM Admin; reuse ERP identity, RBAC/ABAC,
  localization, audit, queued email, PDF/documents, numbering, configuration,
  caching and bulk import/export without duplicating credential/security tables.
- All 99 FRs (73 mandatory + 26 recommended), 22 BRs, 16 NFRs, 88 AT tests,
  25 edge cases, 9 settings, D-01..D-11/OQ-01..OQ-11 resolved/recorded. Core
  invariants: server-computed totals; snapshot prices; draft-only edits; sent
  quotes immutable; version numbers never reused; > BDT 1,00,000 requires
  Director approval bound to content hash and separation of duties; 15x24h
  validity with synchronous acceptance check + idempotent expiry job/notices;
  acceptance/deal-Won/other-quote-cancellation atomic under deal lock;
  manual Won impossible; Lost requires reason and is final; Dhaka calendar-month
  director dashboard definitions (seed December: 7 won, BDT 4,20,000, 7 of 18);
  PDF snapshot/hash/DRAFT watermark; append-only core audit with correlation;
  send/accept/approve idempotency (30 days); ownership 404/role 403/validation
  422/conflict 409.
- Out of scope: invoices, payments, delivery, stock, discounts, taxes,
  multi-currency, customer self-service, payroll, leads, marketing, customer
  service, reopening Lost deals, intermediate stages unless OQ-09 changes.
- Platform rules: SQL Server 2022 real DB for integration tests (never EF
  InMemory); UTC storage + Asia/Dhaka display/business months; Bangla (bn-BD)
  and English (en) first-class UI/errors/templates/PDF/exports, no hardcoded
  user-visible strings; BDT decimal(18,2) + lakh display; all email queued in
  EmailQueueMessages via ICommunicationService with configurable 60s dispatcher
  and no direct SMTP; tenant-scoped ICacheService caching of safe low-churn
  metadata only (never deals/quotes/approvals/secrets); shared bulk
  import/export; module contracts/ABP project pattern; SOLID/repository per
  aggregate + Unit of Work.
- Mandatory agy verification after each BMAD batch with command/prompt/output
  evidence and AGY-CRM-xxx issue log; no gate with unresolved valid finding;
  agy never authors artifacts; bmad-review + AI-DLC gates apply.
- Common-mistake prevention: complete docs/no <...>/all [Answer]: filled/
  BMAD agent lines/Given-When-Then; keep aidlc state/audit current; small typed
  commits; no AI co-author; no secrets/course material/tool lock files;
  lint/tests/coverage/clean-clone make targets/one-command Docker verified;
  no disabled lint rules or skipped tests; no copy-paste/long functions/tests.

Do not write CRM application code, EF migrations or schema changes before the
Application Design and Units Generation gates are approved. Create/refresh
module state, audit and review workspace, run the stage prompts in this
pipeline, answer questions, run bmad-review and agy verification, and stop at
each gate for Product Owner approval.
```

### 9.1 CRM AI-DLC stage and gate sequence

| Stage | CRM gate/output |
|---|---|
| Workspace/context detection | Brownfield module on existing completed platform; reference completed core artifacts; no full reverse-engineering needed unless new gaps discovered; module state records workspace |
| Requirements Analysis | CRM BRD, PRD, SRS, all `[Answer]:` answered, decision register (D-CRM-01 confirmed + remaining decisions resolved), trace matrix v1, explicit approval; `bmad-review` + `agy` closed |
| User Stories | CRM personas, epics, stories with Given/When/Then acceptance criteria, QA checkpoints, story generation plan/trace mapping to 88 `AT-*` + 25 edge cases; `bmad-review` + `agy` closed |
| Workflow Planning | `aidlc-docs/modules/crm/inception/plans/execution-plan.md` formalizing phases/units/waves, quality/test/deploy/bulk-data workstreams, risks/decisions, Mermaid + text fallback; `bmad-review` + `agy` closed |
| Application Design | CRM architecture/integration, ERD + migration/RLS parity, module contract/manifest, API/OpenAPI design, state/concurrency/idempotency, audit/queue-email/PDF/cache/localization/bulk-demo designs, security review, ADRs, test architecture; `bmad-review` + `agy` closed |
| Units Generation | `unit-plan.md`, ticket tree, story→unit→test trace closure, dependency waves, construction exit criteria; `bmad-review` + `agy` closed |
| Construction | Per unit `U-CRM-01..07`: functional design, NFR requirements, NFR design, infrastructure design, code-generation plan, implementation + tests + review evidence; unit gates approved |
| Build and Test | Full suites/coverage/lint/clean-clone/security/perf/pre-release `agy` sweep approved |
| Test-server deployment + live verification | Deploy build, backup app+DB, migration/seed, seed Acme/Bulk data, execute live black-box report, fix/retest, PO acceptance |
| Release readiness / release | Production readiness/runbooks/release checklist, merge `--no-ff` to main, optional tag, post-release smoke, retrospective |

**Document verification gate:** after each CRM BMAD document batch and before its AI-DLC gate, run `agy` verification per Section 3.3, save evidence, log every finding in `AGY-CRM` issue log, fix with owning specialist and re-verify. No stage is complete with unresolved valid findings unless an evidence-backed PO waiver is recorded; no gate bypass.

---

## 10. Phase 4 - CRM Requirements Analysis (BRD, PRD, SRS, Questions, Decisions)

Run one specialist per fresh chat in this order (Mary then John; hand off artifacts by path). All paths below are under `aidlc-docs/modules/crm/inception/requirements/` unless noted.

### 10.1 BRD - Mary (`bmad-agent-analyst`)

```text
@bmad-agent-analyst Write aidlc-docs/modules/crm/inception/requirements/brd.md
for the CRM Quotations & Deal Management module (crm.quotations) of ERP_net_23.
Use docs/CRM_Quotations_Deal_Management_Complete.md (Revision 0.2 governs),
docs/CRM_Quotations_Deal_Management_Execution_Plan.md,
docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md,
AGENTS.md, .agents/rules/*.md, docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md
and existing completed platform architecture/implemented-features documents.

Include business context (Acme Furniture quotations/deal management), goals,
stakeholders/roles (Salesperson, Sales Director, CRM Admin, System; platform/
tenant governance), scope in/out, measurable success criteria, business
requirements with BR/BRQ IDs mapped to the 22 business rules and mandatory
spec items, decisions/assumptions (D-CRM-01 confirmed ERP multi-tenant module;
remaining D-CRM-02/OQ defaults as open items until PO confirms), risks,
dependencies on existing ERP foundations, traceability to spec sections/
requirements, and acceptance of ERP integration constraints (tenant isolation/
RLS, module manifest/entitlement, audit, queued email, PDF, localization,
caching, bulk import/export). Explicitly exclude invoices, payments, delivery,
stock, discounts, taxes, multi-currency, customer self-service, payroll, leads,
marketing and customer service. State that spec D-01 standalone assumption is
superseded. Do not leave angle-bracket placeholders; trace AMD-01..05 where
relevant; end with "BMAD agent: Mary".
```

### 10.2 PRD - John (`bmad-agent-pm`)

```text
@bmad-agent-pm Write aidlc-docs/modules/crm/inception/requirements/prd.md for
the CRM Quotations & Deal Management module in ERP_net_23. Use the approved
brd.md, docs/CRM_Quotations_Deal_Management_Complete.md (0.2 governs),
execution plan/pipeline, AGENTS/rules and existing platform docs.

Include product vision, roles/journeys, capability map mapped to the 99 FRs
(73 mandatory + 26 recommended across DEAL/QUO/LIFE/APP/EXP/ACC/REJ/FIND/
DASH/PDF/NOT/AUD), CRM module screens (deal list, deal detail, quotation
editor/detail, director approvals queue, director dashboard, CRM reference/
settings/admin, bulk import/demo data), module lifecycle/entitlement
experience, bulk dummy/demo data experience (guarded test-only), export/PDF,
notifications, success measures, release phases/units and traceability to every
BR. Cover the platform integration choices explicitly: tenant module
crm.quotations inside ERP, reuse of identity/RBAC/ABAC/localization/audit/
queued email/PDF/numbering/configuration/caching/bulk; no duplicate credential
store. No placeholders; end with "BMAD agent: John".
```

### 10.3 SRS - John (`bmad-agent-pm`)

```text
@bmad-agent-pm Write aidlc-docs/modules/crm/inception/requirements/srs.md
using the approved CRM BRD/PRD, docs/CRM_Quotations_Deal_Management_Complete.md
(0.2 governs), execution plan, platform amendments and existing platform SRS/
design as integration baseline.

Include functional requirements with stable IDs traceable to every spec FR
(FR-DEAL/QUO/LIFE/APP/EXP/ACC/REJ/FIND/DASH/PDF/NOT/AUD - 99 total, 73
mandatory + 26 recommended) covering: deal create/list/detail/update/Lost/
reassign/ownership; quotation drafts, lines, integer quantity, price snapshots,
server totals, refresh prices, versioning, immutability, send checks, reject/
withdraw/discard; high-value approval loop (> BDT 1,00,000 strictly), content
hash binding/invalidation, separation of duties, rejection/resubmission; 15x24h
validity, synchronous expiry acceptance check, idempotent expiry job/notices;
evidence acceptance, atomic deal Won + cancel other quotes, row locks,
idempotency keys/replay/conflict, Lost transitions; rejection/Lost reasons;
search/history/paging; Dhaka-month director dashboard definitions/drill-down;
PDF snapshots/hash/DRAFT watermark; queued notifications/email; append-only
audit/correlation; ownership 404, role 403, validation 422, conflict 409.

Include non-functional NFR-01..NFR-16 (security, reliability, auditability,
performance paging 50/max 200, BDT/lakh, UTC/Dhaka, usability/accessibility,
logging privacy, Bangla/English), data model requirements/constraints/indexes/
RLS, API contract/error codes (section 10.5), settings (9 settings, audited,
never rewrite history), edge cases E-01..E-25, acceptance tests AT-* mapping,
and explicit requirements for ERP multi-tenant integration (module manifest,
tenant RLS/404, reuse of core email queue/PDF/audit/localization/cache/bulk,
no duplicate identity/credentials). Record decisions D-CRM-01 (confirmed),
D-CRM-02.. and OQ-01..OQ-11 statuses with choices/reasons/consequences;
explicitly note D-CRM-01 supersedes spec D-01 standalone. No placeholders;
trace AMD-01..05 where applicable; end with "BMAD agent: John".
```

### 10.4 Requirements questions and decision register

- Create/complete `aidlc-docs/modules/crm/inception/requirements/requirement-verification-questions.md` using AI-DLC lettered options + Other + `[Answer]:`; every question must be answered (no blank). Cover acceptance actor/evidence channels, validity semantics, Director scope, PDF terms text, self-approval sole-Director policy, discard/reassign policy, stages, currency, performance target, demo-data volume/placement/test-server accounts, module ID/roles, and any spec ambiguity.
- Create `aidlc-docs/modules/crm/inception/requirements/decisions.md` recording D-01..D-11, OQ-01..OQ-11, D-CRM-01..D-CRM-xx with choice, rationale, consequence, status/approver/date; link spec D-01 deviation explicitly. Seed ADR placeholders only if approved; no angle-bracket template text.
- Build trace matrix v1 at `aidlc-docs/modules/crm/inception/requirements/trace-matrix.md` mapping BRD→PRD→SRS→AT/E→BR/FR/NFR. Confirm all 73 mandatory FRs and 88 AT IDs appear.

### 10.5 `bmad-review` and `agy` before Requirements gate

Run `bmad-review` on CRM BRD/PRD/SRS/questions/decisions; fix blocking findings. Then run `agy` print mode with the Section 3.3 prompt; save evidence at `aidlc-docs/modules/crm/reviews/agy/YYYYMMDD-HHmm-requirements.md`; log `AGY-CRM-xxx` findings in `issue-log.md`; have owning specialist fix valid findings; re-verify; record status. Append CRM state/audit and present Requirements gate for explicit Product Owner approval (record approver/date/evidence). Do not approve with unresolved valid findings unless documented waiver per gate rule.

**Exit:** CRM BRD/PRD/SRS/questions/decisions/trace matrix approved; all `[Answer]:` complete and decisions recorded; no blocking `bmad-review` findings; `agy` evidence and closed issue log; Requirements gate approved; no CRM code exists.

---

## 11. Phase 5 - CRM Personas, Epics, User Stories, Acceptance Criteria and QA Checkpoints

### 11.1 Personas - Sally (`bmad-agent-ux-designer`)

```text
@bmad-agent-ux-designer Write aidlc-docs/modules/crm/inception/requirements/personas.md
for the CRM module using the CRM spec (0.2), approved BRD/PRD/SRS, execution
plan and platform rules. Cover Salesperson (Rahim/Karim), Sales Director
(Director), CRM Admin, System/background expiry-notice worker, plus platform
admin/tenant owner/admin governance needs (module enablement, no automatic
deal access for generic tenant admin). Include goals, pains, key journeys
(deal creation, quote preparation/price refresh, revision/versioning, high-
value approval, send/accept/reject/withdraw/discard, expiry, Lost/reassign,
director monthly dashboard/drill-down/PDF, reference admin/import, bilingual
Bangla/English, mobile/keyboard accessibility). No placeholders; end with
"BMAD agent: Sally".
```

### 11.2 Epics - Sofia (`bmad-agent-po`)

```text
@bmad-agent-po Write aidlc-docs/modules/crm/inception/requirements/epics.md
for the CRM module. Create epics mapped to CRM spec sections/FR/BRS/NFR/AT/
edge cases and the seven CRM implementation units U-CRM-01..U-CRM-07 in the
execution plan, plus module foundation/manifest/RLS/reference/settings, deals
and draft quotations, lifecycle/send/approval/expiry, acceptance/Lost/
idempotency/concurrency, director dashboard/PDF/queued notifications,
Angular UI/bilingual localization, bulk import/guarded demo data/ops. Include
goals, requirement links, dependencies, acceptance outcomes and risks for
each epic. Trace all 73 mandatory FRs, 88 ATs, 25 edge cases and AMD rules.
No placeholders; end with "BMAD agent: Sofia".
```

### 11.3 User stories and acceptance criteria - Sofia (`bmad-agent-po`)

```text
@bmad-agent-po Write aidlc-docs/modules/crm/inception/requirements/user-stories.md
for the CRM module. Write vertical stories in persona/action/value form with
Given/When/Then acceptance criteria (happy path + refusal/edge) and named
tests using Method_WhenCondition_ExpectOutcome. Map 1:1 to all 88 AT-* tests
and all 25 edge cases E-01..E-25, 22 BRs, all mandatory FRs and 9 scenarios
in spec Appendix C.5. Cover: deal create/list/filter/detail/update/Lost/reassign
and ownership 404; quotation draft/lines/quantity/snapshots/server totals/
refresh/versions/discard/withdraw/reject; send checks/immutability; approval
threshold/content hash/invalidation/resubmission/SOD/approval queue; validity
15x24h/sync expiry/expiry job/notices/expiring list; acceptance evidence/atomic
Won/cancel others/deal lock/idempotency/Lost race; dashboard Dhaka-month
definitions/seed numbers/drill-down; PDF snapshot/hash/watermark; queued
notifications/email; audit/correlation; reference admin/settings; bilingual
UI/en-bn/BDT lakh/Dhaka formatting/responsive/keyboard; guarded bulk/demo
data/idempotency; test-server deploy/rollback/monitoring. Include negative
tests (manual Won, stale approval, cross-tenant 404, role 403, no direct SMTP,
no unlocalized strings). No placeholders; end with "BMAD agent: Sofia".
```

### 11.4 QA checkpoints - Sofia (`bmad-agent-po`)

```text
@bmad-agent-po Write aidlc-docs/modules/crm/inception/requirements/qa-checkpoints.md.
Turn every CRM acceptance criterion into a regression checkpoint with a named
test. Include API status/error matrix (401/403/404/422/409), tenant isolation/
RLS DEMO vs DEMO2 404, ownership anti-enumeration, price snapshot immutability,
server totals, state transition matrix, approval hash/SoD/threshold boundary
(1,00,000 vs 1,00,001), 15x24h expiry boundary incl. exact ValidUntil instant,
atomic acceptance rollback/concurrent acceptance/Lost race/idempotency replay
and 30-day expiry/conflict, dashboard Dhaka month boundary/7-420,000-7-of-18,
PDF snapshot/hash/DRAFT watermark/authorization, queued email no-inline send/
retry/dead-letter, tenant-safe cache no deals/secrets, audit append-only/
correlation, localization bn-BD/en/BDT lakh/Dhaka/bidirectional switching,
responsive/keyboard/no hardcoded strings, bulk import/guarded demo-data
idempotency, clean-clone/make/docker/coverage/security scans and agy evidence
closure. No placeholders; end with "BMAD agent: Sofia".
```

Build trace matrix rows for BRD→PRD→SRS→epic→story→acceptance criterion→QA checkpoint→planned unit/test, including all 88 ATs, 25 edge cases, 22 BRs and AMD/platform rules. Run `bmad-review` on personas/epics/stories/QA; fix blocking findings; run `agy` verification for the Stories batch (Section 3.3), save evidence under `aidlc-docs/modules/crm/reviews/agy/`, log/resolve/re-verify findings. Obtain story plan and generated-stories approvals; update state/audit.

**Exit:** CRM Story gate approved; every acceptance criterion has a named test; every epic maps to requirements; stories/QA cover full spec + module/platform integrations; `agy` evidence and issue log current; no code.

---

## 12. Phase 6 - Excel Companions (Optional, Only If Required)

If course/delivery policy requires workbook companions, create/maintain one committed converter script that reads Markdown tables and writes `.xlsx` workbooks for CRM BRD/PRD/SRS/personas/epics/user-stories/QA (matching Markdown IDs, no empty sheets). Markdown remains the source of truth; regenerate after any doc edit. Do not commit generated files if policy forbids; otherwise commit both converter and current workbooks with typed `docs:` commits. If not required, record "not applicable" in CRM state/audit rather than leaving unfinished placeholders.

---

## 13. Phase 7 - CRM Workflow Planning Gate

```text
@bmad-agent-pm Write aidlc-docs/modules/crm/inception/plans/execution-plan.md
formalizing the CRM module delivery plan from the approved CRM spec, BRD/PRD/
SRS, personas/epics/stories/QA, docs/CRM_Quotations_Deal_Management_Execution_Plan.md
and docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md.

Include phases and depth (module inception through construction, build/test,
test-server deployment/bulk data/live verification, release/retrospective),
units U-CRM-01..U-CRM-07 with sequence/dependencies/waves, quality/test gates,
risks and success criteria, module enablement/entitlement, reference/demo data
workstream (AcmeScenario DEMO, BulkVolume DEMO2, guarded endpoint/CLI), test-
server deployment/backup/rollback/black-box report workstream, open decisions/
owners, trace matrix closure, common-mistake/pre-release checks, Mermaid
workflow with a text fallback, and required agy verification evidence paths
for each CRM BMAD batch. End with "BMAD agent: John".
```

Run `bmad-review` on the workflow plan; run mandatory `agy` verification on this batch (Section 3.3), fix/re-verify valid findings, save evidence and update issue log/state/audit. Present the plan and obtain explicit Workflow Planning approval (approver/date/evidence). No code yet.

**Exit:** CRM Workflow Planning gate approved; execution plan `agy`-verified and consistent with execution plan/pipeline.

---

## 14. Phase 8 - CRM Application Design (Architecture, ERD, ADRs, API, Security)

Run Winston (`bmad-agent-architect`) in a fresh chat with approved CRM BRD/PRD/SRS/stories/decisions, CRM workflow plan, CRM spec 0.2, execution plan/pipeline, existing platform design artifacts and binding platform rules.

```text
@bmad-agent-architect Write the CRM Quotations & Deal Management module
application design under aidlc-docs/modules/crm/inception/application-design/.
Read the CRM spec (Revision 0.2 governs), approved CRM requirements/stories/
workflow plan, docs/CRM_Quotations_Deal_Management_Execution_Plan.md,
docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md, AGENTS.md,
.agents/rules/*.md, platform amendments AMD-01..05 and existing core design
artifacts under aidlc-docs/inception/application-design/ first.

Produce the required CRM focused designs (all complete, with BMAD agent line,
IDs/trace to spec, Mermaid diagrams with text fallback where applicable, no
angle-bracket placeholders):
1. architecture.md: module architecture crm.quotations inside ERP_net_23;
   project layout src/Modules/Erp.Crm{,Application,Infrastructure} following
   existing Erp.Legal/ABP module pattern; module manifest/extension contract
   (permissions, navigation, config, localization, jobs, events, migrations,
   entitlement module:crm.quotations, data ownership); DI/model configuration/
   DbSet wiring via IErpModelConfiguration/ErpDbContext; integration with core
   identity/TenantMembership, RBAC/ABAC, localization, audit, queued email,
   PDF/documents, numbering, configuration, caching, bulk import/export;
   SOLID/repository per aggregate + Unit of Work; tenant isolation/RLS;
   deployment/migration compatibility; test architecture; failure/resiliency
   behavior. Include explicit note D-CRM-01 supersedes spec standalone D-01.
2. erd.md: Mermaid erDiagram with text fallback + table contract, primary/
   foreign keys, unique/check constraints, indexes, RLS filter/block predicates
   and migration parity checklist for CRM reference tables (CrmCustomers,
   CrmProducts, CrmPriceLists, CrmPriceListItems with versions, CrmSalespeople
   linked to User/TenantMembership), CrmDeals (deal number, customer, owner,
   expected amount, Stage Open/Won/Lost, WonAt/WonQuotationId, LostAt/LostBy/
   LostReasonCode/LostReasonText, RowVersion, audit metadata), CrmQuotations
   (deal, unique version per deal, status/approval status, total/currency,
   ContentHash, SentAt/SentBy/ValidUntil, AcceptedAt/By/evidence/channel,
   Rejected/Withdrawn/Cancelled/Expired fields, RowVersion), CrmQuotationLines
   (product/snapshots/price list/version/quantity >=1 integer/unit price
   snapshot/line total/immutable after sent), CrmQuotationApprovals (hash,
   requested/decided, comment, only approval store), CrmQuotationEvidence,
   CrmQuotationPdf (hash/document ref), CRM idempotency table (if core 24h/
   scope is insufficient for 30-day send/accept/approve semantics), notice
   log/dedupe. Define how spec CrmAuditEvent maps to core append-only
   AuditEvents (no mutable duplicate chain). Include all CHECKs/FKs/filtered
   unique one Accepted per deal/indexes and strict SQL Server RLS predicates.
3. module-contract.md: exact manifest/permissions/roles/navigation keys/config
   keys/jobs/events/migrations/entitlement/localization locales; role matrix
   CrmSalesperson (own deals), CrmSalesDirector (all tenant deals/approval/
   dashboard/reassign), CrmAdmin (reference/settings, no deal access), tenant
   admin governance boundaries; server-side authorization/ownership 404 rules.
4. api-design.md: /api/app/crm/... route contracts per execution plan/spec
   sections 10.1-10.5 (reference/read + admin writes, deals CRUD/Lost/reassign/
   audit, quotation create/lines/refresh-prices/submit/approve/reject-approval/
   send/accept/reject/withdraw/discard/create-version/pdf/history/audit,
   dashboard/director + drill + expiring, director approval queue, guarded
   demo-data endpoint), request/response schemas, error codes/HTTP statuses,
   authorization/ownership/idempotency/Idempotency-Key replay/conflict rules,
   paging default 50/max 200/sorting/filtering, locale resolution, correlation
   IDs, OpenAPI strategy.
5. state-concurrency-design.md: named-action state machine/transition matrix,
   Draft editability/immutability, version rules, approval hash canonicalization
   and invalidation, threshold strict > 100,000, send checks, synchronous expiry
   check + idempotent expiry worker/notices, atomic acceptance/deal Won/cancel
   others using deal row lock and one transaction, Lost race/transitions,
   manual-Won refusal, idempotency lifetime/cleanup, optimistic/rowversion
   conflict handling, failure injection rollback strategy, test scenarios.
6. audit-notification-pdf-cache-design.md: core append-only audit event mapping
   with before/after/correlation and no update/delete routes; queued-only
   notification/email templates bn-BD/en and idempotent dedupe keys; PDF from
   stored snapshots with DRAFT watermark, company/deal/version/dates/validity/
   customer/lines/prices/totals/terms settings, content hash storage and
   regeneration check, authorized route; safe tenant-scoped cache for reference/
   settings/navigation only, explicit invalidation, never cache deals/quotes/
   approvals/evidence/PII secrets; cache metrics/isolation tests.
7. localization-design.md: module-owned versioned bn-BD/en resources for all CRM
   UI/error/notification/email/PDF/export strings, stable codes + localized
   messages, BDT lakh formatting/Bangla numerals/Asia/Dhaka dates, placeholder/
   plural validation, fallback chain, missing-key tests, UTF-8/Bangla PDF/font
   checks, no hardcoded user-visible strings.
8. bulk-demo-data-design.md: shared CSV/XLSX import types/templates/dry-run/
   validation/error report/Bangla UTF-8/idempotency for CRM reference data;
   CrmDemoDataSeeder profiles AcmeScenario (DEMO exact December scenario) and
   BulkVolume (DEMO2) generated via domain/application services in batches with
   deterministic keys; guarded POST /api/app/crm/admin/demo-data + optional
   DbMigrator CLI; environment flag Crm__DemoData__Enabled (default false),
   reset disabled by default, permission crm.demo_data.manage, audit, synthetic
   data only, no secrets/logging credentials; counts/verification plan.
9. security-review.md: authN/authZ on every route, ownership 404/role 403,
   cross-tenant/RLS isolation incl. background/report/PDF/demo seed, secret
   handling, PDF/evidence authorization, CSV/XLSX import safety, cache risks,
   audit tamper resistance, injection/upload/export risks, rate limits/support
   access, CSRF/CORS/HTTPS/log privacy (no customer PII beyond name/contact in
   logs), secure defaults, test plan.
10. ui-design.md: screen/route flows/information architecture for deal list,
    deal detail, quotation editor/detail, director approvals queue, director
    dashboard, CRM reference/settings/admin + import/demo data; roles/menu
    visibility; read-only sent views; blocked-action explanations using error
    codes; no manual Won; bilingual/en-bn labels; BDT lakh/Dhaka formatting;
    responsive/mobile/keyboard/accessibility; error/success message behavior
    (inline banners no blocking ABP error overlay); Playwright scenario map.
11. ADRs under application-design/adr/: multi-tenant ERP module integration
    (D-CRM-01 confirmed vs spec D-01), snapshot pricing/hash, lifecycle/
    approval/SoD, validity/expiry timezone, atomic acceptance/Lost/idempotency/
    concurrency, audit mapping to core chain, demo/bulk seeding, PDF storage/
    hash, caching policy, idempotency store decision, localization approach.
    Include recording of confirmed/remaining decisions.
12. test-architecture.md: unit/architecture/API-real-SQL/Angular/Playwright/
    security/performance/clean-clone test mapping to 88 ATs, 25 E cases, 22 BRs,
    134 baseline API + CRM tests, test fixtures/isolation/demo data, failure
    injection/concurrency tests, observability/health checks, evidence paths.
    Include migration parity checklist and explicit acceptance that no EF
    InMemory is used for persistence/RLS tests.

Record assumptions/open points honestly (do not invent legal advice or claim
requirements not confirmed). Trace AMD/platform rules and all CRM spec
requirements. Run no code generation. End with "BMAD agent: Winston".
```

### 14.1 Required CRM design deliverables before gate

Under `aidlc-docs/modules/crm/inception/application-design/` confirm:
`architecture.md`, `erd.md`, `module-contract.md`, `api-design.md`, `state-concurrency-design.md`, `audit-notification-pdf-cache-design.md`, `localization-design.md`, `bulk-demo-data-design.md`, `security-review.md`, `ui-design.md`, `test-architecture.md`, plus `adr/` entries and any supporting diagrams.

### 14.2 Review, `agy` verification, and gate

- Run `bmad-review` on the complete design batch; fix blocking findings with Winston in a fresh chat (hand off artifacts by file path).
- Run mandatory `agy` verification (Section 3.3) against CRM spec/plan/pipeline + platform architecture; save evidence under `aidlc-docs/modules/crm/reviews/agy/`; log `AGY-CRM-xxx`; resolve/re-verify valid findings; record issue-log closure/waivers.
- Verify: every diagram has Mermaid syntax + text fallback; ERD/migration parity includes all tables/FKs/CHECKs/indexes/RLS; module manifest/entitlement/permissions/roles; API/error/status/idempotency/ownership contracts; state machine/concurrency/transaction/expiry; audit mapping/core chain; queued-email only; cache policy/no secrets/no deals cached; localization/bilingual/BDT/Dhaka; bulk/demo data guards; security review; ADRs; test architecture; all 88 ATs/25 E/22 BRs/99 FRs traced; no application code exists.
- Present the design and obtain explicit Application Design gate approval (approver/date/evidence in module and root audit/state).

**Exit:** CRM Application Design gate approved after `bmad-review` and closed `agy` verification; no CRM code yet.

---

## 15. Phase 9 - CRM Units Generation and Ticket Tree

```text
@bmad-agent-po Slice the CRM Quotations & Deal Management module into units,
stories, acceptance criteria and tests in the ticket tree using the approved
CRM PRD/SRS/epics/user-stories/QA/architecture/ERD/module contract/focused
designs/decisions and docs/CRM_Quotations_Deal_Management_Execution_Plan.md.

Write aidlc-docs/modules/crm/inception/plans/unit-plan.md, ticket tree and
unit trace closure. Use the units:
- U-CRM-01 Module foundation, data model, reference data & settings
- U-CRM-02 Deals & Draft quotations
- U-CRM-03 Lifecycle, send, approval & expiry
- U-CRM-04 Acceptance, Lost, idempotency & concurrency
- U-CRM-05 Director dashboard, PDF & notifications
- U-CRM-06 Angular CRM UI & localization
- U-CRM-07 Bulk reference import, demo data & ops
Every story belongs to one unit with acceptance criteria/tests, inputs,
outputs, dependencies and exit criteria. Map all 99 FRs (73 mandatory + 26
recommended), 22 BRs, 16 NFRs, 88 ATs, 25 edge cases, 9 scenarios and 9
settings; include module/platform integration, audit, queued email, cache,
localization, RLS, idempotency/concurrency, demo data and deploy/rollback
stories. Validate traceability closure; no placeholders; end with
"BMAD agent: Sofia".
```

Run `bmad-review`/trace validation, then mandatory `agy` verification for units batch; resolve/re-verify valid findings and save evidence/update issue log. Obtain explicit Units Generation approval (approver/date/evidence). Update state/audit/trace.

**Exit:** CRM Units Generation gate approved; unit plan/ticket tree/trace closure complete; construction authorized; all valid `agy` findings closed; no feature code yet.

---

## 16. Phase 10 - CRM Construction per Unit

Run AI-DLC per-unit loop after dependencies and design artifacts are approved. All unit artifacts live under `aidlc-docs/modules/crm/construction/{unit}/...` (plans under `aidlc-docs/modules/crm/construction/plans/`). One unit/story per fresh chat with Amelia (`@bmad-build`); independent reviews with `@bmad-code-review`.

### 16.1 Per-unit steps

| Step | Work | Output |
|---|---|---|
| 1 | Functional Design: aggregates, entities/value objects, invariants, state transitions, validations, authorization/ownership, API behavior, error codes, acceptance mapping | `aidlc-docs/modules/crm/construction/{unit}/functional-design/` |
| 2 | NFR Requirements: security/RLS, performance/paging, reliability/transaction boundaries, idempotency, audit, localization/accessibility, test targets | `.../{unit}/nfr-requirements/` |
| 3 | NFR Design: SQL locking/isolation, concurrency/idempotency, caching (safe metadata only), observability, failure/retry, RLS/indexes, localization/PDF/email integration | `.../{unit}/nfr-design/` |
| 4 | Infrastructure Design: EF entity/table/constraints/indexes/RLS migration, repository/UoW mappings, DI/module wiring, DbSeeder manifest/permissions/roles/settings/templates, configuration keys, storage/PDF, background job/outbox | `.../{unit}/infrastructure-design/` |
| 5 | Code Generation Plan: exact files, repository interfaces/UoW boundaries, module contract, API/contracts, migrations, localization resources, tests, trace/acceptance links, risks; obtain explicit plan approval | `.../construction/plans/{unit}-code-generation-plan.md` |
| 6 | Code Generation: implement one approved story/unit slice per fresh chat via `@bmad-build`; apply all engineering rules; write unit tests + required API/integration/Angular/E2E tests; update trace/state/audit; commit small typed changes; run `@bmad-code-review` and fix blocking findings | Code, migrations/seed, tests, review evidence |
| 7 | Unit verification: run relevant unit/architecture/API/UI tests, coverage, lint; capture evidence; update module state/audit/trace; re-run `agy` on any materially changed design/plan artifact before approval; obtain unit approval | Unit completion evidence; next unit authorized |

### 16.2 Engineering rules for every CRM story

- **Module/architecture:** CRM lives under `src/Modules/Erp.Crm`, `Erp.Crm.Application`, `Erp.Crm.Infrastructure` with ABP module classes; shared persistence via `ErpDbContext` + `CrmModelConfiguration : IErpModelConfiguration`; `ErpApiModule`/`ErpInfrastructureModule` dependency wiring; `Erp.slnx` references; API endpoints in `src/Erp.Api/EndpointsCrm.cs` registered from `ErpEndpoints.cs`; API/application never reference `DbContext` directly; repository per aggregate + Unit of Work at use-case level; no generic `IRepository<T>` leaking `IQueryable`/EF types. Follow `src/Modules/Erp.Legal*` as concrete pattern.
- **Module manifest/entitlement:** idempotent seed of `crm.quotations` manifest, permission catalog entries, roles `CrmSalesperson`/`CrmSalesDirector`/`CrmAdmin`, navigation keys, config definitions/settings, localization resources/templates; register via `IModuleRegistry`; enable for DEMO/DEMO2 test tenants; enforce `module:crm.quotations` server-side on API/background jobs/reports/exports; disabling preserves data.
- **Tenant isolation/authorization:** `TenantId` on every CRM entity; EF query filter + strict SQL Server RLS filter/block predicates in migration (`FILTER`/`BLOCK` as existing platform pattern); tenant resolved server-side from validated membership, never client header/payload; cross-tenant read/write returns 404; ownership failures 404; role denial 403; validation 422 with field-level errors; conflicts 409 with stable code; no UI-only authorization. Every route/job/report/dashboard/PDF/export checks auth + permission + ownership/tenant.
- **Domain correctness:** server-computed totals and line totals (ignore/reject client totals/prices); line quantity positive integer only (`>=1`, decimals rejected `LINE_QUANTITY_INVALID`); price copied from price list version at line add, never changes; FR-QUO-014 explicit refresh-prices preview/apply only for Draft; snapshots never silently refreshed; products removed from active price list preserve line/snapshot, allow send with warning (FR-QUO-015); one quote belongs to one deal; unique `(DealId, VersionNumber)`; version numbers assigned server-side and never reused; Draft-only edit/delete; sent/final state immutable (`QUOTATION_NOT_EDITABLE`); no generic status endpoint/status PATCH; discard Draft -> Cancelled reason `DiscardedDraft` (never hard delete); create new version copies lines into new Draft, old unchanged; sent withdrawal requires reason -> `Withdrawn`.
- **Approval:** strict threshold `total > 100,000 BDT` requires Director approval (exactly 100,000 does not); approval/content hash canonical deterministic over lines/prices/quantities/totals/currency/template-relevant content; any Draft content edit invalidates approval (`APPROVAL_STALE`/resubmit required regardless new total); pending/rejected block send; rejection requires comment; resubmission records a new approval row, keeps old; approver cannot be creator (`APPROVER_IS_CREATOR`, 403), optional sole-director setting only if PO confirms and audited; send rechecks deal Open, lines present, approval eligibility/hash; approval decision audited with comment/actor/time.
- **Validity/expiry:** `ValidUntil = SentAt + 15*24h` (UTC instant); acceptance checks `now >= ValidUntil` synchronously -> `QUOTATION_EXPIRED` regardless job state; expiry job is idempotent safety net (re-run no duplicate transitions/audit); `Sent -> Expired` via named transition; expiring-soon 3-day window/list (FR-EXP-007/008) and notices deduped; all UTC storage, `Asia/Dhaka` display/business month; settings changes don't rewrite history (BR-22); exact boundary tests.
- **Acceptance/Lost/idempotency/concurrency:** acceptance requires Sent, unexpired, Open deal, evidence (`type`, reference or uploaded signed copy/doc ref per approved D-CRM-02) else `EVIDENCE_REQUIRED`; one SQL transaction locks deal row (`UPDLOCK`/`ROWLOCK` or approved DB lock helper), rechecks no accepted quote/already closed, marks quote Accepted + deal Won + `WonQuotationId` + cancels every other Draft/Sent quotation with correct reasons (`AcceptedOtherVersion`, Draft/Sent cancellation per transition matrix; Expired remains Expired), records evidence/actor/time/channel, writes core audit rows with one correlation ID and idempotency result, all-or-nothing; rollback injection test proves no partial state; concurrent acceptances serialize, loser `DEAL_ALREADY_CLOSED`; Lost shares deal lock, requires controlled reason, `Other` requires text, sets Lost fields, Sent -> Withdrawn `DealLost`, Draft -> Cancelled `DealLost`, final/no reopen (`REOPEN_NOT_ALLOWED`), Lost cannot be accepted; acceptance vs Lost race only one wins; send/accept/approve accept `Idempotency-Key`: same key+same request returns original result (no second audit/win/send), same key different resource/request -> `409 IDEMPOTENCY_KEY_REUSED`, 30-day expiry/unique scope (if core 24h cannot serve, CRM scoped table per design). Manual Won route/field impossible -> `DEAL_WON_BY_ACCEPTANCE_ONLY`; reassign Director-only with active owner validation (`OWNER_INACTIVE`), reason, audit.
- **Audit:** every create/update/Lost/reassign/status change/quotation create/Draft edit/send/approval request/decision/reject/withdraw/discard/expire/accept/win/cancellation writes core hash-chained append-only `AuditEvents` in same transaction/UoW; actor user or `System` for expiry; UTC timestamp, action, resource/id, before/after material fields, correlation ID; `/api/app/crm/.../audit` and history endpoints project; no application update/delete of audit rows (AT-AUD-02).
- **Dashboard/reporting:** all months calendar months in `Asia/Dhaka` converting UTC events; definitions: deals won count (`Stage=Won`, `WonAt` in month), total won value (sum `TotalAmount` of `WonQuotationId` for those deals), accepted quotes (`AcceptedAt` in month), sent quotes (`SentAt` in month regardless later status), raw accepted/sent shown as e.g. `7 of 18` (optional same-month ratio labelled not cohort), outstanding pipeline (Sent unexpired TotalAmount as at now), lost this month grouped by reason; indexed queries only; director role only (Salesperson 403); drill-down returns underlying authorized deals/quotes; exact seed December 2026: 7 won, BDT 420,000, 7 accepted of 18 sent, boundary Nov 30 23:30 UTC counted December, Nov-sent/Dec-accepted counted accepted not sent, `AT-DASH-01..06`.
- **PDF:** generated from stored quotation/line snapshots, never current price list; Draft PDF watermarked `DRAFT` and not sendable; Sent/final PDF shows company name/deal reference/version/dates/valid-until/customer/lines/qty/unit prices/totals/terms from settings (`Crm:Quotation:PdfTermsText`); Bangla/English fonts/content; store generated PDF/document ref + ContentHash; regeneration hash matches snapshots; authorized route (ownership/Director; cross-owner 404); evidence files via authorized routes only.
- **Notifications/email:** in-app `NotificationMessage` + email via `ICommunicationService.EnqueueAsync/EnqueueLocalizedAsync` into `EmailQueueMessages` inside same UoW/transaction for approval requested/decided, deal Won, expiry approaching (3 days) with template keys/locale snapshots/version/placeholder validation; idempotent dedupe keys; existing 60s configurable dispatcher/retries/dead-letter handles sending; **zero direct SMTP/provider library references in CRM/API/application** (architecture test).
- **Localization:** all CRM user-visible strings (Angular UI, validation/errors stable codes + localized messages, notifications, email templates, PDF, exports, bulk templates) come from module-owned versioned `bn-BD`/`en` resources; resolve user/request -> tenant default -> English; Bangla Unicode/search/fonts/PDF embedding, UTF-8 CSV/XLSX; locale never changes stored legal/financial/date meaning; no hardcoded visible text; missing required keys fail tests.
- **Caching:** use `ICacheService` for safe CRM reference/config/navigation metadata only (e.g. active price lists/products/settings if cached), tenant-scoped versioned keys, TTL, explicit invalidation on CRM writes, metrics; **never cache deals/quotations/approvals/evidence/PDF or secrets/PII without approval**; architecture test confines direct `IMemoryCache`.
- **Bulk/demo data:** CRM reference import uses shared `IBulkImportFramework` (CSV/XLSX templates, dry run, validation, error report, background job, idempotency, Bangla UTF-8, audit, secure download); `CrmDemoDataSeeder` via domain/application services in batches (not raw SQL bypassing rules), deterministic seed keys/idempotency, synthetic data only, counts summary no secrets; guarded `POST /api/app/crm/admin/demo-data` requires CRM Admin permission `crm.demo_data.manage` + `Crm__DemoData__Enabled=true` (default false), `ResetEnabled=false`, session tenant context, audit; optional CLI; never enable demo seeding in production.
- **Quality/process:** short cohesive methods/tests, no copy-paste/risky patterns, check dependencies, never disable linters/skip tests, small typed commits, no AI co-author, update trace/state/audit and preserve AGENTS rules; run relevant unit/arch/API/UI/lint tests per story and `bmad-code-review`.

### 16.3 BMAD build prompt template (CRM)

```text
@bmad-build Implement the approved CRM story from the ticket tree in ERP_net_23
(branch feature/crm-quotations-module). Read the story/acceptance criteria,
unit functional/NFR/infrastructure/code-generation design, CRM spec Revision 0.2,
approved CRM architecture/ERD/module contract/API/security designs, AGENTS.md,
.agents/rules/*.md and any AGY-CRM issue assigned to this story first.

Apply SOLID, repository per aggregate + Unit of Work, module boundaries,
tenant-scoped ERP module pattern (src/Modules/Erp.Crm* + IErpModelConfiguration
+ module manifest/entitlement), server-side authorization/RLS/404/403/422/409
rules, queued-only email (no direct SMTP), tenant-safe cache (never cache CRM
deals/quotes/approvals/secrets), Bangla/English localization with no hardcoded
user-visible strings, BDT lakh/Asia/Dhaka formatting, core append-only audit
with correlation, price snapshots/immutability/approval content hash/atomic
acceptance/Lost/idempotency/concurrency/expiry/dashboard/PDF rules as relevant.

Write pure unit tests for every business rule (no DB/network/file/SMTP/real
clock) and required real SQL Server API/integration tests, Angular tests and
Playwright E2E where applicable; never use EF InMemory for persistence/RLS
tests. Keep methods/tests short and single-purpose; do not copy-paste or add
unsafe dependencies; do not disable linters or skip failing tests; no secrets.

Run relevant tests/coverage/lint, update traceability, module/root state/audit
if applicable, and report files changed, tests run, acceptance criteria covered
and open questions. Do not implement unrelated stories. Commit in small typed
commits without any AI co-author line.
```

After each story/slice run `bmad-code-review` (independent review prompt) and resolve blocking findings. Keep commits small and typed; never commit secrets/reports/course materials.

### 16.4 Construction order and unit coverage

1. **U-CRM-01 — Module foundation, data model, reference data & settings:** projects/ABP module wiring/DI/`Erp.slnx`; module manifest/permissions/roles/entitlement/navigation/config/localization/template seed; CRM entities + `CrmModelConfiguration` + additive migration + RLS filter/block predicates on every CRM table + migration parity tests; CRM reference tables (customers/products/price lists/items versions/salespeople linked to User/TenantMembership); reference read/admin APIs/UI baseline; settings definitions/audit; numbering sequence; cache invalidation; security/ownership baseline; existing core suites remain green. Exit tests: migration fresh+upgrade, RLS/cross-tenant, reference CRUD/settings, module registration/entitlement, architecture boundaries.
2. **U-CRM-02 — Deals & Draft quotations:** deals create/list/detail/update/filter/paging/sorting/ownership; Lost API/domain; Director reassign; Draft quote create/edit/delete lines/quantity validation/server totals/price snapshots/refresh-prices preview/apply/hash; version creation basics; errors. Exit: `AT-DEAL-01..11`, `AT-QUO-01..14`, `AT-LIFE-01..05`, ownership/security tests.
3. **U-CRM-03 — Lifecycle, send, approval & expiry:** submit/approve/reject approval loop/hash binding/invalidation/SOD/threshold/queue; send checks/immutability/history; withdraw/reject/discard/reject approval flows; synchronous expiry check/idempotent expiry job/notices/expiring list/settings history. Exit: `AT-LIFE-06..08`, `AT-APP-01..12`, `AT-EXP-01..08`, `AT-AUD-01..03`, `AT-SEC-04..07`.
4. **U-CRM-04 — Acceptance, Lost, idempotency & concurrency:** acceptance evidence/atomic Won+cancel others/deal lock/rollback/concurrency/Lost race/idempotency keys replay/conflict/30-day cleanup/Lost transitions/audit projection endpoints. Exit: `AT-ACC-01..12`, `AT-LOST-01..04`, security/concurrency/idempotency tests.
5. **U-CRM-05 — Director dashboard, PDF & notifications:** Dhaka-month reporting/drill-down/pipeline/lost; PDF snapshot/hash/watermark/authorization/Bangla+English; queued in-app/email templates/idempotent notices; expiry/notification background worker integration. Exit: `AT-DASH-01..06`, `AT-PDF-01..03`, notification/email queue tests, access tests.
6. **U-CRM-06 — Angular CRM UI & localization:** /crm routes/screens/nav/guards/permission-filtered sidebar; deal list/detail; quotation editor/detail; approvals queue; director dashboard; reference/settings/import/demo screens; inline errors/success without blocking overlay; BDT lakh/Dhaka formatting; bn-BD/en resources/switch; responsive/mobile/keyboard/accessibility; Playwright bilingual flows. Exit: Angular specs/build/lint + E2E scenarios.
7. **U-CRM-07 — Bulk reference import, demo data & ops:** shared CSV/XLSX import types/templates/dry run/validation/error reports/Bangla UTF-8/idempotency/audit; `CrmDemoDataSeeder` AcmeScenario/BulkVolume; guarded `POST /api/app/crm/admin/demo-data` + optional `Erp.DbMigrator --crm-demo-seed`; env flags/config; test-server seed verification/counts; migration/rollback/ops docs; OpenAPI/docs updates. Exit: import tests, seed idempotency/counts, deploy/test-server smoke, full suite.

**Construction exit per unit:** functional design/NFR/NFR design/infrastructure design/code-generation plan approved; code + tests merged on branch with review evidence; unit/arch/API/UI tests relevant pass; dependencies/coverage/lint clean for changed surface; trace/state/audit updated; any changed design artifacts re-run through `agy` before unit gate; no unresolved valid findings.

---

## 17. Phase 11 - Build and Test

### 17.1 Required CRM test suites

| Suite | Scope | Tool |
|---|---|---|
| Unit (pure, fakes only) | All 22 BRs + domain/policy rules: deal/quotation invariants, integer quantity, price snapshots, server totals/refresh preview, content hash/invalidation, approval threshold strict >100,000 vs 100,001, SoD, expiration 15×24h boundary, transition matrix, acceptance cancellation matrix/rollback logic/idempotency replay/conflict, Lost transitions, dashboard month definitions/edge boundary, PDF snapshot/hash/watermark rules, BDT lakh/Dhaka formatters, demo seed deterministic idempotency logic, localization fallback/placeholder | xUnit |
| Architecture | Layer dependency rules, module boundaries/no cross-module internals, repository/UoW usage, no `DbContext` leakage, no direct SMTP/provider references outside adapter, direct `IMemoryCache` confined, module manifest/contract, migration/RLS parity tests, no hardcoded CRM strings where feasible | xUnit |
| API/integration (real SQL Server 2022, fresh + upgrade) | Migration fresh/existing DB; seed idempotent; module manifest/entitlement/roles/permissions; every `/api/app/crm/...` route happy/error/auth 401/role 403/ownership+tenant 404/validation 422/conflict 409; reference CRUD/admin/settings/audit; deals/filters/paging/sort; draft lines/snapshots/refresh/hash/versions; submit/approve/reject/send/withdraw/discard/reject/expire; acceptance evidence/atomic/cancel others/rollback injection/concurrent acceptance/Lost race/idempotency replay/conflict/30-day expiry; expiry job idempotency/synchronous acceptance; dashboard exact definitions/seed/UTC-Dhaka boundary; PDF snapshot/hash/watermark/authorization; queued email only+recipient locale/template; audit core chain/immutability/correlation; caching safe metadata/invalidation/tenant isolation/no deals cached; bulk import framework/templates/errors/UTF-8/idempotency; demo seed counts/idempotency/cross-tenant isolation; existing core suite remains green | xUnit WebApplicationFactory + real SQL Server (`ERPNET_TEST_CONNECTION`) |
| Angular | Component/service/guard tests for CRM list filters/paging/sort, detail/actions, quotation calculator/read-only/blocked messages, approvals queue, dashboard metrics/drill-down, reference admin/import/demo, errors/i18n/menu filtering/formatting; `npm test -- --watch=false --coverage`, lint, format, production build | Vitest/Angular CLI |
| E2E/UI | Playwright bilingual (`en`, `bn-BD`) flows: all 9 spec C.5 scenarios, role permissions/no manual Won, blocked action messages, acceptance/Lost/expiry, approval/SOD, cross-owner 404 behavior/no data leak, dashboard/PDF download, reference/import, mobile/keyboard/a11y, BDT lakh/Asia-Dhaka display; local + live test-server smoke | Playwright |
| Security/dependency | `dotnet list Erp.slnx package --vulnerable --include-transitive`, `npm audit --audit-level=high`, secret scan/manual check no secrets/history, auth/MFA/authz/tenant/RLS/upload/export/PDF/import safety checks, Red flags from security review | Scanners + tests + review |
| Performance/clean-clone | Representative CRM list/dashboard/pagination queries with indexes; 50 default/200 max page; bulk DEMO2 volume smoke; fresh clone `make install && make test && make lint`; `docker compose up` health-ready; coverage report; no laptop-only steps | k6/benchmark or timed API metrics as documented; clean-clone script |

### 17.2 Commands

```powershell
dotnet build Erp.slnx -c Release
dotnet test tests/Erp.UnitTests/Erp.UnitTests.csproj
dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj
dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj
dotnet format Erp.slnx --verify-no-changes
cd web
npm ci
npm test -- --watch=false --coverage
npm run lint
npm run format:check
npm run build
cd ..\e2e
npm ci
npx playwright install chromium
npx playwright test
cd ..
make lint
```

Use `Makefile` single-command targets (`make install`, `make build`, `make test`, `make lint`) and ensure Windows-documented equivalents in README match. Never use EF InMemory for persistence/RLS; set `ERPNET_TEST_CONNECTION`/documented test DB, fresh real SQL Server instance/container where possible; clean up CRM temp data after tests. For clean-clone verification see Section 20.

### 17.3 Coverage/quality floors and evidence

- Mandatory pure unit tests for every story/business rule; API/domain line coverage ≥80%, Angular console coverage ≥65% unless stricter/approved; zero compiler warnings and zero lint errors; never disable a linter rule or skip a failing test.
- Write CRM evidence under `aidlc-docs/modules/crm/construction/build-and-test/`: `build-instructions.md`, `unit-test-instructions.md`, `integration-test-instructions.md`, `e2e-test-instructions.md`, `architecture-test-instructions.md`, `security-and-dependency-tests.md`, `clean-clone-verification.md`, `build-and-test-summary.md` (actual commands/results/coverage/commit/test counts; include baseline vs CRM deltas; markdown tables/IDs complete, no placeholders, end with BMAD agent lines where business/design-style evidence).
- Run `bmad-review` on test evidence and resolve blocking findings. Run the mandatory pre-release `agy` verification sweep on the complete CRM BMAD artifact set/build-test evidence per Section 3.3; resolve valid findings/re-verify; issue log closed or PO waivers documented. Update module/root state/audit; obtain explicit Build and Test gate approval.

**Exit:** CRM Build and Test gate approved; all suites/coverage/lint/clean-clone/dependency/security/perf evidence pass; all 88 ATs/25 edge cases/22 BRs/16 NFRs covered; pre-release `agy` sweep closed; no unresolved valid findings.

---

## 18. Phase 12 - Test-Server Deployment, Bulk Dummy Data & Live Verification

Run only after Build and Test gate approval and Product Owner authorization to deploy to the test server. Never deploy to production from this runbook.

### 18.1 Test-server inventory and safety

- URLs: Platform `https://erp.radiowavehub.com`; DEMO `https://demo.erp.radiowavehub.com`; DEMO2 `https://demo1.erp.radiowavehub.com`.
- Host/runtime: systemd `erp-core-api.service`; local API listen `http://127.0.0.1:5080`; deployed dirs `/opt/erp-core/api` and `/opt/erp-core/web`; backups `/opt/erp-backups/abp-full-<stamp>` mode 0700; established local temp helper pattern stops service -> backs up app dirs -> extracts `api-linux`/`web-dist` tar -> chown/chmod -> starts -> polls `/health/ready`. Never commit helpers/secrets; exact server/DB credentials live server-side only / gitignored `CREDENTIALS.md`.
- Test-server env (never production): `Crm__DemoData__Enabled=true` only for seeding/acceptance window (default false; turn off after if required), `Crm__DemoData__ResetEnabled=false`, `Seed__CrmDemo=false` or explicit profile only if approved; existing email dispatcher/capture configuration; no production real SMTP/credentials in repo/logs.
- Before any change capture baseline: `/health/ready` all 3 domains, service active, DEMO/DEMO2 usage/seat counts (`/api/app/tenants/current/usage`), latest backups; verify test-server branch artifact is from approved CRM commit.

### 18.2 Pre-deployment checklist

- [ ] All CRM gates P0-P7 + Build and Test approved with `agy` evidence/issue log closed; PR/commit reviewed; branch clean (`git status`), no secrets/reports/course material staged.
- [ ] Approved CRM commit built from clean checkout; local suites green (unit/arch/API real SQL/Angular/Playwright/lint/clean-clone); OpenAPI regenerated; coverage floors met; dependency/secret scans clean.
- [ ] Migration reviewed: additive CRM tables/constraints/indexes/RLS/seed only; migration parity against ERD; existing core tables untouched except additive module/permission/config/localization/template/sequence seed additions; RLS filter/block verified.
- [ ] **Two backups ready:** application dirs backup convention verified; **SQL Server database backup taken/verified before applying migration** (app dir backup alone does not protect schema/data). Record backup path/stamp in gitignored report.
- [ ] DEMO/DEMO2 seat capacity checked for CRM test users/bulk profile; test accounts list ready; credentials only in gitignored `CREDENTIALS.md`; test server demo-data flags understood.
- [ ] Rollback plan and owner contact/approval recorded.

### 18.3 Deployment steps

1. **Build release artifacts** from approved CRM commit:

```powershell
$stage = "C:\temp\erp-crm-deploy"
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Path $stage | Out-Null
dotnet publish src/Erp.Api/Erp.Api.csproj -c Release -r linux-x64 --self-contained false -o (Join-Path $stage "api-linux")
cd web
npm ci
npm run build
cd ..
Copy-Item -Recurse "web\dist\web\browser" (Join-Path $stage "web-dist")
tar -czf (Join-Path $stage "erp-abp-update.tar.gz") -C $stage api-linux web-dist
Get-FileHash (Join-Path $stage "erp-abp-update.tar.gz") -Algorithm SHA256
```

Record commit hash + tar hash in test report. Do not use stale `--no-restore` if target `linux-x64` assets are absent (`NETSDK1047`); run normal restore/publish.

2. **Take SQL backup before migration** through existing DB admin mechanism (server-side only; no credentials in repo/prompts):

```sql
-- Execute on the live SQL Server using server-side credentials; adapt DB name/path to host.
BACKUP DATABASE [ErpNet] TO DISK = N'/var/opt/mssql/backup/ErpNet-pre-crm-20261219.bak'
WITH COPY_ONLY, INIT, CHECKSUM;
```

Verify backup completed in SQL output/log and record path/stamp in gitignored report. (If host path/DB name differs, use documented server admin runbook; never run blindly with guessed names.)

3. **Upload and deploy** using established SFTP/SSH pattern (local temp helpers; do not commit host credentials):
   - Stop `erp-core-api.service`.
   - Create `/opt/erp-backups/abp-full-<YYYYMMDDHHMMSS>` mode 0700; copy `/opt/erp-core/api` and `/opt/erp-core/web` into it.
   - Remove/replace deployed dirs; extract update tar into `/opt/erp-core` (or stage then swap); rename `api-linux`/`web-dist` to `api`/`web`; `chown -R root:root`, `chmod -R a+rX`.
   - Start `erp-core-api.service`.
4. **Verify startup/migration/seed:** poll `http://127.0.0.1:5080/health/ready` (up to 90 attempts x2s) expecting `status=ready`, `database=true`, dispatcher running/heartbeat fresh, `lastError=null`; check journal/log for CRM migration/seed errors. Startup `InitializeErpDatabaseAsync` applies additive migration + idempotent `DbSeeder`; verify CRM module manifest `crm.quotations`, permissions/roles, settings/config definitions, localization resources/templates, sequence, DEMO/DEMO2 enablement/entitlements; existing platform data/features unchanged.
5. **HTTPS health/smoke checks all 3 domains:**

```powershell
$domains = @("https://erp.radiowavehub.com","https://demo.erp.radiowavehub.com","https://demo1.erp.radiowavehub.com")
$paths = @("/health","/health/ready","/api/abp/application-configuration","/api/abp/application-localization?cultureName=bn-BD","/api/abp/api-definition","/")
foreach ($d in $domains) {
  foreach ($p in $paths) {
    $code = curl.exe -sS -o NUL -w "%{http_code}" "$d$p"
    Write-Output "$code $d$p"
  }
}
```

Confirm `main-*.js` bundle changed/current, `systemctl is-active erp-core-api.service` active, and existing ERP smoke checks (admin/tenant login, tenant switcher, dashboard/company profile/users/email queue/localization en/bn-BD) still pass.

6. **Seed dummy data (approved profiles; Section 18.4):** as CRM Admin in DEMO call `POST /api/app/crm/admin/demo-data` `{ "profile": "AcmeScenario" }`; in DEMO2 call `{ "profile": "BulkVolume" }`. Run each a second time to verify idempotent no duplicates/counts unchanged. Capture counts/summary; confirm no real external email sent (queued/capture transport).
7. **Execute live verification/black-box plan:** create/use tracked `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md` mapped to 88 ATs + edge/security/UI cases; execute API + Playwright/UI checks live; write evidence to gitignored `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md` (case ID/status/evidence/defect/fix). Include:
   - exact December dashboard `7` won, `BDT 420,000`, `7 of 18`; UTC/Dhaka boundary; Nov-sent/Dec-accepted scenario;
   - price snapshots survive price-list change; explicit refresh preview/apply; sent immutable; versions;
   - approval threshold 100,000 vs 100,001, hash invalidation, SOD, reject/resubmit/comment;
   - expiry synchronous acceptance refusal + idempotent job/notices; acceptance evidence/atomic cancellation/rollback/concurrency/Lost race/idempotency replay/conflict;
   - ownership 404/role 403/tenant DEMO vs DEMO2 404/isolation; no manual Won;
   - PDF snapshot/hash/DRAFT watermark/download authorization;
   - audit before/after/correlation/immutability; queued email rows/no inline send;
   - Bangla/English UI/errors/PDF/formatting/BDT/Dhaka/responsive/keyboard;
   - bulk seed counts/paging/perf smoke on DEMO2 and cross-tenant isolation.
8. **Defects:** fix on `feature/crm-quotations-module`, rerun full local regression, commit typed message, rebuild/redeploy with new backup stamp, retest failed cases + regression sweep, update report/state/audit; repeat until no valid open defects.
9. **Post-acceptance cleanup:** restore temp test settings/data; turn off `Crm__DemoData__Enabled` if not needed for reviewer; leave approved Acme/Bulk seed data; keep reports/credentials untracked; verify all domains healthy and record live state/backup path.

### 18.4 Bulk dummy data profiles/verification (summary of execution plan Section 9)

- **DEMO `AcmeScenario` (exact deterministic):** customers `Mr Hasan`, `Rahman Enterprise`, `Chattogram Traders`, inactive customer; products Sofa `BDT 60,000`, Cushion `BDT 1,500` + >=8 furniture items; price list `ACME-2026` v1 (Sofa 60,000/Cushion 1,500), v2 (Sofa 65,000); CRM users Rahim/Karim/Director/CRM Admin; December 2026 exact scenario: 7 Won deals total BDT 420,000, 7 accepted of 18 sent, Nov 30 23:30 UTC won counted Dec, Nov-sent/Dec-accepted, 18 sent statuses/approval states, boundary 100,000 no approval vs 100,001/120,000 approval, Lost each reason incl Other text, Open pipeline; supports 9 C.5 scenarios and AT tests.
- **DEMO2 `BulkVolume` (configurable):** ~100-120 customers, 50 products, 4 price-list versions, 20-25 salespeople, 500 deals (Open/Won/Lost), ~900 quotations across statuses/approvals, ~2,500 lines, ~150 approvals, ~100 evidence, ~2,500 audit events; prior months Jul-Nov plus current Open/Sent/Pending for UI filters; generated via domain/application services in batches; deterministic keys/idempotent; DEMO2 must not contaminate DEMO exact dashboard.
- **Mechanism:** `CrmDemoDataSeeder` via application services; guarded `POST /api/app/crm/admin/demo-data` (`AcmeScenario`/`BulkVolume`/`Both`) requires `crm.demo_data.manage` + `Crm__DemoData__Enabled=true` (default false), `ResetEnabled=false`; optional `Erp.DbMigrator --crm-demo-seed DEMO AcmeScenario`/`DEMO2 BulkVolume`; audit, idempotent, counts only; synthetic data only; no credentials/secrets logged/returned; bulk reference import additionally through shared CSV/XLSX framework.
- **Post-seed verify:** DEMO counts/dashboard exact (7/420,000/7 of 18), boundary cases, snapshots, statuses/approval states, Lost reasons, audit, PDF/hash, queued email, second seed no duplicates; DEMO2 volumes/paging/filters/performance, cross-tenant DEMO/DEMO2 hidden (404/not listed); UI default 50/max 200; bn/en switch; report counts in gitignored `CRM_*_Test_Report.md`.

### 18.5 Rollback/recovery

- **Application:** stop `erp-core-api.service`; restore `/opt/erp-core/api` and `/opt/erp-core/web` from `/opt/erp-backups/abp-full-<pre-deploy stamp>`; start; poll `/health/ready` all domains; verify smoke/health.
- **Database:** if migration/seed corrupts state, restore verified pre-migration SQL backup per server admin procedure (record evidence); additive CRM tables may remain if app rollback + module entitlement disable is approved, but never drop/alter core tables; document action in report/state/audit.
- **Feature switch:** disabling module/`module:crm.quotations` entitlement blocks CRM APIs/jobs/reports/navigation without deleting data; set `Crm__DemoData__Enabled=false` to close seed endpoint immediately.
- Stop and escalate to Product Owner/test-server owner if rollback or DB restore is required; do not attempt hidden destructive recovery.

**Exit:** Test-server acceptance gate approved by Product Owner; live black-box report complete (gitignored); all valid findings fixed/re-tested; backups/rollback evidence recorded; cleanup/live state verified.

---

## 19. Phase 13 - Production Readiness, Release and Publish

### 19.1 Production readiness package (Winston)

```text
@bmad-agent-architect Complete the production readiness package for the CRM
Quotations & Deal Management module under
aidlc-docs/modules/crm/operations/. Use the CRM spec/design/implementation,
approved execution plan, test-server evidence and platform policies.

Produce production-readiness.md, migration-plan.md, release-checklist.md,
release-notes.md and CRM runbooks under operations/runbooks/ covering:
- CRM module enablement/entitlement/plan roles/permissions rollout and
  disable/rollback without data loss;
- CRM additive migration rollout/verification/backup/restore, RLS parity,
  seed/backfill, and safe re-run/idempotency;
- guarded demo/bulk seed endpoint/CLI flags (disabled by default in
  production), synthetic data, cleanup/reset policy and credentials handling;
- expiry background job/notices monitoring, retry/idempotency/alerting;
- PDF/document storage retention/access, queued email templates/dispatcher
  health (reuse core queue runbook; no direct SMTP), tenant-safe cache
  invalidation, audit integrity/verification;
- support access/module troubleshooting/incident response/release rollback;
- UAT scenarios (all 9 C.5 scenarios, approval/SOD, atomic acceptance/Lost/
  concurrency/idempotency, expiry boundary, dashboard exact numbers, PDF/hash,
  cross-tenant/ownership/role errors, Bangla/English/BDT/Dhaka, bulk import/
  demo seed guards);
- monitoring/metrics/alerts/health checks/performance baseline and known
  limitations/residual external prerequisites;
- clean-clone/reproducibility/dependency/secret checks and hand-in checklist
  (README, OpenAPI, .env.example, Dockerfiles/compose, Makefile, SUBMISSION
  if required, architecture/ERD placement, no course material/tool files).

Do not claim any prerequisite/legal/security sign-off that is not actually
recorded. End with "BMAD agent: Winston".
```

### 19.2 Release checklist (includes common-mistake guardrails)

- [ ] All CRM AI-DLC gates approved with recorded approver/date/evidence in module and root state/audit; worktree clean; no unresolved valid `AGY-CRM` findings/waivers unrecorded; `bmad-review` and `bmad-code-review` evidence complete.
- [ ] CRM planning/design documents complete: BRD, PRD, SRS, questions/decisions, personas, epics, stories with Given/When/Then, QA checkpoints, architecture, UML/Mermaid with text fallback, ERD (+migration parity), engineering standards, module contract, API/OpenAPI, security review, focused designs (state/concurrency, audit/email/PDF/cache/localization/bulk-demo), ADRs, unit plan/ticket tree, construction evidence, build/test evidence, production readiness/runbooks/release notes; no `<...>` placeholders; all `[Answer]:` filled; `BMAD agent:` lines present; Excel copies current if required.
- [ ] Test-server deployment + live black-box verification accepted; AcmeScenario DEMO / BulkVolume DEMO2 seeded idempotently; exact dashboard/AT evidence recorded; report gitignored; no secrets/credentials committed; backups/rollback evidence recorded.
- [ ] All local/CI suites pass on final code: Unit, Architecture, API/integration real SQL Server (fresh+upgrade), Angular tests/lint/format/build/coverage, Playwright, CRM E2E, dependency/secret/security/performance checks; coverage floors met; zero warnings/lint errors; no disabled rules/skipped tests.
- [ ] Clean-clone check passes from fresh clone using README/Makefile: `make install` (includes Playwright browser install + all deps), `make build`, `make test` (prints coverage, no hand-started DB/undocumented `.env`), `make lint` (zero errors), `docker compose up` (healthy full stack one command). Fixes committed to Makefile/README/compose/CI/env example; no hidden laptop steps.
- [ ] Dependencies/security: `dotnet list Erp.slnx package --vulnerable --include-transitive` and `npm audit --audit-level=high` clean/accepted; no risky code/copy-paste hotspots/long methods/tests unreviewed; no secrets in history; no course material/transcripts/question papers/tool locks/memory files tracked.
- [ ] Git hygiene: small typed commits, human author only (no AI `Co-Authored-By` line), `.gitignore` strict, no `.env`/reports/credentials/stray files staged, no `--force` rewrite, branch up to date with `origin/main`.
- [ ] Hand-in files current: `README.md` exact setup/usage/test, `docs/api/openapi.yaml` all routes, `.env.example` placeholders, migrations/seed (incl. CRM), `Dockerfile` per component, `docker-compose.yml`, `Makefile`, `SUBMISSION.md` if required, architecture + ERD under application-design, module/root AI-DLC state/audit/reviews complete.
- [ ] Release notes/rollback/support/data retention/operations calendar updated; OpenAPI/implemented-features knowledge updated; external prerequisites disclosed; Product Owner release approval recorded.

### 19.3 Merge and release

```powershell
git switch main
git pull --ff-only
git switch feature/crm-quotations-module
git fetch origin
git status
# After approval and any required merge of origin/main into feature branch:
git switch main
git merge --no-ff feature/crm-quotations-module -m "feat: release CRM quotations and deal management module"
git tag crm-v1.0.0
git push origin main --tags
```

Stop if working tree not clean, gates not approved, report/secret/course files staged, AI co-author detected, or no PO release approval. Post-release: verify `/health/ready` all domains, smoke login/tenant switcher/CRM module visibility/dashboard seed/first-run API, monitor logs/alerts/backups; if release criterion fails, rollback per Section 18.5.

---

## 20. Phase 14 - Handover, Retrospective and Clean-Clone Verification

- Run `@bmad-retrospective` for the completed CRM module; record findings, follow-ups, lessons (including any common-mistake near-misses) under `aidlc-docs/modules/crm/operations/retrospective.md` or review folder; append state/audit.
- Hand over CRM architecture/ADRs/ERD/module contract/API/OpenAPI/runbooks (deploy/rollback, expiry job/notices, demo-data guards, PDF/document storage, queued email, cache, support access, monitoring), test evidence, AI-DLC/agy evidence/issue log, credentials handling procedure (never credentials in repo) and operations calendar.
- Use `bmad-agent-po` to replan next module based on release evidence.
- Final clean-clone verification before handover (run from a temp clone outside repo, document in gitignored report/build-test evidence):

```powershell
$clean = Join-Path $env:TEMP ("erp-crm-clean-" + (Get-Date -Format "yyyyMMddHHmmss"))
git clone https://github.com/fuadwasi/ERP_net_23.git $clean
Set-Location $clean
git switch main
# Follow README for prerequisites; then required one-command checks:
make install
make build
make test
make lint
docker compose up -d
# Verify API/web readiness per README/docker-compose, then tear down temp containers/clone
# Remove-Item -Recurse -Force $clean when done (never commit temp clone)
```

Expected: no manual hidden setup; coverage printed; tests/lint green; Docker one-command starts healthy stack; if any step fails, fix repository and repeat before final acceptance. Record exact commands/output in evidence without credentials/secrets.

**Exit:** handover/retrospective/state/audit complete; clean-clone evidence recorded; release post-smoke verified.

---

## 21. Pre-Commit, Pre-Push and Pre-Release Checklist (Quick Reference)

### Every commit/push

- [ ] `git status --short` shows only intended CRM/docs/rules/tests files staged; explicit `git add path...` (no blind `git add .`).
- [ ] `git diff --cached --check`; review diff; no debug leftovers/TODO scaffolding/long-method bloat/copy-paste.
- [ ] Commit message typed (`docs:`, `feat:`, `fix:`, `test:`, `chore:`, `refactor:`); `git log -1 --format=%B` has no AI `Co-Authored-By:` line.
- [ ] No secrets/`.env`/credentials/reports/course material/transcripts/question papers/tool locks/memory files; `.gitignore` intact.
- [ ] Relevant tests + coverage pass; linters/formatters clean (`make lint`); do not disable rules or skip failures.
- [ ] State/audit/trace/docs updated for the step; no placeholders/missing `BMAD agent:` lines.

### Every AI-DLC gate

- [ ] BMAD artifacts complete, reviewed (`bmad-review`), valid `agy` findings fixed/re-verified with issue-log evidence; no unresolved valid findings/waivers unrecorded.
- [ ] `aidlc-docs/modules/crm/aidlc-state.md` & `audit.md` (and root append at gate) updated; approver/date/evidence recorded.
- [ ] Clean-clone/lint/test status verified as appropriate to phase; docs/no-placeholder/BMAD-agent/Given-When-Then checks pass.
- [ ] No later-stage work started before gate approval (no code/migration before design+units gates).

### Before test-server deploy/release

- [ ] Section 18.2 + 19.2 checklists complete: backups (app+DB), clean branch, correct artifacts/commit, health checks, demo-data flags/guards, credentials only local, rollback ready, live report gitignored.
- [ ] `make install && make build && make test && make lint` and `docker compose up` clean-clone verified; dependency vulnerability checks clean; secret history check clean.
- [ ] Architecture/ERD in required folder; Dockerfiles/compose/.env.example/OpenAPI/README/SUBMISSION/migrations+seed present; release notes/state/audit updated.

---

## 22. Document and Code Tree (CRM Module)

```text
ERP_net_23/
  AGENTS.md                              updated context + durable delivery-hygiene rules
  .gitignore                             secrets/build/AI state/reports/test outputs protected
  .env.example                           placeholder configuration keys (CRM/test/demo flags documented)
  Makefile / docker-compose.yml / README.md
  .agents/
    rules/architecture-and-security.md
    rules/bangladesh-compliance-and-i18n.md
    rules/queued-email-and-caching.md
    rules/delivery-hygiene-and-common-mistakes.md
    skills/erp-bangladesh-compliance/SKILL.md
    skills/erp-queued-email-outbox/SKILL.md
    skills/erp-tenant-memory-cache/SKILL.md
    skills/erp-delivery-hygiene/SKILL.md
  .aidlc/aidlc-rules/                    AWS AI-DLC v1.0.0 unedited
  _bmad/                                 BMAD configuration/tools
  docs/
    CRM_Quotations_Deal_Management_Complete.md
    CRM_Quotations_Deal_Management_Execution_Plan.md
    CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md
    ai/architecture/ERP_Core_Platform_Implemented_Features_Knowledge.md
    api/openapi.yaml
    testing/CRM_Quotations_Deal_Management_BlackBox_Test_Plan.md
    testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md  (gitignored)
    hr-common-mistakes.md                (local input; do not commit course material to public repo)
  aidlc-docs/
    aidlc-state.md / audit.md             (append-only root history)
    inception/...                         (completed core platform artifacts — read-only baseline)
    construction/... / operations/... / reviews/agy/... (core history)
    modules/crm/
      aidlc-state.md / audit.md / tool-report.md
      inception/
        requirements/
          brd.md prd.md srs.md requirement-verification-questions.md decisions.md trace-matrix.md
          personas.md epics.md user-stories.md qa-checkpoints.md
        application-design/
          architecture.md erd.md module-contract.md api-design.md state-concurrency-design.md
          audit-notification-pdf-cache-design.md localization-design.md bulk-demo-data-design.md
          security-review.md ui-design.md test-architecture.md
          adr/
        plans/
          execution-plan.md unit-plan.md trace-matrix.md story-generation-plan.md user-stories-assessment.md ticket-tree.md
      construction/
        plans/U-CRM-01..07-code-generation-plan.md
        U-CRM-01..07/{functional-design,nfr-requirements,nfr-design,infrastructure-design}/
        build-and-test/{build-instructions,unit-test-instructions,integration-test-instructions,e2e-test-instructions,architecture-test-instructions,security-and-dependency-tests,clean-clone-verification,build-and-test-summary}.md
      operations/
        production-readiness.md migration-plan.md release-checklist.md release-notes.md retrospective.md
        runbooks/
      reviews/agy/
        README.md issue-log.md YYYYMMDD-HHmm-{batch}.md
  src/
    Modules/Erp.Crm/ Erp.Crm.Application/ Erp.Crm.Infrastructure/
    Erp.Infrastructure/Persistence/Migrations/... (additive CRM migration)
    Erp.Api/EndpointsCrm.cs, ApiContractsCrm.cs
  web/src/app/ (CRM components/services/routes/i18n resources)
  tests/Erp.UnitTests/Crm*, tests/Erp.ArchitectureTests/Crm*, tests/Erp.ApiTests/Crm*
  e2e/tests/crm-*.spec.ts
  SUBMISSION.md (only if required by delivery policy)
```

---

## 23. Stop Conditions

Stop and ask/record approval before:

- Writing CRM feature code, EF migrations, solution/project changes or schema before Application Design and Units Generation gates are approved.
- Starting/merging without any required Product Owner gate decision/approval or changing confirmed D-CRM-01 (ERP multi-tenant module) / adding standalone mode.
- Merging release branch to `main` or tagging release without test-server acceptance + every gate approved; force-pushing/rewriting shared history.
- Deploying to production (outside this runbook) or enabling test/demo seed endpoint in a production-like environment.
- Committing/deploying with unresolved valid `AGY-CRM` findings contrary to gate rule without documented PO waiver; letting `agy` author artifacts; skipping mandatory `agy`/`bmad-review`.
- Committing secrets/credentials/SMTP passwords/tokens/`.env`, course material/transcripts/question papers, local reports, or AI co-author lines; disabling linter rules, skipping failing tests or lowering approved coverage floors.
- Claiming clean-clone/one-command startup/lint/test/gates complete when they fail on a fresh clone; working around setup manually instead of fixing repo.
- Adding out-of-scope CRM features (invoices/payments/delivery/stock/discounts/taxes/multi-currency/customer portal/payroll/leads/marketing) or changing agreed tenant isolation/module boundary/bulk export security without approval.
- Altering/hardcoding CRM policy constants (threshold/validity/permissions/timezone/currency/settings history/price snapshots) or undermines security/RLS/audit/idempotency/concurrency semantics.
- Applying destructive DB changes/reset without fresh verified backup + explicit PO/DBA approval.
- Changing repository visibility, deleting tracked docs/requirements, enabling OpenSpec or installing new skills without approval.

---

## 24. Definition of Done (CRM Module)

- All CRM AI-DLC stages/gates approved with recorded approver/date/evidence in module + root state/audit; BMAD artifacts complete with no `<...>` placeholders, all `[Answer]:` filled, Given/When/Then acceptance criteria, `BMAD agent:` lines, trace closure (99 FRs incl. 73 mandatory + 26 recommended implemented/deferred with PO approval; 22 BRs, 16 NFRs, 88 ATs, 25 edge cases, 9 settings, D/OQ decisions resolved/recorded; 9 C.5 scenarios).
- Every CRM BMAD batch has `bmad-review` + mandatory `agy` evidence under `aidlc-docs/modules/crm/reviews/agy/`; issue log `AGY-CRM-xxx` closed/waivers documented; pre-release sweep passed; no unresolved valid findings.
- CRM implemented as tenant-scoped ERP module `crm.quotations`: module manifest/entitlement/permissions/roles/navigation/settings/localization/email templates/sequence; additive migration + strict RLS on every CRM table; cross-tenant returns 404; server-side ownership/role checks; all APIs `/api/app/crm/...` documented in OpenAPI.
- Domain invariants proven by named tests: server totals/price snapshots never silently changed; Draft edit only; Sent/final immutable; versions never reused; approval >100,000 bound to content hash/no self-approval/default; 15×24h synchronous expiry + idempotent job/notices; acceptance evidence + atomic Won/cancel others + rollback/concurrency/Lost race/idempotency replay/conflict; manual Won impossible; Lost reason final; dashboard Dhaka-month exact definitions/seed 7-won/BDT 420,000/7-of-18; PDF snapshot/hash/DRAFT watermark/authorized route; append-only core audit + correlation; queued-only email; safe tenant cache; bilingual bn-BD/en with BDT lakh/Asia-Dhaka and no hardcoded strings; guarded/idempotent synthetic demo/bulk data (DEMO AcmeScenario, DEMO2 BulkVolume).
- Angular CRM screens complete for all roles/permissions, responsive/keyboard accessible, inline localized errors without blocking overlay; Playwright bilingual E2E covering all 9 scenarios/roles/security/blocked actions/PDF/dashboard/reference/import.
- All local/CI suites pass: Unit, Architecture, API/integration real SQL Server (fresh + upgrade, never EF InMemory), Angular tests/lint/format/build, Playwright, security/dependency/perf; coverage floors met (API/domain ≥80%, Angular ≥65%); zero compiler warnings/lint errors; dependency scans clean; clean-clone `make install && make test && make lint` + `docker compose up` verified.
- Test server deployed with verified backups (app directories + pre-migration SQL DB), health/readiness all 3 domains, migration/seed successful, CRM module enabled, AcmeScenario DEMO / BulkVolume DEMO2 seeded idempotently, live black-box plan/report complete/gitignored, defects fixed/retested, rollback documented, PO acceptance recorded.
- Production readiness/runbooks/release checklist/release notes/retrospective complete; OpenAPI/implemented-features knowledge/README/ops docs updated; feature branch merged `--no-ff` to `main` after approval, optional tag; post-release smoke/monitoring verified; handover complete.
- Common-mistake prevention verified: complete docs/AI-DLC trail, small typed commits with no AI co-author, no secrets anywhere in history, `.gitignore` strict/no course material/tool/memory files committed, lint/tests/coverage clean, clean-clone one-command startup reproducible, safe dependencies, short focused functions/tests without copy-paste/risky patterns, hand-in files present (`README`, OpenAPI, `.env.example`, Dockerfiles/compose, Makefile, migrations/seed, architecture/ERD in `application-design`, `SUBMISSION.md` if required).

---

## 25. Prompt Appendix (CRM)

**Section 25.1 below contains the complete copy-paste BMAD/AI-DLC prompts** (from the opening `@bmad-...` tag to the end of each code block). The table below is only a quick index to their locations in this document.

| Purpose | Prompt opening |
|---|---|
| Start CRM AI-DLC | `Using AI-DLC, extend the existing ERP_net_23 by adding CRM Quotations & Deal Management (crm.quotations) ...` (Section 9) |
| CRM BRD | `@bmad-agent-analyst Write aidlc-docs/modules/crm/inception/requirements/brd.md ...` (Section 10.1) |
| CRM PRD | `@bmad-agent-pm Write aidlc-docs/modules/crm/inception/requirements/prd.md ...` (Section 10.2) |
| CRM SRS | `@bmad-agent-pm Write aidlc-docs/modules/crm/inception/requirements/srs.md ...` (Section 10.3) |
| CRM Personas | `@bmad-agent-ux-designer Write .../personas.md ...` (Section 11.1) |
| CRM Epics | `@bmad-agent-po Write .../epics.md ...` (Section 11.2) |
| CRM User Stories | `@bmad-agent-po Write .../user-stories.md ...` (Section 11.3) |
| CRM QA Checkpoints | `@bmad-agent-po Write .../qa-checkpoints.md ...` (Section 11.4) |
| CRM Workflow Plan | `@bmad-agent-pm Write .../plans/execution-plan.md ...` (Section 13) |
| CRM Application Design | `@bmad-agent-architect Write CRM application design under aidlc-docs/modules/crm/inception/application-design/ ...` (Section 14) |
| CRM Units | `@bmad-agent-po Slice CRM into units U-CRM-01..07 ...` (Section 15) |
| Build CRM story | `@bmad-build Implement the approved CRM story from the ticket tree ...` (Section 16.3) |
| CRM code review | `@bmad-code-review Review the CRM story/branch against SOLID, repository/UoW, module boundary, tenant/RLS, tests and acceptance criteria...` |
| CRM production readiness | `@bmad-agent-architect Complete CRM production readiness package under aidlc-docs/modules/crm/operations/...` (Section 19.1) |
| Clean-clone verification | Follow Section 20 from fresh clone with `make install && make build && make test && make lint` + `docker compose up` |
| Retrospective | `@bmad-retrospective Run the retrospective for the completed CRM module...` (Section 20) |
| Review CRM docs | `@bmad-review Review CRM requirements/stories/design/test evidence...` |
| `agy` verification (each batch) | `agy -p "<CRM verification prompt with paths, spec/plan/platform checks, findings table AGY-CRM-xxx, PASS/FAIL>" --print-timeout 15m --output-format text` saved under module reviews |
| Fix `agy` finding | Reopen owning specialist (Mary/John/Sally/Sofia/Winston) with CRM spec/plan/pipeline, verification file and `AGY-CRM-xxx`; fix doc, record resolution, targeted `agy` re-verification |
| Delivery hygiene | Follow `.agents/rules/delivery-hygiene-and-common-mistakes.md` / skill `erp-delivery-hygiene`; run pre-commit/pre-gate checks Section 21 |

### 25.1 Full copy-paste BMAD prompt library

These are the complete ready-to-copy prompts for every CRM BMAD step. The same prompts appear in context in the phase sections above; this library keeps them in one place for execution. Copy from the opening `@bmad-...` through the end of the code block.

#### 25.1.1 AI-DLC start - CRM brownfield module extension

```text
Using AI-DLC, extend the existing ERP_net_23 ERP Core Platform by adding the
CRM Quotations & Deal Management module (module id crm.quotations) as a
tenant-scoped module of the existing ERP. This is a brownfield module extension,
not a greenfield project.

Read first (in order):
- docs/CRM_Quotations_Deal_Management_Complete.md (Revision 0.2 governs; Appendix Z traceability only)
- docs/CRM_Quotations_Deal_Management_Execution_Plan.md (v1.1)
- docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md (this runbook)
- AGENTS.md, .agents/rules/*.md, .agents/skills/*/SKILL.md
- docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (AMD-01..AMD-05)
- aidlc-docs/aidlc-state.md, aidlc-docs/audit.md and existing completed platform design artifacts under aidlc-docs/inception/application-design/
- docs/architecture/ERP_Core_Platform_Implemented_Features_Knowledge.md

Context: existing ERP Core Platform on branch feature/crm-quotations-module
(from main at 91d4b9c) with working modules under src/Modules/Erp.*, shared
ErpDbContext/migrations/DbSeeder, Erp.Api endpoints, Angular console, real
SQL Server/xUnit/Playwright tests and deployed test server. No CRM code,
EF migration or CRM schema exists yet. D-CRM-01 is confirmed by the Product
Owner: CRM is a multi-tenant ERP module (not the spec's standalone D-01
assumption). Remaining decisions must be confirmed/recorded per the plan.

Run AI-DLC Inception for the CRM module: Workspace/context assessment using
existing platform artifacts (no unnecessary full reverse engineering),
Requirements Analysis, User Stories, Workflow Planning, Application Design and
Units Generation before any feature code. Write CRM artifacts under
aidlc-docs/modules/crm/ and append root audit/state entries at each gate.
Use one BMAD specialist per fresh chat and hand off artifacts by file path.
Every business/design document ends with its BMAD agent line; no placeholders;
every [Answer]: answered; Given/When/Then criteria with named tests.

Hard constraints:
- CRM is a tenant-scoped module crm.quotations: every CRM table has TenantId with
  EF query filter + strict SQL Server RLS; cross-tenant access returns 404;
  module manifest/entitlement module:crm.quotations; permissions/roles for
  Salesperson, Sales Director and CRM Admin; reuse ERP identity, RBAC/ABAC,
  localization, audit, queued email, PDF/documents, numbering, configuration,
  caching and bulk import/export without duplicating credential/security tables.
- All 99 FRs (73 mandatory + 26 recommended), 22 BRs, 16 NFRs, 88 AT tests,
  25 edge cases, 9 settings, D-01..D-11/OQ-01..OQ-11 resolved/recorded. Core
  invariants: server-computed totals; snapshot prices; draft-only edits; sent
  quotes immutable; version numbers never reused; > BDT 1,00,000 requires
  Director approval bound to content hash and separation of duties; 15x24h
  validity with synchronous acceptance check + idempotent expiry job/notices;
  acceptance/deal-Won/other-quote-cancellation atomic under deal lock;
  manual Won impossible; Lost requires reason and is final; Dhaka calendar-month
  director dashboard definitions (seed December: 7 won, BDT 4,20,000, 7 of 18);
  PDF snapshot/hash/DRAFT watermark; append-only core audit with correlation;
  send/accept/approve idempotency (30 days); ownership 404/role 403/validation
  422/conflict 409.
- Out of scope: invoices, payments, delivery, stock, discounts, taxes,
  multi-currency, customer self-service, payroll, leads, marketing, customer
  service, reopening Lost deals, intermediate stages unless OQ-09 changes.
- Platform rules: SQL Server 2022 real DB for integration tests (never EF
  InMemory); UTC storage + Asia/Dhaka display/business months; Bangla (bn-BD)
  and English (en) first-class UI/errors/templates/PDF/exports, no hardcoded
  user-visible strings; BDT decimal(18,2) + lakh display; all email queued in
  EmailQueueMessages via ICommunicationService with configurable 60s dispatcher
  and no direct SMTP; tenant-scoped ICacheService caching of safe low-churn
  metadata only (never deals/quotes/approvals/secrets); shared bulk
  import/export; module contracts/ABP project pattern; SOLID/repository per
  aggregate + Unit of Work.
- Mandatory agy verification after each BMAD batch with command/prompt/output
  evidence and AGY-CRM-xxx issue log; no gate with unresolved valid finding;
  agy never authors artifacts; bmad-review + AI-DLC gates apply.
- Common-mistake prevention: complete docs/no <...>/all [Answer]: filled/
  BMAD agent lines/Given-When-Then; keep aidlc state/audit current; small typed
  commits; no AI co-author; no secrets/course material/tool lock files;
  lint/tests/coverage/clean-clone make targets/one-command Docker verified;
  no disabled lint rules or skipped tests; no copy-paste/long functions/tests.

Do not write CRM application code, EF migrations or schema changes before the
Application Design and Units Generation gates are approved. Create/refresh
module state, audit and review workspace, run the stage prompts in this
pipeline, answer questions, run bmad-review and agy verification, and stop at
each gate for Product Owner approval.
```

#### 25.1.2 Requirements - Mary BRD

```text
@bmad-agent-analyst Write aidlc-docs/modules/crm/inception/requirements/brd.md
for the CRM Quotations & Deal Management module (crm.quotations) of ERP_net_23.
Use docs/CRM_Quotations_Deal_Management_Complete.md (Revision 0.2 governs),
docs/CRM_Quotations_Deal_Management_Execution_Plan.md,
docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md,
AGENTS.md, .agents/rules/*.md, docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md
and existing completed platform architecture/implemented-features documents.

Include business context (Acme Furniture quotations/deal management), goals,
stakeholders/roles (Salesperson, Sales Director, CRM Admin, System; platform/
tenant governance), scope in/out, measurable success criteria, business
requirements with BR/BRQ IDs mapped to the 22 business rules and mandatory
spec items, decisions/assumptions (D-CRM-01 confirmed ERP multi-tenant module;
remaining D-CRM-02/OQ defaults as open items until PO confirms), risks,
dependencies on existing ERP foundations, traceability to spec sections/
requirements, and acceptance of ERP integration constraints (tenant isolation/
RLS, module manifest/entitlement, audit, queued email, PDF, localization,
caching, bulk import/export). Explicitly exclude invoices, payments, delivery,
stock, discounts, taxes, multi-currency, customer self-service, payroll, leads,
marketing and customer service. State that spec D-01 standalone assumption is
superseded. Do not leave angle-bracket placeholders; trace AMD-01..05 where
relevant; end with "BMAD agent: Mary".
```

#### 25.1.3 Requirements - John PRD

```text
@bmad-agent-pm Write aidlc-docs/modules/crm/inception/requirements/prd.md for
the CRM Quotations & Deal Management module in ERP_net_23. Use the approved
brd.md, docs/CRM_Quotations_Deal_Management_Complete.md (0.2 governs),
execution plan/pipeline, AGENTS/rules and existing platform docs.

Include product vision, roles/journeys, capability map mapped to the 99 FRs
(73 mandatory + 26 recommended across DEAL/QUO/LIFE/APP/EXP/ACC/REJ/FIND/
DASH/PDF/NOT/AUD), CRM module screens (deal list, deal detail, quotation
editor/detail, director approvals queue, director dashboard, CRM reference/
settings/admin, bulk import/demo data), module lifecycle/entitlement
experience, bulk dummy/demo data experience (guarded test-only), export/PDF,
notifications, success measures, release phases/units and traceability to every
BR. Cover the platform integration choices explicitly: tenant module
crm.quotations inside ERP, reuse of identity/RBAC/ABAC/localization/audit/
queued email/PDF/numbering/configuration/caching/bulk; no duplicate credential
store. No placeholders; end with "BMAD agent: John".
```

#### 25.1.4 Requirements - John SRS

```text
@bmad-agent-pm Write aidlc-docs/modules/crm/inception/requirements/srs.md
using the approved CRM BRD/PRD, docs/CRM_Quotations_Deal_Management_Complete.md
(0.2 governs), execution plan, platform amendments and existing platform SRS/
design as integration baseline.

Include functional requirements with stable IDs traceable to every spec FR
(FR-DEAL/QUO/LIFE/APP/EXP/ACC/REJ/FIND/DASH/PDF/NOT/AUD - 99 total, 73
mandatory + 26 recommended) covering: deal create/list/detail/update/Lost/
reassign/ownership; quotation drafts, lines, integer quantity, price snapshots,
server totals, refresh prices, versioning, immutability, send checks, reject/
withdraw/discard; high-value approval loop (> BDT 1,00,000 strictly), content
hash binding/invalidation, separation of duties, rejection/resubmission; 15x24h
validity, synchronous expiry acceptance check, idempotent expiry job/notices;
evidence acceptance, atomic deal Won + cancel other quotes, row locks,
idempotency keys/replay/conflict, Lost transitions; rejection/Lost reasons;
search/history/paging; Dhaka-month director dashboard definitions/drill-down;
PDF snapshots/hash/DRAFT watermark; queued notifications/email; append-only
audit/correlation; ownership 404, role 403, validation 422, conflict 409.

Include non-functional NFR-01..NFR-16 (security, reliability, auditability,
performance paging 50/max 200, BDT/lakh, UTC/Dhaka, usability/accessibility,
logging privacy, Bangla/English), data model requirements/constraints/indexes/
RLS, API contract/error codes (section 10.5), settings (9 settings, audited,
never rewrite history), edge cases E-01..E-25, acceptance tests AT-* mapping,
and explicit requirements for ERP multi-tenant integration (module manifest,
tenant RLS/404, reuse of core email queue/PDF/audit/localization/cache/bulk,
no duplicate identity/credentials). Record decisions D-CRM-01 (confirmed),
D-CRM-02.. and OQ-01..OQ-11 statuses with choices/reasons/consequences;
explicitly note D-CRM-01 supersedes spec D-01 standalone. No placeholders;
trace AMD-01..05 where applicable; end with "BMAD agent: John".
```

#### 25.1.5 Requirements questions and decision register

```text
Using the approved CRM BRD/PRD/SRS and docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md,
complete aidlc-docs/modules/crm/inception/requirements/requirement-verification-questions.md
using AI-DLC lettered options + Other + [Answer] for every question (no blank
answers), and create aidlc-docs/modules/crm/inception/requirements/decisions.md
recording all spec D-01..D-11/OQ-01..OQ-11 and CRM decisions D-CRM-01.. with
choice, rationale, consequence, status, approver/date. Confirm D-CRM-01 as
ERP multi-tenant module crm.quotations (spec D-01 standalone superseded) and
record every remaining Product Owner confirmation needed before design/build
(acceptance actor/evidence channels, validity semantics, Director scope,
quantities, PDF terms, sole-Director self-approval policy, Draft discard,
deal stages, currency, performance target, bulk/demo profiles and test-server
accounts). Build/update aiDLC trace matrix v1 mapping BRD/PRD/SRS/AT/E/FR/BR/
NFR. Do not start code; no placeholders; update state/audit and return summary
for bmad-review + agy verification.
```

#### 25.1.6 Personas - Sally

```text
@bmad-agent-ux-designer Write aidlc-docs/modules/crm/inception/requirements/personas.md
for the CRM module using the CRM spec (0.2), approved BRD/PRD/SRS, execution
plan and platform rules. Cover Salesperson (Rahim/Karim), Sales Director
(Director), CRM Admin, System/background expiry-notice worker, plus platform
admin/tenant owner/admin governance needs (module enablement, no automatic
deal access for generic tenant admin). Include goals, pains, key journeys
(deal creation, quote preparation/price refresh, revision/versioning, high-
value approval, send/accept/reject/withdraw/discard, expiry, Lost/reassign,
director monthly dashboard/drill-down/PDF, reference admin/import, bilingual
Bangla/English, mobile/keyboard accessibility). No placeholders; end with
"BMAD agent: Sally".
```

#### 25.1.7 Epics - Sofia

```text
@bmad-agent-po Write aidlc-docs/modules/crm/inception/requirements/epics.md
for the CRM module. Create epics mapped to CRM spec sections/FR/BRS/NFR/AT/
edge cases and the seven CRM implementation units U-CRM-01..U-CRM-07 in the
execution plan, plus module foundation/manifest/RLS/reference/settings, deals
and draft quotations, lifecycle/send/approval/expiry, acceptance/Lost/
idempotency/concurrency, director dashboard/PDF/queued notifications,
Angular UI/bilingual localization, bulk import/guarded demo data/ops. Include
goals, requirement links, dependencies, acceptance outcomes and risks for
each epic. Trace all 73 mandatory FRs, 88 ATs, 25 edge cases and AMD rules.
No placeholders; end with "BMAD agent: Sofia".
```

#### 25.1.8 User stories and acceptance criteria - Sofia

```text
@bmad-agent-po Write aidlc-docs/modules/crm/inception/requirements/user-stories.md
for the CRM module. Write vertical stories in persona/action/value form with
Given/When/Then acceptance criteria (happy path + refusal/edge) and named
tests using Method_WhenCondition_ExpectOutcome. Map 1:1 to all 88 AT-* tests
and all 25 edge cases E-01..E-25, 22 BRs, all mandatory FRs and 9 scenarios
in spec Appendix C.5. Cover: deal create/list/filter/detail/update/Lost/reassign
and ownership 404; quotation draft/lines/quantity/snapshots/server totals/
refresh/versions/discard/withdraw/reject; send checks/immutability; approval
threshold/content hash/invalidation/resubmission/SOD/approval queue; validity
15x24h/sync expiry/expiry job/notices/expiring list; acceptance evidence/atomic
Won/cancel others/deal lock/idempotency/Lost race; dashboard Dhaka-month
definitions/seed numbers/drill-down; PDF snapshot/hash/watermark; queued
notifications/email; audit/correlation; reference admin/settings; bilingual
UI/en-bn/BDT lakh/Dhaka formatting/responsive/keyboard; guarded bulk/demo
data/idempotency; test-server deploy/rollback/monitoring. Include negative
tests (manual Won, stale approval, cross-tenant 404, role 403, no direct SMTP,
no unlocalized strings). No placeholders; end with "BMAD agent: Sofia".
```

#### 25.1.9 QA checkpoints - Sofia

```text
@bmad-agent-po Write aidlc-docs/modules/crm/inception/requirements/qa-checkpoints.md.
Turn every CRM acceptance criterion into a regression checkpoint with a named
test. Include API status/error matrix (401/403/404/422/409), tenant isolation/
RLS DEMO vs DEMO2 404, ownership anti-enumeration, price snapshot immutability,
server totals, state transition matrix, approval hash/SoD/threshold boundary
(1,00,000 vs 1,00,001), 15x24h expiry boundary incl. exact ValidUntil instant,
atomic acceptance rollback/concurrent acceptance/Lost race/idempotency replay
and 30-day expiry/conflict, dashboard Dhaka month boundary/7-420,000-7-of-18,
PDF snapshot/hash/DRAFT watermark/authorization, queued email no-inline send/
retry/dead-letter, tenant-safe cache no deals/secrets, audit append-only/
correlation, localization bn-BD/en/BDT lakh/Dhaka/bidirectional switching,
responsive/keyboard/no hardcoded strings, bulk import/guarded demo-data
idempotency, clean-clone/make/docker/coverage/security scans and agy evidence
closure. No placeholders; end with "BMAD agent: Sofia".
```

#### 25.1.10 Workflow Planning - John

```text
@bmad-agent-pm Write aidlc-docs/modules/crm/inception/plans/execution-plan.md
formalizing the CRM module delivery plan from the approved CRM spec, BRD/PRD/
SRS, personas/epics/stories/QA, docs/CRM_Quotations_Deal_Management_Execution_Plan.md
and docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md.

Include phases and depth (module inception through construction, build/test,
test-server deployment/bulk data/live verification, release/retrospective),
units U-CRM-01..U-CRM-07 with sequence/dependencies/waves, quality/test gates,
risks and success criteria, module enablement/entitlement, reference/demo data
workstream (AcmeScenario DEMO, BulkVolume DEMO2, guarded endpoint/CLI), test-
server deployment/backup/rollback/black-box report workstream, open decisions/
owners, trace matrix closure, common-mistake/pre-release checks, Mermaid
workflow with a text fallback, and required agy verification evidence paths
for each CRM BMAD batch. End with "BMAD agent: John".
```

#### 25.1.11 Application Design - Winston

```text
@bmad-agent-architect Write the CRM Quotations & Deal Management module
application design under aidlc-docs/modules/crm/inception/application-design/.
Read the CRM spec (Revision 0.2 governs), approved CRM requirements/stories/
workflow plan, docs/CRM_Quotations_Deal_Management_Execution_Plan.md,
docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md, AGENTS.md,
.agents/rules/*.md, platform amendments AMD-01..05 and existing core design
artifacts under aidlc-docs/inception/application-design/ first.

Produce complete CRM deliverables (no placeholders, BMAD agent line, trace
IDs, Mermaid diagrams with text fallback):
1. architecture.md: crm.quotations module inside ERP_net_23; project layout
   src/Modules/Erp.Crm{,Application,Infrastructure} following Erp.Legal/ABP
   pattern; module manifest/extension contract/permissions/navigation/config/
   localization/jobs/events/migrations/entitlement module:crm.quotations/data
   ownership; IErpModelConfiguration/ErpDbContext/ErpApiModule wiring;
   integration with core identity/TenantMembership, RBAC/ABAC, localization,
   audit, queued email, PDF/documents, numbering, configuration, caching, bulk
   import/export; SOLID/repository per aggregate + Unit of Work; tenant
   isolation/RLS; deployment/migration compatibility; test architecture;
   resiliency/failure behavior; D-CRM-01 note superseding spec D-01 standalone.
2. erd.md: Mermaid erDiagram + text fallback + table contract/PK/FK/unique/
   CHECK/indexes/RLS predicates/migration parity checklist for CRM reference
   tables (CrmCustomers, CrmProducts, CrmPriceLists, CrmPriceListItems with
   versions, CrmSalespeople linked to User/TenantMembership), CrmDeals,
   CrmQuotations, CrmQuotationLines, CrmQuotationApprovals, CrmQuotationEvidence,
   CrmQuotationPdf, CRM idempotency table if core 24h/scope insufficient,
   notice dedupe; map CRM audit to core append-only AuditEvents (no duplicate
   mutable chain); all constraints/checks/filtered unique accepted quote/index.
3. module-contract.md: exact manifest/permissions/roles CrmSalesperson/
   CrmSalesDirector/CrmAdmin/navigation/config/jobs/events/migrations/
   entitlement/localization; ownership/server-side auth rules; admin no deal
   access by default.
4. api-design.md: /api/app/crm/... endpoint/request/response contracts per
   execution plan/spec 10.1-10.5, error codes/statuses, auth/ownership/
   idempotency replay/conflict, paging 50/max 200/sort/filter, locale,
   correlation IDs, OpenAPI strategy.
5. state-concurrency-design.md: named-action state machine/transition matrix,
   draft-only edit/immutability/versioning, approval content hash canonicalization/
   invalidation/threshold/SoD, send checks, expiry synchronous check + idempotent
   worker/notices, atomic acceptance/Won/cancel others with deal row lock,
   Lost race/transitions/manual-Won refusal, idempotency lifetime/cleanup,
   concurrency/rollback-injection test design.
6. audit-notification-pdf-cache-design.md: core append-only audit mapping/
   before-after/correlation; queued-only notification/email templates bn-BD/en
   and dedupe; PDF from snapshots with DRAFT watermark/company/deal/version/
   dates/validity/customer/lines/prices/totals/terms/content hash/authorized
   route; safe tenant-scoped cache metadata only/invalidation/metrics/tests
   (never cache deals/quotes/approvals/PII/secrets).
7. localization-design.md: module-owned versioned bn-BD/en resources for UI/
   errors/notifications/email/PDF/export; stable codes + localized messages;
   BDT lakh/Bangla numerals/Asia-Dhaka dates; fallback/placeholder/plural
   validation; missing-key tests; UTF-8/Bangla PDF/fonts; no hardcoded strings.
8. bulk-demo-data-design.md: shared CSV/XLSX import types/templates/dry-run/
   validation/error reports/Bangla UTF-8/idempotency; CrmDemoDataSeeder
   AcmeScenario DEMO exact Dec scenario/BulkVolume DEMO2 via domain services
   in batches/deterministic keys; guarded POST /api/app/crm/admin/demo-data
   + optional DbMigrator CLI; Crm__DemoData__Enabled default false/ResetEnabled
   false/permission/audit/synthetic data/no credentials in logs; count
   verification.
9. security-review.md: authN/authZ/ownership 404/role 403/tenant RLS/background/
   report/PDF/demo isolation, secret handling, imports/upload/export safety,
   cache risks, audit tamper resistance, injection, rate limits/support
   access, HTTPS/log privacy, secure defaults and tests.
10. ui-design.md: CRM route/screen specs (deal list/detail, quotation editor/
    detail, director approvals queue, director dashboard, reference/settings/
    admin/import/demo), role menu visibility, read-only sent views, blocked
    action messages using error codes, no manual Won, bilingual bn-BD/en,
    BDT lakh/Dhaka formatting, responsive/mobile/keyboard/accessibility, inline
    error/success no blocking overlay, Playwright map.
11. ADRs under application-design/adr/: multi-tenant module integration (D-CRM-01
    confirmed vs spec D-01), snapshot pricing/hash, lifecycle/approval/SoD,
    validity/expiry timezone, atomic acceptance/Lost/idempotency/concurrency,
    audit mapping/core chain, demo/bulk seeding, PDF storage/hash, cache policy,
    idempotency store, localization.
12. test-architecture.md: unit/architecture/API-real-SQL/Angular/Playwright/
    security/perf/clean-clone mapping to 88 ATs, 25 E cases, 22 BRs, 134 core
    baseline + CRM tests, fixtures/isolation/demo data, rollback/race tests,
    migration parity, observability/health; never EF InMemory for persistence/
    RLS.
Record open assumptions honestly; do not invent legal/security sign-off. Run
no code generation. End with "BMAD agent: Winston".
```

#### 25.1.12 Units Generation - Sofia

```text
@bmad-agent-po Slice the CRM Quotations & Deal Management module into units,
stories, acceptance criteria and tests in the ticket tree using the approved
CRM PRD/SRS/epics/user-stories/QA/architecture/ERD/module contract/focused
designs/decisions and docs/CRM_Quotations_Deal_Management_Execution_Plan.md.

Write aidlc-docs/modules/crm/inception/plans/unit-plan.md, ticket tree and
unit trace closure. Use the units:
- U-CRM-01 Module foundation, data model, reference data & settings
- U-CRM-02 Deals & Draft quotations
- U-CRM-03 Lifecycle, send, approval & expiry
- U-CRM-04 Acceptance, Lost, idempotency & concurrency
- U-CRM-05 Director dashboard, PDF & notifications
- U-CRM-06 Angular CRM UI & localization
- U-CRM-07 Bulk reference import, demo data & ops
Every story belongs to one unit with acceptance criteria/tests, inputs,
outputs, dependencies and exit criteria. Map all 99 FRs (73 mandatory + 26
recommended), 22 BRs, 16 NFRs, 88 ATs, 25 edge cases, 9 scenarios and 9
settings; include module/platform integration, audit, queued email, cache,
localization, RLS, idempotency/concurrency, demo data and deploy/rollback
stories. Validate traceability closure; no placeholders; end with
"BMAD agent: Sofia".
```

#### 25.1.13 Implementation - `bmad-build` story/unit

```text
@bmad-build Implement the approved CRM story from the ticket tree in ERP_net_23
(branch feature/crm-quotations-module). Read the story/acceptance criteria,
unit functional/NFR/infrastructure/code-generation design, CRM spec Revision 0.2,
approved CRM architecture/ERD/module contract/API/security designs, AGENTS.md,
.agents/rules/*.md and any AGY-CRM issue assigned to this story first.

Apply SOLID, repository per aggregate + Unit of Work, module boundaries,
tenant-scoped ERP module pattern (src/Modules/Erp.Crm* + IErpModelConfiguration
+ module manifest/entitlement), server-side authorization/RLS/404/403/422/409
rules, queued-only email (no direct SMTP), tenant-safe cache (never cache CRM
deals/quotes/approvals/secrets), Bangla/English localization with no hardcoded
user-visible strings, BDT lakh/Asia/Dhaka formatting, core append-only audit
with correlation, price snapshots/immutability/approval content hash/atomic
acceptance/Lost/idempotency/concurrency/expiry/dashboard/PDF rules as relevant.

Write pure unit tests for every business rule (no DB/network/file/SMTP/real
clock) and required real SQL Server API/integration tests, Angular tests and
Playwright E2E where applicable; never use EF InMemory for persistence/RLS
tests. Keep methods/tests short and single-purpose; do not copy-paste or add
unsafe dependencies; do not disable linters or skip failing tests; no secrets.

Run relevant tests/coverage/lint, update traceability, module/root state/audit
if applicable, and report files changed, tests run, acceptance criteria covered
and open questions. Do not implement unrelated stories. Commit in small typed
commits without any AI co-author line.
```

#### 25.1.14 Code Review - `bmad-code-review`

```text
@bmad-code-review Review the implemented CRM story/unit/branch in ERP_net_23
(branch feature/crm-quotations-module) against the approved story and acceptance
criteria, CRM spec Revision 0.2/original requirements, approved architecture/
ERD/module contract/API/state-concurrency/security/audit-email-PDF-cache/
localization/bulk-demo/test designs, AGENTS.md and .agents/rules/*.md.

Check SOLID/dependency direction, repository per aggregate + Unit of Work, no
DbContext leakage, module boundaries/no core edits beyond approved extension
points, tenant isolation/RLS/404/403/422/409 behavior, authorization on every
path (API/job/report/export/PDF), price snapshots/immutability/approval hash/
SoD/expiry/atomic acceptance/Lost/idempotency/concurrency/audit/queued-email/
cache/localization/BDT-Dhaka/PDF rules, pure unit test quality/coverage and
real-SQL/API/Angular/Playwright coverage of acceptance criteria/edge cases,
common-mistake safeguards (no secrets/hardcoded strings/skipped tests/disabled
linters/copy-paste/overlong functions; clean-clone/typed commits/no AI
co-author), and missing tests/trace gaps. Report blocking/major/minor findings
with file/line evidence and required fixes. Do not modify files unless asked.
```

#### 25.1.15 E2E/API test generation - `bmad-qa-generate-e2e-tests`

```text
@bmad-qa-generate-e2e-tests Add API and Playwright E2E tests for the CRM
Quotations & Deal Management feature(s) in ERP_net_23 (branch
feature/crm-quotations-module) following the repository's existing test
harnesses. Read the approved CRM stories/acceptance criteria, QA checkpoints,
test architecture, execution plan/pipeline and AGENTS/rules.

Use real SQL Server for API/integration tests (never EF InMemory), pure fakes
for unit tests, and Playwright with the existing browser/config conventions for
bilingual (en and bn-BD) UI scenarios. Cover the 9 spec C.5 scenarios and
all relevant AT-* cases/edge cases/roles/tenant isolation/ownership 404/403/
422/409/validation/price snapshots/versions/approval hash/SoD/expiry boundary/
atomic acceptance/Lost/idempotency/concurrency/idempotency replay-conflict/
dashboard exact seed numbers/PDF hash/watermark/authorization/audit/queued
email/localization/responsive-keyboard/blocked action messages. Keep tests
short, named Method_WhenCondition_ExpectOutcome, deterministic/idempotent with
unique data and cleanup. Do not disable linters or weaken assertions; do not
commit secrets/reports. Report files/tests added and evidence.
```

#### 25.1.16 Production Readiness - Winston

```text
@bmad-agent-architect Complete the production readiness package for the CRM
Quotations & Deal Management module under
aidlc-docs/modules/crm/operations/. Use the CRM spec/design/implementation,
approved execution plan, test-server evidence and platform policies.

Produce production-readiness.md, migration-plan.md, release-checklist.md,
release-notes.md and CRM runbooks under operations/runbooks/ covering:
- CRM module enablement/entitlement/plan roles/permissions rollout and
  disable/rollback without data loss;
- CRM additive migration rollout/verification/backup/restore, RLS parity,
  seed/backfill, and safe re-run/idempotency;
- guarded demo/bulk seed endpoint/CLI flags (disabled by default in
  production), synthetic data, cleanup/reset policy and credentials handling;
- expiry background job/notices monitoring, retry/idempotency/alerting;
- PDF/document storage retention/access, queued email templates/dispatcher
  health (reuse core queue runbook; no direct SMTP), tenant-safe cache
  invalidation, audit integrity/verification;
- support access/module troubleshooting/incident response/release rollback;
- UAT scenarios (all 9 C.5 scenarios, approval/SOD, atomic acceptance/Lost/
  concurrency/idempotency, expiry boundary, dashboard exact numbers, PDF/hash,
  cross-tenant/ownership/role errors, Bangla/English/BDT/Dhaka, bulk import/
  demo seed guards);
- monitoring/metrics/alerts/health checks/performance baseline and known
  limitations/residual external prerequisites;
- clean-clone/reproducibility/dependency/secret checks and hand-in checklist
  (README, OpenAPI, .env.example, Dockerfiles/compose, Makefile, SUBMISSION
  if required, architecture/ERD placement, no course material/tool files).

Do not claim any prerequisite/legal/security sign-off that is not actually
recorded. End with "BMAD agent: Winston".
```

#### 25.1.17 Retrospective - `bmad-retrospective`

```text
@bmad-retrospective Run the retrospective for the completed CRM Quotations &
Deal Management module (epic/module) in ERP_net_23 using the evidence from
aidlc-docs/modules/crm/ (requirements, design, units, construction,
build-and-test, operations, reviews/agy), test/deployment/bulk-data/black-box
report evidence, git commits and the docs/hr-common-mistakes.md checklist.
Produce aidlc-docs/modules/crm/operations/retrospective.md with sourced
findings, what went well, what failed/near-misses, action items, follow-ups
for future modules, and acceptance/closure status. Confirm no unresolved valid
AGY-CRM findings, no secret/report/course material committed, clean-clone and
hand-in checks met; do not invent evidence. End with "BMAD agent: Sofia" or
the template-defined BMAD owner line.
```

#### 25.1.18 Document/evidence review - `bmad-review`

```text
@bmad-review Review the CRM Quotations & Deal Management module artifacts in
aidlc-docs/modules/crm/ (including the stated stage batch: requirements /
stories / workflow plan / design / units / build-test evidence / production
readiness as applicable) against docs/CRM_Quotations_Deal_Management_Complete.md
(Revision 0.2), docs/CRM_Quotations_Deal_Management_Execution_Plan.md,
docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md, AGENTS.md,
.agents/rules/*.md, platform amendments AMD-01..05 and existing platform
architecture. Check completeness, traceability, contradictions, placeholders,
Given/When/Then criteria, BMAD agent lines, decision coverage, tenant/security/
RLS/audit/queued-email/cache/localization/BDT-Dhaka/PDF/demo-data/test/deploy/
rollback requirements, common-mistake safeguards and gate exit criteria.
Report blocking/major/minor findings with file/section evidence and required
fixes; do not modify files. End with PASS/FAIL/conditional verdict.
```

#### 25.1.19 `agy` verification / fix loop

Use the full CRM verification prompt and PowerShell evidence-save pattern in Section 3.3 (`## Mandatory agy verification process`). After `agy` returns findings, reopen the owning BMAD specialist in a fresh chat with this prompt:

```text
Reopen <BMAD specialist name> for ERP_net_23 CRM module. Read
docs/CRM_Quotations_Deal_Management_Complete.md (Revision 0.2),
docs/CRM_Quotations_Deal_Management_Execution_Plan.md,
docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md,
aidlc-docs/modules/crm/reviews/agy/issue-log.md and the verification evidence
file <verification file path> containing findings <AGY-CRM-xxx list>.
Fix only the valid findings you own in the named CRM artifacts with the
source requirement winning over any wrong document wording; do not invent
requirements or modify files outside your artifact scope. Record resolution
references/status in the issue log when appropriate and update module/root
state/audit if it is a gate-level document. Do not mark findings false
positive without cited evidence; do not edit .aidlc/aidlc-rules. Return the
files changed and confirmation that the artifact is ready for targeted agy
re-verification.
```

### 25.2 Verification prompt appendix (batches)

Use the following openings with the Section 3.3 template and actual CRM document paths:

| Batch | Additional checks to require |
|---|---|
| Requirements | BRD/PRD/SRS/questions/decisions/trace matrix vs CRM spec Revision 0.2 + platform constraints; all `[Answer]:` filled; D/OQ decisions; 99 FR/22 BR/16 NFR/88 AT/25 E; D-CRM-01 ERP module deviation; no placeholders; BMAD agent lines; GM review gaps |
| Stories | personas/epics/user-stories/QA/story plans/trace matrix; Given/When/Then + named tests 1:1 to 88 AT/25 E; all roles/pages/flows/9 C.5 scenarios; module/deploy/bulk-demo/testing coverage; acceptance/edge trace; no placeholders; BMAD agent lines |
| Workflow Planning | CRM execution-plan module doc vs execution plan/pipeline/spec; phases/units/waves/gates/test/deploy/bulk-data workstreams/risks/decisions; Mermaid + text fallback; `agy` evidence paths |
| Design | Complete design deliverables list (architecture/ERD/module contract/API/state-concurrency/audit-email-PDF-cache/localization/bulk-demo/security/UI/test architecture/ADRs); migration/RLS parity; all constraints/invariants; common-mistake/clean-clone/test plan; no code yet |
| Units | Unit plan/ticket tree/trace closure covering U-CRM-01..07, all 99 FR/22 BR/16 NFR/88 AT/25 E/9 scenarios/edge/security/deploy/demo data, dependencies/order/exit criteria; trace closure |
| Pre-release sweep | All CRM inception/construction/build-test/operations artifacts + test/deploy/bulk-data evidence; verify all checks closes prior findings; final PASS/FAIL/residual risks; no unresolved valid findings |

---

## 26. Command Appendix (CRM)

```powershell
# Pre-flight / branch / status
git --version; dotnet --version; node --version; npm --version; docker --version; python --version; agy --version
agy -p "Reply with exactly: AGY_OK" --output-format text
git status --short
git branch --show-current
git log --oneline -10
git switch feature/crm-quotations-module
git log -1 --format=%B   # verify no AI Co-Authored-By line before pushing

# Baseline / regression verification
dotnet build Erp.slnx -c Release
dotnet test tests/Erp.UnitTests/Erp.UnitTests.csproj
dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj
dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj
dotnet format Erp.slnx --verify-no-changes
cd web; npm ci; npm test -- --watch=false --coverage; npm run lint; npm run format:check; npm run build
cd ..\e2e; npm ci; npx playwright install chromium; npx playwright test
cd ..

# Makefile one-command checks (verify from fresh clone before release)
make install
make build
make test
make lint
docker compose up -d
curl.exe -fsS http://127.0.0.1:5080/health/ready

# Dependency/security checks
dotnet list Erp.slnx package --vulnerable --include-transitive
cd web; npm audit --audit-level=high; cd ..
git ls-files | Select-String -Pattern '(^|/)\.env$|CREDENTIALS\.md|_bmad-output|skills-lock\.json|\.agents/\.skill-lock|memory-bank|hr-common-mistakes'

# agy CRM verification (fill prompt & batch; see Section 3.3)
$batch = "requirements"
$out = "aidlc-docs/modules/crm/reviews/agy/$(Get-Date -Format yyyyMMdd-HHmm)-$batch.md"
# Run agy -p $prompt --print-timeout 15m --output-format text; save header/prompt/output with UTF8

# Test-server production build/package
$stage = "C:\temp\erp-crm-deploy"
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Path $stage | Out-Null
dotnet publish src/Erp.Api/Erp.Api.csproj -c Release -r linux-x64 --self-contained false -o (Join-Path $stage "api-linux")
cd web; npm ci; npm run build; cd ..
Copy-Item -Recurse "web\dist\web\browser" (Join-Path $stage "web-dist")
tar -czf (Join-Path $stage "erp-abp-update.tar.gz") -C $stage api-linux web-dist

# Test-server post-deploy health checks (no secrets)
$domains = @("https://erp.radiowavehub.com","https://demo.erp.radiowavehub.com","https://demo1.erp.radiowavehub.com")
$paths = @("/health","/health/ready","/api/abp/application-configuration","/api/abp/application-localization?cultureName=bn-BD","/api/abp/api-definition","/")
foreach ($d in $domains) { foreach ($p in $paths) { "$(curl.exe -sS -o NUL -w '%{http_code}' "$d$p") $d$p" } }
```

Deployment SQL backup/demo-data details are in Section 18; server-side credentials must remain server-side/gitignored.

---

## 27. Definition of Done for This Runbook / Documentation Task

- `docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md` exists, complete, current with platform baseline (existing modules/tests/deploy/fixes), includes BMAD + AWS AI-DLC workflow phases/prompts/gates/`agy`/construction/build-test/test-server deployment/bulk dummy data/live testing/release/retrospective, and integrates common-mistake guardrails.
- `AGENTS.md` updated with current baseline and durable delivery-hygiene/common-mistake rules; `.agents/rules/` updated (existing rules fixed/cleaned + new `delivery-hygiene-and-common-mistakes.md`); `.agents/skills/` updated (existing skills link guards + new `erp-delivery-hygiene/SKILL.md`); `docs/hr-common-mistakes.md` treated as local input (not committed to public repo).
- All new/updated docs/rules/skills pass content checks (no encoding replacement chars/corrupted arrows, no unintended placeholders in committed docs except runbook command syntax variables; all relevant links/paths valid).
- Changes committed on `feature/crm-quotations-module` with small typed commit(s), human author only/no AI co-author line, and pushed to `origin/feature/crm-quotations-module`; unrelated pre-existing modified/untracked files untouched.

---

*End of CRM full execution pipeline.*
