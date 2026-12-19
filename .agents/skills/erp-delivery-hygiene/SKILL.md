---
name: erp-delivery-hygiene
description: >-
  Enforces the common-mistake prevention checklist from docs/hr-common-mistakes.md
  for ERP_net_23 delivery: complete planning and AI-DLC/BMAD artifacts, audit
  trail upkeep, small typed commits with no AI co-author, .gitignore/stray-file
  hygiene, no secrets in history, linters and tests on a clean clone, one-command
  Docker/Makefile startup, coverage reporting, safe dependencies and clean code.
  Use before every commit, push, AI-DLC gate, release, handover, or when a build,
  lint, test or clean-clone check fails.
---

# ERP Delivery Hygiene & Common-Mistake Prevention Skill

Use this skill alongside `.agents/rules/delivery-hygiene-and-common-mistakes.md`,
`architecture-and-security.md`, `bangladesh-compliance-and-i18n.md` and
`queued-email-and-caching.md`. The source review is
`docs/hr-common-mistakes.md` (local course-review input; do not commit course
material/transcripts/question papers into a public repo).

## 1. Planning & AI-DLC Trail Checklist

- Work in AI-DLC/BMAD order: AI-DLC workspace/state -> requirements (BRD, PRD,
  SRS, questions/answers, decisions) -> personas/epics/stories with
  Given/When/Then acceptance criteria -> workflow planning -> application design
  (architecture, UML, ERD, engineering standards, module contract, focused
  designs, ADRs, API, security review) -> units/ticket tree -> construction ->
  build and test -> release readiness.
- No feature/business code, EF migration or solution skeleton before the
  Application Design and Units Generation gates are approved.
- Complete every planning document: remove every `<...>` placeholder, answer
  every `[Answer]:`, include trace IDs and `BMAD agent: <Name>` on each business
  and design document. Add Excel companion workbooks whenever required by the
  delivery/course; generate them from the committed converter and verify they
  match the Markdown IDs (Markdown stays source of truth).
- Update `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` (plus module
  copies/append-only sections) from the first prompt through every stage/gate;
  record approver, date, evidence links, decisions and open items.
- Run `bmad-review` + mandatory `agy` print-mode verification after every BMAD
  document batch; save command/prompt/raw output under
  `aidlc-docs/.../reviews/agy/` and maintain the issue log. No gate with
  unresolved valid findings (fix/re-verify Blocking/Major; fix or PO-accept
  Minor with rationale; cite false positives; waivers documented). Run the
  pre-release sweep before Build and Test / Release Readiness gates.

## 2. Pre-Commit / Pre-Push Checklist

1. `git status --short` — inspect every file; stage explicit paths only (never
   blind `git add .`). No `.env`, credentials, secrets, reports, screenshots,
   course material/transcripts/question papers, `_bmad-output/`, `skills-lock.json`,
   `.agents/.skill-lock.json`, `.agents/*.log`, `.opencode/`, `memory-bank/` or
   build/coverage output.
2. Small, coherent, typed commits: `docs:`, `feat:`, `fix:`, `test:`, `chore:`,
   `refactor:`. Do not deliver a whole project in one/two huge commits.
3. Author is the human. Check `git log -1 --format=%B`; no AI tool
   `Co-Authored-By:` line. Remove it if your tool adds one.
4. Check `.gitignore` still protects secrets, build output, local AI state/locks,
   caches and test reports while keeping `.agents/rules/`, `.agents/skills/`,
   `.aidlc/aidlc-rules/` and `_bmad/` tracked.
5. Run linters/formatters before every push (`make lint`, `dotnet format`,
   `npx eslint --fix`, CSS/Docker/YAML/OpenAPI linters as configured). Never
   disable a rule or skip a failure to make the push pass.
6. Run tests and coverage before pushing (`make test` or suite commands); all
   pass, coverage printed/meeting floors. Unit tests pure/fake-only; real SQL
   Server for integration; Django/Python/Playwright/etc. follow the same
   clean-machine rule.
