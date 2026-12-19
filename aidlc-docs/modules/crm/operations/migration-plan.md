# CRM Module Migration Plan

**Date:** 2026-12-19  
**Owner:** Winston (System Architect)

## Migration

- Single additive EF Core migration `20261218204043_CrmQuotationsModule` creates 14 CRM tables: `CrmCustomers`, `CrmProducts`, `CrmPriceLists`, `CrmPriceListItems`, `CrmSalespeople`, `CrmDeals`, `CrmQuotations`, `CrmQuotationLines`, `CrmQuotationApprovals`, `CrmQuotationEvidence`, `CrmQuotationPdfs`, `CrmIdempotencyKeys`, `CrmNoticeLogs`, `CrmSettings` (see `src/Erp.Infrastructure/Persistence/Migrations/20261218204043_CrmQuotationsModule.cs`).
- Existing core tables are not altered destructively: only additive audit resource query index `IX_AuditEvents_TenantId_ResourceType_ResourceId_OccurredAtUtc` and idempotent seed additions (CRM permissions, roles/role-permission rows for CRM and existing tenant admin roles, module registration `crm.quotations`, DEMO/DEMO2 entitlements, error/localization resources, notification templates).
- Constraints/indexes: unique `(TenantId, Code)` per reference catalog, unique `(TenantId, DealNumber)`, unique `(TenantId, DealId, VersionNumber)`, unique accepted quotation per deal filtered index, unique quote PDF per quotation, unique idempotency key `(TenantId, Key, OperationScope, ActorUserId)`, unique notice log `(TenantId, DedupeKey)`, `CrmDeals.WonQuotationId` FK to `CrmQuotations`, check constraints for statuses/reasons/amounts.
- RLS: `TenantStrictPolicy` FILTER and BLOCK predicates added to all 14 CRM tables (28 predicates); EF global query filters plus explicit tenant predicates add defense in depth.

## Rollout Steps (test server then production)

1. Verify approved commit/artifact hash and clean working tree; run local clean-clone/build/test/lint evidence.
2. Take two backups: existing application dirs (`/opt/erp-core/api`, `/opt/erp-core/web` to `/opt/erp-backups/abp-full-STAMP`) and SQL Server `COPY_ONLY, CHECKSUM` database backup with `RESTORE VERIFYONLY`.
3. Check tenant seat capacity for DEMO/DEMO2 before seeding CRM demo users.
4. Stop `erp-core-api.service`; deploy API and web artifacts; preserve existing `/etc/erp-core/erp-core.env` backup.
5. Start service; startup applies pending additive migration and idempotent seed. Poll `/health/ready` until ready (database true, dispatcher fresh, lastError null); verify startup/log has no CRM migration errors.
6. Verify all three domains health/readiness/application-configuration/localization/api-definition/web bundle changed.
7. Only in the test-server acceptance window: back up env, set `Crm__DemoData__Enabled=true`, restart, seed DEMO `AcmeScenario` and DEMO2 `BulkVolume` via guarded endpoint, verify second calls are `alreadySeeded=true` with zero created rows, run live black-box checks.
8. Cleanup: set `Crm__DemoData__Enabled=false` (leave approved seed data), restart and re-verify readiness/smoke. Never leave reset enabled.

## Rollback

- Application rollback: stop service, restore `/opt/erp-core/api` and `/opt/erp-core/web` from `/opt/erp-backups/abp-full-STAMP`, restore env backup if changed, start, poll `/health/ready`, re-run domain smoke checks.
- Database rollback: restore verified pre-migration SQL backup per server runbook only if migration/seed corrupts data; additive CRM tables can otherwise remain while the previous application runs, or module entitlement `module:crm.quotations` can be disabled to block CRM APIs/navigation/jobs without deleting data.
- Feature kill-switch: set `Crm__DemoData__Enabled=false` and disable tenant entitlement/module to stop access immediately; expiry worker is hosted but can be gated by module disablement; queued CRM emails remain in outbox for dispatcher/inspection.

## Verification Evidence

- Local migration applied to real SQL Server `ErpNet_Test` and fresh `ErpNet_CrmFreshTest`; 28 RLS predicates and FK/index verified via SQL catalog queries.
- `Erp.DbMigrator --recreate --crm-demo-seed DEMO AcmeScenario` on fresh database passed; live test-server evidence recorded in `test-server-deployment-evidence.md`.

BMAD agent: Winston
