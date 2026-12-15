# ERP Core Platform - Requirement Amendments

> **Status:** Approved product-owner direction, 2026-12-15
> **Repository:** `ERP_net_23`
> **Extends:** `docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md`
> **Used by:** `docs/ERP_Core_Platform_Work_Plan.md` and `docs/ERP_Core_Platform_Full_Execution_Pipeline.md`

These amendments are binding additions to the primary knowledge document. Where this document adds specificity or differs from an assumption in the plan, this document wins. Where the knowledge document is silent, the requirement below is mandatory. Every downstream BMAD artifact (BRD, PRD, SRS, epics, stories, QA checkpoints, architecture, UML, ERD, ADRs, API design, security review and production readiness) must reflect them and trace them by ID.

| Amendment | Subject | Locked decision |
|---|---|---|
| AMD-01 | Bangladesh jurisdiction and labour-law compliance | D-27 |
| AMD-02 | Multilanguage and localization | D-28 |
| AMD-03 | Database-queued email with a configurable scheduled dispatcher | D-29 |
| AMD-04 | In-memory caching to avoid avoidable database calls | D-30 |
| AMD-05 | Independent document verification with antigravity-cli (`agy`) | D-31 |

---

## AMD-01 - Bangladesh jurisdiction and labour-law compliance

### Why

The product is focused on use inside Bangladesh. Any workforce, HR, payroll, attendance, leave, contract, termination or statutory-reporting capability built on this Core Platform must follow the labour laws of Bangladesh. The Core Platform is the shared foundation, so it must provide the jurisdiction, effective-dating, legal-rule, calendar, document, numbering, localization, security and audit mechanisms those modules rely on instead of hardcoding rules or deferring them to a later rewrite.

### Mandatory requirements

1. **Bangladesh is the default jurisdiction.** A new tenant defaults to country `BD`, currency `BDT`, timezone `Asia/Dhaka` (Bangladesh Standard Time), and baseline languages `bn-BD` and `en`. A tenant may configure branches with different operational calendars, but the legal jurisdiction must be explicit and recorded in versioned configuration.
2. **Bangladesh labour law is a first-class, configurable legal rule domain.** Future HR/Payroll/workforce modules and any platform feature that affects employees or workers must implement the applicable Bangladesh labour requirements through versioned, effective-dated legal rule sets and policy packs, not through hardcoded constants or undocumented assumptions.
3. **Minimum legal baseline for legal review and design.** The requirements and design must account for the Bangladesh Labour Act, 2006 (Act No. XLII of 2006) as amended, the Bangladesh Labour Rules, 2015 as amended, applicable minimum-wage determinations and sector-specific rules (for example the Bangladesh EPZ Labour Act, 2019 where it applies), together with other Bangladesh statutory obligations identified by qualified legal counsel. Scope cover must include at least: working hours and overtime, weekly and festival holidays, leave and maternity benefits, wages and payment timing, minimum wage and deductions, employment records/registers/notices/forms, termination and separation, child-labour prohibitions, occupational safety and welfare, workers' compensation, and industrial-relations/trade-union obligations relevant to an employer's HR system. This list frames the rule-pack coverage; it is not legal advice and does not replace qualified Bangladesh legal review.
4. **Legal policy packs are versioned and effective-dated.** A legal rule set records jurisdiction, legal source/title, effective from/to dates, version, approval/legal-review reference, status (draft/approved/retired), rule parameters, and localized labels/templates. Changes are approved, audited and never overwrite historical calculations or records. Historical transactions and reports resolve the rule version that applied on their effective date.
5. **Configurable with platform minimums.** Tenants may configure stricter or permitted company policies where the law allows, but a tenant setting must never undercut a mandatory Bangladesh legal minimum enforced by the legal rule set. Validation returns a clear error naming the violated legal rule and version.
6. **Statutory calendars, numbering and documents.** Support versioned holiday calendars (including Bangladesh statutory/festival holidays and weekly rest days), statutory document/register templates in Bangla and English, statutory number sequences with the gap policy of the underlying law, secure document retention/legal hold, and auditable generation of statutory forms and registers.
7. **Bangladesh legal documents in Bangla and English.** All statutory templates, notices, payslips, registers, letters and employee-facing legal communications must render correctly in Bangla and English with Unicode, fonts and date/number/currency formatting appropriate to the tenant and recipient, while keeping stored legal values stable.
8. **Contract boundary.** The Core Platform owns jurisdiction configuration, versioned legal-rule metadata and approval workflow, effective-dated calendars, templates/localization, document storage, numbering, audit and configurable policy evaluation contracts. A future HR/Payroll module consumes these contracts and owns detailed rule execution and statutory outputs. The platform must not ship HR/payroll logic inside core entities, but its data model, module contract and configuration must let a Bangladesh labour-law module plug in without editing core internals.
9. **Compliance verification.** Legal rule packs must be reviewed and signed off by a qualified Bangladesh legal/compliance reviewer before production release. Automated tests must cover effective dating of legal rules, minimum-rule enforcement, statutory calendar resolution, statutory numbering gap policy, localized statutory template rendering and audit of legal-rule changes. UAT must include a Bangladesh labour-law scenario.
10. **Data residency preference.** Keep the Bangladesh hosting/data-residency preference and legal/regulatory data-location confirmation in the design and production-readiness gates.

