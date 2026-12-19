# U-CRM-02 NFR Requirements

**Title:** Deals and Draft quotations, calculation, snapshots and versioning
**Date:** 2026-12-19

- Correctness: totals decimal(18,2), hash deterministic/order-independent.
- Security: ownership checked on every nested route; validation stable codes 422/409/404.
- Auditability: create/update/line/refresh/version actions audited.
- Performance: server-side paging/sorting with indexed deal/quotation fields.

BMAD agent: Amelia
