# CRM Bulk Import & Guarded Demo/Bulk Data Design

**Author:** Winston (System Architect, BMAD)  **Date:** 2026-12-19
**Status:** Design batch draft for `bmad-review`/`agy` verification

## Reference Data Bulk Import
- Uses shared `IBulkImportFramework` with CRM import types: `crm-customers`, `crm-products`, `crm-price-list-items`, `crm-salespeople`; CSV/XLSX templates localized bn-BD/en; columns validated (unique code per tenant, required names, numeric decimal price >=0, quantity rules not applicable, active booleans, salesperson references existing active tenant membership); dry-run + partial/all-or-nothing modes; streaming validation/batch processing; row/field error report with code + localized message; UTF-8 Bangla preserved; idempotency key/batch history; audit; secure expiring error-report download; tenant isolation. Commissioned via existing bulk framework/API endpoints and CRM Admin UI with `imports.manage` + CRM admin permission.

## Demo / Bulk Dummy Data Seeding
- `CrmDemoDataSeeder` application/infrastructure service (deterministic keys `crm-seed-*`, idempotent; generates via `CrmService`/domain paths in batches, never raw SQL bypassing rules; synthetic data only; no secrets logged/returned).
- **AcmeScenario (DEMO):** customers Mr Hasan/Rahman Enterprise/Chattogram Traders + inactive customer; products SOFA-3S 60,000, CUSHION 1,500 + >=8 furniture items; ACME-2026 v1/v2 price lists; CRM users Rahim/Karim/Director/CRM Admin mapped to existing users/memberships/roles (credentials only gitignored `CREDENTIALS.md` / test env, never source/logs); exact December 2026 dashboard scenario: 7 Won deals total BDT 420,000, 7 accepted of 18 sent, deal Won 30 Nov 23:30 UTC (1 Dec Dhaka), Nov-sent/Dec-accepted, 18 Dec sent statuses/approval states, exactly 100,000 vs 100,001/120,000 approval cases, Lost each reason including Other text, Open Drafts/pipeline; supports 9 C.5 scenarios.
- **BulkVolume (DEMO2):** configurable defaults ~100-120 customers, 50 products, 4 price-list versions, 500 deals Open/Won/Lost, ~900 quotations across statuses/approvals, 20-25 salesperson mappings, ~2,500 lines, ~150 approval records, ~100 evidence, ~2,500 audit events; prior months Jul-Nov 2026 plus current Open/Sent/Pending items for UI filters; exact DEMO Acme dashboard untouched; cross-tenant isolation verified.
- **Guarded operations:** See `api-design.md` DTO/settings/locale rules; `CrmDemoDataSeeder` supplies controlled historical timestamps (`2026-11-30T23:30:00Z`, Jul-Nov 2026) via injectable clock/test-time parameters while invoking domain services; bulk includes E-02 inactive-owner and expiring-soon records; internal capacity check reads current usage via repository/service (or grants `users.read` to CrmAdmin for `GET /api/app/tenants/current/usage`) without bypassing seat limits. Expiry job `CrmExpiryJob` is mandatory registered background work + callable method; every tenant iteration uses fresh DI scope/tenant context.

BMAD agent: Winston
