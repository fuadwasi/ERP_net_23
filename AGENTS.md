<!-- bmad:context -->
<!-- Verified 2026-12-15 against 179a9bd. Managed by bmad-project-context; edits inside this block are replaced on refresh. Keep anything you want preserved outside the markers. -->

## ERP_net_23

Bangladesh-focused, bilingual (Bangla `bn-BD` + English `en`), multi-tenant SaaS ERP Core Platform. Target stack (pending SRS/ADR confirmation): ASP.NET Core (.NET LTS), EF Core, SQL Server 2022, Angular standalone, Playwright, and xUnit. Planning and requirements live in `docs/`; official AI-DLC delivery artifacts will live in `aidlc-docs/`.

## Policy

- Plan before code: never create application code, EF Core migrations, or solution skeletons until the AI-DLC Application Design and Units Generation gates are approved.
- Never edit `.aidlc/aidlc-rules/` once imported; keep `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` append-only and current at every stage and gate.
- Run one BMAD specialist per fresh chat (`Mary`, `John`, `Sally`, `Sofia`, `Winston`, `Amelia`/`bmad-build`); hand off upstream artifacts by file path.
- Never run `openspec` commands unless the Product Owner explicitly approves enabling the optional OpenSpec track.
- Never store secrets, SMTP passwords, tokens, or `.env` files in source, readable configuration tables, logs, or git history; use secret references (`SecretReference`).
- Comply with the **Bangladesh Labour Act, 2006 (as amended)** and Bangladesh Labour Rules for all HR, attendance, leave, working hours, overtime, holiday, maternity, separation, and payroll logic; store rules as configurable, effective-dated settings rather than hardcoded constants. `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 to AMD-05) is binding and overrides older plan wording.
- After every BMAD document batch, run antigravity-cli (`agy`) verification in print mode against the source requirements and amendments; save command/prompt/output evidence and `AGY-xxx` issue log under `aidlc-docs/reviews/agy/`. No gate is approved with any unresolved valid finding: valid Blocking/Major findings are fixed by the owning BMAD specialist and re-verified; valid Minor findings are fixed or explicitly accepted by the product owner with rationale; false positives require cited evidence; any unresolved valid finding needs a documented, evidence-backed product-owner waiver. Run the mandatory pre-release sweep before Build and Test / Release Readiness gates. `agy` never replaces `bmad-review`, AI-DLC gates or legal review.

## Where things are

- Core requirements & capability reference (57 KB — shard with `bmad-shard-pro` before specialist loading): `docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md`
- Binding requirement amendments (AMD-01 to AMD-05 / decisions `D-27`–`D-31`): `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md`
- End-to-end work plan (initiatives `I-1`–`I-6`, decisions `D-01`–`D-31`): `docs/ERP_Core_Platform_Work_Plan.md`
- Operational runbook, prompts & release checklist: `docs/ERP_Core_Platform_Full_Execution_Pipeline.md`
- Workspace rules and project skills: `.agents/rules/` and `.agents/skills/`

## Running and verifying

- **TODO (greenfield — solution not yet scaffolded):** confirm `git`, `dotnet`, `node` (>=20), `npm`, `docker`, `python` (>=3.10) and antigravity-cli (`agy -p "Reply with exactly: AGY_OK" --output-format text`) before Phase 0 setup.
- **TODO (after Design/Units gates):** `Makefile` (`make install`, `make run`, `make test`, `make lint`), Docker Compose `mssql`, `dotnet test`, `npm test -- --watch=false --coverage`, and `npx playwright test` will be verified here once scaffolded.
- Unit tests must stay pure (fakes only — never touch a database, network, file system, SMTP server, or real clock); repository/RLS/job/bulk-import integration tests must run against real SQL Server 2022, never EF InMemory.

## Conventions that differ from defaults

- **Emails are always queued, never sent inline:** persist every outbound email to a tenant-scoped email queue table inside the transaction; dispatch exclusively via a scheduled hosted background task running every **1 minute by default (configurable**, e.g. `Communication:EmailQueue:DispatchIntervalSeconds=60`), with safe multi-instance claiming/locks/leases, attempt history, retry/backoff/dead-letter, audited admin retry/cancel and queue monitoring. No module or request path may reference SMTP/provider libraries outside the infrastructure email adapter.
- **Tenant-scoped in-memory caching:** cache low-churn, high-read data (tenant metadata, resolved configuration, permissions/scopes, localization resources, entitlements, non-secret email metadata) through an `ICacheService` abstraction over `IMemoryCache` with tenant-scoped versioned keys, explicit TTL, invalidation on writes/publications, single-flight, metrics and toggles; never cache raw secrets/tokens or share keys across tenants; document multi-instance coherence; direct `IMemoryCache` usage is confined to the caching implementation.
- **Bilingual & Bangladesh regional rules:** support Bangla (`bn-BD`) and English (`en`) first-class across UI, validation errors (stable codes + localized messages), notifications, email templates, PDFs, reports and exports; user/request → tenant default → English fallback; module-owned versioned localization resources; no hardcoded user-visible strings; Bangla Unicode/search/fonts; store timestamps in UTC and display in `Asia/Dhaka` (BST) or user/tenant timezone; default currency `BDT`; locale never changes stored legal/financial meaning.
- **Bangladesh labour law is a configurable, versioned legal-rule domain:** Core Platform supplies jurisdiction metadata, versioned effective-dated approval/legal-review-controlled legal rule sets (Bangladesh Labour Act 2006, Labour Rules 2015 as amended, minimum wage/sector rules), statutory calendars/templates/documents/numbering hooks, documents, audit and contracts; no tenant setting may undercut a mandatory Bangladesh legal minimum; future HR/Payroll modules execute detailed rules via contracts with qualified legal review sign-off; legal content is not legal advice without that review.
- **Identity vs. employee & effective dating:** `User` (central identity with `TenantMembership`) is separate from `Employee` (HR); organizational assignments and reporting lines are effective-dated and never overwrite history.
- **Strict module & persistence boundaries:** Repository per aggregate root + Unit of Work (EF Core in Infrastructure only; no `DbContext` in API/Application/Domain; no generic `IRepository<T>` leaking `IQueryable`); future modules plug in via Module Manifest/Contract without modifying core internals.

## Known pitfalls

- Never trust a tenant ID supplied by client headers/payloads without server-side validation against the authenticated `TenantMembership` (and explicit audited support-access grant when applicable).
- Never rely on UI-hidden menus or feature flags as authorization; enforce RBAC + resource permissions + 9 data scopes + ABAC + approval limits/SoD on every API, background job, report, and export path.

<!-- /bmad:context -->
