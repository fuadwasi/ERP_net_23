# U-CRM-03 Code Generation Plan

**Title:** Send, approval loop, validity/expiry, rejection/withdrawal, audit history
**Stories:** US-CRM-014..019
**Date:** 2026-12-19

## Steps
1. Send validates Draft/Open deal/lines; strictly > BDT 100,000 requires Director approval bound to current ContentHash; pending/rejected/invalidated/stale send returns 409 stable codes.
2. Submit-for-approval creates append-only approval records; reject requires comment; resubmission adds new record; creator cannot approve own quotation (`APPROVER_IS_CREATOR`) unless audited sole-director setting/override with explicit reason and no other active Director.
3. Any Draft content change invalidates prior approval; refresh-prices apply invalidates approval; send is idempotent with `Idempotency-Key`.
4. ValidUntil = SentAt + 15?24h; mandatory hosted `CrmExpiryJob` idempotently expires Sent quotes and queues 3-day notices with dedupe; synchronous check refuses expired acceptance; reject/withdraw/discard require notes/reasons; history/audit projections exposed.

## Tests / Verification
- CrmQuotationLifecycleApiTests approval/SoD/stale/idempotency
- CrmAcceptanceExpiryApiTests expiry synchronous/job/notices/reject/withdraw/discard
- Unit CrmPolicyTests approval/validity

## Acceptance Evidence
Implementation and test results are recorded in `construction/crm-implementation-evidence.md` and `construction/build-and-test/build-test-report.md`.

BMAD agent: Amelia
