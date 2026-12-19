# ADR-0001 - CRM as a Tenant-Scoped ERP Module (D-CRM-01)

**Status:** Accepted (2026-12-19, Product Owner directive confirmed D-CRM-01; supersedes spec D-01/OQ-02 standalone assumption). **Author:** Winston.

## Context
Specification Revision 0.2 assumed standalone single-company deployment (D-01), while Product Owner directed adding CRM as a module of the existing multi-tenant ERP_net_23 and deploying/testing on its test server.

## Decision
Implement CRM as `crm.quotations` module inside ERP_net_23 with local CRM reference masters (`CrmCustomers`, `CrmProducts`, `CrmPriceLists`, `CrmPriceListItems`, `CrmSalespeople` linked to existing `User`/`TenantMembership`), tenant-scoped every table (`TenantId`, EF filter, SQL RLS filter/block), module manifest/entitlement `module:crm.quotations`, roles `CrmSalesperson`/`CrmSalesDirector`/`CrmAdmin`, reuse of core identity/RBAC/ABAC/localization/audit/email outbox/PDF/numbering/configuration/caching/bulk import.

## Consequences
Spec's standalone D-01/OQ-02 deviation is explicit; all routes require tenant context; cross-tenant returns 404; no duplicate credential store; additive migration/seed; integration/deploy tests on DEMO/DEMO2; future customer/product/employee masters can migrate via contracts.

BMAD agent: Winston
