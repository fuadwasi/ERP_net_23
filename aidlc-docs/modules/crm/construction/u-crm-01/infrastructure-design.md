# U-CRM-01 Infrastructure Design

**Title:** Module foundation, data model, references, settings, RLS and catalog
**Date:** 2026-12-19

- Projects `Erp.Crm`, `Erp.Crm.Application`, `Erp.Crm.Infrastructure`; shared `ErpDbContext` with CRM DbSets; `CrmModelConfiguration` indexes/checks; migration `20261218204043_CrmQuotationsModule` adds tables/RLS/indexes.
- `DbSeeder.Crm` seeds permissions/roles/module manifest/entitlement/localization/templates; `ErpPermissionDefinitionProvider` picks up permission constants; `/api/app/crm` entitlement gate checks module enablement.

BMAD agent: Amelia
