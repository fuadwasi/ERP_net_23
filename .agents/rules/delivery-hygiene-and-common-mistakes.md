---
trigger: always_on
description: >-
  Prevents the common course/delivery mistakes reviewed in
  docs/hr-common-mistakes.md: unfinished planning/AI-DLC docs, thin audit
  trails, oversized or untyped commits, AI co-author lines, stray/course/tool
  files, broken .gitignore, skipped linters, laptop-only tests, broken
  one-command startup, secrets in history, missing hand-in files, unsafe
  dependencies, risky code, duplication and overly long methods/tests.
---

# Delivery Hygiene & Common-Mistake Prevention Rules

Source: `docs/hr-common-mistakes.md` (local course-review input; do not commit
that source transcript/question paper/course material to a public repository).
These rules apply to every phase, branch, story, document, commit, push, gate
and release in `ERP_net_23`.

## 1. Complete Planning & AI-DLC Trail (Never Thin or Stale)

- Follow the order before writing feature code: AI-DLC workspace -> requirements
  (BRD/PRD/SRS) -> personas/epics/stories/QA -> workflow planning -> architecture
  and design -> units/ticket tree -> construction -> build/test -> release.
- Every planning/business/design document must be completed: no `<...>` template
  placeholders, every `[Answer]:` line answered, and each business/design
  document ends with its `BMAD agent: <Name>` line.
- Every user story includes Given/When/Then acceptance criteria with a named test
  (`Method_WhenCondition_ExpectOutcome`) and traceability to requirement IDs.
- Keep `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md` current from the
  first prompt of every initiative/module; append-only entries for every stage,
  approval gate, verification round and decision. Module work also records state
  in `aidlc-docs/modules/<module>/` and appends to the root state/audit at gates.
- After every BMAD document batch run `bmad-review` and print-mode `agy`
  verification per AMD-05; save command/prompt/output evidence and the
  `AGY-xxx`/`AGY-<MODULE>-xxx` issue log; no gate with unresolved valid findings
  (fix Blocking/Major and re-verify; fix or PO-accept Minor with rationale;
  document any waiver). Run the pre-release sweep before Build and Test / Release
  Readiness gates.
- If a course/delivery requires Excel companions, keep the converter in the repo
  and regenerate every workbook from the Markdown source; never leave stale
  copies. Markdown remains the source of truth.

## 2. Commits, History & Git Hygiene

- Commit after each small coherent step; do not deliver tens of thousands of
  lines in one or two commits. Use typed prefixes: `feat:`, `fix:`, `docs:`,
  `test:`, `chore:`, `refactor:`.
- The human/user is the author. Do **not** add an AI tool as co-author
  (`Co-Authored-By: <AI tool>` or similar). Before pushing, inspect the commit
  message (`git log -1 --format=%B`) and remove any AI co-author line.
- Never commit secrets, real credentials, `.env`, tokens, private keys, SMTP
  passwords or connection strings. Only `.env.example` with fake/placeholder
  values is tracked. If a secret ever enters history, rotate it and get the
  repository owner/trainer to clean history; deleting the file in a later commit
  is not enough.
- Keep `.gitignore` intact/effective: ignore `.env*` except `.env.example`,
  `bin/`, `obj/`, `node_modules/`, `dist/`, coverage/test artifacts, build
  output, local AI state/locks/caches, `_bmad-output/`, `skills-lock.json`,
  `.agents/.skill-lock.json`, `.agents/*.log`, `.opencode/`, `.aidlc/*` except
  `.aidlc/aidlc-rules/`, and gitignored test reports/credentials. Keep
  `.agents/rules/` and `.agents/skills/` tracked.
- Do not commit course material (session recordings/transcripts, question
  papers, review hand-outs), personal agent memory files (`memory-bank/`), tool
  locks/caches or temporary screenshots/test downloads. Read `git status --short`
  before every commit and stage explicit paths, not blind `git add .`.
- Keep architecture drawings and the ERD under
  `aidlc-docs/inception/application-design/` (module equivalents under
  `aidlc-docs/modules/<module>/.../application-design/`), not only buried inside
  an SRS.
- Keep hand-in files present and filled: `SUBMISSION.md` where required,
  `README.md` with real setup/usage/test instructions, `docs/api/openapi.yaml`,
  `.env.example`, `Dockerfile` per component and `docker-compose.yml`, Makefile
  and migrations/seed data.

## 3. Reproducible Builds, Tests & One-Command Startup

