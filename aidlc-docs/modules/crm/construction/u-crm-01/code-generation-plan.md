# U-CRM-01 Code Generation Plan

**Title:** Module foundation, data model, references, settings, RLS and catalog
**Stories:** US-CRM-001..004
**Date:** 2026-12-19

## Steps
1. Tenant-scoped CRM module manifest/entitlement `crm.quotations`, roles `CrmSalesperson`/`CrmSalesDirector`/`CrmAdmin` and permission catalog are seeded idempotently.
2. Reference masters (customers, products, price lists, price-list items with versions/effective dates, salespeople linked to core User/TenantMembership) support authorized CRUD, unique code conflicts and validation.
3. CRM settings (9 settings + optional sole-director self-approval guard) are read/updated by CRM Admin, validated and audited; defaults apply when not overridden.
4. All CRM entities carry TenantId, EF global filter and SQL Server RLS filter/block predicates; cross-tenant reads/writes return 404 or are blocked at DB.

## Tests / Verification
- CrmReferenceSettingsApiTests (2 facts)
- CrmArchitectureTests (4 facts)
- Unit PolicyTests cache TTL update
- CRM architecture test verifies RLS predicates for all 14 tables and catalog registration

## Acceptance Evidence
Implementation and test results are recorded in `construction/crm-implementation-evidence.md` and `construction/build-and-test/build-test-report.md`.

BMAD agent: Amelia
