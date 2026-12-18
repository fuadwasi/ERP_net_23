# U-CRM-04 Functional Design

**Title:** Acceptance, atomic deal win, Lost race, concurrency and idempotency
**Stories:** US-CRM-020..022
**Date:** 2026-12-19

- Acceptance requires Sent/unexpired quotation/Open deal/evidence (reference or uploaded document)/valid channel; sets quotation Accepted, deal Won and WonQuotationId, cancels other Draft/Sent versions `AcceptedOtherVersion` (Expired remains Expired) atomically in one transaction under deal row lock.
- Any failure rolls back all changes; concurrent accepts serialize with one success and loser 409 `DEAL_ALREADY_CLOSED`; Lost uses same deal lock and finalizes Sent -> Withdrawn `DealLost`, Draft -> Cancelled `DealLost`; Lost is final (`REOPEN_NOT_ALLOWED`).
- Idempotency keys are scoped `(TenantId, Key, OperationScope, ActorUserId)` for 30 days; same request replays original response without duplicate win/audit/email; same key different request 409 `IDEMPOTENCY_KEY_REUSED`; expired rows are overwritten.

BMAD agent: Amelia
