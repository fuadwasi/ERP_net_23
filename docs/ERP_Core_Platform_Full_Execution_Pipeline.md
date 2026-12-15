# Full Execution Pipeline - ERP Core Platform (AI-DLC + BMAD + SQL Server)

> **Status:** Working guide, updated 2026-12-15 for amendments AMD-01 to AMD-05 - **Branch:** `release/erp-core-v1`
> **IMPORTANT:** This is an internal execution runbook. It is not a product requirement document. Archive it outside the repository before public release if the release policy forbids internal working docs.
> **Companion:** `docs/ERP_Core_Platform_Work_Plan.md`
> **Primary requirement input:** `docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md`
> **Binding amendments:** `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` - Bangladesh jurisdiction/labour-law compliance (AMD-01), Bangla/English multilingual support (AMD-02), database-queued email with configurable 1-minute scheduled dispatcher (AMD-03), tenant-safe in-memory caching (AMD-04) and mandatory antigravity-cli (`agy`) verification of BMAD documents (AMD-05)

---

## 1. Purpose

This is the end-to-end runbook for turning `ERP_net_23` into a publish-ready ERP Core Platform:

- **AWS AI-DLC** runs the lifecycle stages, question files, approval gates, state and append-only audit.
- **BMAD** specialists write the BRD, PRD, SRS, personas, epics, stories, acceptance criteria, QA checkpoints, architecture, UML, ERD, engineering standards, module contract and release readiness artifacts.
- **OpenSpec** is an optional data-model/spec accelerator. It is not a substitute for AI-DLC gates or the BMAD architect's ERD.
- The product is a **modular monolith** designed for future ERP modules.
- The code follows **SOLID**, the **repository pattern with Unit of Work**, mandatory **unit tests**, and a shared **bulk import/export** capability.
- The product is focused on **Bangladesh**: default jurisdiction `BD`, `BDT`, `Asia/Dhaka`, Bangla/English; versioned, effective-dated, legally reviewed **Bangladesh labour-law/jurisdiction rule packs** and statutory calendars/documents so workforce/HR/Payroll modules follow Bangladesh labour laws without hardcoded rules.
- The UI, validation/errors, notifications, email templates, PDFs, reports and exports are **multilingual** in Bangla (`bn-BD`) and English (`en`) and extensible to more languages; no hardcoded user-visible strings; locale never changes stored legal/financial meaning.
- **All email is queued in a database table** with tenant context; a **scheduled dispatcher runs every 1 minute by default (configurable)** and sends through a provider adapter. Request paths and modules never send email directly or open SMTP connections.
- **In-memory caching** via a tenant-safe cache abstraction over `IMemoryCache` avoids unwanted database calls for read-heavy low-churn reference data with explicit TTL, invalidation, metrics, single-flight and multi-instance coherence; never cache secrets.
- **SQL Server 2022** is the database.
- After each BMAD document batch is generated, **antigravity-cli (`agy`)** verifies it against the source requirements and amendments. Every finding is logged (`AGY-xxx`). No gate is approved with any unresolved valid finding: valid Blocking/Major findings are fixed by the owning BMAD specialist and re-verified; valid Minor findings are fixed or explicitly accepted by the product owner with rationale; false positives require cited evidence; any unresolved valid finding needs a documented, evidence-backed product-owner waiver in the audit/decision log.
- The final state merges the release branch to `main`, tags the release and publishes the product according to the team's visibility policy.

Nothing in this runbook should bypass an AI-DLC gate. No application code, migration or solution skeleton is created before the Application Design and Units Generation gates are approved.

---

## 2. Locked Defaults (confirm or override)

| Decision | Default |
|---|---|
| Branch | `release/erp-core-v1` created from `main` |
| Merge and tag | `--no-ff` merge to `main` only at the final release gate; Product Owner approves the release tag (default `v1.0.0`; use a course-submission tag only if required) |
| Database | SQL Server 2022 via Docker Compose for development; real SQL Server for integration/API tests |
| Runtime stack | ASP.NET Core on an approved .NET LTS (proposed .NET 10), EF Core, Angular standalone, Playwright |
| Architecture | Modular monolith; module manifest/contract; Core Platform modules and business modules with explicit boundaries |
| Engineering standards | SOLID; repository per aggregate; Unit of Work; no `DbContext` leakage; architecture tests; mandatory unit tests per story |
| Bulk data | Shared CSV/XLSX bulk import/export framework: templates, validation, dry run, background jobs, error reports, secure export downloads |
| AI-DLC | AWS AI-DLC rules v1.0.0 imported unedited at `.aidlc/aidlc-rules/`; `aidlc-docs/` for state, audit, plans, inception and construction evidence |
| BMAD | BMAD `method` and `core-tools` installed in the repository; one specialist per fresh chat; `_bmad/` committed |
| Scope | Whole Core Platform program; first delivery wave I-1 Tenant & Identity and I-2 Organization & Authorization; I-6 module/bulk designed in parallel and delivered after core tenant, authorization, job and document foundations |
| Commit | `AGENTS.md`, `.gitignore`, `.agents/rules/`, `.agents/skills/`, `_bmad/`, `.aidlc/aidlc-rules/`, `aidlc-docs/` (including `reviews/agy/`), application code, tests, OpenAPI, README, Makefile, `.env.example`, compose and Dockerfiles |
| Ignore | `.agents/.skill-lock.json`, `.agents/*.log`, `.opencode/`, `skills-lock.json`, `_bmad-output/`, `.aidlc/` runtime, `aidlc/` runtime, `bin/`, `obj/`, `node_modules/`, build output, `.env` (except `.env.example`), local secrets and caches. Keep `.agents/rules/` and `.agents/skills/` tracked |
| Extra docs | `docs/` is working material; archive it outside the repository before publishing if the release policy requires no extra docs; keep only `docs/api/openapi.yaml` when required |
| OpenSpec | Optional, permission-gated track for structured data-model/change specs; not enabled unless the product owner approves it |
| Jurisdiction and labour law | Bangladesh default (`BD`, `BDT`, `Asia/Dhaka`); versioned, effective-dated, legally reviewed legal rule sets covering Bangladesh Labour Act 2006, Labour Rules 2015 as amended, minimum wage and applicable sector rules; statutory calendars/templates/numbering/documents; qualified Bangladesh legal review sign-off before production; no hardcoded rules and no tenant override below mandatory legal minimum |
| Multilanguage | Bangla (`bn-BD`) and English (`en`) first-class in UI, validation/errors, notifications, email templates, PDFs, reports and exports; module-owned versioned localization resources; user/request -> tenant default -> English fallback; Bangla search/fonts/Unicode; missing-key CI check; additional languages extensible |
| Email delivery | All email persisted to database queue table (`EmailQueueMessages`, final name per ERD) with tenant/recipient/sender/content/locale/status/schedule/attempts/lock/idempotency metadata; hosted scheduled dispatcher default every **60 seconds**, configurable via validated `Communication:EmailQueue:DispatchIntervalSeconds`; batch/concurrency/retry-backoff/dead-letter/suppression/admin operations/attempt history; no direct SMTP anywhere else |
| Caching | `ICacheService` cache-aside abstraction over `IMemoryCache`; tenant-scoped versioned keys, explicit TTL, invalidation on writes/publications, single-flight, bounded size, metrics/toggles; canonical keys `Platform:Cache:Enabled`, `Platform:Cache:DefaultTtlSeconds`, `Platform:Cache:MaxEntries`, `Platform:Cache:Features:{Feature}:Enabled`, `Platform:Cache:Features:{Feature}:TtlSeconds`, `Platform:Jurisdiction:DefaultCountry`, `Platform:Jurisdiction:DefaultCurrency`, `Platform:Jurisdiction:DefaultTimeZone`, `Platform:Localization:DefaultLanguage`, `Platform:Localization:FallbackLanguage`, `Platform:Localization:SupportedLanguages`; never cache secrets/tokens; direct cache use confined by architecture tests; multi-instance coherence plan |
| Document verification | antigravity-cli (`agy`) print-mode verification after every BMAD document batch; evidence and `AGY-xxx` issue log under `aidlc-docs/reviews/agy/`; valid findings fixed by owning BMAD specialist and re-verified before gate; `agy` does not replace `bmad-review`, AI-DLC gates or legal review |

If any row changes, update this table before running later phases.

---

## 3. Skills, agents and permission

### 3.1 Installed BMAD skills used in this pipeline

The repository will install the BMAD `method` and `core-tools` modules with the `bmad` setup skill. The available skills used in this runbook are:

| Skill | Purpose |
|---|---|
| `bmad` | Repository setup, module installation, status, active initiative and help |
| `bmad-project-context` | Refresh/verify existing lean `AGENTS.md` repository context |
| `bmad-shard-pro` | Split or add a line-indexed TOC to the 57 KB knowledge document |
| `bmad-agent-analyst` (Mary) | BRD and business discovery |
| `bmad-agent-pm` (John) | PRD (program or initiative) and SRS |
| `bmad-agent-ux-designer` (Sally) | Personas and admin UX guidance where screens are in scope |
| `bmad-agent-po` (Sofia) | Epics, stories, acceptance criteria, QA checkpoints, ticket tree, trace matrix |
| `bmad-agent-architect` (Winston) | Architecture, UML, ERD, engineering standards, module contract, bulk design, ADRs, API design, security review, production readiness |
| `bmad-build` | Implement one story per fresh chat with tests and review evidence |
| `bmad-code-review` | Independent review of a story, branch or PR against SOLID, repository, module boundary and test requirements |
| `bmad-qa-generate-e2e-tests` | Add API/E2E tests for working features using the repository harness |
| `bmad-review` | Independent review lenses on BRD, PRD, SRS, architecture, plans and test evidence |
| `bmad-party-mode` / `bmad-advanced-elicitation` | Contested-decision debate and named critique revision |
| `bmad-deep-recon` | Cited standards, vendor or repository research |
| `bmad-retrospective` | Whole-epic retrospective before closure |

BMAD rule: one specialist per fresh chat. John, Sally, Winston and Sofia do not run inline in each other's chats. Hand off artifacts by file path.

### 3.2 Optional OpenSpec track (permission needed)

**Purpose:** OpenSpec can produce structured change specs, capability requirements, design notes and task slices for the data model. It is useful for generating an initial domain model from the knowledge document and for keeping change proposals reviewable.

**How it would be used:**

1. Invoke the `openspec` skill to initialize or inspect the OpenSpec workspace in `ERP_net_23`.
2. Use `openspec-new-change` or `openspec-propose` for a change named `core-platform-data-model`.
3. Produce capability specs and data-model notes for tenants, identity/membership, organization, authorization, configuration, communication, workflow, audit, jobs, documents, numbering, API clients, entitlements, module registration, import/export and related entities.
4. Continue with `openspec-continue-change` and `openspec-verify-change` as needed.
5. Hand the resulting specs to Winston (`bmad-agent-architect`) for reconciliation with the BMAD architecture, the DDL/ERD and the migration plan. OpenSpec does not replace the AI-DLC Application Design gate or the BMAD architect's ERD.

**Permission:** OpenSpec is available in this environment, but it is not enabled for this project unless the product owner approves it. No OpenSpec command should run before that approval.

### 3.3 Additional skill installations

No additional skill installation is requested at this time. The installed BMAD `method` and `core-tools` modules plus the optional OpenSpec track cover documentation, data modeling, planning, construction and validation. The local antigravity-cli (`agy`) executable is an existing verification tool, not a new skill installation. If a later phase needs a new skill, explain its purpose, scope and data access before installing it and obtain explicit approval.

### 3.4 Mandatory independent verification with antigravity-cli (`agy`)

After BMAD generates documents, verify them with `agy` before the related AI-DLC gate. `agy` is on `PATH` (local install typically `$env:LOCALAPPDATA\agy\bin\agy.exe`; resolve with `Get-Command agy`) and supports non-interactive print mode (`agy -p "<prompt>" --print-timeout 15m --output-format text`; check `agy --help` if flags change). It verifies; it does not author official artifacts or replace `bmad-review`, AI-DLC gates, legal review or human approval.

**Required batches and timing:**

| When | BMAD documents verified | Gate blocked until |
|---|---|---|
| After Requirements batch, before Requirements gate | `brd.md`, `prd.md`, `srs.md`, `requirement-verification-questions.md`, `decisions.md` | Findings triaged; valid findings resolved/re-verified per standardized gate rule |
| After Stories batch, before Story gate | `personas.md`, `epics.md`, `user-stories.md`, `qa-checkpoints.md`, story plan, trace matrix | Same |
| After Workflow Planning batch, before Workflow Planning gate | `execution-plan.md` | Same |
| After Design batch, before Application Design gate | `architecture.md`, `erd.md`, engineering standards, module contract, bulk import/export design, `communication-email-queue-design.md`, `localization-design.md`, `caching-design.md`, `bangladesh-labor-law-design.md`, ADRs, API design, security review | Same |
| After Units batch, before Units gate | `unit-plan.md`, ticket tree and trace closure | Same |
| Mandatory pre-release sweep (required before Build and Test / Release Readiness gates) | Production readiness, runbooks, build/test evidence, release checklist and complete inception document set | Same; rerun if any document changed after an earlier batch verification |

**Procedure:**