- Everything must work on a brand-new machine/clone using only repo
  instructions and public package sources:
  - Pin the .NET SDK in `global.json` where required and use only public NuGet
    feeds (no laptop-only package sources/cached credentials).
  - `make install` (or the documented one-command install) must install backend,
    web, e2e dependencies **and** the Playwright browser (`npx playwright install
    chromium` or equivalent), with no manual steps.
  - Tests must not require a hand-started database/`.env` that a fresh machine
    does not have. Use `.env.example`/defaults and make the Makefile/CI start or
    connect to the documented SQL Server container/instance. If an environment
    file is required, provide a documented copy/setup step and committed example.
  - `make test` runs unit, architecture, API/integration (real SQL Server) and
    UI tests and prints coverage (API/domain >=80% line, console >=65% unless a
    stricter/approved floor applies).
  - `make lint` (and CI lint) must report zero errors; run linters locally or
    auto-fix (`dotnet format`, `npx eslint --fix`, etc.) before every push. Never
    disable a linter rule, skip a failing test, or lower a coverage floor to make
    a check pass.
  - `docker compose up` (and the documented one-command app start) must start the
    full stack from a clean clone, with database health checks/readiness and no
    manual steps.
- TypeScript/JavaScript, CSS/HTML, Python, Dockerfile, YAML and OpenAPI files must
  pass their configured linters/formatters; clean-clone verification must be run
  before release/merge and fixed in the repository (Makefile/README/compose),
  not worked around manually on one laptop.
- Unit tests stay pure (fakes only; no DB/network/file system/SMTP/real clock);
  integration/repository/RLS/job/bulk tests use real SQL Server 2022, never EF
  InMemory. Keep tests short, named and one case per test.

## 4. Code Quality, Dependencies & Review

- Check for known vulnerabilities before release and on dependency changes:
  `dotnet list Erp.slnx package --vulnerable --include-transitive` and
  `npm audit --audit-level=high`; update flagged libraries. No insecure or
  unmaintained libraries.
- Avoid risky code patterns and copy-paste duplication. Extract repeated logic
  into one shared function/helper. Keep methods/functions short and focused; keep
  tests small and single-purpose. Remove dead code/leftover TODO scaffolding.
- Every new/changed behavior has tests (unit + appropriate integration/API/UI);
  every story acceptance criterion maps to a passing test. Run `bmad-code-review`
  and fix blocking findings before proceeding.
- Maintain strict module/layer boundaries, repository per aggregate + Unit of
  Work, tenant isolation/RLS, server-side authorization, queued-only email,
  tenant-scoped caching, bilingual resources and other project rules in this
  directory.

## 5. Mandatory Checks Before Commit, Push, Gate or Release

Run and record evidence (report/PR/audit as appropriate):

1. `git status --short` — only intended files staged; no secrets, `.env`, reports,
   credentials, course material, tool locks/caches or unrelated edits.
2. `git diff --cached --check` and review the staged diff; split large changes
   into typed, coherent commits; inspect `git log -1 --format=%B` for no AI
   co-author.
3. `make lint` / documented lint+format commands pass with zero errors; no
   disabled rules.
4. `make test` or documented suites pass with coverage (API + Angular + E2E);
   unit tests remain pure; integration tests use real SQL Server.
5. Clean-clone smoke when preparing a gate/release: clone into a temp directory,
   follow README/`make install`, `make test`, `make lint`, `docker compose up`
   with no manual undocumented steps; clean up the temp copy afterwards without
   committing it.
6. Documentation checks: every required AI-DLC/BMAD document exists and is
   complete; no `<...>` placeholders; all `[Answer]:` filled; `BMAD agent:` lines
   present; Given/When/Then criteria traced to named tests; `aidlc-state.md` and
   `audit.md` updated; `agy` evidence and issue log closed/waived; architecture
   drawings/ERD in the required design folder; OpenAPI/README/.env.example/
   migrations/seed/Docker/Makefile up to date.
7. Security scan: no secrets in tracked files or new commits/history; no real
   credentials in reports/logs; dependency vulnerability checks clean/accepted.
8. Release only from a clean branch with all AI-DLC gates approved and no
   unresolved valid `agy` findings; never force-push or rewrite shared history.

## 6. When Something Cannot Pass on a Clean Machine

Do not claim completion or tell the reviewer to "run it manually." Fix the
repository: add the missing step to Makefile/README/CI/compose/example env,
remove private dependencies, pin public package sources, install the browser in
the install target, add DB health checks, and re-run the clean-clone check. If a
blocked check needs owner-only action (credentials, repo visibility, history
rewrite/secret rotation), stop and document the exact blocker and evidence.
