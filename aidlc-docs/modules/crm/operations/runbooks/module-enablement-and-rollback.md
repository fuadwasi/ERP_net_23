# Runbook: CRM Module Enablement and Rollback

1. Confirm platform health: `/health/ready` returns ready with database true, dispatcher running and `lastError=null` on all domains.
2. Enable tenant access: ensure `module:crm.quotations` entitlement is enabled for the tenant plan/tenant and the module manifest is registered (`crm.quotations`, version 1.0.0). Users need CRM roles/permissions (`CrmSalesperson`, `CrmSalesDirector`, `CrmAdmin`) and appropriate data scope.
3. Disable access without data loss: remove/disable tenant entitlement or module registration; `/api/app/crm/*` returns `ENTITLEMENT_REQUIRED` and navigation hides CRM routes; background expiry job skips disabled tenants; data remains intact for re-enablement.
4. Application rollback: stop `erp-core-api.service`, restore `/opt/erp-core/api` and `/opt/erp-core/web` from `/opt/erp-backups/abp-full-STAMP`, restore `/etc/erp-core/erp-core.env` backup if flags changed, start service, poll `/health/ready`, smoke all domains.
5. Database rollback: restore pre-migration `COPY_ONLY` backup only per server admin procedure on confirmed corruption; additive CRM tables are safe to leave when rolling back application binaries.
6. Audit the incident/change with operator, time, backup paths and smoke evidence; never commit credentials or reports.

BMAD agent: Winston
