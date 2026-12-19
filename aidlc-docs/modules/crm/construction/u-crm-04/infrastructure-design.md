# U-CRM-04 Infrastructure Design

**Title:** Acceptance, atomic deal win, Lost race, concurrency and idempotency
**Date:** 2026-12-19

- Raw parameterized row-lock queries in `CrmDealRepository`/`CrmQuotationRepository`; `CrmIdempotencyRepository`; `ExecuteIdempotentTransactionalAsync` persists idempotency result in same transaction.

BMAD agent: Amelia
