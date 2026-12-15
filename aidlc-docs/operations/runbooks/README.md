# Production Runbooks Index

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Date**: 2026-12-15
**Owner**: Winston (System Architect)

| Runbook | File | Use when |
|---|---|---|
| Tenant onboarding and provisioning | `tenant-onboarding-provisioning.md` | New tenant registration, plan, domain, owner invitation |
| Tenant suspension / reactivation / retirement | `tenant-suspension-reactivation.md` | Lifecycle change or abuse/compliance action |
| SMTP/provider change and queued test email | `smtp-provider-change-and-test-email.md` | Tenant/provider change, credential rotation, test email |
| Email queue stalled/backlog/dead-letter | `email-queue-stalled-backlog-dead-letter.md` | Backlog, dispatcher heartbeat missing, dead-letter handling |
| Cache clear/toggle/invalidation incident | `cache-toggle-invalidation-incident.md` | Stale cache, cache failure, toggle/clear |
| Localization publication and fallback | `localization-publication-fallback.md` | Resource/template publication, missing key/fallback |
| Bangladesh legal rule publication/legal review/rollback | `bangladesh-legal-rule-publication-review-rollback.md` | Legal rule pack approval, activation, rollback |
| Backup / restore / DR | `backup-restore-and-dr.md` | Scheduled backup, restore drill, data recovery |
| Incident response | `incident-response.md` | Production outage/security incident |
| Release and rollback | `release-and-rollback.md` | Deployment, failed release rollback |
| Module enable/upgrade | `module-enable-upgrade.md` | Module registration, enable/disable, upgrade |
| Support access governance | `support-access-governance.md` | Temporary support access request/approval/revocation |
| Bulk import/export recovery | `bulk-import-export-recovery.md` | Failed/stuck import batch, export token issues |

All runbooks avoid printing credentials; use secret references and audit trails. Evidence/audit checks use `/api/v1/audit` and `/api/v1/audit/verify`.

BMAD agent: Winston
