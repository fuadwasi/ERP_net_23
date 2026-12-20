# CRM Module Retrospective - `crm.quotations`

**Date:** 2026-12-19  
**Scope:** U-CRM-01..07, Build & Test, Test-Server Acceptance, Release Readiness on `feature/crm-quotations-module`

## What Went Well

- AI-DLC/BMAD documentation gates produced complete requirements/design/unit traceability before coding; every `agy` batch generated findings that were triaged and closed.
- Core CRM invariants were implemented with real-SQL concurrency tests: deal row locking for atomic acceptance/Lost, rollback injection, Lost-vs-Accept race, same-key concurrent idempotency replay, synchronous expiry + idempotent notice dedupe, approval hash binding/SoD/invalidation, exact Dhaka-month dashboard and snapshot PDF regeneration.
- Independent fresh-context code review caught three real Major defects not found by earlier self-review (cross-tenant evidence document check, concurrent same-idempotency-key replay race, zero-difference refresh-prices approval invalidation) and all were fixed with regression tests.
- Test-server deployment succeeded with verified SQL/app/env backups, additive migration and RLS parity (14 tables, 28 predicates); live AcmeScenario and BulkVolume data produced exact expected counts and dashboard values; guard flag was turned off after acceptance.
- Clean-clone reproducibility issues found and fixed: `web/.npmrc` legacy peer deps + Dockerfile copy, Playwright browser install in Makefile; background email worker timer now does not start in test host when queue disabled, eliminating a pre-existing flaky integration test race.

## What Did Not Go Well / Near Misses

- First construction `agy` verification found Blocking/Major gaps in OpenAPI validity, stale Draft PDF watermark cache, Angular deep-link/editor/reference UI and missing tests; they were fixed before release.
- Batch Python edits initially wrote non-ASCII Bengali literals as ASCII `?` characters; independent re-review caught it. Lesson: use Unicode-safe file editing tools or escaped literals and assert raw Unicode bytes/codepoints in tests.
- Public test-server seeding through Cloudflare timed out (>45s client and ~100s proxy limit) and left partially committed synthetic DEMO2 rows. Recovery required a fresh pre-reclean SQL backup, scoped DEMO2 transaction cleanup and server-local authenticated seeding. Lesson: long-running bulk seed endpoints need idempotent resume or server-side/CLI execution; document proxy timeouts.
- Clean-clone API run exposed a pre-existing flaky email priority test due background dispatcher timer/race; fixed in product worker and test fixture.
- Final `agy` re-verification was blocked by provider quota exhaustion (HTTP 429, reset window ~00:00 UTC); documented PO waiver recorded with attempt output `20261219-construction-final2.md`, to be re-run after quota reset.
- Test host had memory pressure (7.6 GB RAM nearly full, swap full), making DEMO2 heavy endpoints slow (6-28s) during live checks; recorded as capacity follow-up.

## Action Items

1. Re-run final `agy` construction/release verification after quota reset and append output to `aidlc-docs/modules/crm/reviews/agy/` (owner: PO/Amelia).
2. Improve BulkVolume seeding idempotency for interrupted runs (reuse existing deals by number / cleanup guidance in runbook) and prefer CLI/background execution for large seeds.
3. Optimize dashboard and large tenant list queries with SQL projections/paging at database level; review test-server memory allocation and swap pressure before large load tests.
4. Refresh dev-only `@abp/ng.schematics` transitive dependencies (`tar`, `zod`, MCP SDK) when compatible ABP/Angular versions allow.
5. Plan legacy Angular console test coverage improvement toward the 65% whole-console floor (CRM module itself is above 73% lines).
6. Track external core prerequisites: real secret manager, real SMTP adapter and qualified Bangladesh legal sign-off.

BMAD agent: bmad-retrospective


## UI Modularization Follow-up (2026-12-20)

- Split CRM console into focused pages and nested sidebar submenu; added professional workspace CSS and bilingual labels; expanded unit tests to 43/43 and E2E coverage to CRM sub-pages and responsive/accessibility parity. See `ui-redesign.md`.
