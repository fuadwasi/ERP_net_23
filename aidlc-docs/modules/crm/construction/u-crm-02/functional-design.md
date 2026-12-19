# U-CRM-02 Functional Design

**Title:** Deals and Draft quotations, calculation, snapshots and versioning
**Stories:** US-CRM-006..013
**Date:** 2026-12-19

- Deals require active customer/owner/expected amount; list filters stage/customer/search with Director all-tenant vs Salesperson own scoping and paging default 50/max 200.
- Deal update is Open-only; manual Won returns `DEAL_WON_BY_ACCEPTANCE_ONLY`; Lost requires valid reason (`Other` requires text); Director reassignment requires active owner and reason.
- Draft quotations accept lines with integer quantity >=1, ignore client price, snapshot product/price-list/version/unit price, compute line/quotation totals and deterministic content hash server-side.
- Explicit refresh-prices previews/applies changes; removed price-list products keep snapshots and surface non-blocking warnings; versions are sequential and never reused.

BMAD agent: Amelia