### Required traceability IDs

- Use `FR-LGL-xx` for labour-law/jurisdiction functional requirements and `NFR-LGL-xx` where needed.
- Add a BRD business requirement, PRD feature(s), epics, user stories and QA checkpoints for Bangladesh legal rule packs and statutory compliance.
- ERD must include versioned legal rule set / effective-dated policy metadata, statutory calendars/holidays, and their audit/approval links (final table names are Winston's decision in `erd.md`).

---

## AMD-02 - Multilanguage and localization support

### Mandatory requirements

1. **Baseline languages:** full support for Bangla (`bn-BD`) and English (`en`), with Bangla and English both treated as first-class product languages. Additional languages must be addable through module/localization resources without schema or code rewrites.
2. **Scope:** localize all user-visible text: UI labels, navigation, validation and error messages, API error display messages (stable error codes remain language-neutral), notifications, email templates, subject/body/date/number formatting, PDFs, exports, reports, administrative screens, help text and system-generated documents. User-entered business data is not auto-translated.
3. **Language resolution:** resolve effective language from user preferred language, overridden by explicit request/UI locale, then tenant default language, then platform fallback English. The user's language preference must never change stored dates, currency, legal values, or accounting rules.
4. **Tenant and user settings:** tenant administrators configure default language and supported locale settings; each user selects their display language. Email queue entries snapshot the recipient's resolved locale at enqueue time; the dispatcher renders/sends the localized template and content that matches that locale.
5. **Locale-aware formatting:** timezone-aware storage in UTC with `Asia/Dhaka` display by default; BDT currency and configurable number/date/time formats; optional Bangla numeral display; Unicode normalization and Bangla-aware collation/search for Bangla input (including search, reports, exports and documents).
6. **Templates:** templates are keyed by `TemplateKey + Locale + Version`, versioned and auditable; missing translations follow the fallback chain; placeholders and pluralization are validated; templates never concatenate untranslated fragments.
7. **Resource management and module contract:** localization resources are owned per module, registered through the module manifest, versioned and discoverable. Translation import/export is governed; missing keys for required locales fail build/tests. No hardcoded user-visible strings in application code.
8. **Bangla rendering:** PDF and document generation must embed/use Bangla-capable fonts, handle conjunct forms and Unicode correctly, and produce readable Bangla and English statutory/operational documents. Exports (CSV/XLSX) must round-trip Bangla UTF-8 text without corruption.
9. **Caching:** localization resource dictionaries and templates are cached by locale, tenant/module and resource version with explicit invalidation on translation/template publication (see AMD-04).
10. **Verification:** automated tests for Bangla and English resources, fallback behavior, placeholder/plural validation, missing-key detection, number/date/currency formatting, Bangla search, template rendering in both languages and exported/PDF text integrity. Playwright UI checks cover key flows in both languages, including right-to-left-safe layout principles where relevant. QA includes localization regression checkpoints for every locale-critical acceptance criterion.

### Required traceability IDs

- Use `FR-LOC-xx` and `NFR-LOC-xx` for localization requirements.
- Add BRD/PRD/SRS/epic/story/QA coverage for multilingual UI, notifications, exports and documents.

---

## AMD-03 - Database-queued email delivery with a configurable scheduled dispatcher

### Mandatory rule

**No request path or module may send email directly to an SMTP/provider endpoint.** Every email (invitations, account recovery, MFA, notifications, approval/workflow emails, statutory/HR communications, bulk notifications, test messages and module-originated messages) is first persisted to a database queue table with full tenant context. A scheduled background task/dispatcher reads the queue table and sends queued messages to recipients through the provider adapter. The dispatcher runs every **1 minute by default**, and the interval is **configurable**.

### Mandatory requirements

1. **Shared service only.** Modules and application use cases call the shared communication interface (`ICommunicationService` / email queue contract) that enqueues to the queue table. They must not reference `SmtpClient`, MailKit, provider SDKs, or create their own SMTP clients. An architecture test enforces that only the infrastructure email dispatcher/provider adapter can use email-sending libraries.
2. **Queue table is the source of truth.** The queue is a dedicated table (proposed `EmailQueueMessages`, final name confirmed in the ERD) with at least: `Id`, `TenantId`, recipient address/display name, optional cc/bcc, resolved sender/reply-to, subject, rendered HTML/body or template snapshot, template key/locale/version, template data (sensitive data protected), provider configuration reference, `Status` (e.g. `Queued`, `Processing`, `Sent`, `Failed`, `DeadLettered`, `Cancelled`, `Suppressed`), priority, `ScheduledForUtc`, `AvailableAtUtc`, attempt count, max attempts, next-attempt time, lock owner/lease expiry, last error code/message, provider message ID, idempotency key, correlation ID, created-by/created/updated/sent timestamps and concurrency row version.
3. **Delivery history.** Persist per-attempt delivery results (for example `EmailDeliveryAttempts`) with attempt number, times, outcome, provider response code/message and duration, and keep delivery/suppression/bounce state for retry and audit. Delivery result updates must be auditable and must not allow cross-tenant access.
4. **Scheduled dispatcher, default 60 seconds, configurable.** Implement a hosted scheduled task (e.g. `BackgroundService` using a `PeriodicTimer` or an approved scheduler) whose dispatch interval is read from configuration, default **60 seconds**. Provide configuration keys with validation, e.g. `Communication:EmailQueue:Enabled`, `Communication:EmailQueue:DispatchIntervalSeconds` (default `60`), `Communication:EmailQueue:BatchSize`, `Communication:EmailQueue:MaxConcurrency`, `Communication:EmailQueue:MaxAttempts`, `Communication:EmailQueue:RetryBaseDelaySeconds`, `Communication:EmailQueue:LockLeaseSeconds`, `Communication:EmailQueue:RetentionDays`. The default must remain 1 minute when unconfigured; changing the configuration key changes the interval without code changes. Document how the setting is applied at startup/runtime.
5. **Safe concurrent dispatch.** Multiple app instances must not send the same queued message twice. Claim messages transactionally with row-level locks/leases (for example `UPDLOCK`/`READPAST` or `sp_getapplock` plus a durable lease and status transition), isolate tenants, respect per-tenant provider configuration/sending limits, and enforce idempotency keys. Never mix tenants within one provider credential context.
6. **Enqueue is fast and durable.** Enqueue and commit within the originating transaction/outbox where consistency matters, validate addresses/template/sender, resolve/record tenant and locale context, and return a queued status. No SMTP connection is opened during enqueue or in an HTTP request. The admin "send test email" action also enqueues and shows the queue status.
7. **Retries, failure and suppression.** Transient failures retry with exponential backoff up to configured max attempts, with jitter; permanent failures and exhausted retries move to dead-letter/failed state and raise alerts; support cancellation, manual retry/re-queue by authorized administrators (audited), bounce/suppression handling, and retention/cleanup of old queue rows per policy. Respect provider-specific error classification.
8. **Scheduled/priority delivery.** Support `ScheduledForUtc`, priority and optional per-tenant sending limits so operational and bulk notifications do not starve transactional invitations/recovery.
9. **Security and privacy.** SMTP/provider credentials remain secret references retrieved only by the dispatcher's provider adapter; queue content is protected at rest and minimized where possible; logs and error messages redact credentials and sensitive content; queue APIs enforce tenant/permission checks; retries and dead-letter views are audited.
10. **Observability and admin UX.** Expose queue depth, oldest pending age, processing count, sent/failed/dead-letter counts, dispatch duration, last run time and dispatcher heartbeat; alert on dispatcher stall, dead-letter growth and backlog; provide a tenant/platform admin view of queued/failed messages with permission scoping, safe content preview, retry/cancel actions and delivery history. Health/readiness reflects queue worker state.
11. **Development and testing.** Development/test can use a mail sink or captured transport; unit tests use fakes and never touch SMTP. Integration tests must use a real SQL Server queue table, a deterministic test dispatcher/interval override and a capture transport to prove: emails are persisted not sent on enqueue; dispatcher sends only due messages; default interval is 60 seconds and configuration overrides it; retries/backoff/dead-letter; concurrent dispatchers do not duplicate; cross-tenant isolation of queue/credentials; no architecture reference to SMTP outside Infrastructure; cancellation and manual retry; scheduled-for behavior; queue cleanup/retention.
12. **Docs and configuration.** Update `.env.example`, SRS NFRs, API design, ERD, security review, runbooks and production readiness with queue configuration, operational procedures and failure handling.

### Required traceability IDs

- Use `FR-COM-xx` for communication requirements including queued email, `NFR-COM-xx` where applicable.
- Add BRD/PRD/SRS/epic/story/QA/ERD/architecture/sequence diagram coverage for API behavior, queue table, scheduled dispatcher and admin queue operations. Replace any earlier "worker sends directly" wording with: request -> persist queue row -> scheduled dispatcher (60s default, configurable) -> provider adapter -> update attempt/delivery result.

---

## AMD-04 - In-memory caching to avoid unnecessary database calls

### Mandatory requirements

1. **Goal.** Add an in-memory cache-aside layer for read-heavy, low-churn, tenant-scoped platform reference data so repeated requests do not issue unnecessary database queries. Caching must be safe, measurable, configurable and never compromise tenant isolation, security, legal correctness or freshness-critical behavior.
2. **Abstraction and implementation.** Application/domain code depends on a cache abstraction (e.g. `ICacheService` plus a cache-key factory/policy in Application/Infrastructure boundaries); infrastructure implements it with ASP.NET Core `IMemoryCache` by default. Direct `IMemoryCache` usage is confined to the infrastructure caching implementation (enforced by architecture tests). Design the abstraction so an optional distributed cache can be added later without changing callers.
3. **Tenant-safe keys.** Every tenant-scoped cache key must include the tenant identity and resource namespace/version (for example `tenant:{tenantId}:config:{scope}:{key}:v{version}`), and platform-global keys must be clearly namespaced and never contain tenant-private data. Cache entries for one tenant must never be readable by another tenant. Domain/legal values cached must preserve the same scoping as the database query (no filtered-read cache leaks).
4. **Cache candidates (priority).** Start with high-volume reference lookups: localization resource strings and templates (locale + version), platform/module manifests and navigation metadata, configuration definitions and resolved tenant/branch/module values (keyed by version/scope), feature entitlements/plan metadata, permission catalog/role definitions (invalidated on role/permission changes and user security-stamp changes), email templates/provider metadata (non-secret), currency/timezone/format lookups, organization unit/tree lookups keyed by version, and static lookup lists. Do not cache credentials, secrets, one-time tokens, active sessions beyond safe validation, or transactional mutable state where staleness causes incorrect business decisions. Cache authorization decisions only with explicit versioning/invalidation and short TTL.
5. **Expiration and invalidation.** Every entry has an explicit TTL and size/policy. Invalidate on write/update/delete/config publication/role-permission change/tenant lifecycle change/template or translation publication via a reusable invalidation service. Support version-stamp keys so a tenant-scoped invalidation is effective without flushing other tenants. Document that `IMemoryCache` is process-local: in a multi-instance deployment, design cross-node coherence (event-driven invalidation via the shared outbox/event bus or version checks against cheap version tokens; optionally a distributed cache adapter) or keep TTLs/version checks short enough for the approved staleness bound.
6. **Resilience.** Prevent cache stampedes with per-key locking/single-flight, avoid caching transient failures as valid data, bound cache size and handle eviction, allow per-feature disable during incident, and never let a cache miss turn into an unhandled error or a database call without timeout/retry policy.
7. **Configuration and observability.** Provide validated configuration with canonical key names: `Platform:Cache:Enabled` (default true in production), `Platform:Cache:DefaultTtlSeconds`, `Platform:Cache:MaxEntries`, and per-feature toggles/TTLs using `Platform:Cache:Features:{Feature}:Enabled` and `Platform:Cache:Features:{Feature}:TtlSeconds` (feature names such as `Localization`, `Configuration`, `Modules`, `Entitlements`, `Permissions`, `EmailTemplates`, `Organization`). Also define locale/jurisdiction defaults using canonical keys: `Platform:Jurisdiction:DefaultCountry=BD`, `Platform:Jurisdiction:DefaultCurrency=BDT`, `Platform:Jurisdiction:DefaultTimeZone=Asia/Dhaka`, `Platform:Localization:DefaultLanguage=bn-BD`, `Platform:Localization:FallbackLanguage=en` and `Platform:Localization:SupportedLanguages=bn-BD,en`. Emit hit/miss/eviction/invalidation counters and durations via metrics/logs; add health/ops documentation. Logs must not include cached secrets or sensitive payloads.
8. **Testing.** Unit tests cover cache-hit avoids repository call, cache-miss populates, TTL expiry, invalidation on write, disabled mode, failure fallback, and tenant-separated keys. Integration tests against real SQL Server verify a repeated query does not hit the database after first load where instrumented, invalidation updates behavior, tenant A cannot receive tenant B's cached data, and concurrent fill is single-flight. Include a benchmark/performance note showing the reduction in unwanted database calls for chosen candidates.
9. **Docs.** Add a caching design section to architecture/NFR design, ADR (D-30), configuration keys in `.env.example`, security consideration (no secrets, tenant isolation), and runbook/ops notes.

### Required traceability IDs

- Use `FR-CCH-xx`/`NFR-CCH-xx` for caching requirements where useful, and link to performance NFRs.
- Add architecture/ADR, ERD where version columns are needed, tests and QA checkpoints for cache isolation/invalidation and avoidance of redundant database calls.

---

## AMD-05 - Independent document verification with antigravity-cli (`agy`)

### Mandatory rule

After BMAD documents are generated, they must be verified with antigravity-cli (`agy`) before their AI-DLC gate is approved, and every valid issue found must be resolved by the owning BMAD specialist and re-verified. `agy` is an independent verifier; it does not replace `bmad-review`, AI-DLC gates, legal review or human approval, and it must not author the official artifacts.

### Procedure

1. **Tool check (Phase 0).** Confirm `agy` is installed and can run non-interactively (`Get-Command agy`; local install typically `$env:LOCALAPPDATA\agy\bin\agy.exe`, on `PATH` as `agy`). Record the tool version/availability in `aidlc-docs/` or the tool report. If unavailable, mark the verification gate blocked and report — do not silently skip.
2. **When to verify.** Run `agy` after each BMAD document batch is generated and before its gate:
   - Requirements batch: `brd.md`, `prd.md`, `srs.md`, `requirement-verification-questions.md`, `decisions.md`.
   - Stories batch: `personas.md`, `epics.md`, `user-stories.md`, `qa-checkpoints.md`, story plan and trace matrix.
   - Workflow Planning batch: `execution-plan.md` (before the Workflow Planning gate).
   - Design batch: `architecture.md`, `erd.md`, `engineering-standards.md`, `module-contract.md`, `bulk-import-export-design.md`, new `communication-email-queue-design.md`, `localization-design.md`, `caching-design.md`, `bangladesh-labor-law-design.md`, ADRs, `api-design.md`, `security-review.md`.
   - Units batch: `unit-plan.md`, ticket tree and trace closure.
   - Mandatory pre-release sweep: production readiness, runbooks, build/test evidence, release checklist and complete inception document set (required before Build and Test / Release Readiness gates; an earlier batch re-run satisfies it only if all documents are unchanged, otherwise rerun the sweep).
3. **How to run (non-interactive, read-only intent).** From the repository root run print mode with a clear verification prompt, redirect the answer to an evidence file and do not allow document mutation. Example:

```powershell
$prompt = @'
You are an independent document verifier for the ERP Core Platform (ERP_net_23).
Verify the generated BMAD documents listed below against the source requirements and against each other. Do not modify any files; only report findings. Read the files from disk in the repository.

Sources of truth:
- docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md
- docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md
- docs/ERP_Core_Platform_Work_Plan.md
- docs/ERP_Core_Platform_Full_Execution_Pipeline.md
- The AI-DLC rules at .aidlc/aidlc-rules/ if present.

Check at minimum:
1. Completeness: required sections, IDs, owners, verification methods, opening/closing BMAD agent line, no unexplained angle-bracket template placeholders.
2. Traceability: BRD -> PRD -> SRS -> epics -> stories -> acceptance criteria -> QA checkpoints; every requirement has an ID and verification.
3. Cross-document contradictions, unsupported assumptions and missing open decisions.
4. Mandatory amendments: Bangladesh jurisdiction and Bangladesh labour-law compliance (versioned effective-dated legal rule sets, legal review, statutory calendars/documents in Bangla and English); Bangla and English multilingual support, localization resources/templates/exports; all email queued in a database table and sent by a scheduled dispatcher every 1 minute by default and configurable, with no direct SMTP from request paths; in-memory caching with tenant-safe keys, TTL/invalidation, no secrets and avoidable database-call reduction; SOLID, repository per aggregate + Unit of Work, module contract, bulk import/export, mandatory unit tests; AMD-05 process checks (working `agy` verification command/prompt/output evidence and `AGY-xxx` issue log per batch, owning-specialist fixes, re-verification and standardized gate rule).
5. Architecture/ERD quality: Mermaid syntax, text fallbacks, table/constraint/index/RLS coverage, repository boundaries, queue and legal-rule tables, cache/versioning needs.
6. Security/privacy risks and missing test/acceptance checkpoints.
Return a findings table with Finding ID (AGY-xxx), severity (Blocking/Major/Minor), file and section/line, issue, evidence, recommended fix; then a verdict PASS or FAIL and the list of checks not possible. Do not invent content that is not in the file.

Documents to verify:
- <list of document paths>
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

Save the actual dated output filename with the prompt and command preceding the raw output. Keep the prompt plus the raw output in `aidlc-docs/reviews/agy/`. If the local CLI requires different flags on the day, check `agy --help` and record the command used. Do not paste secrets or credentials into prompts. Large batches may be split per document set.

4. **Issue log and resolution loop.** Create/update `aidlc-docs/reviews/agy/issue-log.md` with columns: Finding ID, source verification file, severity, document/section, issue summary, disposition (valid/false positive/out of scope with reason), owner BMAD specialist, fix commit/reference, re-verified date, status. For every valid Blocking or Major finding: reopen the owning BMAD specialist in a fresh chat with the specific source files and finding, fix the document (or upstream source if the document is right), record the change, rerun `agy` on the corrected document or targeted check, and update the issue log to `Resolved`. Valid Minor findings must be fixed or explicitly accepted by the product owner with rationale in the issue log. False positives require cited evidence.
5. **Gate rule.** Standardized across all documents: no gate may be approved with any unresolved valid finding. Valid Blocking/Major findings must be fixed and re-verified; valid Minor findings must be fixed or explicitly accepted by the product owner with rationale in the issue log; false positives require cited evidence; any unresolved valid finding requires a documented, evidence-backed product-owner waiver in the AI-DLC audit/decision log. The verification record, issue log and re-verification evidence are linked in `aidlc-docs/audit.md` and `aidlc-docs/aidlc-state.md` for the stage. `agy` findings never bypass AI-DLC question answering or BMAD review; they add an independent check.
6. **Roles.** The BMAD author of the affected artifact owns fixes. The delivery lead/architect triages findings and maintains the log. `agy` is the verifier, not the author; do not let it silently rewrite official artifacts. Keep official document authorship with the named BMAD agent line.

### Required traceability IDs and evidence

- Use `AGY-xxx` for verification findings and `aidlc-docs/reviews/agy/` for evidence.
- Add `aidlc-docs/reviews/agy/` to the document/code tree in the pipeline and reference it in the release checklist.
- Add "all required `agy` verifications completed, issue log closed and re-verification evidence attached" to the definition of done and release readiness gate.