1. **Tool check (Phase 0).** Run `agy -p "Reply with exactly: AGY_OK" --output-format text`; record availability/version and command. If unavailable, mark the verification gate blocked and report; never silently skip.
2. **Read-only verification prompt.** From the repository root, list the batch documents and source requirements (`docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md`, `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md`, this pipeline and the work plan). Instruct `agy` not to modify files and to check: completeness, unexplained angle-bracket placeholders, IDs/owners/verification, traceability, cross-document contradictions, missing open decisions, mandatory AMD-01 to AMD-05 content (including AMD-05 process checks: working `agy` verification command/prompt/output evidence and `AGY-xxx` issue log per batch, owning-specialist fixes, re-verification and standardized gate rule; Bangladesh labour-law versioned legal rule sets/statutory documents in Bangla/English; Bangla/English localization; database email queue + scheduled dispatcher default 60s/configurable with no direct SMTP; tenant-safe in-memory caching; SOLID/repository per aggregate + Unit of Work/module contract/bulk import/export/mandatory unit tests), Mermaid/ERD quality, security/privacy risks and missing test checkpoints. Require a findings table with `AGY-xxx`, severity (`Blocking`/`Major`/`Minor`), file/section, issue, evidence and recommended fix, plus PASS/FAIL verdict and impossible checks.
3. **Save evidence.** Save the command, prompt and raw `agy` output under `aidlc-docs/reviews/agy/{yyyyMMdd-HHmm}-{batch}.md` (write a header with the command/prompt into the file before appending `agy` output). Do not paste secrets/credentials into prompts. Commit verification evidence with documents.
4. **Issue log and fix loop.** Maintain `aidlc-docs/reviews/agy/issue-log.md`: Finding ID, source verification file, severity, document/section, issue, disposition (`valid`/`false positive`/`out of scope` with cited reason), owner BMAD specialist, fix reference, re-verified date, status. Every valid Blocking/Major finding is fixed by the owning BMAD specialist in a fresh chat (the source requirement wins if the document is wrong), then re-verified with `agy` (targeted check or rerun) and marked Resolved. Valid Minor findings are fixed or explicitly accepted by the product owner with rationale in the log; false positives require cited evidence.
5. **Gate rule (standardized across all documents).** No gate may be approved with any unresolved valid finding. Valid Blocking/Major findings must be fixed and re-verified; valid Minor findings must be fixed or explicitly accepted by the product owner with rationale in the issue log; false positives require cited evidence; any unresolved valid finding requires a documented, evidence-backed product-owner waiver in the AI-DLC audit/decision log. Link the verification file, issue log and re-verification evidence in `aidlc-docs/audit.md` and `aidlc-docs/aidlc-state.md`. `agy` findings never bypass AI-DLC question answering or BMAD review.
6. **Authorship.** Keep official BMAD agent authorship lines; `agy` verifies, the named BMAD agent owns fixes. Do not let `agy` silently rewrite artifacts.

Example command:

```powershell
$prompt = @'
You are an independent document verifier for ERP_net_23. Do not modify any files.
Verify the listed BMAD documents against:
- docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md
- docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md
- docs/ERP_Core_Platform_Work_Plan.md
- docs/ERP_Core_Platform_Full_Execution_Pipeline.md
- .aidlc/aidlc-rules/ if present

Check completeness, traceability, contradictions, angle-bracket placeholders, and AMD-01 to AMD-05:
Bangladesh labour-law compliance via versioned effective-dated legally reviewed rule sets and Bangla/English statutory documents; Bangla and English localization across UI/notifications/emails/PDFs/exports; all email queued in a database table and sent by a scheduled dispatcher every 1 minute by default and configurable with no direct SMTP; tenant-safe in-memory caching with TTL/invalidation/no secrets; SOLID, repository per aggregate + Unit of Work, module contract, bulk import/export and mandatory unit tests; AMD-05 process checks (working agy verification command/prompt/output evidence and AGY-xxx issue log per batch, owning-specialist fixes, re-verification and standardized gate rule). Also check Mermaid/ERD quality, security/privacy risks and missing acceptance/test checkpoints.
Return a findings table (AGY-xxx, severity Blocking/Major/Minor, file/section, issue, evidence, recommended fix), then PASS/FAIL verdict and any checks not possible.
Documents to verify:
<paths>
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

## 4. Phase 0 - Pre-flight

### 4.1 Verify tools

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

Expected: git, a supported .NET SDK, Node 20 or newer, npm, Docker with SQL Server-capable Linux containers or a reachable SQL Server instance, Python 3.10 or newer for optional workbook generation, and `agy` installed and returning `AGY_OK` in print mode (resolve with `Get-Command agy`; local install typically `$env:LOCALAPPDATA\agy\bin\agy.exe`; record the resolved path and command). If `agy` is unavailable, mark the document verification gate blocked and report; do not skip it.

### 4.2 Confirm repository state

```powershell
Set-Location (git rev-parse --show-toplevel)
git status
git switch main
git pull --ff-only
Test-Path "docs\Requirements\ERP_Core_Platform_Foundation_Knowledge.md"
Test-Path "docs\Requirements\ERP_Core_Platform_Requirement_Amendments.md"
Test-Path "docs\ERP_Core_Platform_Work_Plan.md"
Test-Path "docs\ERP_Core_Platform_Full_Execution_Pipeline.md"
Test-Path "AGENTS.md"
Test-Path ".gitignore"
Test-Path ".agents\rules\bangladesh-compliance-and-i18n.md"
Test-Path ".agents\skills\erp-queued-email-outbox\SKILL.md"
```

Expected: knowledge document, binding amendments, work plan, pipeline, `AGENTS.md`, `.gitignore`, `.agents/rules/` and `.agents/skills/` present (or refreshed in Phase 0), no application code, no `_bmad/`, no `.aidlc/`.

### 4.3 Import the AWS AI-DLC rules unedited

Copy or download the v1.0.0 rules into `.aidlc/aidlc-rules/`. Never edit the rules.

Option A - copy from the module rules install used in the workspace:

```powershell
# Replace with the path to an existing local AWS AI-DLC v1.0.0 rules install; never edit the rules
$src = "<path-to-existing-aidlc-rules>"
$dst = ".aidlc\aidlc-rules"
New-Item -ItemType Directory -Force -Path $dst | Out-Null
Copy-Item -Path (Join-Path $src "*") -Destination $dst -Recurse -Force
```

Option B - download the v1.0.0 release if the rules are not available locally:

```powershell
$tmp = "$env:TEMP\aidlc-v1"
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
gh release download v1.0.0 --repo awslabs/aidlc-workflows --pattern "ai-dlc-rules-*.zip" --dir $tmp
Expand-Archive (Get-ChildItem $tmp -Filter *.zip | Select-Object -First 1).FullName -DestinationPath $tmp -Force
New-Item -ItemType Directory -Force -Path ".aidlc\aidlc-rules" | Out-Null
Copy-Item "$tmp\aidlc-rules\*" ".aidlc\aidlc-rules\" -Recurse -Force
```

Verify:

```powershell
Test-Path ".aidlc\aidlc-rules\aws-aidlc-rules\core-workflow.md"
Get-Content ".aidlc\aidlc-rules\VERSION"
```

Expected: `True` and `1.0.0`.

### 4.4 Install BMAD in this repository

In a fresh session in `ERP_net_23`, invoke the `bmad` skill and run its setup action for the repository. Install the `method` and `core-tools` modules. Verify `_bmad/` exists and the method skill is available.

Then run `bmad-project-context` to refresh/verify the existing lean `AGENTS.md` (already present at repository root; keep it tracking the binding amendments and `.agents/` project rules/skills) so it records:

- Repository purpose and module boundary rules.
- The AWS AI-DLC rules path and the rule never to edit it.
- BMAD workflow commands and sample prompts.
- Build, test and lint commands.
- SOLID, repository, Unit of Work, modularity and mandatory unit-test rules.
- Bangladesh jurisdiction/labour-law compliance (versioned effective-dated legal rule sets, statutory calendars/templates, legal review, HR/Payroll contract boundary), Bangla/English localization, database-queued email with configurable 1-minute default scheduled dispatcher and no direct SMTP, tenant-safe in-memory caching, and `agy` verification after BMAD document batches.
- Secrets and local environment rules.

Then run `bmad-shard-pro` on `docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md` to produce a line-indexed TOC or shards. The document is 57 KB, above the 50 KB BMAD sharding threshold. Make `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 to AMD-05) discoverable in the TOC/shard index; it is a binding addendum.

### 4.5 Create the AI-DLC document scaffold

Create:

```text
aidlc-docs/
  aidlc-state.md
  audit.md
  inception/
    requirements/
    application-design/
    plans/
  construction/
    plans/
    build-and-test/
  operations/
  reviews/
    agy/
      README.md
      issue-log.md
```

Seed `aidlc-docs/aidlc-state.md` with project information, greenfield workspace state, code-location rules, extension configuration placeholder, stage progress checkboxes and next step. Seed `aidlc-docs/audit.md` with the required heading format and the initial raw user request (including the 2026-12-15 amendment directives on Bangladesh labour law, multilingual support, queued email with 1-minute configurable scheduled dispatcher, in-memory caching and `agy` verification). Both files are append-only and current from the first prompt. Create `aidlc-docs/reviews/agy/README.md` and `issue-log.md` with the finding-log columns (`Finding ID`, `Source verification file`, `Severity`, `Document/section`, `Issue summary`, `Disposition`, `Owner BMAD specialist`, `Fix reference`, `Re-verified date`, `Status`). Record `agy` tool availability/command in the tool report or `aidlc-docs/`.

### 4.6 Add repository hygiene

Create `.env.example` with every configuration key and placeholder values only, including canonical keys:
- `Communication__EmailQueue__Enabled`, `Communication__EmailQueue__DispatchIntervalSeconds=60`, `Communication__EmailQueue__BatchSize`, `Communication__EmailQueue__MaxConcurrency`, `Communication__EmailQueue__MaxAttempts`, `Communication__EmailQueue__RetryBaseDelaySeconds`, `Communication__EmailQueue__LockLeaseSeconds`, `Communication__EmailQueue__RetentionDays`
- `Platform__Cache__Enabled`, `Platform__Cache__DefaultTtlSeconds`, `Platform__Cache__MaxEntries`, `Platform__Cache__Features__{Feature}__Enabled`, `Platform__Cache__Features__{Feature}__TtlSeconds` (features: Localization, Configuration, Modules, Entitlements, Permissions, EmailTemplates, Organization)
- `Platform__Jurisdiction__DefaultCountry=BD`, `Platform__Jurisdiction__DefaultCurrency=BDT`, `Platform__Jurisdiction__DefaultTimeZone=Asia/Dhaka`
- `Platform__Localization__DefaultLanguage=bn-BD`, `Platform__Localization__FallbackLanguage=en`, `Platform__Localization__SupportedLanguages=bn-BD,en`
- data-protection/secret placeholders (no secrets)

Verify/update the existing `.gitignore`: it must ignore `.env`, `.env.*` except examples, `bin/`, `obj/`, `node_modules/`, test output, coverage, `.agents/.skill-lock.json`, `.agents/*.log`, `.opencode/`, `skills-lock.json`, `_bmad-output/`, AI caches, and `.aidlc/*` except `.aidlc/aidlc-rules/`; it must keep `.agents/rules/` and `.agents/skills/` tracked (only their local lock/log/caches ignored). Create a starter `README.md` with placeholder-safe setup/usage/test sections and no secrets. Confirm `_bmad/` is not ignored and commit `aidlc-docs/reviews/agy/` evidence (do not ignore verification evidence).

### 4.7 First commit

```powershell
git add _bmad .aidlc/aidlc-rules aidlc-docs docs .gitignore .env.example AGENTS.md .agents/rules .agents/skills README.md
git commit -m "chore: initialise ERP core platform workspace with AI-DLC and BMAD"
```

Do not add application code. Do not add secrets. Do not commit local AI state/locks/caches (`.agents/.skill-lock.json`, `.agents/*.log`, `.opencode/`, `skills-lock.json`, `_bmad-output/`), but DO commit `.agents/rules/` and `.agents/skills/` project rules/skills.

**Exit:** tools verified including `agy` print-mode readiness, AWS AI-DLC rules present and unedited, BMAD installed, `AGENTS.md` refreshed/verified, `.gitignore` verified and `.agents/rules/` + `.agents/skills/` tracked, knowledge document sharded and amendments indexed, state/audit and `aidlc-docs/reviews/agy/` seeded, first commit created, no application code.

---

## 5. Phase 1 - Branch and Git hygiene

Create the release branch from clean `main`:

```powershell
git switch main
git pull --ff-only
git switch -c release/erp-core-v1
git status
```

Rules:

- One typed commit per coherent step: `feat`, `fix`, `refactor`, `docs`, `test` or `chore`.
- Commit tests with the behaviour they cover.
- Never commit `.env`, secrets, credentials, `.agents/.skill-lock.json`, `.agents/*.log`, `.opencode/`, `skills-lock.json` or `_bmad-output/`. DO commit `.agents/rules/` and `.agents/skills/` project rules/skills.
- `_bmad/`, `.aidlc/aidlc-rules/`, `aidlc-docs/` and application code are committed.
- Every business and design document ends with its `BMAD agent: Name` line.
- No angle-bracket template placeholder remains in `aidlc-docs/`, README or SUBMISSION.

**Exit:** clean branch, typed commits, no secrets or local AI state/locks/caches staged; `.agents/rules/` and `.agents/skills/` tracked and committed with `AGENTS.md`/`.gitignore`.

---

## 6. Phase 2 - AI-DLC and BMAD scaffolding checks

Confirm the files and paths:

```powershell
Test-Path ".aidlc\aidlc-rules\aws-aidlc-rules\core-workflow.md"
Test-Path "aidlc-docs\aidlc-state.md"
Test-Path "aidlc-docs\audit.md"
Test-Path "_bmad"
```

