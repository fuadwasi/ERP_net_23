# Database Migration, Seed and Rollback Plan

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Date**: 2026-12-15
**Owner**: Winston (System Architect)

## Schema and migration
- EF Core SQL Server migration `20261215155955_InitialCreate` creates all 60 tables, primary/unique/foreign keys, indexes and SQL Server row-level security policies for tenant isolation.
- Apply migrations automatically at API startup via `Database.MigrateAsync()` inside `InitializeErpDatabaseAsync`, then run idempotent `DbSeeder`.
- Seed includes: platform administrator account, permissions/roles, plans, Bangladesh jurisdiction defaults (`BD`/`BDT`/`Asia/Dhaka`/`bn-BD`/`en`), Bangla/English localization baseline resources/templates, legal rule metadata seeded as Draft/PendingLegalReview (not approved), modules registry baseline.

## Verified paths
- **Empty database**: verified in integration tests and Playwright E2E — fixture creates database, applies migration (including RLS), seeds, and executes 92 API/integration tests (80 SQL Server-backed DB tests + 12 in-process CacheServiceTests) + 4 Playwright E2E flows against real SQL Server.
- **Existing database**: API startup runs `MigrateAsync()` idempotently; existing test database was reused across runs with seed idempotency.
- **Rollback/downgrade**: no production down-migration is shipped/tested for the initial migration. Rollback strategy:
  1. Application rollback to previous container/artifact (previous schema compatible within same release).
  2. For destructive/forward-only schema errors, restore latest verified backup (`BACKUP DATABASE ... WITH INIT, COMPRESSION, CHECKSUM`; `RESTORE DATABASE ... WITH REPLACE, RECOVERY`) and redeploy previous tag.
  3. Forward-fix with a new EF migration is preferred over manual DB edits; never edit production schema manually.
- **Backup/restore and DR**: procedures and RPO/RTO expectations documented in `runbooks/backup-restore-and-dr.md`. A production restore drill must be executed in target environment before go-live; local workstation did not execute a full backup/restore because of service permissions/time.

## Migration checklist before go-live
- [ ] Backup production database and verify restore to a staging instance.
- [ ] Run `dotnet ef migrations script --idempotent` output review by DBA.
- [ ] Apply to staging clone of production data, measure duration/locks, verify RLS policies present.
- [ ] Verify seed administrator password rotated and demo tenant disabled (`Seed__DemoTenant=false`).
- [ ] Verify legal rule packs approved by qualified reviewer with audit references; no Draft rule is active.
- [ ] Verify rollback plan and previous artifact tag available.

BMAD agent: Winston
