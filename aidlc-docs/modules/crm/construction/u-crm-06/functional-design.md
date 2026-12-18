# U-CRM-06 Functional Design

**Title:** Angular CRM UI, routing/guards, bilingual labels and responsive screens
**Stories:** US-CRM-026..028
**Date:** 2026-12-19

- CRM proxy service uses ABP `RestService` and `PagedApiService`; no component calls legacy `ApiService` HTTP methods.
- Routes `/crm/deals`, `/crm/deals/:id`, `/crm/approvals`, `/crm/dashboard`, `/crm/reference` guarded by auth/tenant/module-enablement/CRM permission checks; navigation items filtered by permission.
- Screens provide deal list/create/detail, Draft quotation editor/lifecycle actions, Director approval queue/dashboard/drill-down, and reference/settings/demo-data admin with inline error/message handling and bilingual i18n keys; BDT lakh/Asia/Dhaka formatting.

BMAD agent: Amelia
