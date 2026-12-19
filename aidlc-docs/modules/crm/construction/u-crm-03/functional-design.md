# U-CRM-03 Functional Design

**Title:** Send, approval loop, validity/expiry, rejection/withdrawal, audit history
**Stories:** US-CRM-014..019
**Date:** 2026-12-19

- Send validates Draft/Open deal/lines; strictly > BDT 100,000 requires Director approval bound to current ContentHash; pending/rejected/invalidated/stale send returns 409 stable codes.
- Submit-for-approval creates append-only approval records; reject requires comment; resubmission adds new record; creator cannot approve own quotation (`APPROVER_IS_CREATOR`) unless audited sole-director setting/override with explicit reason and no other active Director.
- Any Draft content change invalidates prior approval; refresh-prices apply invalidates approval; send is idempotent with `Idempotency-Key`.
- ValidUntil = SentAt + 15?24h; mandatory hosted `CrmExpiryJob` idempotently expires Sent quotes and queues 3-day notices with dedupe; synchronous check refuses expired acceptance; reject/withdraw/discard require notes/reasons; history/audit projections exposed.

BMAD agent: Amelia
