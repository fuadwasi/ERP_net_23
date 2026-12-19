# ADR-0002 - Snapshot Pricing, Content-Hash Approval, Expiry & Atomic Acceptance

**Status:** Accepted. **Author:** Winston.

## Decision
- Persist unit price/product snapshots per line; server computes totals; explicit Draft-only refresh-prices preview/apply; Sent/final immutable; versions sequential never reused.
- Approval threshold strictly > BDT 100,000; approval bound to deterministic ContentHash; any Draft content edit invalidates approval; no creator self-approval by default (optional audited setting false).
- `ValidUntilUtc = SentAtUtc + 15×24h`; acceptance checks synchronously; expiry job idempotent safety net.
- Acceptance uses transaction + deal row lock, evidence requirement, atomically marks quote Accepted/deal Won/cancels other Draft/Sent versions; rollback on failure; concurrent acceptance/Lost serialize; Lost final; manual Won refused; 30-day scoped idempotency keys for send/accept/approve.

## Consequences
DB constraints/indexes (unique version, filtered unique Accepted per deal, checks) + real SQL concurrency/rollback/idempotency tests; settings never rewrite history; BR-01..22 trace verified.

BMAD agent: Winston
