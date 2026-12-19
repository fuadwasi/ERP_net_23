# CRM Test-Server Deployment Evidence

**Date:** 2026-12-19  
**Approved commit/artifact:** final runtime `5b26ea0` on `feature/crm-quotations-module`; first deployment `d207a6e` tar SHA-256 `35bfa40701fa4e7a7fb1ec232460ac8101b5b888faa9aa75a0d961ec74daea3a`; final redeploy `5b26ea0` tar SHA-256 `9e4e33c392701a861e58a049dcdff3c3c82742676878bea1e51d0120e99ac754`  
**Database:** `AcmeLogistics` on test server; service `erp-core-api.service` (`/opt/erp-core/api`, `/opt/erp-core/web`)

## Backups and Deployment

- SQL Server pre-migration backup: `/var/opt/mssql/backup/AcmeLogistics-pre-crm-20261218221337.bak` (22 MB, COPY_ONLY, INIT, CHECKSUM; `RESTORE VERIFYONLY` valid).
- SQL Server pre-reclean backup: `/var/opt/mssql/backup/AcmeLogistics-pre-crm-reclean-20261218223301.bak` (valid) before cleaning partial synthetic DEMO2 rows after the public endpoint timeout incident.
- Env backups: `/opt/erp-backups/erp-core.env.pre-crm-20261218221337.bak`, `/opt/erp-backups/erp-core.env.pre-crm-acceptance.bak` (mode 0600).
- App dirs backups: `/opt/erp-backups/abp-full-20261219042247` (first CRM deploy), `/opt/erp-backups/abp-full-20261219060751` (final redeploy backup including prior CRM build).
- Deployed API `linux-x64` publish + production Angular web dist; first deploy bundle `main-UB2ACI2B.js` (previous baseline `main-VFABAO75.js`), final redeploy bundle `main-VYYIDWFV.js` (includes accessible legal calendar labels). Final service active, ready, no post-redeploy errors; all 3 domains health/smoke 200; seed markers still 2, DEMO deals 32, DEMO2 deals 500, guard flag still false.
- Startup: service active, NRestarts=0, `/health/ready` ready (database true, dispatcher running/fresh, lastError null), no post-deploy error logs.
- Schema/catalog verification: migration `20261218204043_CrmQuotationsModule`; 14 CRM tables; 28 `TenantStrictPolicy` predicates on CRM tables; module registration `crm.quotations` = 1; CRM permissions = 22; CRM notification templates = 8; CRM localization resources = 20.
- Public HTTPS health/smoke all 3 domains: `/health`, `/health/ready`, `/api/abp/application-configuration`, `/api/abp/application-localization?cultureName=bn-BD`, `/api/abp/api-definition`, `/` all returned 200.

## Live Data Seeding and Verification

- DEMO `AcmeScenario` seeded through guarded endpoint while `Crm__DemoData__Enabled=true`: created 4 customers, 13 products, 32 deals, 33 quotations, 39 lines, 4 approvals, 7 evidence; second call `alreadySeeded=true` with created sum 0.
- Exact live DEMO Director dashboard for 2026-12: `dealsWonCount=7`, `totalWonValue=BDT 420000`, `acceptedCount=7`, `sentCount=18`, `acceptedOfSent=7 of 18`, `outstandingPipeline=BDT 293500`, `needsReassignment=1`; drill-down `deals-won` totalCount=7.
- Live DEMO2 `BulkVolume` seeded (server-local authenticated call): customers 100, products 50, price list items 200, salespeople 22, deals 500, quotations 900, lines 2500, approvals 150, evidence 100, audit events 960; repeat call `alreadySeeded=true` with zero created.
- Live isolation/security: unauthenticated CRM API 401; cross-owner deal 404; CrmAdmin deals 403; DEMO2 director fetching DEMO deal 404; DEMO2 December dashboard won=0.
- Live PDF: English accepted PDF 200/PDF header/hash header; bn-BD PDF 200/139,183 bytes regenerated with different hash.
- Post-seed DB counts: DEMO 4/13/14/5/32/33/39/4/7; DEMO2 100/50/200/22/500/900/2500/150/100; CRM audit events 105 DEMO / 1051 DEMO2; 82 CRM in-app notifications; CRM queued email rows observed (CrmApprovalRequested, CrmExpirySoon) with capture transport Sent; no inline SMTP.
- Credentials/report: live black-box report at gitignored `docs/testing/CRM_Quotations_Deal_Management_BlackBox_Test_Report.md`; no credentials committed or logged.

## Incident / Recovery During Acceptance

- Public `POST /api/app/crm/admin/demo-data` for BulkVolume exceeded the client 45s timeout and a later public attempt hit Cloudflare 504 (~100s), leaving partially committed synthetic DEMO2 rows. Took fresh pre-reclean SQL backup, deleted only DEMO2 CRM deal/quotation synthetic rows in a transaction (customers/products/price-list items kept), then completed BulkVolume via server-local `127.0.0.1:5080` authenticated request. No core or other-tenant data was altered; repeat seed returned `alreadySeeded=true` and exact counts.
- Test host memory pressure observed during acceptance (7.6 GB RAM near full, swap full, shared CPU load ~1.3): DEMO2 heavy list/dashboard calls took ~6-28s while DEMO small-tenant checks were responsive. Recorded as operational capacity follow-up for the shared test host, not a functional product defect.
- Cleanup: `Crm__DemoData__Enabled=false` restored (reset false), service restarted, `/health/ready` ready, guarded endpoint returned 403 for DEMO admin, dashboard remained exact; remote temp upload/script removed; synthetic DEMO/DEMO2 data retained for reviewers.

## Local Reproducibility Evidence

- Clean-clone flow verified from fresh local clone at `5b26ea0`: `dotnet restore`, `dotnet build` Release, `dotnet format --verify-no-changes`, Unit 37/37, Architecture 30/30, API 148/148 real SQL Server (1m19s), `web npm ci` (uses committed `.npmrc` legacy-peer-deps), Angular lint/format/Vitest 33/33/build, `e2e npm ci`, Playwright Chromium install, e2e lint/format, fresh `ErpNet_E2E` database Playwright 18/18 passed in 52.6s. GNU make is absent on the workstation; documented equivalents from README were executed.
- Docker compose config validated with `.env.example`; `web/Dockerfile` copies `.npmrc`; both `erpcrmtest-api` and `erpcrmtest-web` images built successfully. Container runtime `docker compose up` could not start Linux containers on this workstation (Docker Desktop/WSL stuck in `Created`, known baseline limitation); verify on healthy Docker/CI host before go-live.


## Post-Release Smoke (2026-12-19)

- Release merge commit `6b3131e` on `main`, tag `crm-v1.0.0`, pushed to origin.
- `/health/ready` HTTP 200 on all 3 domains; public web bundle `main-VYYIDWFV.js`.
- Live Director December 2026 dashboard returns 7 Won / BDT 420,000 / `7 of 18`.
- Guarded `POST /api/app/crm/admin/demo-data` returns 403 with `Crm__DemoData__Enabled=false`.
- Final runtime redeploy artifact backup `/opt/erp-backups/abp-full-20261219060751`; seed markers 2; DEMO 32 deals / DEMO2 500 deals retained.

BMAD agent: Winston