Confirm the BMAD context and sharding outputs exist. Confirm the repository is still greenfield: no `.cs`, `.ts`, `.csproj`, `.sln`/`.slnx` or `package.json` application files.

**Exit:** AI-DLC rules and BMAD present, AI-DLC state/audit current, workspace code-free.

---

## 7. Phase 3 - Start AI-DLC (greenfield)

Open a fresh session in `ERP_net_23` and start with this prompt:

```text
Using AI-DLC, start the ERP Core Platform & Foundation project for ERP_net_23
from the knowledge document in docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md,
the binding requirement amendments in docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md,
the work plan in docs/ERP_Core_Platform_Work_Plan.md and the execution pipeline in
docs/ERP_Core_Platform_Full_Execution_Pipeline.md.

Context: greenfield. The repository currently has the knowledge document,
the work plan, the AI-DLC rules and the BMAD scaffold only. There is no
application code. The solution skeleton is created only after the design
and unit gates are approved.

Run initialization, requirements, stories, workflow planning, application
design and units generation before any feature code. Produce the submission
and delivery documents under aidlc-docs/ with the BRD, PRD, SRS, personas,
epics, user stories with Given/When/Then acceptance criteria, QA checkpoints,
architecture, UML diagrams, ERD schema diagram, engineering standards,
module contract and ADRs.

Hard constraints:
- Multi-tenant SaaS ERP focused on Bangladesh: default country BD, currency
  BDT, Asia/Dhaka timezone, Bangla (bn-BD) and English (en) first-class.
- Bangladesh labour-law compliance is mandatory for workforce/HR/Payroll
  capabilities: versioned, effective-dated, legally reviewed legal rule sets
  covering Bangladesh Labour Act 2006, Bangladesh Labour Rules 2015 as amended,
  minimum wage and applicable sector-specific rules; statutory calendars,
  statutory templates/registers/notices in Bangla and English, statutory
  numbering/gap hooks, configurable without hardcoding one universal rule set,
  no tenant override below mandatory Bangladesh legal minimum, qualified
  Bangladesh legal/compliance review sign-off before production; Core Platform
  provides the legal-rule framework/contracts and future HR/Payroll modules
  execute detailed rules without editing core internals.
- Multilanguage: full Bangla and English support across UI, validation/error
  messages (stable error codes + localized messages), notifications, email
  templates, PDFs, reports and exports; user/request -> tenant default -> English
  fallback; module-owned versioned localization resources; Bangla Unicode
  normalization, collation/search and fonts; no hardcoded user-visible strings;
  locale never changes stored legal/financial meaning; additional languages
  extensible.
- Email delivery: all emails are persisted to a database queue table with
  full tenant context; a scheduled background dispatcher sends them through a
  provider adapter every 1 minute by default, configurable (e.g.
  Communication:EmailQueue:DispatchIntervalSeconds default 60); request paths
  and modules never send email directly or reference SMTP/provider libraries;
  safe multi-instance claiming (locks/leases), idempotency, attempt history,
  scheduled/priority delivery, retry/backoff/dead-letter, suppression/bounce,
  audited admin retry/cancel, queue monitoring/alerts and localization snapshot.
- In-memory caching: cache-aside abstraction over IMemoryCache for read-heavy
  low-churn tenant-scoped reference data (localization/templates, module
  manifests, config, entitlements, permission catalog, non-secret email
  metadata, org tree lookups), tenant-scoped versioned keys, explicit TTL,
  invalidation on writes/publications, single-flight, bounded size, metrics and
  toggles; never cache secrets/tokens/mutable transactional state; direct cache
  access confined by architecture tests; document multi-instance coherence.
- Independent verification: after each BMAD document batch, run
  antigravity-cli (agy) print mode against the source requirements and
  amendments; save raw output under aidlc-docs/reviews/agy/, log AGY-xxx
  findings in issue-log.md, resolve every valid finding per the standardized
  gate rule (AMD-05) with the
  owning BMAD specialist and re-verify before gate approval; agy does not
  replace bmad-review, AI-DLC gates or legal review.
- One tenant owns its data; no cross-tenant access without explicit,
  audited platform support access.
- Central identity with tenant memberships; user is not the same as employee.
- Server-side authorization for every protected operation; RBAC, resource
  permissions, data scopes, contextual rules, approval authority.
- SOLID, repository pattern with Unit of Work, mandatory unit tests,
  architecture tests and code review.
- Modular monolith with a module manifest and extension contract so future
  ERP modules can be added without editing core internals.
- Shared bulk import/export framework with CSV/XLSX templates, validation,
  dry run, background processing, error reports, audit and secure downloads.
- SQL Server 2022, EF Core migrations and seed data, one-command start,
  hashed passwords, OpenAPI, 422/401/403/404/409, paging, UTC storage,
  Dhaka display, no secrets in source or history.
- Every business and design document names its BMAD agent.
- Docs under aidlc-docs/ are the official delivery artifacts; docs/ is
  working material and is archived before release.

Answer every [Answer]: line in the AI-DLC question files. Keep
aidlc-docs/aidlc-state.md and aidlc-docs/audit.md current from this prompt.
Approve each stage explicitly and record the approver. Do not write feature
code before the design and unit gates are approved.
```

### 7.1 AI-DLC stage and gate sequence

| Stage | Gate / output |
|---|---|
| Workspace Detection | Greenfield, no reverse engineering; state file records workspace |
| Requirements Analysis | BRD, PRD, SRS, question file answered, decision register, explicit approval; `agy` verification closed |
| User Stories | Personas, epics, stories with acceptance criteria, QA checkpoints, story plan approved, generated stories approved; `agy` verification closed |
| Workflow Planning | `aidlc-docs/inception/plans/execution-plan.md` approved; `agy` verification closed |
| Application Design | Architecture, UML, ERD, engineering standards, module contract, bulk design, email-queue/localization/caching/Bangladesh-labour-law designs, ADRs, API design, security review approved; `agy` verification closed |
| Units Generation | `aidlc-docs/inception/plans/unit-plan.md` and ticket tree approved; `agy` verification closed |
| Construction | Per-unit Functional Design, NFR Requirements, NFR Design, Infrastructure Design, Code Generation plan and implementation approved |
| Build and Test | All suites, coverage, lint, architecture tests, bulk import/export tests, security and performance approved |
| Release readiness | Production readiness, UAT, runbooks, migrations, backups, monitoring and go-live approved |

Answer every extension opt-in question (Security Baseline, Resiliency Baseline, Property-Based Testing) and record the answer and reason in `aidlc-docs/aidlc-state.md`.

**Document verification gate (all BMAD batches):** After each BMAD batch is generated and before the corresponding AI-DLC gate, run `agy` verification per section 3.4 / AMD-05, save command/prompt/output evidence under `aidlc-docs/reviews/agy/`, log every finding in `issue-log.md`, resolve every valid finding per the standardized gate rule with the owning BMAD specialist (Blocking/Major fixed and re-verified; Minor fixed or explicitly PO-accepted with rationale; false positives cited), re-verify and record the result in `audit.md`/`aidlc-state.md`. Stage outputs are not complete with any unresolved valid finding unless a documented product-owner waiver is recorded.

---

## 8. Phase 4 - BMAD document generation

Run one specialist per fresh chat in the order below. Every prompt names the upstream artifacts and requires IDs, traceability and the BMAD agent line.

### 8.1 BRD - Mary (`bmad-agent-analyst`)

```text
@bmad-agent-analyst Write aidlc-docs/inception/requirements/brd.md for the
ERP Core Platform & Foundation using docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md
(or its sharded sections), docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md
(binding AMD-01 to AMD-05) and docs/ERP_Core_Platform_Work_Plan.md.

Include business context, stakeholders, measurable objectives, scope in/out,
business requirements with BR-xx IDs, business rules, risks, assumptions,
dependencies, open decisions and traceability. Include business requirements
for future-module extensibility, SOLID/repository maintainability, mandatory
unit testing and bulk import/export. Also include business requirements for:
- Bangladesh jurisdiction and labour-law compliance (statutory risk, legal
  review sign-off, configurable effective-dated legal rule sets, statutory
  calendars/documents, future HR/Payroll module compliance);
- Bangla/English multilingual market requirement and localization quality;
- reliable queued email delivery with 1-minute configurable dispatcher and
  visibility/retry;
- operational efficiency and database load reduction via tenant-safe
  in-memory caching;
- independent document verification via antigravity-cli (agy) before gates.

Every business requirement has an owner, source and verification. Every open
question is recorded. State that legal rule content requires qualified
Bangladesh legal review and is not legal advice. Use IDs and trace AMD-01 to
AMD-05. Do not leave angle-bracket placeholders. End with "BMAD agent: Mary".
```

### 8.2 PRD - John (`bmad-agent-pm`)

```text
@bmad-agent-pm Write aidlc-docs/inception/requirements/prd.md for the ERP
Core Platform & Foundation. Use the prd-program template for the whole
platform (or prd only if the Product Owner has approved a single MVP initiative).
Use aidlc-docs/inception/requirements/brd.md,
docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md and
docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (binding AMD-01
to AMD-05) as sources.

Include product vision, roles, capability map, initiatives I-1 to I-6
(incorporating email queue/scheduled dispatcher in I-3/I-4, localization and
Bangladesh jurisdiction/labour-law framework in I-5, localization resources in
I-6), features with F-xx IDs, user journeys, platform and tenant admin screen
inventory (including email queue/delivery status admin, language/regional
settings, legal rule publication/approval where applicable), bulk
import/export journeys and screens, module enablement experience, release
phases, success measures and traceability to every BR.

Explicitly cover product features/journeys for:
- Bangladesh jurisdiction defaults and versioned/effective-dated labour-law
  rule packs, statutory calendars/documents/templates, legal review/approval,
  and future HR/Payroll module compliance contract;
- Bangla and English multilinguality across UI, notifications, email
  templates, PDFs, reports and exports, tenant default and user preference;
- all emails queued in a database table and delivered by a scheduled
  dispatcher every 1 minute by default and configurable, with queue status,
  retry/dead-letter and admin visibility; no direct SMTP; Bangla/English
  templates;
- in-memory caching transparent to users with up-to-date configuration/roles,
  tenant isolation, and reduced redundant database calls;
- independent agy document verification gate before AI-DLC approvals.

No angle-bracket placeholders. Trace AMD-01 to AMD-05. End with
"BMAD agent: John".
```

### 8.3 SRS - John (`bmad-agent-pm`)

```text
@bmad-agent-pm Write aidlc-docs/inception/requirements/srs.md using the
srs template and the approved BRD and PRD. Use the binding amendments in
docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (AMD-01 to
AMD-05) and the knowledge document as sources.

Include functional requirements with FR-xx IDs (including FR-LGL for
Bangladesh jurisdiction/labour-law, FR-LOC for localization, FR-COM for
communication/email queue and FR-CCH for caching where useful),
non-functional requirements with measurable targets and NFR-xx IDs,
interfaces, data requirements, security and privacy, tenancy, identity and
memberships, organization and effective dating, authorization,
configuration, communication, workflow, scheduled jobs, documents, numbering,
API and integration, localization, jurisdiction and labour law, entitlements,
search, monitoring and data governance.

Mandatory requirements to specify with testable acceptance criteria:
- Bangladesh jurisdiction defaults (BD, BDT, Asia/Dhaka, bn-BD/en); versioned,
  effective-dated, approval-controlled legal rule sets covering Bangladesh
  Labour Act 2006, Bangladesh Labour Rules 2015 as amended, minimum wage and
  applicable sector-specific rules; statutory calendars/holidays, statutory
  templates/registers/notices in Bangla and English, statutory numbering/gap
  policy hooks, legal review sign-off; tenant may not undercut mandatory legal
  minimum; HR/Payroll executes detailed rules via module contracts; legal
  claims cited and not legal advice; data residency preference.
- Bangla (bn-BD) and English (en) first-class localization of UI, validation
  and error messages (stable codes + localized text), notifications, email
  templates, PDFs, reports, exports and admin screens; language resolution
  user/request -> tenant default -> English fallback; module-owned versioned
  resources; placeholder/plural validation; Bangla Unicode normalization,
  collation/search and fonts; locale-aware date/number/currency formatting
  (optional Bangla numerals); no hardcoded user-visible strings; missing-key
  tests; locale never changes stored legal/financial meaning; additional
  languages extensible.
- All email persisted to the database queue table with full metadata
  (tenant, recipients, sender, template/locale/content snapshot, status,
  priority, schedule, attempts/max attempts, next-attempt, lock/lease, last
  error, provider message ID, idempotency key, correlation ID, timestamps, row
  version) and delivery attempt history/suppression; no request path/module
  sends inline or opens SMTP; scheduled hosted dispatcher default every 60
  seconds, configurable via validated Communication:EmailQueue:* keys; safe
  concurrent claiming/locks across instances, tenant isolation, retries with
  exponential backoff/jitter, dead-letter, scheduled/priority delivery,
  audited admin inspect/cancel/retry, queue metrics/alerts/heartbeat and
  retention cleanup; "send test" enqueues; development/test capture transport.
- In-memory cache-aside abstraction over IMemoryCache for read-heavy
  low-churn tenant reference data (localization resources/templates, module
  manifests, config, entitlements, permission catalog, non-secret email
  metadata, org tree lookups, static lookups); tenant-scoped versioned keys,
  explicit TTL/policies, invalidation on write/publication, single-flight,
  bounded size, metrics and configuration toggles; never cache secrets/tokens/
  mutable transactional state; direct IMemoryCache usage confined to the cache
  implementation; multi-instance coherence via versioned keys/outbox events or
  optional distributed adapter; tests proving hit avoids repository/DB call and
  cross-tenant isolation.
- Independent verification with antigravity-cli (agy) after BMAD document
  batches, `AGY-xxx` issue log, owning specialist resolution and re-verification
  before gates (`aidlc-docs/reviews/agy/`).

Record explicit decisions (all D-01 to D-31) with choice, reason and
consequence for:
- D-01 MVP boundary (whole platform vs first wave I-1/I-2) and program PRD scope;
- D-02 tenant isolation model;
- D-03 central identity, tenant membership, login and invitation policy;
- D-04 user versus employee ownership;
- D-05 effective-dating and historical integrity;
- D-06 RBAC, permissions, data scopes, ABAC and approval authority;
- D-07 configuration scope, inheritance, versioning and platform minimums;
- D-08 secret storage, hosting and data residency;
- D-09 workflow engine scope;
- D-10 communication scope and provider model (database email queue + 1-minute
  configurable scheduled dispatcher, no direct SMTP);
- D-11 subscription/billing build or integrate;
- D-12 API/integration scope;
- D-13 localization, search and Bangladesh-specific rules (Bangla/English,
  versioned effective-dated labour-law rule packs, statutory documents);
- D-14 NFR targets (including cache database-call reduction and queue latency);
- D-15 data governance, retention, legal hold and export;
- D-16 support access governance;
- D-17 audit tamper resistance;
- D-18 document upload safety;
- D-19 number sequence gap policy;
- D-20 repository visibility and release access;
- D-21 persistence pattern (repository per aggregate + Unit of Work, EF Core in Infrastructure);
- D-22 module extension contract (manifest fields, extension points, data ownership, migrations, permissions, navigation, jobs, events);
- D-23 engineering enforcement (SOLID rules, architecture tests, mandatory unit tests, coverage floors);
- D-24 bulk import/export formats, modes and limits (CSV/XLSX, all-or-nothing vs partial success, limits, background threshold);
- D-25 bulk import/export security and operations (dry run, idempotency, error report, malware scan, export expiry, audit, retention);
- D-26 future module enablement and upgrade path (entitlement, module migrations, compatibility, contract tests);
- D-27 Bangladesh labour-law/jurisdiction framework and legal review ownership (locked by AMD-01);
- D-28 multilingual architecture and resource governance (locked by AMD-02);
- D-29 database email queue, scheduled dispatcher interval and operations (locked by AMD-03);
- D-30 in-memory caching strategy, key scoping and multi-instance coherence (locked by AMD-04);
- D-31 antigravity-cli (`agy`) verification process and gate waiver policy (locked by AMD-05).

Also record explicit requirements and verification for SOLID design,
repository pattern with Unit of Work, modular module contracts, mandatory
unit tests, architecture tests and bulk import/export. Do not leave
angle-bracket placeholders. Trace AMD-01 to AMD-05. End with
"BMAD agent: John".
```