7. Update docs/traceability/state/audit for the change; no placeholders, no
   missing `BMAD agent:` lines, no unused/stale workbooks.

## 3. Clean-Clone & Reproducibility Check

Before an AI-DLC gate or release (and periodically during construction), verify
from a brand-new clone/temp directory using only repository instructions:

```powershell
git clone <repo-url> "$env:TEMP\erp-clean-check"
Set-Location "$env:TEMP\erp-clean-check"
# Follow README one-command setup / Makefile
make install
make build
make test
make lint
docker compose up -d
# Then verify health/readiness or smoke URL, and clean up the temp clone
```

Expected on a fresh machine (no cached packages/browsers, no hand-made `.env`):
- `make install` installs .NET packages, web packages, e2e packages **and**
  Playwright browsers; no manual hidden steps.
- `make test` works without hand-starting the database/creating an undocumented
  `.env`; prints coverage; unit/architecture/API/Angular/Playwright pass.
- `make lint` reports zero errors for .NET, Angular/TS, CSS/HTML, Docker/YAML/
  OpenAPI as configured.
- `docker compose up` starts the stack with health checks/readiness from a clean
  clone; the app opens and can be called.
- .NET uses `global.json` SDK pin/public NuGet sources; Angular installs the test
  browser in `make install`; Playwright has `webServer` or documented app start;
  DB/health dependencies wait for readiness.

If any step fails on a fresh clone, fix the repo (Makefile/README/compose/
`.env.example`/CI/config) and rerun; do not hand-wave it as "works on my
machine." Record the clean-clone evidence in the gate/report (without committing
temporary folders or secrets).

## 4. Code & Dependency Quality Guardrails

- Before release/dependency changes: run
  `dotnet list Erp.slnx package --vulnerable --include-transitive` and
  `npm audit --audit-level=high`; update vulnerable packages and record results.
- Avoid risky code patterns; keep functions/methods short and focused; extract
  repeated copy-paste logic into shared helpers; keep tests short and
  single-purpose.
- No secrets in source, logs, reports, configuration files or git history. If a
  secret was ever committed, rotate it and have the owner/trainer clean history;
  deleting it later is insufficient.
- Keep architecture diagrams and ERD in
  `aidlc-docs/inception/application-design/` (or module equivalent), include
  Dockerfile(s), `docker-compose.yml`, `.env.example`, `docs/api/openapi.yaml`,
  migrations/seed data, README instructions and `SUBMISSION.md` where required.
- Keep all project-specific rules active: SOLID, repository per aggregate + Unit
  of Work, module manifest/contract, server-side authorization/RLS, queued-only
  email, tenant-scoped cache, Bangla/English localization, Bangladesh legal-rule
  versioning, audit, coverage and AI-DLC/`agy` evidence.

## 5. Gate / Release Hand-in Checklist

- [ ] Every required planning/design/build/test/AI-DLC document exists and is
      complete (no `<...>`, all `[Answer]:` filled, `BMAD agent:` lines,
      Given/When/Then, Excel companions if required).
- [ ] `aidlc-docs` state/audit current; `bmad-review` + `agy` evidence and issue
      log closed/waived; all gates approved by Product Owner with evidence.
- [ ] Small typed commits, no AI co-author, clean `git status` and `.gitignore`;
      no secrets anywhere in history; no course material/tool files tracked.
- [ ] Linters zero errors; tests/coverage/clean-clone checks pass; one-command
      Docker/Makefile startup works.
- [ ] Architecture + ERD in right folder; Dockerfiles/compose/.env.example/
      OpenAPI/README/SUBMISSION/migrations+seed current.
- [ ] Dependencies vulnerability scan clean/accepted; no risky code/copy-paste/
      long-method hotspots unreviewed.
- [ ] Release/merge only after all gates and the mandatory pre-release `agy`
      sweep; report exact commands/evidence to the reviewer.
