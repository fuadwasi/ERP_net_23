# Runbook: CRM Demo / Bulk Data Guard

1. Default configuration disables seeding: `Crm__DemoData__Enabled=false` and `Crm__DemoData__ResetEnabled=false` in production and normal operation.
2. Test-server acceptance window only: back up `/etc/erp-core/erp-core.env`, set `Crm__DemoData__Enabled=true`, keep reset false, restart `erp-core-api.service`, poll `/health/ready`.
3. Seed as authenticated CRM admin (`crm.demo_data.manage` permission) via `POST /api/app/crm/admin/demo-data` with `{ "profile": "AcmeScenario" }` for DEMO or `{ "profile": "BulkVolume" }` for DEMO2; CLI alternative `Erp.DbMigrator --crm-demo-seed DEMO AcmeScenario` under equivalent env.
4. Verify counts and idempotency: repeat the same call; response must be `alreadySeeded=true` with zero created rows; DEMO exact December dashboard `7 / BDT 420,000 / 7 of 18`; DEMO2 `BulkVolume` 500 deals/900 quotations/2500 lines/150 approvals/100 evidence; cross-tenant isolation.
5. Seat capacity is pre-checked; data is synthetic-only; passwords come only from env `Seed__DemoPassword`; audit records the seed result. Reset is refused with 409 by design; use verified database backup workflow before any destructive reset.
6. Close the window: set `Crm__DemoData__Enabled=false` (or remove the line), restart service, verify `/health/ready` and that the demo-data endpoint returns 403 for an authenticated admin. Never log or commit credentials.

BMAD agent: Winston