### 8.4 Requirements question file and decision register

Create or complete `aidlc-docs/inception/requirements/requirement-verification-questions.md`. Every question uses the AI-DLC format with lettered options, an Other option and `[Answer]:`. No blank answer is acceptable. Create `aidlc-docs/inception/requirements/decisions.md` with all decisions D-01 to D-31 (choice, reason, consequence, status/approver) and record every decision in the SRS decision table; seed an ADR where architectural.

Run `bmad-review` on the BRD, PRD and SRS. Fix every blocking finding before the Requirements gate.

### 8.5 Mandatory `agy` verification before the Requirements gate

After BMAD generates the requirements batch and `bmad-review` findings are fixed, run `agy` print mode per section 3.4 / AMD-05 against the source requirements and amendments. Save the command, prompt and raw output at `aidlc-docs/reviews/agy/{yyyyMMdd-HHmm}-requirements.md`. Create/triage `aidlc-docs/reviews/agy/issue-log.md` (`AGY-xxx`), resolve every valid finding per the standardized gate rule with the owning BMAD specialist (Mary for BRD, John for PRD/SRS) in a fresh chat, then re-verify with `agy` and record resolution. Update `aidlc-docs/audit.md` and `aidlc-docs/aidlc-state.md` with the evidence links and gate status. Do not approve the Requirements gate with any unresolved valid finding unless a documented product-owner waiver is recorded per AMD-05.

**Exit:** BRD, PRD and SRS approved; all `[Answer]:` lines complete; decisions recorded; trace matrix v1 built; no blocking `bmad-review` findings; mandatory `agy` verification evidence and closed issue log present; AMD-01 to AMD-05 traced.

---

## 9. Phase 5 - Personas, epics, stories, acceptance criteria and QA

### 9.1 Personas - Sally (`bmad-agent-ux-designer`)

```text
@bmad-agent-ux-designer Write aidlc-docs/inception/requirements/personas.md
for the ERP Core Platform using the knowledge document and binding amendments
docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (AMD-01 to
AMD-05). Cover platform administrator, platform support engineer, tenant owner,
tenant administrator, HR administrator, HR officer, compliance/legal reviewer
(Bangladesh labour-law rule packs), localization/translation reviewer, finance
manager, branch manager, department manager, employee/worker, auditor,
external consultant and any other role required by the knowledge document.

Include goals, pains and key journeys. Include admin console and bulk
import/export user needs where relevant, Bangla/English language preference
and fallback, email queue visibility/retry needs, and labour-law/statutory
document/calendar visibility/review needs. No angle-bracket placeholders.
End with "BMAD agent: Sally".
```

### 9.2 Epics - Sofia (`bmad-agent-po`)

```text
@bmad-agent-po Write aidlc-docs/inception/requirements/epics.md for the
ERP Core Platform & Foundation. Create epics mapped to initiatives I-1 to
I-6, PRD features, BR and SRS requirement IDs, and amendments AMD-01 to
AMD-05. Include tenant and identity, organization and effective dating,
authorization, configuration and communication (database email queue +
configurable 1-minute scheduled dispatcher), audit, workflow,
documents/numbering/jobs, API/integration/localization/entitlements (Bangla
and English first-class, extensible), Bangladesh jurisdiction/labour-law
framework (versioned effective-dated legal rule sets, statutory
calendars/documents/templates/numbering, legal review), in-memory caching
foundation, module extension framework and bulk import/export.

Every epic has a goal, requirement links, dependencies, acceptance outcomes
and risks. Explicitly include epics/stories for AMD-01 to AMD-05 and ensure
`FR-LGL`, `FR-LOC`, `FR-COM` and `FR-CCH` requirements are covered. No
angle-bracket placeholders. End with "BMAD agent: Sofia".
```

### 9.3 User stories and acceptance criteria - Sofia (`bmad-agent-po`)

```text
@bmad-agent-po Write aidlc-docs/inception/requirements/user-stories.md for
the ERP Core Platform. Write vertical stories in persona/action/value form.
Each story has at least three Given/When/Then acceptance criteria covering
the happy path and at least one refusal or edge case, and each criterion
names its test using Method_WhenCondition_ExpectOutcome. Use the knowledge
document, approved BRD/PRD/SRS and binding amendments
docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (AMD-01 to
AMD-05). Trace every story to requirement IDs including FR-LGL, FR-LOC,
FR-COM and FR-CCH where applicable.

Cover tenant isolation, authentication/MFA/recovery, invitations and
memberships, user lifecycle, organization and effective-dating transfers,
authorization scopes and approval limits, configuration precedence and
versioning, secrets and SMTP configuration, audit, workflow approvals and
delegation, documents, numbering and jobs, localization, entitlements,
support access, module registration/enablement, and bulk import/export
(templates, validation, dry run, partial failure, error report, authorization,
background processing and secure download).

Mandatory additional story coverage:
- Bangladesh jurisdiction defaults and versioned/effective-dated legal rule
  sets for labour law, statutory calendars/holidays, statutory templates in
  Bangla/English, statutory numbering gap policy, legal review/approval audit,
  mandatory-minimum enforcement (tenant cannot undercut), HR/Payroll contract
  boundary, and legal-rule change history/effective-date resolution.
- Bangla/English localization of UI, validation/error messages (stable codes),
  notifications, email templates, PDFs, reports and exports; tenant default and
  user preferred language resolution with English fallback; missing key/
  placeholder/plural validation; Bangla Unicode/search/fonts; locale-aware
  formatting; exports UTF-8 round-trip; no hardcoded strings.
- All emails persisted to the database queue table (no inline send/SMTP);
  scheduled dispatcher runs every 60 seconds by default and respects a
  configurable interval; batch/concurrency/locking prevents duplicates;
  retries with backoff, dead-letter, scheduled/priority, suppression/bounce,
  attempt history, idempotency, tenant isolation/per-tenant provider config,
  audited admin inspect/cancel/retry, test email queued, queue metrics/alerts
  and retention cleanup; localized email locale snapshot/rendering.
- In-memory caching: cache-aside with `ICacheService`; tenant-scoped versioned
  keys; hits avoid database/repository calls; TTL expiry; invalidation on
  config/role/permission/template/publication/tenant changes; disabled/toggle
  mode; failure fallback; single-flight; bounded size; no secrets/secrets-like
  tokens cached; metrics; multi-instance coherence design; cross-tenant
  isolation and no stale authorization/legal decisions.
- Independent verification process: `agy` verification evidence/`AGY-xxx`
  issue log and re-verification before gates (process story/acceptance where
  delivery governance is in scope).

No angle-bracket placeholders. End with "BMAD agent: Sofia".
```

### 9.4 QA checkpoints - Sofia (`bmad-agent-po`)

```text
@bmad-agent-po Write aidlc-docs/inception/requirements/qa-checkpoints.md.
Turn every acceptance criterion into a regression checkpoint with a named
test using Method_WhenCondition_ExpectOutcome. Include cross-tenant 404,
role 401/403, validation 422, conflict 409, secret masking, lockout,
effective-dating history, configuration precedence, approval limits,
self-approval refusal, workflow transitions, outbox retry/dead-letter,
localization and Bangla search, number sequence concurrency, module boundary
and contract tests, SOLID dependency direction, repository/Unit of Work and
bulk import/export checkpoints.

Also include named QA checkpoints for AMD-01 to AMD-05:
- Bangladesh legal rule effective dating and historical resolution, legal
  review/approval audit, tenant override below mandatory minimum rejected,
  statutory calendar/holiday resolution, statutory numbering gap policy,
  Bangla/English statutory template rendering, legal-rule change audit and
  HR/Payroll contract boundary.
- Bangla and English resource completeness/missing-key failure, fallback
  chain, placeholder/plural validation, localized validation/error messages,
  date/number/currency/Bangla numeral formatting, Bangla search/collation,
  PDF/export UTF-8/Bangla text integrity, email template locale snapshot, user
  language preference persistence and Playwright key flows in both languages.
- No email sent by enqueue or request path; row persisted with required
  queue metadata; default dispatch interval is 60 seconds and configuration
  override changes it; due-only dispatch; scheduled-for/priority; lock/lease
  prevents duplicate across concurrent dispatchers; retry/backoff/dead-letter;
  attempt history; suppression/bounce; idempotency; tenant isolation/provider
  credentials; admin inspect/cancel/retry audited; test email queued; queue
  cleanup/retention; architecture test bans direct SMTP outside adapter.
- Cache hit avoids repository/database call; miss populates; TTL expiry;
  invalidation on write/publication/role-permission change; disabled mode;
  failure fallback; single-flight; size bound/eviction; tenant-scoped keys and
  cross-tenant isolation; secrets never cached; metrics emitted; stale
  authorization/legal/config values not served; multi-instance coherence.
- `agy` verification evidence exists per BMAD batch, issue log rows have
  owners/dispositions/re-verification, and gate approval is blocked with any
  unresolved valid finding unless fixed/re-verified or PO-accepted (Minor) or
  documented waiver (per AMD-05 standardized gate rule).

No angle-bracket placeholders. End with "BMAD agent: Sofia".
```

Build the trace matrix from BRD to PRD to SRS to epic to story to acceptance criterion to QA checkpoint to planned test, including AMD-01 to AMD-05 links. Run `bmad-review` on personas, epics, stories and QA and fix blocking findings. Then run mandatory `agy` verification on the stories batch per section 3.4 / AMD-05, save evidence (command/prompt/output) under `aidlc-docs/reviews/agy/`, log `AGY-xxx` findings in `issue-log.md`, resolve every valid finding per the standardized gate rule with the owning BMAD specialist (Sally for personas, Sofia for epics/stories/QA) and re-verify; record evidence in `audit.md`/`aidlc-state.md`. Obtain the story-plan approval and then the generated-stories approval.

**Exit:** story gate approved after `agy` verification; every acceptance criterion has a named test; every epic maps to requirements; epics/stories/QA cover module extension, bulk import/export, Bangladesh labour-law/jurisdiction compliance, Bangla/English localization, email queue + configurable dispatcher and in-memory caching; valid `agy` findings resolved and re-verified.

---

## 10. Phase 6 - Excel companions (optional)

If the delivery requires workbook companions, maintain one committed converter script that reads markdown tables and writes an `.xlsx` workbook per document. Generate companions for BRD, PRD, SRS, personas, epics, user-stories and QA checkpoints. Verify every workbook opens, has no empty sheet and carries the same IDs as the Markdown.

The Markdown files remain the source of truth. Regenerate the workbooks from the committed script after any document edit.

---

## 11. Phase 7 - Workflow Planning gate

Write `aidlc-docs/inception/plans/execution-plan.md` with:

