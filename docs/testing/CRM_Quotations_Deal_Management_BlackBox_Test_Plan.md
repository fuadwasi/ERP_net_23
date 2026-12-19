# CRM Quotations & Deal Management — Black-Box Test Plan

**Date:** 2026-12-19  
**Module:** `crm.quotations` (ERP_net_23 tenant-scoped module)  
**Test report (gitignored):** `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md`

## Scope

Verify deployed API/UI on test server domains for DEMO (AcmeScenario) and DEMO2 (BulkVolume), plus tenant/platform isolation and security.

| Area | Cases |
|---|---|
| Auth/entitlement | 401 without token, 403 salesperson/dashboard/reassign/admin boundary, module disable -> `ENTITLEMENT_REQUIRED`, re-enable restores |
| References/settings | Customer/product/price-list/item/salesperson CRUD, unique code 409, validation 422, settings validation/audit, no history rewrite |
| Deals | Create with active customer/owner, filters stage/customer/search, paging default 50/max 200, ownership 404, update Open only, manual Won 409, reassign Director active owner + reason, Lost reason/Other text/finality |
| Quotations | Draft lines/quantity integer >=1 (`LINE_QUANTITY_INVALID`), server totals/snapshots, price-list change immutability, refresh preview/apply, removed product warning, discard, versioning |
| Approval | Strict > 100,000 threshold, submit/pending/reject-comment/resubmit history, approve hash-bound, stale `APPROVAL_STALE`, content change invalidation, self-approval refusal `APPROVER_IS_CREATOR` |
| Send/validity | Send requires lines/approval/open deal, 15×24h `ValidUntilUtc`, idempotent send, accepted/expired/rejected/withdrawn lifecycle, synchronous expiry refusal, idempotent expiry job notices |
| Acceptance | Evidence required, atomic Accepted+Won+other cancellations `AcceptedOtherVersion`, Expired unchanged, concurrent accepts one success/one `DEAL_ALREADY_CLOSED`, Lost vs accept race, 30-day idempotency replay/reuse 409 |
| Dashboard | DEMO December 2026 exactly 7 won / BDT 420,000 / 7 accepted of 18 sent; 30 Nov 23:30 UTC counted December; Nov-sent/Dec-accepted counted accepted Dec not sent Dec; lost reasons; pipeline; needs reassignment; drill-down; salesperson 403 |
| PDF/notifications/audit | DRAFT watermark on draft, snapshot content after price change, stored hash matches regeneration, ownership 404; queued email rows + in-app notifications (no inline SMTP); hash-chain audit append-only, correlation IDs |
| Bulk import/demo | CRM CSV/XLSX templates, dry-run, validation error CSV, Bangla UTF-8, idempotency; guarded demo endpoint disabled default/enabled test-only, reset guard, idempotent second seed, capacity checks |
| Bilingual/UX | English/Bangla labels switch, BDT lakh grouping, Asia/Dhaka display, keyboard/labels/responsive/no horizontal overflow |

## Environments / Accounts

- DEMO domain `https://demo.erp.radiowavehub.com` (AcmeScenario).
- DEMO2 domain `https://demo1.erp.radiowavehub.com` (BulkVolume).
- Platform `https://erp.radiowavehub.com` for platform health/module controls.
- Credentials live only in gitignored `CREDENTIALS.md`; reports are gitignored and never committed.
- Test-server-only guard: `Crm__DemoData__Enabled=true` during seeding/verification, `Crm__DemoData__ResetEnabled=false`; restore disabled after seeding where appropriate.

## Pass Criteria

All critical API/UI cases above pass, DEMO dashboard exact figures, DEMO2 volume counts and isolation, PDF/hash/notification/audit checks pass, existing platform health/readiness remains 200 on all three domains, no secrets/reports committed.

BMAD agent: Sofia
