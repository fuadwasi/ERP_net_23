# Runbook: Backup, Restore and Disaster Recovery

## Policy targets (confirm per organization SLA)
- Target RPO <= 15 minutes using SQL Server full + log backups (or managed SQL automated backups); RTO <= 4 hours for full-region restore; daily backup verification.
- Encrypt backups at rest (TDE/backup encryption), restrict access to DBA/break-glass roles, store offsite/cross-region per data-residency decision; no credentials in scripts/repo.

## Backup (DBA/automation)
- Full: `BACKUP DATABASE [ErpNet] TO DISK = N'<backup-path>\ErpNet-full-yyyymmdd.bak' WITH INIT, COMPRESSION, CHECKSUM, STATS = 10;`
- Log (full recovery model): `BACKUP LOG [ErpNet] TO DISK = N'<backup-path>\ErpNet-log-yyyymmddhhmm.trn' WITH CHECKSUM;`
- Verify: `RESTORE VERIFYONLY FROM DISK = N'<backup-path>\...bak' WITH CHECKSUM;`
- Store backups in access-controlled, encrypted location separate from application secrets.

## Restore / DR drill
1. Provision SQL Server (or managed instance) in DR region; provision app with same release tag and secrets via secret manager.
2. Restore full + log chain with `RESTORE DATABASE [ErpNet] FROM DISK=... WITH NORECOVERY, REPLACE;` then `RESTORE LOG ... WITH RECOVERY;` (or point-in-time `STOPAT`).
3. Apply pending EF migrations on startup (`MigrateAsync`) if restoring older backup for forward release; verify `GET /health/ready`, seed integrity, RLS policies, audit chain `GET /api/v1/audit/verify`.
4. Smoke test: platform admin sign-in/MFA, tenant sign-in localized UI, email queue dispatch (capture/provider test), legal rule resolve, cache invalidation, import/export.
5. Schedule restore drills (quarterly recommended) and record evidence in operations calendar. Note: restore drill not executed on this workstation; must execute before production go-live.

BMAD agent: Winston