- Phases to execute and depth per phase.
- Initiative and unit sequence, dependencies and first delivery wave I-1 and I-2.
- Quality gates, test strategy, risks and success criteria.
- Bulk import/export and module extension workstream.
- Bangladesh labour-law/jurisdiction compliance, Bangla/English localization, database email queue + configurable 1-minute dispatcher and in-memory caching workstreams.
- Mandatory `agy` verification gate and evidence paths for each BMAD document batch.
- Open decisions and owners.
- Mermaid workflow visualization with a text fallback.

Run `bmad-review` on the plan; run mandatory `agy` verification on the Workflow Planning batch (`execution-plan.md`) per section 3.4 / AMD-05, resolve valid findings per the standardized gate rule, re-verify and save evidence (command/prompt/output) under `aidlc-docs/reviews/agy/`. Present it and obtain explicit Workflow Planning approval; record approver, date and evidence.

**Exit:** execution plan `agy`-verified and approved.

---

## 12. Phase 8 - Architecture, UML, ERD, ADRs and engineering design

Run Winston (`bmad-agent-architect`) in a fresh chat with the approved PRD, SRS, stories, decisions, work plan and binding amendments (`docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md`).

```text
@bmad-agent-architect Write the application design for the ERP Core Platform
& Foundation in aidlc-docs/inception/application-design/. Read
docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (AMD-01 to
AMD-05) first; these are binding.

Use arch-enterprise for the program architecture (or arch-spine for an
approved MVP initiative), solution-design, decision-record, api-design and
security-review where appropriate.

Produce:
1. architecture.md with context, component and module views; SOLID dependency
   rules; repository and Unit of Work boundaries; module manifest and
   extension contract; bulk import/export pipeline; tenancy and security
   architecture; communication (database email queue + scheduled dispatcher),
   workflow, jobs, audit, document, numbering, configuration, integration,
   localization, Bangladesh jurisdiction/labour-law framework and caching
   views; NFR tactics; deployment view.
2. communication-email-queue-design.md: all email persisted to the database
   queue table; no request path/module sends inline or references SMTP;
   scheduled hosted dispatcher runs every 1 minute by default and interval is
   configurable via validated settings; safe concurrent claiming/locks/leases
   across instances; tenant-isolated provider configuration/secret references
   and locale/template snapshot; statuses/priority/scheduled-for/attempts/
   max-attempts/next-attempt/last-error/provider message ID/idempotency/
   correlation/row version; delivery attempt history, suppression/bounce;
   retry/backoff/jitter/dead-letter; audited admin inspect/cancel/retry; test
   email enqueued and status shown; metrics, heartbeat, backlog/dead-letter
   alerts, retention cleanup; dev/test capture transport; configuration keys;
   unit/integration/architecture test plan.
3. localization-design.md: Bangla (bn-BD) and English (en) first-class,
   additional languages extensible; module-owned versioned resource
   dictionaries/templates; language resolution user/request -> tenant default
   -> English; localized UI, validation/errors (stable code + localized
   message), notifications, email templates, PDFs, reports, exports and admin
   screens; template key + locale + version, placeholder/plural validation;
   Bangla Unicode normalization, collation/search, fonts/PDF embedding;
   optional Bangla numerals; locale-aware date/number/currency formatting;
   language preference vs stored data; missing-key CI/build checks; resource
   import/export governance; caching/invalidation by locale/version; UI/
   Playwright/test plan for both languages; no hardcoded user-visible strings.
4. caching-design.md: ICacheService/cache-key-policy abstraction over
   IMemoryCache; tenant-scoped versioned keys; platform-global namespace;
   priority cache candidates (localization/templates, module manifests/
   navigation, configuration resolution, entitlements/plan metadata, permission
   catalog/role definitions, non-secret email provider metadata/templates,
   currency/timezone/format lookups, org tree lookups, static lookups);
   explicit TTL/size/policies; invalidation service and version stamps on
   writes/publications/config/role/permission/tenant lifecycle; single-flight
   anti-stampede; failure/disabled behavior; bounded size/eviction; never cache
   secrets/tokens/mutable transactional state; optional distributed adapter and
   multi-instance coherence (outbox/event invalidation/version checks or
   distributed cache) with staleness bound; metrics/toggles/configuration keys;
   architecture rule confining direct IMemoryCache usage; tests and expected
   reduction in unwanted DB calls; ADR D-30.
5. bangladesh-labor-law-design.md: default BD/BDT/Asia/Dhaka/bn-BD/en;
   versioned, effective-dated, approval/legal-review-controlled legal rule
   sets covering Bangladesh Labour Act 2006, Bangladesh Labour Rules 2015 as
   amended, minimum-wage determinations and applicable sector-specific rules;
   statutory calendars/weekly rest/festival holidays; statutory document/
   register/notice templates in Bangla/English; statutory numbering/gap policy
   hooks; legal values stable and as-of effective-date resolution; no tenant
   setting below mandatory legal minimum and clear error naming rule/version;
   legal-rule publication/approval/retire audit; Core Platform framework vs
   future HR/Payroll module contracts and data ownership; data residency
   preference; qualified Bangladesh legal review sign-off; legal disclaimer;
   tests/UAT for legal scenarios; ADR D-27 and legal-policy trace IDs.
6. UML diagrams in Mermaid with a text fallback under every diagram:
   system context/component; module boundary and extension points;
   repository/Unit of Work class diagram; tenant onboarding sequence;
   login and membership selection sequence; authorization decision sequence;
   user lifecycle state; effective-dated transfer sequence; configuration
   change sequence; queued email delivery sequence (module -> shared service
   -> INSERT queue row -> scheduled dispatcher every 60s default/configurable
   -> provider adapter -> attempt/delivery result); email queue dispatcher
   state/retry flow (Queued/Processing/Sent/Failed/DeadLettered, lock/lease,
   backoff); localization resolution/template/cache-invalidation sequence;
   cache-aside sequence (tenant-scoped key, hit/miss, populate, invalidation);
   Bangladesh legal-rule resolution/effective-date approval sequence; bulk
   import job sequence; bulk export sequence; tenant lifecycle state; domain
   class diagram; deployment flowchart.
7. erd.md with a Mermaid erDiagram, table contract, primary keys, foreign
   keys, unique constraints, indexes, row-level security and migration parity
   checklist. Include tenants, subscriptions, domains, identities, credentials,
   sessions, memberships, invitations, organization units, positions,
   employee organization assignments, reporting relationships, roles,
   permissions, role assignments, data access policies, delegations, approval
   limits, configuration definitions/values/versions, secret references,
   email provider configurations, email queue messages (all required queue
   columns/status/indexes/locking fields), email delivery attempts/
   suppressions, localization resources/template translations, notification
   templates/messages, workflow definitions/instances, audit events,
   scheduled jobs, job executions, document metadata, number sequences, API
   clients, feature entitlements, module registrations/manifests, import
   batches, import rows/errors, export requests, Bangladesh jurisdiction/legal
   rule sets, legal rule versions/effective dates/approval/legal-review
   metadata, statutory calendars/holidays, and versioning/invalidation fields
   needed for effective dating and caching. Document RLS/tenant isolation for
   queue/legal/localization/cache-related tables and indexes for dispatcher
   polling/due messages and legal effective-date lookups.
8. engineering-standards.md for SOLID, repository pattern, Unit of Work,
   mandatory unit testing, architecture tests and dependency rules; explicitly
   no-direct-SMTP outside the email provider adapter, localization resource/
   no-hardcoded-string rule, legal-rule effective-dating/minimum-enforcement
   rule, caching abstraction/direct-IMemoryCache confinement and tenant-safe
   cache key rule.
9. module-contract.md for the module manifest and extension points, including
   versioned localization resources (Bangla/English required), legal-policy
   extension metadata where relevant, permissions, navigation, configuration,
   jobs/events/migrations and entitlement hooks.
10. bulk-import-export-design.md for templates, validation, dry run, partial
    success, background jobs, error reports, security, audit and limits;
    localized templates/exports (Bangla/English) and UTF-8 round-trip.
11. ADRs with decision-record for the open decisions, including repository
    pattern, module contract, bulk import/export, unit-test enforcement,
    Bangladesh labour-law/jurisdiction framework (D-27), multilingual
    localization strategy (D-28), database email queue + scheduled dispatcher
    (D-29), in-memory caching strategy and multi-instance coherence (D-30) and
    agy verification process (D-31).
12. api-design.md with resource/action conventions, versioning, authentication,
    tenant context, stable error contract + localized display messages and
    Accept-Language/user locale resolution, email queue enqueue/status/admin
    retry/cancel endpoints, legal-rule/localization endpoints if applicable,
    paging, idempotency, correlation IDs and OpenAPI strategy.
13. security-review.md covering tenant isolation, authentication, MFA/recovery,
    authorization, secret handling, support access, SMTP/email queue content and
    credentials, cache cross-tenant/secret risks, legal-rule tamper resistance,
    localization/template injection, document upload, bulk import file handling,
    export download authorization, audit tamper resistance and injection risks.

Record explicit assumptions/open points for legal rule content review. Do not
invent legal advice; cite sources and require qualified Bangladesh legal review.
Run bmad-review on the design. No angle-bracket placeholders. Trace AMD-01 to
AMD-05 and end with "BMAD agent: Winston".
```

### 12.1 Required focused design deliverables

Before the design gate, confirm these exist under `aidlc-docs/inception/application-design/`:
- `architecture.md`
- `erd.md`
- `engineering-standards.md`
- `module-contract.md`
- `bulk-import-export-design.md`
- `communication-email-queue-design.md`
- `localization-design.md`
- `caching-design.md`
- `bangladesh-labor-law-design.md`
- `api-design.md`, `security-review.md` and `adr/`

### 12.2 Optional OpenSpec data-model track

Only if the product owner has approved OpenSpec:

1. Invoke the `openspec` skill to initialize or inspect the OpenSpec workspace.
2. Use `openspec-new-change` or `openspec-propose` for the change `core-platform-data-model`.
3. Generate capability specs and data-model notes for the entities listed in the ERD prompt (including email queue/delivery attempts, localization resources, legal rule sets/statutory calendars and cache versioning fields).
4. Continue with `openspec-continue-change` and verify with `openspec-verify-change`.
5. Give the resulting specs to Winston for reconciliation with `erd.md`, ADRs and the migration plan.

OpenSpec output is an input to the BMAD architect, not a bypass of the AI-DLC design gate.

### 12.3 Design gate and mandatory `agy` verification

After `bmad-review` findings are fixed, run `agy` verification on the design batch per section 3.4 / AMD-05, save evidence (command/prompt/output) under `aidlc-docs/reviews/agy/`, log `AGY-xxx` findings in `issue-log.md`, resolve every valid finding per the standardized gate rule with Winston in a fresh chat, re-verify and record the evidence in `audit.md`/`aidlc-state.md`.

Verify:

- Every diagram has Mermaid syntax and a text fallback.
- ERD matches planned migrations table by table; includes email queue/delivery attempts, localization resources/template translations, legal rule sets/effective dating, statutory calendars/holidays and cache-version fields with RLS/indexes.
- SOLID, repository/Unit of Work, module boundaries, bulk import/export and unit test rules are explicit.
- Architecture tests are planned for dependency direction, module isolation, repository usage, no-direct-SMTP outside the email adapter and direct-`IMemoryCache` confinement.
- Focused designs cover: database email queue + scheduled dispatcher (60-second default configurable, no direct SMTP), Bangla/English localization (resources/templates/PDF/exports/fallback/caching), in-memory caching (tenant-scoped keys/TTL/invalidation/no secrets/single-flight/multi-instance coherence), and Bangladesh jurisdiction/labour-law compliance (versioned effective-dated legal rule sets, legal review, statutory documents/calendars/templates/numbering, HR/Payroll contract boundary).
- The security review and ADRs (including D-27 to D-31) are complete.
- Valid `agy` findings are resolved and re-verified; issue log closed or waivers documented.
- No application code exists.

Present the design and obtain explicit Application Design approval; record the approver, date and evidence.

---

## 13. Phase 9 - Units Generation and ticket tree

Run Sofia (`bmad-agent-po`) in a fresh chat with the approved PRD, stories, architecture, ERD and decisions.

```text
@bmad-agent-po Slice the ERP Core Platform into initiatives, epics, stories
and acceptance criteria in the ticket tree. Use the approved PRD, epics,
user-stories, architecture, ERD, focused designs, binding amendments
(docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md, AMD-01 to
AMD-05) and unit plan. Mark the first delivery wave I-1 and I-2, and include
the module extension framework, shared bulk import/export framework,
Bangladesh jurisdiction/labour-law framework, Bangla/English localization,
database email queue + configurable scheduled dispatcher and in-memory caching
foundation units.

Write aidlc-docs/inception/plans/unit-plan.md and the unit of work,
dependency, story map and wave artifacts. Every story belongs to one unit;
every unit has scope, dependencies, inputs, outputs, exit criteria and
requirement/story mapping (including AMD-01 to AMD-05 trace IDs). Validate
traceability. No angle-bracket placeholders. End with "BMAD agent: Sofia".
```

Suggested units:

- U-01 Tenant and isolation (including tenant-scoped cache key context and core jurisdiction/locale defaults contract `BD`/`BDT`/`Asia/Dhaka`/`bn-BD`/`en`)
- U-02 Identity, authentication and membership
- U-03 Organization and effective dating
- U-04 Authorization and approval authority
- U-05 Configuration and secrets
- U-06 Communication, database email queue, scheduled dispatcher (default 60s/configurable, no direct SMTP) and localized templates (depends on U-10a localization foundation)
- U-07 Audit and governance
- U-08 Workflow and approval
- U-09 Documents, numbering and scheduled jobs
- U-10a Localization foundation (module-owned versioned `bn-BD`/`en` resource dictionaries/templates, request/user -> tenant default -> English fallback, placeholder/plural/locale validation, resource caching) and Bangladesh jurisdiction/labour-law foundation (versioned effective-dated legal-rule metadata/approval, statutory calendar/template/numbering hooks, HR/Payroll contracts) — delivered early before U-06
- U-10b API, integrations, entitlements and remaining localization/legal-governance extensions
- U-11 Module extension framework and module manifest
- U-12 Bulk import/export framework
- U-13 Platform and tenant admin console units where in scope
- U-14 In-memory caching foundation and observability (tenant-scoped versioned keys, invalidation, metrics, multi-instance coherence; delivered early after U-01)

