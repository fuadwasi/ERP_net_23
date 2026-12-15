# Release Checklist - ERP Core Platform v1.0.0

**Date**: 2026-12-16
**Branch**: `release/erp-core-v1` -> `main`
**Release tag**: `v1.0.0` (created after Release Readiness gate approval on merge commit `1ea6210`)
**Approver**: Product Owner (standing instruction) for pipeline stages; external items recorded below.

## Repository and documentation
- [x] `git status` clean after final commit; `_bmad/`, `.aidlc/aidlc-rules/`, `AGENTS.md`, `.gitignore`, `.agents/rules/`, `.agents/skills/` committed; local AI state/locks ignored.
- [x] `aidlc-docs/` contains BRD, PRD, SRS, personas, epics, 54 user stories/165 criteria, QA checkpoints, architecture (19 diagrams), ERD (60 tables), engineering standards, module contract, bulk import/export, email-queue, localization, caching and Bangladesh labour-law designs, ADRs, plans, unit/construction designs and code-generation plans, build/test instructions and evidence, production readiness and runbooks, reviews/agy evidence/issue log.
- [x] Every generated BMAD document has `BMAD agent:` line; no angle-bracket template placeholders in authored artifacts.
- [x] `docs/api/openapi.yaml` committed and matches running API routes (134 paths exported from `/openapi/v1.json`, including legal-document-requirements endpoints; regenerate after any route change).
- [x] `.env.example` complete with placeholders only; no `.env`, password, key or token tracked (verified).

## Verification
- [x] `dotnet build Erp.slnx`: 0 warnings, 0 errors.
- [x] Unit tests 22 passed; architecture tests 13 passed; API/integration tests 92 passed (real SQL Server).
- [x] Coverage floors met: API suite 92.93% line / 63.52% branch (Api 96.44%, Application 92.10%, Domain 99.20%, Infrastructure 89.09%), console lines 96.42%.
- [x] Angular tests 18 passed, lint/format/build pass; Playwright 4/4 pass.
- [x] Vulnerable package scan (.NET/NuGet + npm web/e2e) clean; secret scan clean.
- [x] OpenAPI export committed.
- [ ] CI workflow executed on GitHub Actions (workflow committed; local environment cannot run GitHub Actions).
- [ ] Docker images build & `docker compose` one-command startup verified (Docker/WSL unavailable locally; Dockerfiles/compose committed).
- [ ] `make install/run/test/lint` executed (GNU make not installed locally; equivalent commands verified; Makefile committed).

## Governance and external prerequisites
- [x] Units Generation gate approved and construction/build-and-test evidence recorded.
- [x] Build and Test and Release Readiness gates approved (Product Owner standing instruction 2026-12-16) after final targeted pre-release `agy` closure PASS (`20261216-0005-prerelease-final3.md`, 0 valid findings, 83 findings all Resolved, no waivers).
- [x] Pre-release `agy` sweep re-verification clean after AGY-063..AGY-083 fixes: final targeted closure PASS (`20261216-0005-prerelease-final3.md`) with 0 valid findings; issue log closed (83 total: 9 Blocking, 32 Major, 42 Minor; 0 open; no waivers).
- [ ] Qualified Bangladesh legal/compliance sign-off for production legal rule packs recorded (external human prerequisite; seeded packs remain Draft/PendingLegalReview).
- [ ] Production secret manager/SMTP adapter bound (interfaces and queue/dispatcher behavior verified; capture adapter/in-memory secret store are reference implementations).
- [ ] Backup/restore drill and production-scale load/DR test executed in target environment.

## Release notes / rollback
- Release notes: `aidlc-docs/operations/release-notes.md`.
- Rollback: `runbooks/release-and-rollback.md`, `runbooks/backup-restore-and-dr.md`.
- Post-release smoke checks: health/readiness, localized sign-in, invitation queued + dispatcher, legal resolve with disclaimer, cache invalidation, audit verify, module manifest, import/export. Automated smoke evidence: 92 API/integration tests (including health/readiness, localization, queue dispatcher, legal, cache, audit, modules, import/export), 18 Angular unit tests and 4 Playwright E2E flows passed on fresh databases after the final code edit. Any failed criterion triggers rollback review.

BMAD agent: Winston
