# U-13 Code Generation Plan - Platform and tenant admin console

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-13 - Platform and tenant admin console
**Stories**: US-045
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
web/src/app/api.service.ts; web/src/app/i18n.service.ts; web/src/app/login.component.ts; web/src/app/dashboard.component.ts; web/src/app/platform.component.ts; web/src/app/auth.guard.ts; web/src/app/app.routes.ts; web/src/app/behavior.spec.ts; e2e/playwright.config.ts; e2e/tests/admin-flows.spec.ts

## Repository Interfaces and Unit of Work Boundaries
No direct data access; all reads/writes through ApiService HTTP wrapper
Standalone Angular components with signals; API base path /api/v1 proxied in dev/nginx; guards enforce authentication/platform role; i18n keys map bn-BD/en resources; no server secrets in client storage.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Client keeps only token/user/tenant in localStorage; server remains source of truth for tenant-scoped data; language change updates i18n resources; no secrets stored.

## Legal Rule Handling
UI labels/errors available in Bangla and English; Asia/Dhaka/BDT/bilingual defaults surfaced; statutory/legal screens show legal rule sets and disclaimer via API; tests cover Bangla/English flows.

## Tests and Acceptance Links
web behavior.spec.ts (16 total Angular tests across app.spec, i18n.service.spec and behavior.spec); e2e/tests/admin-flows.spec.ts: tenant administrator sign-in/dashboard data, Bangla/English switch persisted across reload, platform route denial for tenant admin, localized invalid sign-in error; web lint, format:check, build; target coverage statements/lines/branches/functions above floors

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