Note: Core Platform provides the Bangladesh jurisdiction/legal-rule framework, versioned effective-dated legal rule metadata, statutory calendars/templates/numbering hooks, documents, audit and contracts. Detailed HR/Payroll labour-law rule execution belongs to a future module unless the approved MVP includes HR; that module must consume these contracts and require qualified Bangladesh legal review sign-off. Do not hardcode labour-law rules in core entities.

Run `bmad-review` or Sofia's trace validation; then run mandatory `agy` verification on the units batch per section 3.4 / AMD-05, resolve valid findings per the standardized gate rule with Sofia and re-verify, save evidence (command/prompt/output) under `aidlc-docs/reviews/agy/` and log findings in `issue-log.md`. Obtain explicit Units Generation approval and record the approver, date and evidence.

**Exit:** unit plan and ticket tree approved after `agy` verification; first wave and construction order authorized; units cover module extension, bulk import/export, legal-rule framework, localization, email queue dispatcher and caching; valid `agy` findings resolved/re-verified.

---

## 14. Phase 10 - Construction per unit

For each unit, run the AI-DLC per-unit loop. Do not start a unit until its dependencies and design artifacts are approved.

### 14.1 Per-unit steps

| Step | Work | Output |
|---|---|---|
| 1 | Functional Design: aggregates, data model, business rules, state transitions, validation, authorization, error contract and acceptance mapping | `aidlc-docs/construction/{unit}/functional-design/` |
| 2 | NFR Requirements: latency, throughput, security, audit, retention, localization, accessibility and test targets | `aidlc-docs/construction/{unit}/nfr-requirements/` |
| 3 | NFR Design: in-memory caching (tenant-scoped keys, TTL, invalidation, single-flight, metrics, multi-instance coherence), indexing, concurrency, retry, idempotency, secrets and observability tactics; email queue dispatcher interval default 60s/configurable, locks/leases and backoff; localization resource/template caching | `aidlc-docs/construction/{unit}/nfr-design/` |
| 4 | Infrastructure Design: database schema and migration (queue/legal/localization/caching version tables as relevant), storage, secrets, worker, email queue dispatcher, deployment and configuration including `Communication:EmailQueue:*` and `Platform:Cache:*` | `aidlc-docs/construction/{unit}/infrastructure-design/` |
| 5 | Code Generation Part 1: code-generation plan with files, repository interfaces, Unit of Work boundaries, module contracts, localization resources, cache usage, legal-rule handling, tests and acceptance links; obtain explicit approval | `aidlc-docs/construction/plans/{unit}-code-generation-plan.md` |
| 6 | Code Generation Part 2: implement one story per fresh chat using `bmad-build`; apply SOLID, repository/Unit of Work, module contract, no-direct-SMTP, localization, legal-rule and caching rules; write mandatory unit tests and required API/integration/UI tests; run `bmad-code-review` | Code, tests, review evidence |
| 7 | Run unit, API, architecture, UI, localization, email-queue, legal-rule, cache, coverage and lint checks; present Request Changes or Continue to Next Stage; update state and audit; re-run `agy` on any changed design/plan artifact before approval | Unit completion evidence |

### 14.2 Engineering rules for every story

- Domain and Application layers define repository and service interfaces; Infrastructure implements them with EF Core.
- No `DbContext` in controllers, domain entities or application services; no business rules in repositories; no generic repository leaking LINQ or EF types.
- Unit of Work owns transaction boundaries at the use-case level.
- New modules register through the module manifest and contract; they do not edit core switch statements or another module's internals.
- Every business rule in the story has a unit test with fakes; unit tests do not touch a database, network, file system, SMTP or real clock.
- Repository implementations, EF filters, RLS, Unit of Work transactions, background jobs and bulk import/export are covered by integration tests against real SQL Server.
- Bulk import/export uses the shared framework; a module supplies only its template, row mapper, validators, permissions and export projection (with Bangla/English localized templates and UTF-8 round-trip where applicable).
- All email goes through the shared communication service into the database queue table; no module or request path references SMTP/provider libraries or sends inline; the scheduled dispatcher runs every 60 seconds by default (configurable via validated settings), safely claims due messages with locks/leases, records attempts, retries/backoff/dead-letters, isolates tenants, snapshots locale/template and supports audited admin retry/cancel.
- All user-visible strings come from module-owned versioned localization resources with Bangla (`bn-BD`) and English (`en`) keys; templates/PDFs/exports/notifications are localized with fallback and tested; validation/error messages use stable codes plus localized text; no hardcoded user-visible strings.
- Bangladesh jurisdiction/labour-law data is versioned, effective-dated, approval/legal-review controlled and audited; no hardcoded labour-law constants or universal checklist; tenant configuration cannot undercut mandatory Bangladesh legal minimums; statutory calendars/templates/numbering/documents are supported; future HR/Payroll modules consume platform contracts and require qualified legal review sign-off.
- Caching uses the `ICacheService` abstraction with tenant-scoped versioned keys, explicit TTL, invalidation on writes/publications and no secrets/tokens; direct `IMemoryCache` access is confined to the caching implementation; metrics and tests evidence hits/misses/invalidation/cross-tenant safety; multi-instance coherence is designed (versioned keys/outbox events or optional distributed adapter).
- No linter rule is disabled to hide a finding; no secret, token or password is committed.
- Every story has acceptance criteria linked to named tests; update traceability and `aidlc-docs/aidlc-state.md` / `audit.md`; changed BMAD documents/design plans re-verified with `agy` and valid findings resolved.

### 14.3 BMAD build prompt

```text
@bmad-build Implement the approved story from the ticket tree in ERP_net_23.
Read the story, acceptance criteria, unit functional design, NFR design,
infrastructure design, code-generation plan, architecture/engineering
standards, binding amendments (docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md)
and any agy verification issue assigned to this story first.

Apply SOLID, repository pattern with Unit of Work and module contract rules.
Enforce the amendment rules: no direct SMTP/provider call outside the email
adapter (all email queued in the database table; scheduled dispatcher default
60s configurable), Bangla/English localization resources for all user-visible
strings (no hardcoded text), Bangladesh legal-rule effective-dating/minimum
enforcement and no hardcoded labour-law constants, tenant-safe in-memory
caching via the cache abstraction with invalidation and no secrets, SOLID
repository/Unit of Work boundaries, module contract and shared bulk
import/export usage.

Write mandatory unit tests for every business rule (no database, network,
file system, SMTP or real clock in unit tests). Add the API, integration, UI,
localization, email-queue, legal-rule and cache tests required by the
acceptance criteria. Use real SQL Server for repository/integration tests and
a capture transport/test dispatcher configuration for email tests. Do not
disable linter rules or add secrets.

Run the relevant tests, coverage and lint. Update traceability, issue-log
resolution/re-verification evidence if an `agy` finding was fixed, and unit
progress notes. Report files changed, tests run, acceptance criteria covered
and any open question. Do not implement unrelated stories.
```

After each story, run `bmad-code-review` and resolve blocking findings before the next story.

### 14.4 Construction order

1. U-01 Tenant model, tenant context, isolation and jurisdiction/locale defaults contract (`BD`/`BDT`/`Asia/Dhaka`/`bn-BD`/`en`, tenant-scoped cache key context)
2. U-14 In-memory caching foundation, observability and multi-instance coherence (tenant-scoped versioned keys, invalidation, metrics, single-flight; rolled out to cache candidates as units land)
3. U-10a Localization foundation (`bn-BD`/`en` resource dictionaries/templates, fallback, validation, resource caching) and Bangladesh jurisdiction/labour-law foundation (versioned effective-dated legal-rule metadata/approval, statutory calendar/template/numbering hooks, HR/Payroll contracts) — before U-06 consumes localized templates
4. U-02 Identity, authentication and memberships
5. U-03 User lifecycle and organization structure with effective dating
6. U-04 Roles, permissions, data scopes, ABAC and approval authority
7. U-05 Configuration and secret management
8. U-06 Email queue table, scheduled dispatcher (default 1 minute, configurable), notifications and localized templates
9. U-07 Audit and governance
10. U-08 Workflow, approval and delegation
11. U-09 Documents, numbering and scheduled jobs
12. U-10b API, integrations, entitlements and remaining localization/legal-governance extensions
13. U-11 Module extension framework and module manifest
14. U-12 Bulk import/export framework
15. U-13 Platform and tenant admin console units where in scope (delivered incrementally alongside the units whose screens they cover; platform/tenant admin experiences completed before release)

The module contract and bulk import/export framework are built once and consumed by every later module. The Core Platform supplies the Bangladesh labour-law/jurisdiction framework and contracts; any future HR/Payroll module implements detailed legal rules through those contracts with qualified legal sign-off.

---

## 15. Phase 11 - Build and Test

### 15.1 Required suites

| Suite | Scope | Tool |
|---|---|---|
| Unit | Domain rules, use cases with fakes, validation, policy, effective dating, configuration resolution, template rendering/localization fallback/placeholder rules, numbering, import validators/mappers; email queue dispatcher schedule default 60s/configurable, due selection, retry/backoff/dead-letter/status transitions, no inline SMTP; localization resource/template/formatting rules; Bangladesh legal-rule effective dating/minimum enforcement/statutory calendar/numbering; cache hit/miss/TTL/invalidation/disabled/tenant-key/single-flight/no-secrets; no database/network | xUnit |
| Architecture | SOLID dependency direction, module isolation, module manifest, repository/Unit of Work usage, no direct SMTP/provider SDK outside email adapter, direct `IMemoryCache` confined to cache implementation, no hardcoded user-visible strings check where feasible | xUnit plus architecture-test library |
| API and integration | Every endpoint good/bad input, 401/403/404/409/422, locale selection, tenant isolation, RLS, migrations, seed, email queue persisted-not-sent on enqueue, dispatcher default/overridden interval, due-only/scheduled/priority, lock/lease no-duplicate concurrent dispatchers, retry/backoff/dead-letter, attempts/suppression/bounce, provider config/secrets/tenant isolation, admin retry/cancel, queue cleanup; repository/Unit of Work; bulk import/export; export authorization; Bangla/English resource/template/PDF/export integrity; legal rule versioning/effective-date/approval audit; cache DB-call avoidance/invalidation/tenant isolation against real SQL Server | WebApplicationFactory plus real SQL Server |
| UI | Platform and tenant administration, invitations, organization, roles/permissions, configuration, communication/email queue admin screens and bulk import/export screens; key flows in Bangla and English including language switch/persisted preference | Playwright |
| Security | Dependency vulnerabilities, secret scanning, auth/MFA, authorization by API, secret masking, template injection, email queue content/credential protection, cache cross-tenant/secret checks, legal-rule tamper/audit controls, upload safety, export expiry | Scanners and tests |
| Performance and resilience | Baseline latency/throughput, representative bulk import/export, queue backlog/dispatch throughput, cache hit-rate/DB-call reduction, backup/restore and DR checks | Load and operational tests |

### 15.2 Commands

```powershell
dotnet build Erp.slnx
dotnet test
cd web
npm ci
npm test -- --watch=false --coverage
npm run lint
npm run format:check
cd ..\e2e
npx playwright test
```

Adjust project and solution paths to the scaffold actually created; keep `make install`, `make run`, `make test` and `make lint` as the single-command interface.

If the repository uses `Makefile` targets, the checker and team should run:

```makefile
install:
	dotnet restore
	cd web && npm ci
	cd e2e && npm ci

run:
	docker compose up -d mssql
	dotnet run --project api

test:
	dotnet test
	cd web && npm test -- --watch=false --coverage
	cd e2e && npx playwright test

lint:
	dotnet format --verify-no-changes
	cd web && npm run lint
	cd web && npm run format:check
	cd e2e && npm run format:check
```

### 15.3 Coverage and quality floors

