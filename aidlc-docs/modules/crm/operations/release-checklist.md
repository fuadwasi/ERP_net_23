# CRM Quotations & Deal Management (`crm.quotations`) - Release Checklist

**Date:** 2026-12-19  
**Branch:** `feature/crm-quotations-module` -> `main`  
**Release tag:** `crm-v1.0.0`  
**Approver:** Product Owner (standing directive to execute the full CRM pipeline)

## Repository and Documentation

- [x] Planning/design artifacts complete: BRD/PRD/SRS/questions/decisions, personas, epics, 31 stories with Given/When/Then, QA checkpoints, workflow plan, architecture/ERD/module contract/API/security/focused designs, ADRs, unit plan/ticket tree, construction U-CRM-01..07 docs and build/test evidence.
- [x] BMAD agent lines present on business/design/operations docs; no unresolved template placeholders in CRM deliverables.
- [x] CRM operations package: production-readiness, migration-plan, release-notes, release-checklist, runbooks, test-server-deployment-evidence.
- [x] `docs/api/openapi.yaml` valid YAML, 178 paths incl. 44 CRM paths / 54 operations (all reference/admin/deal/quotation/approval/dashboard/PDF routes).
- [x] `README.md` updated (CRM module, test counts, OpenAPI count, clean-clone install notes); `docs/architecture/ERP_Core_Platform_Implemented_Features_Knowledge.md` appended CRM section.
- [x] `.env.example` placeholders only; `.env`, `CREDENTIALS.md`, `docs/hr-common-mistakes.md` and CRM live reports gitignored, never tracked.
- [x] AI-DLC module/root `aidlc-state.md`, `audit.md`, `implementation-log.md`, `reviews/agy/issue-log.md` updated through Build & Test, test-server acceptance, release readiness and release.

## Verification and Gates

- [x] Unit 37/37, Architecture 30/30, API real SQL Server 148/148 (clean post-commit run ~1m09s-1m21s).
- [x] Angular Vitest 33/33, production build succeeded, ESLint/Prettier pass; CRM line coverage 73.2% (68.7% incl. guard+proxy) above 65% module floor; legacy whole-console coverage (~17.5%) disclosed as core backlog.
- [x] CRM Playwright 3/3; clean-clone fresh-DB full Playwright **18/18** passed in 52.6s; deterministic test MFA config and legal-page labels fixed.
- [x] `dotnet format Erp.slnx --verify-no-changes`, `web` lint + `format:check`, `e2e` lint + `format:check` pass.
- [x] Fresh DB `Erp.DbMigrator --recreate --crm-demo-seed DEMO AcmeScenario` passed; RLS 28 predicates and FK/index verified locally and live.
- [x] Independent fresh-context code review: initial FAIL (3 Major + valid minors) fixed with real-SQL regression tests and Encoding regression corrected; final verdict PASS (`reviews/bmad-code-review-crm-independent.md`).
- [x] `agy` findings AGY-CRM-066..075 addressed; issue log updated. The final `agy` construction re-run could not execute because the provider returned HTTP 429 quota exhaustion (`20261219-construction-final2.md`); all prior 066..075 findings were verified resolved by the prior `agy` run or fixed with independent review/tests. PO-documented waiver accepted for this external quota delay; re-run `agy` after quota reset (00:00 UTC reset window) as the first post-release follow-up.
- [x] Test-server acceptance gate approved: backup/dir/env/DB backups, additive migration applied, 14 tables/28 RLS predicates, guard flag used and disabled, DEMO AcmeScenario + DEMO2 BulkVolume seeded idempotently, live black-box cases 19/19 PASS, gitignored report complete. Final runtime redeploy from `5b26ea0` (backup `/opt/erp-backups/abp-full-20261219060751`, bundle `main-VYYIDWFV.js`) verified healthy on all 3 domains, dashboard exact, guard 403.

## Dependencies / Security

- [x] `dotnet list Erp.slnx package --vulnerable --include-transitive`: no vulnerable packages.
- [x] `e2e` `npm audit --audit-level=high`: 0 vulnerabilities.
- [ ] `web` `npm audit --audit-level=high`: 4 high advisories in dev-only `@abp/ng.schematics` transitive tooling (`tar`, `zod`, MCP SDK); no shipped runtime exposure. Accepted for this release with dependency refresh backlog item (breaking downgrade not applied).
- [x] No secrets/credentials/tokens/private keys in git history; no AI `Co-Authored-By` lines; commits small and typed; no course material or tool locks tracked.

## Release Package / Handover

- [x] Release notes, migration/rollback plan, runbooks, production readiness and test-server evidence complete.
- [x] `README`, `Makefile`, `.env.example`, `docker-compose.yml`, Dockerfiles (incl. `.npmrc`), migrations/seed, OpenAPI, architecture/ERD artifacts present.
- [x] Retrospective and handover recorded under `aidlc-docs/modules/crm/operations/`.
- [x] Merge `feature/crm-quotations-module` to `main` with `--no-ff` (merge commit `6b3131e`), tag `crm-v1.0.0`, push branch/main/tags; post-release health/smoke checks all domains passed (ready 200, live dashboard 7/BDT 420,000/7 of 18, demo-data guard 403, bundle `main-VYYIDWFV.js`).

BMAD agent: Winston
