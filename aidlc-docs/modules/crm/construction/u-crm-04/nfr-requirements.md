# U-CRM-04 NFR Requirements

**Title:** Acceptance, atomic deal win, Lost race, concurrency and idempotency
**Date:** 2026-12-19

- Atomicity/Consistency: UPDLOCK/ROWLOCK on CrmDeals within transaction; filtered unique accepted-per-deal index.
- Security/idempotency: evidence and key checks server-side; no duplicate effects on retry.
- Auditability: accepted, won and each cancellation audit share one correlation ID.

BMAD agent: Amelia