- Unit tests are mandatory for every story and every business rule.
- API/domain line coverage at least 80 percent; console coverage at least 65 percent, unless a stricter project floor is approved.
- Zero compiler warnings and zero linter findings; never disable a rule to silence a finding.
- Every acceptance criterion and edge case has a named passing test.
- Architecture tests fail the build on SOLID dependency violations, module isolation breaches and repository/Unit of Work misuse.
- Bulk import/export tests cover validation, dry run, partial failure, duplicates, tenant violations, authorization, background retry, cancellation, idempotency, error report, secure download expiry and audit.
- Email queue tests cover no direct send from enqueue/request path, queue row metadata/status, dispatcher default 60-second and configurable interval, due-only/scheduled/priority delivery, concurrent dispatcher no-duplicate via locks/leases, retry/backoff/jitter/dead-letter, attempt history, suppression/bounce, tenant/provider isolation, idempotency, admin inspect/cancel/retry audit, test email queued, queue cleanup/retention and observability metrics/alerts; architecture test confirms SMTP/provider SDK references only in the approved email adapter.
- Localization tests cover Bangla (`bn-BD`) and English (`en`) completeness, missing-key build/test failure, fallback chain, placeholder/plural validation, stable error code + localized message, date/number/currency formatting and optional Bangla numerals, Bangla search/collation, PDF font/Unicode rendering, CSV/XLSX UTF-8 round-trip, email template locale snapshot and Playwright flows in both languages.
- Bangladesh labour-law tests cover versioned/effective-dated legal rule resolution, approval/legal-review audit, mandatory-minimum enforcement (tenant cannot undercut), statutory calendar/holiday resolution, statutory numbering gap policy, Bangla/English statutory template rendering, legal-rule change history and HR/Payroll contract boundary; record qualified Bangladesh legal/compliance sign-off for rule packs.
- Caching tests cover hit avoids repository/DB call, miss populates, TTL expiry, invalidation on config/role/permission/template/publication/tenant changes, disabled/toggle mode, failure fallback, tenant-scoped keys and cross-tenant isolation, no secrets/tokens cached, single-flight fill, bounded size/eviction, metrics, and multi-instance coherence design/tests (versioned keys/outbox events or optional distributed adapter).
- Write `aidlc-docs/construction/build-and-test/build-instructions.md`, `unit-test-instructions.md`, `integration-test-instructions.md`, `performance-test-instructions.md`, `architecture-test-instructions.md`, `bulk-import-export-tests.md`, `email-queue-tests.md`, `localization-tests.md`, `bangladesh-labor-law-tests.md`, `caching-tests.md` and `build-and-test-summary.md`.

Run `bmad-review` on the test evidence and resolve findings. Run the mandatory pre-release `agy` verification sweep on the complete BMAD document set and release evidence per section 3.4 / AMD-05, resolve every valid finding per the standardized gate rule with owning specialists and re-verify; ensure issue log is closed or waivers documented. Present results and obtain explicit Build and Test approval.

**Exit:** all suites pass; unit tests exist for every story; architecture tests pass (including no-direct-SMTP and cache confinement); bulk import/export, localization, Bangladesh labour-law, email-queue dispatcher and caching tests pass; coverage floors met; lint clean; security and performance evidence recorded; pre-release `agy` verification evidence and closed issue log present.

---

## 16. Phase 12 - Production readiness

Run Winston (`bmad-agent-architect`) with the `production-readiness` and `migration-plan` templates.

```text
@bmad-agent-architect Complete the production readiness package for the ERP
Core Platform. Read the binding amendments
(docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md, AMD-01 to
AMD-05). Cover architecture, security, tenancy, identity, organization,
authorization, configuration, secrets, communication (database email queue +
scheduled dispatcher), workflow, audit, documents, numbering, background jobs,
API/integration, localization (Bangla/English), Bangladesh jurisdiction/
labour-law compliance, caching, entitlements, search, monitoring and data
governance.

Include:
- environment configuration and secret manager, including validated
  Communication:EmailQueue:* (DispatchIntervalSeconds default 60) and
  Platform:Cache:* settings and Bangladesh hosting/data-residency decision;
- CI/CD pipeline with build, unit, architecture, API/integration, UI,
  localization missing-key checks, coverage, lint, dependency scan, secret
  scan and migration checks;
- database migrations, seed (including Bangla/English localization resources
  and Bangladesh jurisdiction defaults), and rollback/backup plan tested on
  empty and existing databases;
- observability, health, readiness, metrics, alerts, job failures, email queue
  dispatcher heartbeat/queue depth/oldest pending/delivery failures/dead-letter,
  cache hit/miss/eviction/invalidation metrics and import/export queue alerts;
- security hardening, rate limits, MFA/recovery, secret rotation, queue
  content/credential protection, cache tenancy/secret checks, legal-rule
  tamper evidence and support access governance;
- production runbooks for onboarding, provisioning, suspension/reactivation,
  SMTP change and queued test email, email queue stalled/backlog/dead-letter
  handling/manual retry/cancel, cache clear/toggle/invalidation incident
  handling, localization resource/template publication/fallback, Bangladesh
  legal rule publication/legal review/rollback, backup/restore, incident
  response, release/rollback, module enable/upgrade and bulk import/export
  recovery;
- UAT scenarios including tenant onboarding in Bangla/English, employee
  invitation queued then delivered by dispatcher (no direct SMTP), approval
  with self-approval refusal, SMTP change and queued test email, employee
  transfer with history, temporary support access, cross-tenant denial, bulk
  import with dry run and error report, authorized export download, module
  registration, Bangladesh labour-law effective-date/minimum/statutory-calendar
  scenario, Bangla/English PDF/export rendering and cache hit/invalidation;
- qualified Bangladesh legal/compliance sign-off for legal rule packs and the
  legal disclaimer that rule content requires legal review.

Use production-readiness and migration-plan templates. End with
"BMAD agent: Winston".
```

### 16.1 Production readiness checklist

- [ ] Environment configuration and secret manager verified; no secret in source, logs, images or history; `Communication:EmailQueue:DispatchIntervalSeconds` default 60 and cache/locale/jurisdiction settings validated.
- [ ] CI/CD builds, tests, coverage, lint, architecture tests (including no-direct-SMTP and cache confinement), localization missing-key check, dependency and secret scans, migration check and release artifact tagging.
- [ ] Migrations apply to empty and existing databases; seed includes Bangla/English localization resources and Bangladesh jurisdiction defaults; backup, restore and rollback tested; module migration/upgrade path tested.
- [ ] Health, readiness, metrics, alerts, structured logs and audit review verified; no secrets or unnecessary personal data in logs; email queue dispatcher heartbeat/backlog/dead-letter alerts and cache hit/miss/invalidation metrics verified.
- [ ] Bulk import/export limits, background chunking, retry, cancellation, error-report retention, export expiry, malware scanning and audit verified.
- [ ] Email delivery controls verified: all messages persisted to queue table, no inline SMTP, scheduled dispatcher default 1 minute configurable, safe locking/no duplicate, retries/backoff/dead-letter, attempts/suppression/bounce, audited admin retry/cancel, retention cleanup and monitoring.
- [ ] Localization controls verified: Bangla and English complete for required scopes, missing-key CI check, resource/template publication and cache invalidation, Bangla PDF/export rendering, user/tenant language resolution and Playwright flows.
- [ ] Bangladesh jurisdiction/labour-law controls verified: versioned effective-dated legally reviewed rule sets, statutory calendars/templates/numbering/documents, no tenant override below legal minimum, change audit and qualified legal/compliance sign-off.
- [ ] Caching controls verified: tenant-scoped versioned keys, TTL/invalidation, no secrets cached, single-flight/size bounds, toggle/runbook, multi-instance coherence behavior, metrics and measured reduction in unwanted database calls.
- [ ] UAT scenarios passed and signed off, including Bangla/English, labour-law statutory, queued email dispatcher and cache invalidation scenarios.
- [ ] Pre-release `agy` verification sweep evidence exists, valid findings resolved/re-verified and issue log closed (waivers documented if any).
- [ ] Release notes, rollback plan, support access process and data retention/export process ready.
- [ ] Release readiness approved and recorded in AI-DLC state/audit.

---

## 17. Phase 13 - Release and publish

### 17.1 Release branch merge

```powershell
git switch main
git pull --ff-only
git switch release/erp-core-v1
git status
git switch main
git merge --no-ff release/erp-core-v1 -m "feat: release ERP core platform v1"
git tag v1.0.0
git push origin main --tags
```

Stop before merging if `git status` is not clean or a gate is not approved.

### 17.2 Publish checklist

- [ ] `git status` clean; `_bmad/`, `.aidlc/aidlc-rules/`, `AGENTS.md`, `.gitignore`, `.agents/rules/` and `.agents/skills/` committed; no local AI state/locks/caches (`.agents/.skill-lock.json`, `.agents/*.log`, `.opencode/`, `skills-lock.json`, `_bmad-output/`).
- [ ] `aidlc-docs/` has BRD, PRD, SRS, personas, epics, user stories with acceptance criteria, QA checkpoints, architecture, UML, ERD, engineering standards, module contract, bulk import/export design, email-queue/localization/caching/Bangladesh-labour-law designs, ADRs, plans, build/test evidence, production readiness and `reviews/agy/` evidence/issue log.
- [ ] Every business and design document has its `BMAD agent:` line; no angle-bracket template line remains.
- [ ] Architecture and ERD Mermaid diagrams are present with text fallbacks; ERD matches migrations table by table, including email queue/delivery attempts, localization resources, legal rule sets/statutory calendars and cache-version fields.
- [ ] Mandatory `agy` verification evidence exists for every BMAD document batch; `AGY-xxx` issue log is closed for valid findings or carries documented product-owner waivers with re-verification evidence.
- [ ] Bangladesh labour-law/jurisdiction framework verified: versioned effective-dated legally reviewed rule sets, statutory calendars/templates/numbering/documents, mandatory-minimum enforcement, qualified legal/compliance sign-off and future HR/Payroll contract boundary.
- [ ] Bangla and English localization verified across UI, validation/errors, notifications, email templates, PDFs, reports and exports; missing-key check, fallback, Bangla search/fonts/Unicode and no hardcoded user-visible strings.
- [ ] Email queue verified: all email persisted to database table, no direct SMTP outside adapter, scheduled dispatcher default 60-second/configurable interval, locks/no duplicates, retries/backoff/dead-letter, attempt history, suppression/bounce, admin cancel/retry audited, queue monitoring and cleanup.
- [ ] In-memory caching verified: tenant-scoped keys, hit avoids unwanted DB calls, TTL/invalidation, single-flight, no secrets, disabled/toggle, metrics and multi-instance coherence plan/tests.
- [ ] OpenAPI is committed at `docs/api/openapi.yaml` and matches all routes.
- [ ] SQL Server migrations and seed apply to a clean database; one-command start works.
- [ ] `.env.example` is complete; no `.env`, password, key or token in history.
- [ ] `make install`, `make run`, `make test` and `make lint` work from a clean clone.
- [ ] Unit, architecture, API/integration, UI, bulk import/export, security and performance suites pass; coverage floors met; coverage reports written.
- [ ] SOLID, repository/Unit of Work, module boundary and mandatory unit test evidence recorded.
- [ ] Module manifest and extension contract tests pass; a new module can register without core changes.
- [ ] Bulk import/export templates, validation, dry run, partial failure, error reports, retries, idempotency, secure downloads and audit pass.
- [ ] README has Setup, Usage and Test with exact commands; release notes and runbooks are ready.
- [ ] Repository visibility and release access confirmed per team policy.
- [ ] Release tag pushed; post-release smoke checks pass; monitoring stable.

### 17.3 Post-release checks

Run health and readiness checks, tenant onboarding smoke test (Bangla/English defaults), sign-in, invitation queued and delivered by scheduled dispatcher without direct SMTP, localized email/PDF/export smoke, legal-rule/statutory-calendar check, cache hit/invalidation smoke, audit write, module manifest check, import/export smoke test and backup check. Monitor alerts and roll back if a release criterion fails.

---

## 18. Phase 14 - Handover and retrospective

- Run `bmad-retrospective` for each completed epic and record follow-ups.
- Hand over architecture, ADRs, ERD, engineering standards, module contract, bulk import/export runbooks, email queue dispatcher/manual retry/dead-letter runbooks, localization resource/template publication and fallback guide, Bangladesh legal-rule legal-review/publication/rollback guide, cache operations/multi-instance coherence runbook, support access governance, operations calendar, `agy` verification evidence/issue log and release notes.
- Use `bmad-agent-po` to replan the next initiative based on release evidence, including future HR/Payroll Bangladesh labour-law rule-pack work via module contracts.
- Keep the operations calendar for access reviews, dependency updates, backup restore tests, DR exercises, secret rotation, retention reviews, legal-rule legal reviews and translation reviews.

---

## 19. Document and code tree

```text
ERP_net_23/
  .aidlc/aidlc-rules/                 AWS AI-DLC v1.0.0 rules, unedited
  .agents/
    rules/                            committed project rules (Bangladesh/i18n, email/cache, architecture/security)
    skills/                           committed project skills (erp-bangladesh-compliance, erp-queued-email-outbox, erp-tenant-memory-cache)
  .gitignore                          ignores local locks/logs/caches, tracks .agents/rules + .agents/skills
  .env.example
  _bmad/                              BMAD configuration and agents
  AGENTS.md                           lean repo context (refreshed by bmad-project-context)
  aidlc-docs/
    aidlc-state.md
    audit.md
    inception/
      requirements/
        brd.md
        prd.md
        srs.md
        personas.md
        epics.md
        user-stories.md
        qa-checkpoints.md
        requirement-verification-questions.md
        decisions.md
      application-design/
        architecture.md
        erd.md
        engineering-standards.md
        module-contract.md
        bulk-import-export-design.md
        communication-email-queue-design.md
        localization-design.md
        caching-design.md
        bangladesh-labor-law-design.md
        api-design.md
        security-review.md
        adr/
      plans/
        execution-plan.md
        unit-plan.md
        trace-matrix.md
        user-stories-assessment.md
        story-generation-plan.md
    construction/
      plans/
      build-and-test/
      {unit}/
        functional-design/
        nfr-requirements/
        nfr-design/
        infrastructure-design/
    operations/
      production-readiness.md
      runbooks/
    reviews/
      agy/
        README.md
        issue-log.md
        {yyyyMMdd-HHmm}-{batch}.md
  api/ or src/                        ASP.NET Core solution and modules
  web/                                Angular console
  tests/
    unit/
    architecture/
    api/
  e2e/                                Playwright project
  docs/api/openapi.yaml               committed API contract
  docker-compose.yml
  Makefile
  README.md
  SUBMISSION.md                       only if a course submission requires it
```

