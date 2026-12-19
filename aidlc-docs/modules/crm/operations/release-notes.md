# CRM Quotations & Deal Management - Release Notes

**Release:** `crm-v1.0.0` (module `crm.quotations`)  
**Date:** 2026-12-19  
**Branch:** `feature/crm-quotations-module` merged to `main`

## Highlights

- New tenant-scoped CRM module `crm.quotations` delivered as an additive ERP_net_23 module: reference data (customers, products, price lists/items, salespeople), deals (Open/Won/Lost), versioned quotations with server-computed totals, immutable line/price snapshots, deterministic content hashes, refresh-prices preview/apply with differences and warnings, and Draft editing.
- Approval workflow strictly above configurable threshold (default BDT 100,000) with content-hash binding, segregation of duties/self-approval refusal, audited sole-director override setting, rejection/resubmission and automatic invalidation on content change.
- 15 x 24h validity with synchronous expiry checks and mandatory idempotent hosted expiry sweep; expiry-soon notices deduplicated; acceptance/Lost atomic under deal row lock with deal Won/Lost finality, cancellation/withdrawal of other versions, evidence validation, 30-day scoped idempotency and concurrency-safe deal numbering.
- Director dashboard with Asia/Dhaka calendar months, exact Acme scenario verification (December 2026: 7 Won, BDT 420,000, 7 of 18 accepted/sent), drill-downs, lost reasons, pipeline and reassignment indicators.
- PDF quotation rendering from snapshots with embedded Noto Sans Bengali, DRAFT watermark, hash headers, status/locale/terms/party aware regeneration; queued-only localized email notifications and in-app notifications.
- Bilingual bn-BD/en CRM Angular console with sidebar navigation, guarded routes, reference/settings administration, bulk CSV/XLSX import with localized templates, deals/quotations/approvals/dashboard screens and deep-link notifications.
- Guarded synthetic demo/bulk seeding (`AcmeScenario`, `BulkVolume`) via `POST /api/app/crm/admin/demo-data` and `Erp.DbMigrator --crm-demo-seed`, disabled by default, idempotent, capacity pre-checked, synthetic-only, audited.
- Core hash-chained audit for every mutation; tenant-scoped safe metadata cache (`CrmMetadata`) with explicit invalidation; SQL RLS + EF filters on all 14 CRM tables.

## Verification Summary

- Unit 37/37, Architecture 30/30, API real SQL Server 148/148, Angular 33/33 + production build, CRM Playwright 3/3, fresh-DB migrator + CLI seed pass, lint/format clean.
- Independent fresh-context code review: final PASS after fixing 3 Major findings and valid minors.
- `agy` verification evidence and issue log under `aidlc-docs/modules/crm/reviews/agy/` (AGY-CRM-066..076 closed; post-reset `agy` verification recorded in `20261219-construction-final3.md` / latest re-run; PO-documented quota waiver covered the temporary HTTP 429 window).
- Live test-server deployment and seed verification recorded in `aidlc-docs/modules/crm/operations/test-server-deployment-evidence.md` and gitignored `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md`.

## Known Limitations / Notes

- Demo/bulk seed endpoint is disabled by default in production; test server was enabled only for the acceptance window then disabled again.
- `web` dev-only `@abp/ng.schematics` transitive npm advisories remain accepted (not shipped runtime); schedule dependency refresh.
- Dashboard loads tenant dataset in memory after indexed tenant predicates; optimize with SQL projections for very large tenants.
- First concurrent PDF generation can hit unique race; retry safely. Real external SMTP/secret manager and Bangladesh legal sign-off remain external core prerequisites.

BMAD agent: Winston
