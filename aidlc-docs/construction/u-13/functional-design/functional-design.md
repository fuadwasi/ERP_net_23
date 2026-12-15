# U-13 Functional Design - Platform and tenant admin console

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-13 - Platform and tenant admin console
**Stories**: US-045
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
Angular standalone UI: Login, Dashboard, Platform admin pages; client-side session state and i18n service

## Business Rules and Validation
Tenant admin and platform admin route boundaries enforced client-side and by API; login stores JWT/user/tenant, selects first membership if needed; language switch bn-BD/en persists user preference/local storage and reloads strings; localized labels/errors; dashboard shows tenant usage (DEMO, BDT, Asia/Dhaka, en/bn-BD), users, org units, email queue, legal rule sets, localization completeness; logout clears state; platform route blocked for non-platform admin.

## API Surface
Consumes /api/v1/auth/login, /auth/memberships, /auth/session/tenant, /tenants/current/usage, /users, /org/units, /email-queue, /legal/rule-sets, /localization/check

## Acceptance Mapping
web behavior.spec.ts (16 total Angular tests across app.spec, i18n.service.spec and behavior.spec); e2e/tests/admin-flows.spec.ts: tenant administrator sign-in/dashboard data, Bangla/English switch persisted across reload, platform route denial for tenant admin, localized invalid sign-in error; web lint, format:check, build; target coverage statements/lines/branches/functions above floors

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
