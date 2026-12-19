# U-CRM-07 Code Generation Plan

**Title:** Bulk reference import, demo/bulk seeding and operations
**Stories:** US-CRM-005,029..031
**Date:** 2026-12-19

## Steps
1. Shared bulk framework supports CRM reference import types `crm-customers`, `crm-products`, `crm-price-list-items`, `crm-salespeople` with localized templates, CSV/XLSX, dry-run, validation error reports, Bangla UTF-8 preservation, idempotency and audit.
2. `CrmDemoDataSeeder` idempotently creates deterministic `AcmeScenario` (exact December dashboard, approval/expiry/Lost/Open scenarios) and `BulkVolume` (configurable default 100 customers/50 products/4 versions/500 deals/900 quotations/2500 lines/150 approvals/100 evidence) in batches using domain repositories.
3. Guarded `POST /api/app/crm/admin/demo-data` requires `crm.demo_data.manage` + `Crm:DemoData:Enabled=true` (default false), separate reset flag, capacity precheck, no secrets in response/logs and audit; second seed returns existing summary without duplication.

## Tests / Verification
- CrmBulkImportDemoApiTests CRM CSV import dry-run/errors/idempotency/Bangla/templates
- CrmBulkImportDemoApiTests BulkVolume exact volume counts/idempotency/dashboard isolation
- CrmDemoPdfApiTests AcmeScenario seed/dashboard/PDF/queue/idempotency

## Acceptance Evidence
Implementation and test results are recorded in `construction/crm-implementation-evidence.md` and `construction/build-and-test/build-test-report.md`.

BMAD agent: Amelia
