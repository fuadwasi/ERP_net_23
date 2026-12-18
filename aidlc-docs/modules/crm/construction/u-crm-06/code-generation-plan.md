# U-CRM-06 Code Generation Plan

**Title:** Angular CRM UI, routing/guards, bilingual labels and responsive screens
**Stories:** US-CRM-026..028
**Date:** 2026-12-19

## Steps
1. CRM proxy service uses ABP `RestService` and `PagedApiService`; no component calls legacy `ApiService` HTTP methods.
2. Routes `/crm/deals`, `/crm/deals/:id`, `/crm/approvals`, `/crm/dashboard`, `/crm/reference` guarded by auth/tenant/module-enablement/CRM permission checks; navigation items filtered by permission.
3. Screens provide deal list/create/detail, Draft quotation editor/lifecycle actions, Director approval queue/dashboard/drill-down, and reference/settings/demo-data admin with inline error/message handling and bilingual i18n keys; BDT lakh/Asia/Dhaka formatting.

## Tests / Verification
- web/src/app/crm/crm.spec.ts (8 specs: formatting, guard branches, all five screens/actions)
- CrmArchitectureTests Angular proxy/guard/no legacy API assertions
- e2e/tests/crm-flows.spec.ts (2 Playwright tests)

## Acceptance Evidence
Implementation and test results are recorded in `construction/crm-implementation-evidence.md` and `construction/build-and-test/build-test-report.md`.

BMAD agent: Amelia
