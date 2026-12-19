# U-CRM-01 Functional Design

**Title:** Module foundation, data model, references, settings, RLS and catalog
**Stories:** US-CRM-001..004
**Date:** 2026-12-19

- Tenant-scoped CRM module manifest/entitlement `crm.quotations`, roles `CrmSalesperson`/`CrmSalesDirector`/`CrmAdmin` and permission catalog are seeded idempotently.
- Reference masters (customers, products, price lists, price-list items with versions/effective dates, salespeople linked to core User/TenantMembership) support authorized CRUD, unique code conflicts and validation.
- CRM settings (9 settings + optional sole-director self-approval guard) are read/updated by CRM Admin, validated and audited; defaults apply when not overridden.
- All CRM entities carry TenantId, EF global filter and SQL Server RLS filter/block predicates; cross-tenant reads/writes return 404 or are blocked at DB.

BMAD agent: Amelia
