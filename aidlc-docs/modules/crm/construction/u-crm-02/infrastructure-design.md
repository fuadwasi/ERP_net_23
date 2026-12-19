# U-CRM-02 Infrastructure Design

**Title:** Deals and Draft quotations, calculation, snapshots and versioning
**Date:** 2026-12-19

- Repository interfaces one per aggregate root (`ICrmDealRepository`, `ICrmQuotationRepository`, target reference repos) implemented in CRM Infrastructure.
- `CrmService.Deals.cs`, `CrmService.Quotations.cs`, pure `CrmPolicies.cs`, `EndpointsCrm.cs`; cache only reference/settings metadata.

BMAD agent: Amelia
