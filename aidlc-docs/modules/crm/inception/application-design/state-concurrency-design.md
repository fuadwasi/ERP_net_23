# CRM State, Concurrency, Expiry & Idempotency Design

**Author:** Winston (System Architect, BMAD)  **Date:** 2026-12-19
**Status:** Design batch draft for `bmad-review`/`agy` verification

## State Machine (named actions only)
- `QuotationStatus`: Draft, Sent, Accepted, Rejected, Expired, Withdrawn, Cancelled. `ApprovalStatus`: NotRequired, Pending, Approved, Rejected. `DealStage`: Open, Won, Lost.
- Draft: edit/add/remove lines (`Draft->Draft`, recalculates totals/hash; content edit invalidates approval), submit-for-approval (`ApprovalStatus Pending` only if total > threshold or explicitly allowed), approve/reject approval (Director not creator), send (lines present, not closed, approval satisfied/current hash), discard (`Cancelled` DiscardedDraft), deal Lost -> Cancelled DealLost, other accepted -> Cancelled AcceptedOtherVersion.
- Sent: accept (unexpired/open/evidence -> Accepted), reject note -> Rejected, withdraw reason -> Withdrawn, expire at ValidUntil -> Expired, other accepted -> Cancelled AcceptedOtherVersion, deal Lost -> Withdrawn DealLost. Final states immutable; create-version copies lines into new Draft with next sequential version never reused; no generic status mutation route.
- Deal: create Open; update Open details only; reassign Director active owner with reason; mark Lost requires valid controlled reason (`Other` text); Lost final (`REOPEN_NOT_ALLOWED`); Won only via acceptance setting `WonQuotationId`; manual Won -> 409 `DEAL_WON_BY_ACCEPTANCE_ONLY`.

## Concurrency & Atomicity
- Acceptance: `IUnitOfWork.ExecuteInTransactionAsync`; begin transaction; lock deal row via SQL `SELECT ... WITH (UPDLOCK, ROWLOCK)` (or EF transaction + explicit lock query); validate deal Open and no accepted quote; validate quote Sent/unexpired/evidence; update quote Accepted + evidence, deal Won/WonQuotationId, other Draft/Sent versions Cancelled (`AcceptedOtherVersion`; Expired unchanged); append audit rows with one correlation ID; save + commit; rollback on any failure. Simultaneous accepts serialize; loser returns 409 `DEAL_ALREADY_CLOSED`; filtered unique index on accepted quote per deal enforces DB invariant.
- Lost: same deal row lock; validate reason; set Lost fields; Sent -> Withdrawn DealLost, Draft -> Cancelled DealLost; audit; commit; concurrent acceptance vs Lost first commit wins, loser refused.
- Send: lock quotation row; recheck Draft/open deal/lines/approval/hash; set Sent/SentBy/SentAt/ValidUntil; audit/outbox; commit. Draft edit concurrent with approve/send uses RowVersion/transaction to prevent stale send; stale hash -> `APPROVAL_STALE`.
- Rollback tests inject failure after quotation update before cancellations and assert full rollback.

## Expiry & Validity
- `ValidUntilUtc = SentAtUtc.AddHours(360)` (15×24h exact UTC). Acceptance synchronously checks `clock.UtcNow >= ValidUntilUtc` -> 409 `QUOTATION_EXPIRED`; deal stays Open; no reliance on job.
- Scheduled expiry service/job (`CrmExpiryJob` method callable from hosted service/test) scans Sent due quotes, locks/updates each Sent -> Expired once (`ExpiredAtUtc`), audits `System`, queues 3-day notice once via `CrmNoticeLog` dedupe; rerunning is idempotent (no duplicate transition/audit/notice). Expiring-soon list uses `ValidUntilUtc > now && ValidUntilUtc <= now+days*24h`; owned/sales scope. Settings changes never rewrite already-sent quote `ValidUntilUtc`/approval history (BR-22).
- Timezone: store UTC; dashboard converts `WonAtUtc`/`AcceptedAtUtc`/`SentAtUtc`/`LostAtUtc` to Asia/Dhaka calendar month boundaries (UTC+6).

## Idempotency
- Table `CrmIdempotencyKeys`: unique `(TenantId, Key, OperationScope, ActorUserId)`; fields RequestHash (method+path/resourceId+canonical body), StatusCode, ResponseJson, ExpiresAtUtc=now+30d.
- On send/accept/approve with `Idempotency-Key`: lookup unexpired row; if exists and RequestHash same -> return stored status/body without re-executing; if exists different hash -> 409 `IDEMPOTENCY_KEY_REUSED`; if absent execute, save result in same transaction/after commit with unique handling; expired treat as absent/cleanup. Same key different quotation/request triggers conflict; same key same quotation replays.
- Result persisted atomically with action so retries after success replay original and no duplicate audit/email/win.

## Approval Invalidation & Edge Semantics (Addendum)
- Track prior approval state: any Draft content edit after an Approved/Rejected/Pending approval marks approval invalidated (`ApprovalStatus` reset/NotRequired plus `LastApprovalInvalidated=true` or pending records superseded). Sending an invalidated quote returns 409 `APPROVAL_STALE` or `APPROVAL_REQUIRED` (even if new total <=100,000) and submit-for-approval is allowed; exactly 100,000 new unapproved Draft still NotRequired.
- `POST /approve` requires optional/current `expectedContentHash` (or compares approval record hash to current quote `ContentHash`); mismatch returns 409 `APPROVAL_STALE` (E-08).
- `refresh-prices?apply=true` recalculates hash and invalidates approval; Draft send with removed product returns non-blocking warnings in quote detail/send response (FR-QUO-015/E-04).
- `create-version` requires `DealStage == Open` (otherwise 409/404) and new Draft `ApprovalStatus=NotRequired`; `PATCH /deals/{id}` on Lost/Won refuses stage/reopen (`REOPEN_NOT_ALLOWED`/`DEAL_WON_BY_ACCEPTANCE_ONLY`).
- Lost vs accept race: loser returns 409 `DEAL_ALREADY_CLOSED`; Lost commits Withdrawn `DealLost` for Sent and Cancelled `DealLost` for Draft.
- `E-19` self-approval sole-director override requires no other active `CrmSalesDirector` in tenant, setting enabled, and explicit audited reason; otherwise `APPROVER_IS_CREATOR`.

BMAD agent: Winston