`docs/` is working material. Archive it outside the repository before public release if the release policy requires no extra docs; keep `docs/api/openapi.yaml` when required.

---

## 20. Prompt Appendix

| Purpose | Prompt opening |
|---|---|
| Start AI-DLC | `Using AI-DLC, start the ERP Core Platform & Foundation project for ERP_net_23...` |
| BRD | `@bmad-agent-analyst Write aidlc-docs/inception/requirements/brd.md...` |
| PRD | `@bmad-agent-pm Write aidlc-docs/inception/requirements/prd.md...` |
| SRS | `@bmad-agent-pm Write aidlc-docs/inception/requirements/srs.md...` |
| Personas | `@bmad-agent-ux-designer Write aidlc-docs/inception/requirements/personas.md...` |
| Epics | `@bmad-agent-po Write aidlc-docs/inception/requirements/epics.md...` |
| User stories and acceptance criteria | `@bmad-agent-po Write aidlc-docs/inception/requirements/user-stories.md...` |
| QA checkpoints | `@bmad-agent-po Write aidlc-docs/inception/requirements/qa-checkpoints.md...` |
| Architecture, UML, ERD, engineering standards, module contract, bulk design, email-queue, localization, caching, Bangladesh labour-law designs, ADRs | `@bmad-agent-architect Write .../application-design/...` (binding amendments AMD-01 to AMD-05) |
| Units and ticket tree | `@bmad-agent-po Slice the ERP Core Platform into initiatives, epics, stories...` |
| Build a story | `@bmad-build Implement the approved story from the ticket tree...` |
| Code review | `@bmad-code-review Review the story/branch against SOLID, repository pattern, module boundaries, unit tests and acceptance criteria...` |
| Production readiness | `@bmad-agent-architect Complete the production readiness package...` |
| Retrospective | `@bmad-retrospective Run the retrospective for the completed epic...` |
| Review documents | `@bmad-review Review the BRD, PRD, SRS and architecture...` |
| `agy` document verification (each BMAD batch) | `agy -p "<verification prompt with document paths, sources, AMD-01 to AMD-05 checks, findings table AGY-xxx, PASS/FAIL>" --print-timeout 15m --output-format text` and save under `aidlc-docs/reviews/agy/` |
| Fix an `agy` finding | Reopen the owning BMAD specialist (`@bmad-agent-analyst`/`-pm`/`-po`/`-architect`) in a fresh chat with `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md`, the verification file and `AGY-xxx` finding; fix the document, record resolution, then rerun `agy` targeted verification |

### 20.1 OpenSpec prompts (only after permission)

| Purpose | Prompt opening |
|---|---|
| Initialize OpenSpec | `Use the openspec skill to initialize or inspect the OpenSpec workspace in ERP_net_23.` |
| Propose data model change | `Use openspec-propose (or openspec-new-change) to propose the core-platform-data-model change...` |
| Continue change | `Use openspec-continue-change to produce the next artifact for core-platform-data-model.` |
| Verify change | `Use openspec-verify-change on core-platform-data-model.` |
| Reconcile with BMAD | `@bmad-agent-architect Reconcile the OpenSpec data-model specs with architecture.md and erd.md; update ADRs and the migration plan.` |

### 20.2 Verification prompts (from AMD-05)

| Purpose | Prompt opening |
|---|---|
| Verify requirements batch | `You are an independent document verifier for ERP_net_23. Do not modify files. Verify brd.md, prd.md, srs.md, requirement-verification-questions.md and decisions.md against docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md, docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md, the work plan and pipeline. Check AMD-01 to AMD-05, traceability, contradictions and placeholders. Return a findings table (AGY-xxx, severity, file/section, issue, evidence, fix), PASS/FAIL verdict and checks not possible.` |
| Verify stories batch | Same opening, listing `personas.md`, `epics.md`, `user-stories.md`, `qa-checkpoints.md`, story plan and trace matrix; verify labour-law, localization, email-queue dispatcher, caching and `agy` coverage in stories/QA. |
| Verify Workflow Planning batch | Same opening, verifying `execution-plan.md` before the Workflow Planning gate, including the AMD-01 to AMD-05 workstreams, gates/evidence paths and sequence/dependencies. |
| Verify design batch | Same opening, listing `architecture.md`, `erd.md`, `engineering-standards.md`, `module-contract.md`, `bulk-import-export-design.md`, `communication-email-queue-design.md`, `localization-design.md`, `caching-design.md`, `bangladesh-labor-law-design.md`, `api-design.md`, `security-review.md` and `adr/`; check required tables/columns/sequences/tests. |
| Verify units batch | Same opening, listing `unit-plan.md`, ticket tree/trace closure; verify unit coverage (including U-14 caching, email queue dispatcher, localization, legal-rule framework) and AMD-01 to AMD-05 traceability. |
| Pre-release sweep | Same opening, listing production readiness, runbooks, build/test evidence, release checklist and full inception document set; final PASS/FAIL and residual findings. |
| Fix and re-verify | Reopen owning BMAD specialist with the verification output and issue-log row; fix document; rerun targeted `agy` verification and update `issue-log.md` status to `Resolved` with date/evidence. |

---

## 21. Command Appendix

```powershell
# Pre-flight
git --version
dotnet --version
node --version
npm --version
docker --version
python --version
agy --version
agy -p "Reply with exactly: AGY_OK" --output-format text

# Independent document verification (example; list actual batch documents in $prompt)
$prompt = @'
You are an independent document verifier for ERP_net_23. Do not modify any files.
Verify the listed BMAD documents against:
- docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md
- docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md
- docs/ERP_Core_Platform_Work_Plan.md
- docs/ERP_Core_Platform_Full_Execution_Pipeline.md
Check completeness, traceability, contradictions, angle-bracket placeholders, AMD-01 to AMD-05 (Bangladesh labour-law compliance; Bangla/English localization; database email queue + scheduled dispatcher default 1 minute configurable with no direct SMTP; tenant-safe in-memory caching; SOLID/repository + Unit of Work/module contract/bulk import/export/unit tests; AMD-05 process checks — working agy verification command/prompt/output evidence and AGY-xxx issue log per batch, owning-specialist fixes, re-verification and standardized gate rule), Mermaid/ERD quality, security/privacy and missing test checkpoints.
Return a findings table (AGY-xxx, severity, file/section, issue, evidence, fix), PASS/FAIL verdict and checks not possible.
Documents to verify: <paths>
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

# Email queue / cache configuration keys to document in .env.example (values are placeholders only)
# Communication__EmailQueue__Enabled=true
# Communication__EmailQueue__DispatchIntervalSeconds=60
# Communication__EmailQueue__BatchSize=50
# Communication__EmailQueue__MaxConcurrency=4
# Communication__EmailQueue__MaxAttempts=5
# Communication__EmailQueue__RetryBaseDelaySeconds=60
# Communication__EmailQueue__LockLeaseSeconds=120
# Communication__EmailQueue__RetentionDays=30
# Platform__Cache__Enabled=true
# Platform__Cache__DefaultTtlSeconds=300
# Platform__Cache__MaxEntries=10000
# Platform__Cache__Features__Localization__Enabled=true
# Platform__Cache__Features__Localization__TtlSeconds=3600
# Platform__Cache__Features__Configuration__Enabled=true
# Platform__Cache__Features__Configuration__TtlSeconds=300
# Platform__Cache__Features__Modules__Enabled=true
# Platform__Cache__Features__Modules__TtlSeconds=600
# Platform__Cache__Features__Entitlements__Enabled=true
# Platform__Cache__Features__Entitlements__TtlSeconds=300
# Platform__Cache__Features__Permissions__Enabled=true
# Platform__Cache__Features__Permissions__TtlSeconds=60
# Platform__Cache__Features__EmailTemplates__Enabled=true
# Platform__Cache__Features__EmailTemplates__TtlSeconds=600
# Platform__Cache__Features__Organization__Enabled=true
# Platform__Cache__Features__Organization__TtlSeconds=300
# Platform__Jurisdiction__DefaultCountry=BD
# Platform__Jurisdiction__DefaultCurrency=BDT
# Platform__Jurisdiction__DefaultTimeZone=Asia/Dhaka
# Platform__Localization__DefaultLanguage=bn-BD
# Platform__Localization__FallbackLanguage=en
# Platform__Localization__SupportedLanguages=bn-BD,en

# Branch
git switch main
git pull --ff-only
git switch -c release/erp-core-v1

# AI-DLC rules check
Test-Path ".aidlc\aidlc-rules\aws-aidlc-rules\core-workflow.md"
Get-Content ".aidlc\aidlc-rules\VERSION"

# Database
docker compose up -d mssql
dotnet ef migrations add InitialCreate --project src/Erp.Infrastructure --startup-project src/Erp.Api
dotnet ef database update --project src/Erp.Infrastructure --startup-project src/Erp.Api

# Build and test
dotnet build
dotnet test
cd web; npm ci; npm test -- --watch=false --coverage; npm run lint; npm run format:check
cd ..\e2e; npx playwright test

# OpenAPI export (adjust port and route to the actual app)
Invoke-WebRequest http://localhost:5080/openapi/v1.json -OutFile docs/api/openapi.yaml

# Release
git switch main
git merge --no-ff release/erp-core-v1 -m "feat: release ERP core platform v1"
git tag v1.0.0
git push origin main --tags
```

Replace placeholder project names and ports with the scaffold actually created. Keep the same commands in the README and Makefile.

---

## 22. Stop Conditions

Stop and ask before:

- Merging the release branch to `main` without every gate approved.
- Force-pushing or rewriting history.
- Changing repository visibility to public or private.
- Deleting `docs/` or any tracked requirement document.
- Committing a secret, credential, token or real SMTP password.
- Switching from SQL Server to another database.
- Enabling OpenSpec or installing another skill without approval.
- Bypassing the AI-DLC design or unit gate.
- Skipping mandatory `agy` document verification, approving a gate with any unresolved valid `AGY-xxx` finding contrary to the AMD-05 standardized gate rule without a documented product-owner waiver, or allowing `agy` to silently author official artifacts.
- Disabling a linter rule, skipping a failing test or accepting a coverage floor below the approved minimum.
- Changing the agreed MVP boundary, tenant isolation model or bulk import/export mode after approval.
- Changing the email delivery rule (all email queued in the database table; scheduled dispatcher every 1 minute by default/configurable; no direct SMTP) or adding direct SMTP/provider sends outside the email adapter.
- Hardcoding Bangladesh labour-law rules or allowing a tenant configuration below a mandatory Bangladesh legal minimum; publishing legal rule packs without qualified legal review sign-off.
- Shipping user-visible strings without Bangla/English localization resources or changing stored legal/financial meaning by display locale.
- Caching secrets/tokens or using cross-tenant cache keys; bypassing tenant-safe invalidation; using direct `IMemoryCache` access outside the cache implementation.
- Committing without recording the verification evidence/issue-log status for changed BMAD documents.

---

## 23. Definition of Done

- All AI-DLC stages have recorded approvals and current state/audit.
- BRD, PRD, SRS, personas, epics, stories with Given/When/Then acceptance criteria, QA checkpoints, architecture, UML, ERD, engineering standards, module contract, bulk import/export design, communication-email-queue/localization/caching/Bangladesh-labour-law designs, ADRs, API design and security review are complete and reviewed.
- Every BMAD document batch passed mandatory `agy` verification: evidence saved under `aidlc-docs/reviews/agy/`, `AGY-xxx` issue log closed for valid findings (or documented waivers) and re-verification recorded in state/audit.
- Bangladesh jurisdiction/labour-law compliance is evidenced: versioned effective-dated legally reviewed legal rule sets, statutory calendars/holidays, statutory templates/registers/notices in Bangla and English, statutory numbering gap policy, mandatory-minimum enforcement, legal review sign-off, audit and future HR/Payroll contract boundary.
- Multilanguage localization is evidenced in Bangla (`bn-BD`) and English (`en`): UI, validation/errors, notifications, email templates, PDFs, reports and exports; fallback chain; missing-key checks; Bangla search/fonts/Unicode; optional Bangla numerals and locale-aware formatting; no hardcoded user-visible strings; locale never changes stored legal/financial meaning.
- Email delivery is evidenced: all email persisted to the database queue table, no direct SMTP/provider calls outside the email adapter, scheduled dispatcher default 60 seconds and configurable interval, safe concurrent claiming/no duplicates, priority/scheduled delivery, retry/backoff/dead-letter, attempt history, suppression/bounce, tenant/provider isolation, audited admin retry/cancel, test email queued, queue metrics/alerts/retention and cleanup.
- In-memory caching is evidenced: cache abstraction over `IMemoryCache`, tenant-scoped versioned keys, hits avoid unwanted database calls, explicit TTL/invalidation, single-flight, bounded size, toggles/metrics, failure behavior, no secrets/tokens cached, cross-tenant isolation tests, direct usage confined by architecture tests and multi-instance coherence plan/tests.
- Every requirement, story, acceptance criterion and edge case maps to a named test; tests pass.
- SOLID, repository pattern with Unit of Work, modular module contracts and mandatory unit tests are implemented and evidenced.
- New modules can register through the manifest/contract without changing core internals; module enable/upgrade and contract tests pass.
- Bulk import/export works for templates, validation, dry run, partial failure, error report, background jobs, retries, idempotency, audit, secure exports and tenant/permission isolation.
- Production readiness, UAT, migrations, backups, secrets, monitoring, alerts, runbooks and rollback are approved; qualified Bangladesh legal/compliance sign-off is recorded for legal rule packs.
- Release is tagged, pushed and verified; post-release checks pass; handover and retrospective are complete.

---

*End of execution pipeline.*
