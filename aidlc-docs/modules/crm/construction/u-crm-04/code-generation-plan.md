# U-CRM-04 Code Generation Plan

**Title:** Acceptance, atomic deal win, Lost race, concurrency and idempotency
**Stories:** US-CRM-020..022
**Date:** 2026-12-19

## Steps
1. Acceptance requires Sent/unexpired quotation/Open deal/evidence (reference or uploaded document)/valid channel; sets quotation Accepted, deal Won and WonQuotationId, cancels other Draft/Sent versions `AcceptedOtherVersion` (Expired remains Expired) atomically in one transaction under deal row lock.
2. Any failure rolls back all changes; concurrent accepts serialize with one success and loser 409 `DEAL_ALREADY_CLOSED`; Lost uses same deal lock and finalizes Sent -> Withdrawn `DealLost`, Draft -> Cancelled `DealLost`; Lost is final (`REOPEN_NOT_ALLOWED`).
3. Idempotency keys are scoped `(TenantId, Key, OperationScope, ActorUserId)` for 30 days; same request replays original response without duplicate win/audit/email; same key different request 409 `IDEMPOTENCY_KEY_REUSED`; expired rows are overwritten.

## Tests / Verification
- CrmAcceptanceExpiryApiTests valid acceptance/idempotent replay/key reuse/atomic cancellation
- CrmAcceptanceExpiryApiTests concurrent accept 200/409 exactly one winner
- CrmQuotationLifecycleApiTests Lost/DealLost/REOPEN/finality

## Acceptance Evidence
Implementation and test results are recorded in `construction/crm-implementation-evidence.md` and `construction/build-and-test/build-test-report.md`.

BMAD agent: Amelia
