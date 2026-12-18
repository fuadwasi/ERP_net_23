# CRM Quotations & Deal Management: Complete Requirements Specification

**Edition:** Compiled. Revision 0.2 is the governing text. Revision 1.0 is carried in full in Appendix Z for traceability. Where they differ, 0.2 governs.
**Module:** CRM. **Project:** Project 3, Quotations. **Business example:** Acme Furniture.
**Currency:** Bangladeshi Taka (৳ / BDT). **Time basis:** UTC storage; business dates, expiry and reporting months in Asia/Dhaka (UTC+6).
**Status:** Draft for review. Two decisions (D-01 deployment, D-02 acceptance) are assumed and must be confirmed before design.

---

## 0. Document Control

### 0.1 Revision history

| Version | Change |
|---|---|
| 1.0 | Full requirements draft expanded from the question paper. Kept verbatim in Appendix Z. |
| 0.2 | Corrected lifecycle gaps, promoted mandatory behaviour, fixed inconsistencies, added missing features, completed tests and decisions. Carries forward the scenarios, configuration, multi-tenancy option, localisation, implementation recommendations and source limitations from 1.0. |

### 0.2 Reading guide

- **[MANDATORY]** Stated in the question paper, or required for the paper's rules to hold. Every mandatory item has a test.
- **[RECOMMENDED]** Technical or operational detail that is not essential to the brief.
- **[ASSUMED]** A default chosen so design can proceed. Listed in section 16 for confirmation.
- Requirement IDs are stable and are never reused.

---

## 1. Purpose and Scope

This specification defines the CRM Quotations and Deal Management module. Salespeople create deals, prepare quotations from a price list, send them to customers, and manage versions. A deal is Won only when a customer accepts a quotation. Directors approve high-value quotations and see monthly results.

The question paper asks for an API, a database and a simple screen. Scope is limited to what the paper requires, plus the recommendations listed here and marked as such.

**[ASSUMED] D-01 Deployment.** This module is a standalone build for one company, Acme Furniture. It has no tenant column and does not depend on an ERP platform. Multi-tenant ERP deployment is described in section 4.4 as an alternative.

---

## 2. Source Traceability

Every mandatory item in the question paper maps to requirements in this document. Appendix A gives the full mapping.

| Paper item | Summary | Covered by |
|---|---|---|
| 01 Record | Deal with customer, salesperson, expected amount; quotation lines from price list with total | 8.1, 8.2 |
| 02 Check | Quantity at least 1; price kept when price list changes | 8.2 |
| 03 Flow | Draft, Sent, then Accepted, Rejected or Expired; sent quotations immutable | 8.3, 9.1 |
| 04 Find | List deals by stage and customer; see all versions | 8.8 |
| 05 Access | Salesperson sees own deals only; above ৳1,00,000 needs Director approval | 5, 8.4 |
| 06 Time | Sent quotation valid 15 days, then Expired and not acceptable | 8.5 |
| 07 Numbers | Director sees deals won this month, their total, accepted versus sent | 8.9, 15 |
| 08 History | Acceptance wins the deal and cancels other quotations atomically; no manual Won; Lost needs reason; audit | 8.6, 8.7, 8.12 |

---

## 3. Goals and Success Criteria

### 3.1 Goals

1. A deal is Won only by accepted quotation, never by a salesperson's judgement.
2. Sent quotations cannot change after the customer has seen them.
3. Prices offered are kept exactly as quoted.
4. High-value quotations are approved before they are sent.
5. Acceptance after expiry is impossible.
6. The Director sees reliable monthly figures.
7. Every change is traceable to a person and time.

### 3.2 Success criteria

The module is acceptable when every test in section 14 passes, every mandatory item in section 8 is implemented, and the Director's monthly figures match the seed scenario in section 15.

---

## 4. Scope

### 4.1 In scope

Deal create, list, detail, update and Lost. Customer and salesperson association. Product selection from a price list. Quotation header and lines with quantity validation and totals. Unit price snapshots. Lifecycle and versioning. Approval for high-value quotations. 15-day validity and expiry. Acceptance, rejection and withdrawal. Atomic win and cancellation. Search and version history. Director dashboard. Printable quotation (PDF). Notifications. Ownership-based access. Audit history. API, database and simple screen.

### 4.2 Out of scope

Invoices, payments, delivery, stock, discounts, taxes. Per-line price overrides by salespeople. Multi-currency. Customer self-service portal (deferred; see D-02). Payroll, lead generation, marketing, customer service.

The module may calculate totals from prices and quantities. It must not calculate discounts or taxes.

### 4.3 Reference data

**[ASSUMED] D-01.** Customers, salespeople, products and price lists are maintained in this module's reference tables, through a simple administrator screen or import. The module reads them and never silently changes them.

### 4.4 Alternative: multi-tenant ERP deployment

**[RECOMMENDED, only if D-01 changes]** If Acme is part of a multi-tenant ERP:

- Scope every deal, quotation, line, approval and audit event to a tenant.
- Prevent cross-tenant reads and writes, and return 404 for other tenants' records.
- Take tenant context from the authenticated session, never from a client field.
- Apply tenant isolation to background expiry jobs and reporting.
- Use the ERP's authoritative Customer, Employee, Product and Price List masters where available. Avoid duplicate master records.
- Follow the ERP's Bangla and English localisation approach (section 12, NFR-16).

---

## 5. Actors and Permissions

### 5.1 Actors

- **Salesperson:** works on own deals only.
- **Sales Director:** approves high-value quotations, sees all deals and reports, can reassign deals.
- **Admin:** maintains reference data and settings. Not a sales role; cannot see or change deals unless also granted a sales role.
- **System:** computes totals, enforces rules, runs expiry, writes audit events.

**[RECOMMENDED]** Separation of duties: a person cannot approve a quotation they created. If the Director is the only approver, the rule is waived only by an explicit, audited setting (OQ-07).

### 5.2 Permission matrix

Key: **A** allowed; **Own** only on own deals; **-** not allowed; **R** read only; **Req** a second person must approve.

| Action | Salesperson | Sales Director | Admin | System |
|---|---|---|---|---|
| Create deal | Own (as owner) | A | - | - |
| View deal and quotations | Own | A | - | - |
| Edit deal details | Own, Open only | A | - | - |
| Mark Lost with reason | Own, Open | A | - | Validate reason |
| Mark Won by hand | - | - | - | Never |
| Reassign deal owner | - | A | - | Validate owner active |
| Create and edit Draft quotation | Own | A | - | Validate |
| Add or change lines (Draft) | Own | A | - | Price from list |
| Submit for approval | Own | A | - | Evaluate threshold |
| Approve or reject approval | - | A (not own) | - | Enforce separation |
| Send quotation | Own, when eligible | A, when eligible | - | Enforce |
| Record acceptance | Own, with evidence | A | - | Enforce |
| Record rejection | Own | A | - | Enforce |
| Withdraw sent quotation | Own | A | - | Enforce |
| Discard Draft | Own | A | - | Enforce |
| Create new version | Own | A | - | Copy lines |
| Download PDF (sent versions) | Own | A | - | Generate |
| View Director dashboard | - | A | - | Calculate |
| View audit history | Own records, R | A | - | Record |
| Maintain customers, products, price lists | - | - | A | Validate |
| Change settings | - | - | A (audited) | Enforce |

---

## 6. Core Concepts

### 6.1 Deal

| Field | Rule |
|---|---|
| DealId | Required, unique. Shown as a readable reference such as `DL-2026-000123`. |
| CustomerId | Required; must exist and be active. |
| OwnerId (salesperson) | Required; must be an active salesperson. |
| ExpectedAmount | Required, zero or more, BDT. Estimate only; never used for reporting won value. |
| Stage | `Open`, `Won` or `Lost`. Set only by the system (Won) or by the Lost action. |
| WonAt, WonQuotationId | Set together, only on acceptance. |
| LostAt, LostBy, LostReasonCode, LostReasonText | Set together, only on Lost. Reason is required (section 8.7). |
| Created, Updated (at and by) | System-set. |

**[RECOMMENDED]** Optional deal title, expected close date and notes. The deal reference is generated, never typed.

### 6.2 Quotation

| Field | Rule |
|---|---|
| QuotationId | Required, unique. |
| DealId | Required. |
| VersionNumber | Sequential within the deal, never reused. Unique (DealId, VersionNumber). |
| Status | `Draft`, `Sent`, `Accepted`, `Rejected`, `Expired`, `Withdrawn`, `Cancelled` (section 9). |
| ApprovalStatus | `NotRequired`, `Pending`, `Approved`, `Rejected` (section 6.5). |
| TotalAmount | Sum of line totals. System-calculated, never trusted from the client. |
| Currency | `BDT` in v1. |
| ContentHash | Hash of lines, prices, quantities and total. Binds approval to the exact content. |
| SentAt, SentBy | Required once Sent. |
| ValidUntil | SentAt + 15 days (section 8.5). |
| AcceptedAt, AcceptedBy, AcceptanceEvidence | Required once Accepted. |
| RejectedAt, RejectedBy, RejectionNote | Required once Rejected. |
| WithdrawnAt, WithdrawnBy, WithdrawalReason | Required once Withdrawn. |
| CancelledAt, CancelReason | Required once Cancelled. CancelReason: `AcceptedOtherVersion`, `DiscardedDraft`, `DealLost`. |
| ExpiredAt | Set by the expiry check. |

### 6.3 Quotation line

| Field | Rule |
|---|---|
| LineId | Required. |
| QuotationId | Required. |
| ProductId | Required; must exist in the price list used. |
| ProductCodeSnapshot, ProductNameSnapshot | Copied at line creation. |
| PriceListId, PriceListVersion | Copied at line creation (FR-QUO-012). |
| Quantity | Integer, at least 1 (D-05). |
| UnitPriceSnapshot | Decimal(18,2). Copied from the price list when the line is added. Never editable by a salesperson. |
| LineTotal | Quantity × UnitPriceSnapshot. System-calculated. |

### 6.4 Approval record

One table, `CrmQuotationApproval`, holds each approval request and decision: QuotationId, ContentHash, RequestedBy, RequestedAt, Decision (`Pending`, `Approved`, `Rejected`), DecidedBy, DecidedAt, Comment. The quotation's ApprovalStatus is derived from the latest record.

### 6.5 Enumerations

| Enumeration | Values | Meaning |
|---|---|---|
| QuotationStatus | Draft, Sent, Accepted, Rejected, Expired, Withdrawn, Cancelled | See section 9. |
| ApprovalStatus | NotRequired, Pending, Approved, Rejected | Approval state of the current content. |
| DealStage | Open, Won, Lost | Deal outcome. Intermediate stages are out of v1 (OQ-09). |
| CancelReason | AcceptedOtherVersion, DiscardedDraft, DealLost | Why a quotation was cancelled. |
| LostReasonCode | PriceTooHigh, CustomerChoseCompetitor, ProjectPostponed, NoResponse, Other | Controlled list for reporting. Free text required when Other. |
| WithdrawalReason | Free text, required | Why a Sent quotation was withdrawn. |

### 6.6 Versioning rule

A Sent, Accepted, Rejected, Expired, Withdrawn or Cancelled quotation is never edited. A revision is a new version, created by copying lines from an existing version into a new Draft.

---

## 7. Business Rules

| ID | Rule |
|---|---|
| BR-01 | Every deal has a customer, an active owner and an expected amount. |
| BR-02 | A salesperson sees and changes only their own deals and their quotations. |
| BR-03 | A quotation belongs to exactly one deal. |
| BR-04 | Every line quantity is an integer of at least 1. |
| BR-05 | Line total = quantity × unit price snapshot. Quotation total = sum of line totals. |
| BR-06 | A unit price is copied from the price list when the line is added and never changes afterwards. Price-list changes do not alter existing lines. |
| BR-07 | Draft quotations may be edited by authorised users. Sent and later-state quotations are immutable. |
| BR-08 | A revision of a non-Draft quotation is a new version. |
| BR-09 | A new quotation starts as Draft. Its ApprovalStatus is NotRequired, or Pending once submitted above the threshold. |
| BR-10 | A quotation with total strictly above ৳1,00,000 (100,000) needs Director approval of its current content before it can be sent. Exactly 100,000 does not need approval. |
| BR-11 | Any change to an approved Draft's content invalidates the approval. The quotation must be approved again, whatever its new total. |
| BR-12 | A Sent quotation is valid for 15 days from SentAt and then becomes Expired. |
| BR-13 | An expired, withdrawn, rejected or cancelled quotation can never be accepted. |
| BR-14 | Acceptance of a quotation sets the deal to Won, records the accepted quotation on the deal, and cancels all other non-final quotations of the same deal. |
| BR-15 | Acceptance, deal Won and cancellations are one atomic operation. |
| BR-16 | A deal can never be set to Won by any action other than acceptance. |
| BR-17 | A deal can be marked Lost only with a reason. |
| BR-18 | A Lost deal is final in v1. Its open quotations are withdrawn or cancelled automatically (section 8.7). |
| BR-19 | Every create, change, decision and state transition records actor and time. |
| BR-20 | The Director dashboard shows current-month won deals, won value and accepted versus sent counts, using the definitions in section 15. |
| BR-21 | Historical quotations are never recalculated from the current price list. |
| BR-22 | Settings changes never rewrite the expiry or approval history of quotations already sent. |

---

## 8. Functional Requirements

### 8.1 Deals

| ID | Label | Requirement |
|---|---|---|
| FR-DEAL-001 | MANDATORY | Create a deal with customer, owner and expected amount. |
| FR-DEAL-002 | MANDATORY | Store the owner on every deal. |
| FR-DEAL-003 | MANDATORY | Store the expected amount. |
| FR-DEAL-004 | MANDATORY | List deals filtered by stage. |
| FR-DEAL-005 | MANDATORY | List deals filtered by customer. |
| FR-DEAL-006 | MANDATORY | Enforce salesperson ownership in the API, not only in the UI. |
| FR-DEAL-007 | MANDATORY | Mark a deal Lost only with a reason. |
| FR-DEAL-008 | MANDATORY | No endpoint sets a deal to Won except acceptance. |
| FR-DEAL-009 | MANDATORY | Reassign a deal owner: Director only, with reason, audited. Owner must be active. |
| FR-DEAL-010 | RECOMMENDED | Show ownership and stage history to authorised users. |
| FR-DEAL-011 | RECOMMENDED | Show a variance between expected amount and the accepted quotation total. |

### 8.2 Quotation creation and calculation

| ID | Label | Requirement |
|---|---|---|
| FR-QUO-001 | MANDATORY | Create a Draft quotation for an own deal. |
| FR-QUO-002 | MANDATORY | Select products from the price list. |
| FR-QUO-003 | MANDATORY | Set a quantity per line. |
| FR-QUO-004 | MANDATORY | Reject any quantity below 1 with a field-specific error. |
| FR-QUO-005 | MANDATORY | Store the unit price snapshot on each line. |
| FR-QUO-006 | MANDATORY | Line total = quantity × snapshot price. |
| FR-QUO-007 | MANDATORY | Quotation total = sum of line totals. |
| FR-QUO-008 | MANDATORY | Totals are computed on the server; client totals are ignored. |
| FR-QUO-009 | MANDATORY | Edit Draft quotations. |
| FR-QUO-010 | MANDATORY | Reject every edit to a non-Draft quotation. |
| FR-QUO-011 | MANDATORY | Refuse to send a quotation with no lines. |
| FR-QUO-012 | MANDATORY | Record the price-list ID and version used for each line. |
| FR-QUO-013 | MANDATORY | A salesperson cannot type or change a unit price. |
| FR-QUO-014 | RECOMMENDED | An explicit "Refresh prices" action on a Draft re-reads prices and shows the differences before saving. Prices are never refreshed silently. |
| FR-QUO-015 | RECOMMENDED | If a product is removed from the price list after a line was added, the line stays, the quotation can still be sent, and the user is warned. |

### 8.3 Lifecycle and versioning

| ID | Label | Requirement |
|---|---|---|
| FR-LIFE-001 | MANDATORY | New quotations start as Draft. |
| FR-LIFE-002 | MANDATORY | A Draft becomes Sent only after send checks and any required approval. |
| FR-LIFE-003 | MANDATORY | A Sent quotation is immutable: lines, quantities, prices, totals and customer-facing content. |
| FR-LIFE-004 | MANDATORY | A revision is a new version under the same deal. |
| FR-LIFE-005 | MANDATORY | Show every version of a deal with its number and status. |
| FR-LIFE-006 | MANDATORY | A Sent quotation can be marked Rejected by the salesperson with a rejection note, or by the Director. |
| FR-LIFE-007 | MANDATORY | A Sent quotation becomes Expired after 15 days (section 8.5). |
| FR-LIFE-008 | MANDATORY | Status changes happen only through named actions; there is no generic status update. |
| FR-LIFE-009 | RECOMMENDED | "Create new version" copies lines from a chosen version into a new Draft. The old version is unchanged. |
| FR-LIFE-010 | RECOMMENDED | Version numbers are assigned by the system and are never reused. |
| FR-LIFE-011 | RECOMMENDED | Discard a Draft that was never sent. It becomes Cancelled with reason DiscardedDraft; it is never hard-deleted. |
| FR-LIFE-012 | RECOMMENDED | Withdraw a Sent quotation before acceptance, with a required reason. It becomes Withdrawn and can no longer be accepted. |

### 8.4 Approval (high-value)

| ID | Label | Requirement |
|---|---|---|
| FR-APP-001 | MANDATORY | A quotation above ৳1,00,000 requires Director approval before it can be sent. |
| FR-APP-002 | MANDATORY | Block sending while approval is Pending or Rejected. |
| FR-APP-003 | MANDATORY | The Director can approve or reject a submitted quotation. |
| FR-APP-004 | MANDATORY | Record approver, decision, timestamp and comment. Rejection requires a comment. |
| FR-APP-005 | MANDATORY | Approval is bound to the ContentHash. Sending checks that the approved hash equals the current hash. |
| FR-APP-006 | MANDATORY | Any change to an approved Draft's content invalidates the approval (BR-11). |
| FR-APP-007 | MANDATORY | After a rejection, the salesperson revises the Draft and resubmits. Each submission is a new approval record. |
| FR-APP-008 | MANDATORY | The Director cannot approve a quotation they created (separation of duties, D-07). |
| FR-APP-009 | RECOMMENDED | The threshold is a controlled setting, initially 1,00,000 BDT, with the "strictly above" rule. Changes are audited and do not affect already-sent quotations. |
| FR-APP-010 | RECOMMENDED | Notify the Director when approval is requested, and the salesperson when it is decided. |

### 8.5 Validity and expiry

| ID | Label | Requirement |
|---|---|---|
| FR-EXP-001 | MANDATORY | A Sent quotation is valid for 15 days. |
| FR-EXP-002 | MANDATORY | ValidUntil = SentAt + 15 × 24 hours (D-03). |
| FR-EXP-003 | MANDATORY | Acceptance is refused once the current time is at or after ValidUntil. |
| FR-EXP-004 | MANDATORY | Expired status is applied when the expiry check runs. |
| FR-EXP-005 | MANDATORY | Acceptance checks expiry synchronously, so correctness does not depend on the scheduled job. |
| FR-EXP-006 | MANDATORY | Expiry processing is idempotent and safe to run more than once. |
| FR-EXP-007 | RECOMMENDED | Notify the salesperson 3 days before ValidUntil. |
| FR-EXP-008 | RECOMMENDED | An "expiring soon" filter on deal and quotation lists. |
| FR-EXP-009 | MANDATORY | Store all instants in UTC and display them in Asia/Dhaka. |

### 8.6 Acceptance, win and cancellation

| ID | Label | Requirement |
|---|---|---|
| FR-ACC-001 | MANDATORY | Record acceptance of a Sent, unexpired quotation (acceptance actor per D-02). |
| FR-ACC-002 | MANDATORY | Acceptance requires evidence: an evidence reference, such as an uploaded signed copy or a recorded customer message. |
| FR-ACC-003 | MANDATORY | Acceptance sets the quotation Accepted and the deal Won, in one transaction. |
| FR-ACC-004 | MANDATORY | Acceptance cancels every other Draft and Sent quotation on the deal, with reason AcceptedOtherVersion. |
| FR-ACC-005 | MANDATORY | The transaction locks the deal row, so concurrent acceptances on one deal serialise. At most one can succeed. |
| FR-ACC-006 | MANDATORY | Any failure rolls back everything. No partial state is visible. |
| FR-ACC-007 | MANDATORY | Acceptance is refused if the deal is Won or Lost, or a quotation is already Accepted. |
| FR-ACC-008 | MANDATORY | Acceptance and send accept an `Idempotency-Key` header. A retry with the same key and the same quotation returns the original result. The same key with a different quotation is refused. |
| FR-ACC-009 | MANDATORY | Record who accepted, when, the evidence reference, and the channel. |
| FR-ACC-010 | MANDATORY | A Lost deal cannot be accepted. Acceptance and Lost use the same deal lock; the first to commit wins, and the other is refused. |

### 8.7 Rejection, Lost and withdrawal

| ID | Label | Requirement |
|---|---|---|
| FR-REJ-001 | MANDATORY | Record a Sent quotation as Rejected, with a note. |
| FR-REJ-002 | MANDATORY | Mark a deal Lost with a reason from the controlled list. "Other" requires text. |
| FR-REJ-003 | MANDATORY | Refuse Lost with a blank or missing reason. |
| FR-REJ-004 | MANDATORY | Lost is final in v1. Reopening is not available (D-04). |
| FR-REJ-005 | MANDATORY | When a deal becomes Lost, its Sent quotations become Withdrawn with reason DealLost, in the same transaction. Draft quotations become Cancelled with reason DealLost. |
| FR-REJ-006 | RECOMMENDED | Preserve Lost reason, actor and time. |

### 8.8 Search and history

| ID | Label | Requirement |
|---|---|---|
| FR-FIND-001 | MANDATORY | Filter deals by stage. |
| FR-FIND-002 | MANDATORY | Filter deals by customer. |
| FR-FIND-003 | MANDATORY | Show every quotation version of a deal with its status. |
| FR-FIND-004 | MANDATORY | Ownership applies to search results as well as to single records. |
| FR-FIND-005 | RECOMMENDED | Each version shows lines, saved prices, total, status, sent date, expiry, approval and outcome. |
| FR-FIND-006 | RECOMMENDED | Server-side paging and sorting. |

### 8.9 Director dashboard

| ID | Label | Requirement |
|---|---|---|
| FR-DASH-001 | MANDATORY | Deals won this month (count). |
| FR-DASH-002 | MANDATORY | Total won value this month (BDT). |
| FR-DASH-003 | MANDATORY | Accepted quotations and sent quotations this month, as raw counts (for example, 7 of 18). |
| FR-DASH-004 | RECOMMENDED | Show a percentage, labelled as a same-month ratio, not a cohort conversion rate. |
| FR-DASH-005 | RECOMMENDED | Show Sent, unexpired quotations as outstanding pipeline value. |
| FR-DASH-006 | RECOMMENDED | Show Lost deals this month, grouped by LostReasonCode. |
| FR-DASH-007 | RECOMMENDED | Drill-down from every figure to the underlying deals and quotations. |
| FR-DASH-008 | MANDATORY | Month boundaries use Asia/Dhaka. |

Definitions are in section 15.

### 8.10 Printable quotation

| ID | Label | Requirement |
|---|---|---|
| FR-PDF-001 | RECOMMENDED | Generate a PDF for any Sent or later-state version. Draft versions show a DRAFT watermark and cannot be sent to a customer. |
| FR-PDF-002 | RECOMMENDED | The PDF shows company name, deal reference, version, date, validity date, customer, lines, quantities, unit prices, totals, and terms text from settings. |
| FR-PDF-003 | MANDATORY | The PDF is generated from stored snapshots, never from the current price list. |
| FR-PDF-004 | RECOMMENDED | Store the generated PDF with its ContentHash so a later copy can be checked. |

### 8.11 Notifications

| ID | Label | Requirement |
|---|---|---|
| FR-NOT-001 | RECOMMENDED | In-app notifications for approval requested, approval decided, deal Won, and expiry approaching. |
| FR-NOT-002 | RECOMMENDED | Email for the same events through an outbox table, with retry and dead-letter handling. |

### 8.12 Audit

| ID | Label | Requirement |
|---|---|---|
| FR-AUD-001 | MANDATORY | Record every deal and quotation change with actor, timestamp and action. |
| FR-AUD-002 | MANDATORY | Audit: deal create and update; owner and stage changes; Lost; quotation create and Draft edits; send; approval requests and decisions; rejection; withdrawal; discard; expiry; acceptance; win; cancellation of other quotations. |
| FR-AUD-003 | MANDATORY | Identify the acting user or system process. |
| FR-AUD-004 | MANDATORY | Audit rows are append-only for application users. |
| FR-AUD-005 | RECOMMENDED | Before and after values for material fields. |
| FR-AUD-006 | RECOMMENDED | A correlation ID links all audit rows from one request. |

---

## 9. Status Models and Workflows

### 9.1 Quotation status

| Status | Type | Meaning |
|---|---|---|
| Draft | Editable | Being prepared. Not visible to the customer. |
| Sent | Active | Sent to the customer. Immutable. Running its 15-day validity. |
| Accepted | Final | Customer accepted. Deal is Won. |
| Rejected | Final | Customer or Director rejected it. |
| Expired | Final | Validity ended without acceptance. |
| Withdrawn | Final | Salesperson withdrew a Sent quotation (before acceptance), or the deal was Lost. |
| Cancelled | Final | Draft discarded, another version was accepted, or the deal was Lost. |

No status is entered by a generic update. Each transition below is one named action.

### 9.2 Transition matrix

| From | Action | To | Conditions |
|---|---|---|---|
| (new) | Create | Draft | Own deal, Open |
| Draft | Edit lines | Draft | Own deal, Open. An approved Draft whose content changes loses its approval (BR-11). |
| Draft | Submit for approval | Draft (ApprovalStatus Pending) | Total above threshold; not created by the approver |
| Draft | Director approves | Draft (ApprovalStatus Approved) | Hash current; approver is not the creator |
| Draft | Director rejects approval | Draft (ApprovalStatus Rejected) | Comment required |
| Draft | Send | Sent | Lines present; ApprovalStatus NotRequired or Approved with current hash; deal Open |
| Draft | Discard | Cancelled (DiscardedDraft) | Never sent |
| Draft | Deal becomes Lost | Cancelled (DealLost) | Same transaction as Lost |
| Draft | Another version accepted | Cancelled (AcceptedOtherVersion) | Same transaction as acceptance |
| Sent | Accept | Accepted | Unexpired; deal Open; no other accepted; evidence present |
| Sent | Reject | Rejected | Note present |
| Sent | Withdraw | Withdrawn | Reason present; deal Open |
| Sent | Expire | Expired | Current time at or after ValidUntil |
| Sent | Another version accepted | Cancelled (AcceptedOtherVersion) | Same transaction as acceptance |
| Sent | Deal becomes Lost | Withdrawn (DealLost) | Same transaction as Lost |
| Accepted, Rejected, Expired, Withdrawn, Cancelled | Any | None | Final. A new version is created instead. |

### 9.3 Deal stage

- **Open:** the default. Editing, sending and quoting are allowed.
- **Won:** set only by acceptance (BR-16).
- **Lost:** set by the Lost action with a reason. Final in v1 (FR-REJ-004).

### 9.4 Quotation lifecycle

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Draft: edit lines
    Draft --> PendingApproval: submit (above threshold)
    PendingApproval --> Draft: approval rejected (note), revise and resubmit
    PendingApproval --> ApprovedDraft: Director approves current content
    ApprovedDraft --> Draft: content changed (approval invalidated)
    ApprovedDraft --> Sent: send
    Draft --> Sent: send (no approval needed)
    Draft --> Cancelled: discard / deal Lost / other version accepted
    Sent --> Accepted: customer accepts before ValidUntil
    Sent --> Rejected: rejected
    Sent --> Expired: 15 days elapse
    Sent --> Withdrawn: salesperson withdraws, or deal Lost
    Sent --> Cancelled: other version accepted
    Accepted --> [*]
    Rejected --> [*]
    Expired --> [*]
    Withdrawn --> [*]
    Cancelled --> [*]
```

Approval status is stored separately from the quotation status. The diagram shows it as a state for clarity.

### 9.5 Approval flow

```mermaid
flowchart TD
    A[Salesperson prepares Draft] --> B[System computes total and ContentHash]
    B --> C{Total strictly above 1,00,000?}
    C -- No --> S[Eligible to send]
    C -- Yes --> D[Submit for approval: ApprovalStatus Pending]
    D --> E{Director decision}
    E -- Reject with comment --> R[Draft back to salesperson]
    R --> A
    E -- Approve --> F[Approval bound to current ContentHash]
    F --> G{Content changed later?}
    G -- Yes --> H[Approval invalidated; resubmit]
    H --> D
    G -- No --> S
    S --> T[Send: check hash, deal Open, lines present]
    T --> U[Sent; ValidUntil = SentAt + 15 days]
```

### 9.6 Acceptance flow

```mermaid
flowchart TD
    A[Acceptance request with Idempotency-Key] --> B{Key seen before?}
    B -- Yes, same quotation --> R1[Return original result]
    B -- Yes, different quotation --> X1[409 IDEMPOTENCY_KEY_REUSED]
    B -- No --> C[Validate actor owns deal or is Director]
    C --> D[Validate evidence reference]
    D --> E[Begin transaction]
    E --> F[Lock deal row]
    F --> G{Deal Open and no accepted version?}
    G -- No --> X2[Rollback; 409 DEAL_ALREADY_CLOSED]
    G -- Yes --> H{Quotation Sent and now before ValidUntil?}
    H -- No --> X3[Rollback; refuse with reason]
    H -- Yes --> I[Quotation Accepted; record evidence]
    I --> J[Deal Won; WonQuotationId set]
    J --> K[Cancel other Draft and Sent versions]
    K --> L[Write audit events]
    L --> M[Commit]
    M --> N[Return success; store Idempotency-Key result]
```

### 9.7 Lost deal flow

```mermaid
flowchart TD
    A[Mark Lost request with reason] --> B{Reason valid?}
    B -- No --> X[422 LOST_REASON_REQUIRED]
    B -- Yes --> C[Begin transaction; lock deal row]
    C --> D{Deal Open?}
    D -- No --> X2[Refuse]
    D -- Yes --> E[Deal Lost]
    E --> F[Sent versions Withdrawn, reason DealLost]
    F --> G[Draft versions Cancelled, reason DealLost]
    G --> H[Audit; commit]
```

---

## 10. API Requirements

Routes are illustrative. Use the platform's conventions once they are known. All routes are versioned, JSON over HTTPS, and authenticated.

**[MANDATORY] Rules for all endpoints**

- Ownership failures return **404**, not 403, so another salesperson's records are not revealed.
- Role failures (for example, a salesperson calling approve) return **403**.
- Validation failures return **422** naming the fields.
- Conflicts (concurrent acceptance, stale approval, already-closed deal) return **409** with a stable code.
- Mutating calls that can be retried (send, accept, approve) accept an `Idempotency-Key` header.
- Totals in responses are computed by the server.

### 10.1 Reference data (read; Admin writes)

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/v1/crm/customers?search=` | Find active customers |
| GET | `/api/v1/crm/products?priceList=` | List products and current prices |
| GET | `/api/v1/crm/price-lists` | List price lists and versions |
| GET | `/api/v1/crm/salespeople` | List active salespeople |
| POST/PATCH | `/api/v1/crm/admin/...` | Maintain the above (Admin only) |

### 10.2 Deals

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/crm/deals` | Create deal |
| GET | `/api/v1/crm/deals?stage=&customerId=&page=&sort=` | List and filter |
| GET | `/api/v1/crm/deals/{dealId}` | Get deal |
| PATCH | `/api/v1/crm/deals/{dealId}` | Update details (Open only) |
| POST | `/api/v1/crm/deals/{dealId}/mark-lost` | Mark Lost (reason required) |
| POST | `/api/v1/crm/deals/{dealId}/reassign` | Director reassigns owner (reason required) |
| GET | `/api/v1/crm/deals/{dealId}/quotations` | All versions with status |
| GET | `/api/v1/crm/deals/{dealId}/audit` | Deal history |

No route sets a deal to Won. The stage is read-only through PATCH.

### 10.3 Quotations

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/crm/deals/{dealId}/quotations` | Create Draft |
| GET | `/api/v1/crm/quotations/{quotationId}` | Get version with lines, prices, approval |
| POST | `/api/v1/crm/quotations/{quotationId}/lines` | Add line (product and quantity; price taken from list) |
| PATCH | `/api/v1/crm/quotations/{quotationId}/lines/{lineId}` | Change quantity (Draft only) |
| DELETE | `/api/v1/crm/quotations/{quotationId}/lines/{lineId}` | Remove line (Draft only) |
| POST | `/api/v1/crm/quotations/{quotationId}/refresh-prices` | Preview, then apply current prices (Draft only) |
| POST | `/api/v1/crm/quotations/{quotationId}/submit-for-approval` | Request approval |
| POST | `/api/v1/crm/quotations/{quotationId}/approve` | Director approves (Idempotency-Key) |
| POST | `/api/v1/crm/quotations/{quotationId}/reject-approval` | Director rejects with comment |
| POST | `/api/v1/crm/quotations/{quotationId}/send` | Send (Idempotency-Key) |
| POST | `/api/v1/crm/quotations/{quotationId}/accept` | Record acceptance with evidence (Idempotency-Key) |
| POST | `/api/v1/crm/quotations/{quotationId}/reject` | Record customer rejection |
| POST | `/api/v1/crm/quotations/{quotationId}/withdraw` | Withdraw Sent (reason required) |
| POST | `/api/v1/crm/quotations/{quotationId}/discard` | Discard Draft |
| POST | `/api/v1/crm/quotations/{quotationId}/create-version` | New Draft copied from this version |
| GET | `/api/v1/crm/quotations/{quotationId}/pdf` | Printable PDF (Sent or later) |
| GET | `/api/v1/crm/quotations/{quotationId}/history` | Lifecycle history |
| GET | `/api/v1/crm/quotations/{quotationId}/audit` | Audit rows |

### 10.4 Dashboard

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/v1/crm/dashboard/director?month=YYYY-MM` | Director monthly figures (Dhaka month) |
| GET | `/api/v1/crm/dashboard/director/drill?metric=&month=` | Underlying records |
| GET | `/api/v1/crm/quotations/expiring?days=3` | Quotations expiring soon, owned by the caller |

### 10.5 Error codes

| Code | HTTP | When |
|---|---|---|
| LINE_QUANTITY_INVALID | 422 | Quantity below 1 or not an integer |
| QUOTATION_NOT_EDITABLE | 409 | Edit on a non-Draft |
| QUOTATION_NO_LINES | 422 | Send with no lines |
| APPROVAL_REQUIRED | 409 | Send above threshold without approval |
| APPROVAL_PENDING | 409 | Send while pending |
| APPROVAL_REJECTED | 409 | Send after rejection |
| APPROVAL_STALE | 409 | Approved hash differs from current content |
| APPROVER_IS_CREATOR | 403 | Director approves own quotation |
| PRICE_LIST_ITEM_UNAVAILABLE | 422 | Product not on current price list when adding |
| QUOTATION_EXPIRED | 409 | Accept after ValidUntil |
| QUOTATION_NOT_ACCEPTABLE | 409 | Accept a non-Sent quotation |
| DEAL_ALREADY_CLOSED | 409 | Deal Won or Lost, or another version accepted |
| EVIDENCE_REQUIRED | 422 | Accept without evidence |
| LOST_REASON_REQUIRED | 422 | Mark Lost with blank or missing reason |
| DEAL_WON_BY_ACCEPTANCE_ONLY | 409 | Any attempt to set Won directly |
| IDEMPOTENCY_KEY_REUSED | 409 | Same key used for a different request |
| OWNER_INACTIVE | 422 | Reassign to an inactive salesperson |
| REOPEN_NOT_ALLOWED | 409 | Any attempt to reopen a Lost deal in v1 |
| RESOURCE_NOT_FOUND | 404 | Unknown or not-owned record (never differentiated) |

---

## 11. Data Model

### 11.1 Tables

**CrmDeal:** Id, DealNumber (unique), CustomerId, OwnerId, ExpectedAmount decimal(18,2) >= 0, Stage (Open/Won/Lost), WonAt, WonQuotationId, LostAt, LostBy, LostReasonCode, LostReasonText, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, RowVersion.

**CrmQuotation:** Id, DealId, VersionNumber, Status, ApprovalStatus, TotalAmount decimal(18,2), Currency (BDT), ContentHash, SentAt, SentBy, ValidUntil, AcceptedAt, AcceptedBy, AcceptanceEvidenceRef, AcceptanceChannel, RejectedAt, RejectedBy, RejectionNote, WithdrawnAt, WithdrawnBy, WithdrawalReason, CancelledAt, CancelReason, ExpiredAt, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, RowVersion.

**CrmQuotationLine:** Id, QuotationId, ProductId, ProductCodeSnapshot, ProductNameSnapshot, PriceListId, PriceListVersion, Quantity int >= 1, UnitPriceSnapshot decimal(18,2) >= 0, LineTotal decimal(18,2), CreatedAt, CreatedBy.

**CrmQuotationApproval:** Id, QuotationId, ContentHash, RequestedBy, RequestedAt, Decision (Pending/Approved/Rejected), DecidedBy, DecidedAt, Comment. This is the only approval store.

**CrmIdempotencyKey:** Key, Scope (route and actor), RequestHash, ResultRef, CreatedAt, ExpiresAt (30 days).

**CrmEvidence:** Id, QuotationId, Type, Reference, FileRef (optional), RecordedBy, RecordedAt.

**CrmAuditEvent:** Id, EntityType, EntityId, Action, FieldName, OldValue, NewValue, ActorUserId, ActorType (User/System), OccurredAt (UTC), CorrelationId.

**Reference tables:** Customer, Product, PriceList, PriceListItem (with Version), Salesperson (linked to a user). Standalone per D-01.

### 11.2 Constraints

- Primary keys everywhere.
- Unique (DealId, VersionNumber) on CrmQuotation.
- CHECK Quantity >= 1 on CrmQuotationLine.
- CHECK Stage IN (Open, Won, Lost); CHECK Status and ApprovalStatus IN their enumerations.
- Filtered unique index: at most one CrmQuotation with Status = Accepted per DealId.
- Foreign keys: Deal to Customer and Salesperson; Quotation to Deal; Line to Quotation; Approval to Quotation.
- CHECK: WonAt and WonQuotationId are both set or both null.
- CHECK: LostAt, LostBy and LostReasonCode are set together, and LostReasonText is set when the code is Other.

### 11.3 Indexes

Deal (Stage, OwnerId, CustomerId, WonAt). Quotation (DealId, Status, SentAt, AcceptedAt, ValidUntil). Audit (EntityType, EntityId, OccurredAt). Idempotency (Key, Scope), unique.

### 11.4 Concurrency

- RowVersion on Deal and Quotation.
- Acceptance and Lost take an update lock on the deal row.
- Sending takes an update lock on the quotation row and rechecks the ContentHash.

---

## 12. Non-Functional Requirements

| ID | Area | Requirement |
|---|---|---|
| NFR-01 | Security | Authentication required on every route. Authorisation checked on the server for every request, including nested resources and search. |
| NFR-02 | Security | Ownership failures return 404 (section 10). Test every route for cross-owner access. |
| NFR-03 | Security | HTTPS only. Input validated on the server. Errors never expose stack traces. |
| NFR-04 | Security | The PDF and evidence files are served only through authorised routes. |
| NFR-05 | Reliability | Acceptance, Lost and send are atomic. A failed call leaves no partial change. |
| NFR-06 | Reliability | Retries of send, accept and approve never produce a second outcome. |
| NFR-07 | Reliability | Expiry processing is idempotent and retryable. |
| NFR-08 | Auditability | Audit rows are written in the same transaction as the change. Append-only for application users. |
| NFR-09 | Performance | Deal and quotation lists page at 50 rows by default, maximum 200. The Director dashboard reads from indexed fields only. |
| NFR-10 | Performance | Response-time targets are set from the platform baseline, not from this document. To be confirmed (OQ-11). |
| NFR-11 | Localisation | Currency shown in BDT with lakh grouping (৳1,00,000). Stored as numbers. |
| NFR-12 | Time | Stored in UTC; displayed and reported in Asia/Dhaka. |
| NFR-13 | Usability | Blocked actions explain why, using the error codes in section 10.5. Pending approvals are visible on the Director screen. |
| NFR-14 | Accessibility | Keyboard-usable screens, real labels, readable on a phone. |
| NFR-15 | Logging | No customer personal data beyond name and contact details in logs. |
| NFR-16 | Localisation (ERP option) | If D-01 changes to the ERP option, the UI follows the ERP's Bangla and English localisation approach, and dates and times use the tenant locale and time zone. |

---

## 13. Edge Cases and Decided Behaviour

| # | Case | Decided behaviour |
|---|---|---|
| E-01 | Customer reference missing or inactive | Deal create refused, 422 naming customerId. |
| E-02 | Owner inactive | Cannot create or reassign to them (OWNER_INACTIVE). Existing open deals stay with them until the Director reassigns; the Director dashboard lists them as needing reassignment. |
| E-03 | Quotation with no lines | Can be saved as Draft; cannot be sent (QUOTATION_NO_LINES). |
| E-04 | Product removed from the price list after a Draft line was added | Line stays with its snapshot; quotation can still be sent; user is warned (FR-QUO-015). |
| E-05 | Price list changed while a Draft is open | Draft keeps its prices. Refresh is explicit (FR-QUO-014). |
| E-06 | API attempts to set a unit price | Field ignored or refused with 422; price is never taken from the client. |
| E-07 | Draft changed after approval | Approval invalidated (BR-11). Must be submitted again. |
| E-08 | Director approves a stale version | Refused (APPROVAL_STALE): approval is for the ContentHash, and the content has changed. |
| E-09 | Quotation expires while the acceptance page is open | Acceptance refused at submit time by the synchronous check (FR-EXP-005). |
| E-10 | Two users accept different versions concurrently | Deal lock serialises them. Winner is accepted; the other gets DEAL_ALREADY_CLOSED. |
| E-11 | Deal marked Lost while acceptance is in progress | Same deal lock. First commit wins; the other is refused (FR-ACC-010). |
| E-12 | Acceptance retried after network timeout | Same Idempotency-Key returns the original success. No second win. |
| E-13 | Expiry job runs twice or late | Idempotent. Acceptance does not depend on it. |
| E-14 | Guessed quotation or deal ID | 404, identical to a missing record. |
| E-15 | Cross-owner or cross-tenant access | 404. |
| E-16 | Month boundary | Asia/Dhaka month. A quotation accepted at 23:30 UTC on the last day of a month is counted in the Dhaka month, which is the next day. |
| E-17 | Exactly 1,00,000 versus 1,00,001 | 1,00,000: no approval. 1,00,001: approval required. |
| E-18 | Generic update attempts to set Won | Refused (DEAL_WON_BY_ACCEPTANCE_ONLY). |
| E-19 | Director approves own quotation | Refused (APPROVER_IS_CREATOR). Another Director approves, if one exists. If none exists, the setting in OQ-07 applies. |
| E-20 | Salesperson's approval was rejected and they do not resubmit | Quotation stays Draft and can be discarded or resubmitted. Nothing is sent. |
| E-21 | Lost deal with Sent quotations | Sent quotations withdrawn with reason DealLost (FR-REJ-005). |
| E-22 | Reopen requested | Refused (REOPEN_NOT_ALLOWED) in v1. Create a new deal instead. |
| E-23 | Quantity given as a decimal | Refused (LINE_QUANTITY_INVALID). Integer only (D-05). |
| E-24 | Setting changed (threshold, validity) | Applies only to quotations created or sent after the change (BR-22). |
| E-25 | Evidence file missing at acceptance | Refused (EVIDENCE_REQUIRED) unless a reference is typed. |

---

## 14. Acceptance Criteria and Tests

Each test is named after its ID. Expected values use the question paper's examples.

### 14.1 Deals

| ID | Given | When | Then |
|---|---|---|---|
| AT-DEAL-01 | Active customer and salesperson | Deal created with expected 80,000 | 201; stage Open; deal number generated |
| AT-DEAL-02 | No customer | Deal created | 422 naming customerId |
| AT-DEAL-03 | Salesperson A's deal | Salesperson B requests it | 404 |
| AT-DEAL-04 | Deals in Open, Won and Lost | Filter stage=Open | Only Open deals returned |
| AT-DEAL-05 | Deals for two customers | Filter by customer | Only that customer's deals |
| AT-DEAL-06 | Salesperson B lists deals | Searching with another owner's ID in the query | Only own deals; no other rows |
| AT-DEAL-07 | Deal Open | Mark Lost with empty reason | 422 LOST_REASON_REQUIRED; stage unchanged |
| AT-DEAL-08 | Deal Open | Mark Lost with reason PriceTooHigh | Lost; LostAt, LostBy, reason saved; audited |
| AT-DEAL-09 | Deal Open | PATCH with stage=Won | 409 DEAL_WON_BY_ACCEPTANCE_ONLY; no change |
| AT-DEAL-10 | Deal Open | Director reassigns to an active salesperson, with reason | Owner changed; audit row |
| AT-DEAL-11 | Deal Open | Reassign to an inactive salesperson | 422 OWNER_INACTIVE |

### 14.2 Quotation creation and calculation

| ID | Given | When | Then |
|---|---|---|---|
| AT-QUO-01 | Own Open deal | Draft created | Status Draft; ApprovalStatus NotRequired; version 1 |
| AT-QUO-02 | Draft | Line added with quantity 1 | 201; line total equals unit price |
| AT-QUO-03 | Draft | Line quantity 0 | 422 LINE_QUANTITY_INVALID |
| AT-QUO-04 | Draft | Line quantity -2 | 422 LINE_QUANTITY_INVALID |
| AT-QUO-05 | Draft | Line quantity 1.5 | 422 LINE_QUANTITY_INVALID |
| AT-QUO-06 | Sofa 60,000 × 1; cushion 1,500 × 2 | Totals computed | Line totals 60,000 and 3,000; quotation total 63,000 |
| AT-QUO-07 | Client sends total 1 | Quotation saved | Server total 63,000; client value ignored |
| AT-QUO-08 | Draft line with sofa at 60,000 | Price list changed to 65,000 | Line still 60,000 |
| AT-QUO-09 | Draft line with sofa at 60,000 | Refresh prices previewed and applied | Line 65,000; old and new shown before apply |
| AT-QUO-10 | Draft with lines | Salesperson sends unit price 1 in the API | Refused or ignored; snapshot unchanged |
| AT-QUO-11 | Sent quotation | Edit line quantity | 409 QUOTATION_NOT_EDITABLE |
| AT-QUO-12 | Sent quotation | Edit via PATCH on quotation | 409 QUOTATION_NOT_EDITABLE |
| AT-QUO-13 | Draft with no lines | Send | 422 QUOTATION_NO_LINES |
| AT-QUO-14 | Line added from price list version 3 | Quotation saved | Line stores PriceListId and PriceListVersion 3 |

### 14.3 Lifecycle and versioning

| ID | Given | When | Then |
|---|---|---|---|
| AT-LIFE-01 | Sent version 1 | Create new version | New Draft version 2 with copied lines; version 1 unchanged |
| AT-LIFE-02 | Version 1 Sent, version 2 Draft | Create another version | Version 3; numbers never reused |
| AT-LIFE-03 | Versions 1 (Rejected) and 2 (Sent) | List versions for deal | Both shown with statuses |
| AT-LIFE-04 | Sent quotation | Any generic status update attempted | Refused; no generic route exists |
| AT-LIFE-05 | Draft | Discard | Status Cancelled with reason DiscardedDraft; row kept |
| AT-LIFE-06 | Sent | Withdraw without reason | 422 |
| AT-LIFE-07 | Sent | Withdraw with reason | Withdrawn; cannot be accepted afterwards |
| AT-LIFE-08 | Rejected version | Accept attempted | 409 QUOTATION_NOT_ACCEPTABLE |

### 14.4 Approval

| ID | Given | When | Then |
|---|---|---|---|
| AT-APP-01 | Draft total 1,00,000 exactly | Send | Sent without approval |
| AT-APP-02 | Draft total 1,00,001 | Send without approval | 409 APPROVAL_REQUIRED |
| AT-APP-03 | Draft 1,00,001 pending | Send | 409 APPROVAL_PENDING |
| AT-APP-04 | Draft 1,20,000 | Director approves; salesperson sends | Sent; approval record shows approver and time |
| AT-APP-05 | Approved draft 1,20,000 | Salesperson lowers a line; total 90,000 | Approval invalidated (BR-11); send refused until resubmitted |
| AT-APP-06 | Approved draft 1,20,000 | Salesperson raises total to 1,30,000 | Approval invalidated; send refused |
| AT-APP-07 | Pending approval | Director rejects with comment | Draft; ApprovalStatus Rejected; send refused |
| AT-APP-08 | Rejected approval | Salesperson revises and resubmits | New approval record; old record kept |
| AT-APP-09 | Pending approval | Director rejects with no comment | 422 |
| AT-APP-10 | Director created the quotation | Director approves own | 403 APPROVER_IS_CREATOR |
| AT-APP-11 | Approval for hash H1; content now H2 | Send | 409 APPROVAL_STALE |
| AT-APP-12 | Salesperson calls approve | Approve called | 403 |

### 14.5 Validity and expiry

| ID | Given | When | Then |
|---|---|---|---|
| AT-EXP-01 | Quotation sent 1 Dec 2026 10:00 Dhaka | ValidUntil read | 16 Dec 2026 10:00 Dhaka (15 × 24 h) |
| AT-EXP-02 | Sent 1 Dec | Accept on 17 Dec | 409 QUOTATION_EXPIRED; deal stays Open |
| AT-EXP-03 | Sent at T | Accept at T + 15 days minus one second | Accepted |
| AT-EXP-04 | Sent at T | Accept at exactly T + 15 days | 409 QUOTATION_EXPIRED |
| AT-EXP-05 | Sent, expiry job not run | Accept after ValidUntil | Refused, because the check is synchronous |
| AT-EXP-06 | Expiry job runs twice | Second run | No change; no duplicate audit |
| AT-EXP-07 | Sent, 2 days left | Expiring-soon list | Included |
| AT-EXP-08 | Sent, 4 days left | Expiring-soon list with days=3 | Excluded |

### 14.6 Acceptance

| ID | Given | When | Then |
|---|---|---|---|
| AT-ACC-01 | Deal Open; version 2 Sent and valid | Accept with evidence | Version 2 Accepted; deal Won; WonQuotationId = version 2; version 1 Cancelled (AcceptedOtherVersion) |
| AT-ACC-02 | Deal Open; version 1 Draft, version 2 Sent | Accept version 2 | Draft version 1 also Cancelled |
| AT-ACC-03 | Acceptance without evidence | Accept | 422 EVIDENCE_REQUIRED |
| AT-ACC-04 | Failure injected after version 2 updated, before cancellations | Accept | Full rollback; deal Open; version 1 Sent; version 2 Sent |
| AT-ACC-05 | Two versions Sent | Two accepts at the same time | Exactly one succeeds; the other 409 DEAL_ALREADY_CLOSED |
| AT-ACC-06 | Accept version 2 succeeded | Retry same request with same Idempotency-Key | Original success returned; no second audit win |
| AT-ACC-07 | Key used for version 2 | Same key used for version 1 | 409 IDEMPOTENCY_KEY_REUSED |
| AT-ACC-08 | Deal already Won | Accept another version | 409 DEAL_ALREADY_CLOSED |
| AT-ACC-09 | Deal Lost | Accept | 409 DEAL_ALREADY_CLOSED |
| AT-ACC-10 | Deal Open; Lost and Accept run together | Both submitted | Only one commits; the other refused |
| AT-ACC-11 | Accepted | Audit read | Actor, time, evidence reference, channel present |
| AT-ACC-12 | Expired version 1, Sent version 2 | Accept version 2 | Accepted; version 1 remains Expired (not cancelled) |

### 14.7 Lost and withdrawal

| ID | Given | When | Then |
|---|---|---|---|
| AT-LOST-01 | Deal Open with Sent version 1 and Draft version 2 | Mark Lost with reason | Lost; version 1 Withdrawn (DealLost); version 2 Cancelled (DealLost) |
| AT-LOST-02 | Lost deal | Create version | Refused (deal not Open) |
| AT-LOST-03 | Lost deal | Reopen | 409 REOPEN_NOT_ALLOWED |
| AT-LOST-04 | Reason Other with no text | Mark Lost | 422 |

### 14.8 Access and security

| ID | Given | When | Then |
|---|---|---|---|
| AT-SEC-01 | Salesperson A | Requests a quotation of B | 404 |
| AT-SEC-02 | Salesperson A | Lists quotations, including B's | B's not returned |
| AT-SEC-03 | Salesperson A | Downloads PDF of B's quotation | 404 |
| AT-SEC-04 | Any user | Calls any route without a token | 401 |
| AT-SEC-05 | Salesperson | Calls Director dashboard | 403 |
| AT-SEC-06 | Salesperson | Calls reassign | 403 |
| AT-SEC-07 | Guessed IDs | Sequential ID probing | Always 404 for missing and not-owned records alike |

### 14.9 Audit

| ID | Given | When | Then |
|---|---|---|---|
| AT-AUD-01 | Deal updated | Audit read | Row with actor, UTC time, before and after |
| AT-AUD-02 | Any audit row | Application user attempts update or delete | Refused |
| AT-AUD-03 | Acceptance | Audit read | Rows for accepted, won, and each cancellation, sharing one correlation ID |

### 14.10 Director dashboard

| ID | Given | When | Then |
|---|---|---|---|
| AT-DASH-01 | Seed December: 7 deals won, ৳4,20,000 total, 7 of 18 quotations accepted | Dashboard for December | 7; ৳4,20,000; 7 of 18 |
| AT-DASH-02 | Deal won 30 Nov 23:30 UTC (1 Dec Dhaka) | December dashboard | Counted in December |
| AT-DASH-03 | Quotations sent in November, accepted in December | December dashboard | Counted as accepted in December, not as sent |
| AT-DASH-04 | Salesperson calls dashboard | Request | 403 |
| AT-DASH-05 | Lost deals in December | Dashboard | Count by LostReasonCode shown |
| AT-DASH-06 | Sent unexpired quotations | Dashboard | Outstanding pipeline value shown |

### 14.11 PDF

| ID | Given | When | Then |
|---|---|---|---|
| AT-PDF-01 | Draft | PDF requested | Watermarked DRAFT; cannot be sent |
| AT-PDF-02 | Sent version; price list later changed | PDF generated | Shows snapshot prices and total |
| AT-PDF-03 | Sent version | PDF hash stored | Hash matches later regeneration from snapshots |

---

## 15. Reporting Definitions

All months are calendar months in Asia/Dhaka.

| Metric | Definition | Source timestamp |
|---|---|---|
| Deals won this month | Count of deals with Stage Won and WonAt in the month | WonAt |
| Total won value this month | Sum of TotalAmount of WonQuotationId for those deals | WonAt; quotation total |
| Accepted quotations | Count of quotations with Status Accepted and AcceptedAt in the month | AcceptedAt |
| Sent quotations | Count of quotations with SentAt in the month, regardless of later status | SentAt |
| Accepted of sent (raw) | Shown as "accepted / sent", for example 7 of 18 | Both as above |
| Same-month ratio (optional) | accepted ÷ sent, labelled as same-month, not cohort | Both as above |
| Outstanding pipeline | Sum of TotalAmount for Sent quotations with ValidUntil in the future, as at now | SentAt, ValidUntil |
| Lost this month | Count of deals with LostAt in the month, grouped by reason | LostAt |

**Caveat.** The accepted-of-sent figure is a period comparison, not a matched cohort. A true conversion rate needs a defined observation window and grouping by send date. Until the Director asks for that, the dashboard shows raw counts.

---

## 16. Decisions and Open Questions

### 16.1 Assumed decisions (confirm or change)

| # | Topic | Default used in this document | Reason |
|---|---|---|---|
| D-01 | Deployment | Standalone, single company; no tenant column; reference tables local | Brief describes a standalone tool |
| D-02 | Who records acceptance | Salesperson records acceptance with evidence; Director may also record; customer self-service deferred | Fastest route that keeps acceptance verifiable |
| D-03 | 15-day meaning | 15 × 24 hours from SentAt, displayed in Dhaka time | Testable and simple |
| D-04 | Reopening a Lost deal | Not allowed in v1 | Avoids the contradiction; new deal instead |
| D-05 | Quantity type | Integer | Furniture is counted in units |
| D-06 | Money precision | decimal(18,2); lakh display; whole-taka display when all prices are whole | Covers paisa without clutter |
| D-07 | Separation of duties | Creator cannot approve own quotation; if no other Director exists, the setting in OQ-07 decides | Prevents self-approval |
| D-08 | Threshold | Strictly above 1,00,000 | Literal brief wording |
| D-09 | Lost reasons | Controlled list plus text for Other | Enables reporting |
| D-10 | Withdrawal | New Withdrawn status for Sent quotations | Lets a salesperson pull an offer without implying rejection |
| D-11 | Evidence at acceptance | Required: reference or uploaded file | Makes acceptance verifiable |

### 16.2 Open questions (must be answered before build)

| # | Question | Why it matters | Owner |
|---|---|---|---|
| OQ-01 | **Who records acceptance, and what evidence is accepted?** (signed copy, email, phone note) | Core of the brief | Sales Director |
| OQ-02 | **Is this a standalone tool or part of a multi-tenant ERP?** | Changes the data model and authorisation | Client management |
| OQ-03 | Is the 15-day validity 15 × 24 hours, or through the 15th calendar day? | Edge cases AT-EXP-03 and 04 | Sales Director |
| OQ-04 | Should Directors see every salesperson's deals, or only their own region? | Access rules and dashboard | Sales Director |
| OQ-05 | Are quantities always whole units? | LINE_QUANTITY_INVALID | Sales Director |
| OQ-06 | Should the customer-facing PDF show terms text, and what text? | PDF content | Sales Director |
| OQ-07 | If the Director is the only approver, may the Director approve their own quotation, with an audit note? | Approval flow with one Director | Client management |
| OQ-08 | Who may discard Drafts (salesperson, or Director only)? | Permission matrix | Sales Director |
| OQ-09 | Are intermediate deal stages needed (for example, Proposal sent)? | Stage model | Sales Director |
| OQ-10 | Is BDT the only currency? | Currency fields | Client management |
| OQ-11 | What response-time targets apply, and which platform baseline do they follow? | NFR-10 | Client management |

### 16.3 Settings

Settings are controlled, audited and changeable only by Admin. A change never rewrites the history of quotations already sent (BR-22). The initial values are:

| Setting | Initial value | Notes |
|---|---|---|
| High-value approval threshold | 1,00,000 BDT | Applies to amounts strictly above the threshold (D-08). |
| Quotation validity | 15 days | Boundary semantics per D-03 and OQ-03. |
| Default currency | BDT | Per the source examples; OQ-10. |
| Deal stages | Open, Won, Lost | Further stages only if OQ-09 requires them. |
| Cancel reasons | AcceptedOtherVersion, DiscardedDraft, DealLost | Fixed list. |
| Expiring-soon window | 3 days | Used by FR-EXP-007 and FR-EXP-008. |
| Idempotency key lifetime | 30 days | Used by FR-ACC-008. |
| Default business time zone | Asia/Dhaka | Used for months, expiry display and reports. |
| PDF terms text | Empty until supplied | OQ-06. |

---

## 17. Delivery Plan

| Phase | Scope | Exit test set |
|---|---|---|
| 0 | Repository, API skeleton, database, seed data (customers, products, price list, salespeople, one Director), CI | Build and test on a fresh clone |
| 1 | Deals: create, list, detail, filter, Lost; Draft quotations and lines; calculation; price snapshots | AT-DEAL, AT-QUO |
| 2 | Lifecycle: send, immutability, versions, reject, withdraw, discard, expiry | AT-LIFE, AT-EXP (except acceptance) |
| 3 | Approval loop, Director queue, hash binding, separation of duties, ownership on all routes | AT-APP, AT-SEC |
| 4 | Acceptance with evidence, idempotency, concurrency, Lost race, cancellations | AT-ACC, AT-LOST, AT-EXP |
| 5 | Director dashboard, reporting definitions, drill-down, PDF, notifications | AT-DASH, AT-PDF, AT-AUD |
| 6 | Failure injection, concurrency and end-to-end browser tests; usability check with the Director | All tests in section 14 |

Each phase closes only when its tests pass and its open questions are answered.

---

## 18. Definition of Done

- Every MANDATORY item in section 8 is implemented and tested.
- Every test in section 14 passes.
- Ownership is enforced by the API; another salesperson's records return 404 everywhere.
- Approval is required and bound to content; the approval loop works end to end.
- Sent quotations are immutable; revisions create versions.
- Prices survive price-list changes and appear unchanged in PDFs.
- Expired quotations cannot be accepted, even when the scheduled job is late.
- Acceptance, Lost and send are atomic, idempotent and safe under concurrency.
- Manual Won is impossible through every route.
- The Director dashboard matches the section 15 definitions and the seed scenario.
- Audit rows exist for every change and cannot be altered by application users.
- Explicitly excluded features (invoices, payments, delivery, stock, discounts, taxes) are absent.

---

## Appendix A. Traceability to the Question Paper

| Paper item | Requirement IDs | Tests |
|---|---|---|
| 01 Record | FR-DEAL-001 to 003; FR-QUO-001 to 007 | AT-DEAL-01, AT-QUO-01, AT-QUO-06 |
| 02 Check | FR-QUO-004, FR-QUO-005, BR-06, FR-QUO-013 | AT-QUO-03, AT-QUO-08 |
| 03 Flow | FR-LIFE-001 to 004, FR-LIFE-007, section 9 | AT-LIFE-01, AT-QUO-11 |
| 04 Find | FR-DEAL-004, 005; FR-LIFE-005; FR-FIND-001 to 004 | AT-DEAL-04, AT-DEAL-05, AT-LIFE-03 |
| 05 Access | FR-DEAL-006; FR-APP-001 to 004; FR-FIND-004 | AT-DEAL-03, AT-APP-01, AT-APP-02, AT-SEC-01 |
| 06 Time | FR-EXP-001 to 006; BR-12 | AT-EXP-01 to 05 |
| 07 Numbers | FR-DASH-001 to 003; section 15 | AT-DASH-01 to 03 |
| 08 History | FR-ACC-001 to 010; FR-DEAL-008; FR-REJ-002 to 005; FR-AUD-001 to 004 | AT-ACC-01 to 12, AT-LOST-01, AT-AUD-01 |

---

## Compilation Notes

This file combines two sources:

1. **Revision 0.2** (sections 0 to 18 and Appendix A) is the governing text.
2. **Carried-forward content from revision 1.0** is included in Appendix C, unchanged except for heading numbers. The complete 1.0 text is in Appendix Z, unchanged, for traceability.

Changes made while compiling:

- The response-time figure of 500 ms at 50,000 deals, which was not in the question paper, is removed. Response targets are now OQ-11.
- AT-DEAL-09 now lists one status code (409 DEAL_WON_BY_ACCEPTANCE_ONLY).
- Draft quotations cancelled by a Lost deal now carry reason DealLost (previously DiscardedDraft), so the Lost audit trail is accurate.
- The approval threshold is written as 1,00,000 in lakh format throughout.
- NFR-16 (ERP localisation) is added, so the 1.0 localisation requirement is kept for the ERP option.
- Acceptance attempts with a reused Idempotency-Key for a different quotation return IDEMPOTENCY_KEY_REUSED, consistent with section 10.5.

---

## Appendix C. Carried-Forward Content from Revision 1.0

The following sections from 1.0 are retained because they are not replaced by revision 0.2. Their numbering reflects 1.0.


### C.1 User interface requirements (1.0 section 10)

The brief asks for a simple screen. The following is a practical minimum set.


### 10.1 Deal list

Display deal reference, customer, salesperson, expected amount, stage and last-updated date. Provide stage and customer filters. A salesperson sees only their own deals; the Director sees their authorized scope.

### 10.2 Deal detail

Display deal/customer/owner information, expected amount, stage and quotation version list. Provide actions to create a quotation, open a version and mark Lost (requiring a reason). Do not provide a manual Mark Won action.

### 10.3 Quotation editor

For a Draft, show deal/customer, version, product selector, quantity, saved unit price, line total and quotation total. Provide Save Draft, Submit for Approval (when needed) and Send (when eligible). Validation messages must identify the affected field or line.

### 10.4 Quotation detail

For a Sent quotation, show quotation reference/version, deal/customer, product lines, saved prices, quantities, total, status, sent date, valid-until date and approval/outcome information. It must be read-only.

### 10.5 Director approval screen

Show pending quotations with deal/customer, salesperson, version, total, submission date and line details. Provide Approve and Reject actions. **[RECOMMENDED]** Capture a decision comment.

### 10.6 Director dashboard

At minimum display:
1. Deals won this month.
2. Total value of deals won this month.
3. Accepted quotations.
4. Sent quotations.

**[RECOMMENDED]** Show accepted/sent as raw counts (for example, 7 of 18) and optionally a percentage, with drill-down.


### C.2 Validation and edge cases (1.0 section 17)


Explicitly handle:
1. Missing or invalid customer reference.
2. Inactive salesperson.
3. Quotation with no lines.
4. Product removed from an active price list after Draft creation.
5. Price-list change while a Draft is being edited.
6. API attempt to manipulate a saved unit price.
7. Draft changed after approval.
8. Director approval of a stale/different version.
9. Quotation expires while acceptance page is open.
10. Two users attempt to accept different versions concurrently.
11. Deal marked Lost while acceptance is in progress.
12. Acceptance request retried after network timeout.
13. Expiry job runs more than once.
14. Guessed quotation/deal identifier.
15. Cross-tenant access attempt.
16. Month boundary or reporting time-zone difference.
17. Exactly ৳100,000 versus ৳100,001.
18. Manual Won update through a generic endpoint.

The system must fail safely: no inconsistent states, unauthorized disclosure or silent changes to historical prices.


### C.3 Configuration (1.0 section 18)


The source defines initial values of approval above ৳100,000 and validity of 15 days.

**[RECOMMENDED]** Store these as controlled settings:

| Setting | Initial value | Notes |
|---|---:|---|
| High-value approval threshold | BDT 100,000 | Applies to amounts strictly above threshold, pending confirmation |
| Quotation validity | 15 days | Exact date-boundary semantics to be agreed |
| Default currency | BDT | Based on source examples |
| Basic deal outcomes | Open, Won, Lost | Further stages configurable |
| Other quotation outcome | Cancelled | Recommended status after another version is accepted |

Only authorized administrators should change settings. Changes should be audited. A policy change must not silently rewrite expiry or approval history for quotations already sent.


### C.4 Implementation recommendations (1.0 section 19)


1. Treat sent quotations as immutable customer-facing records.
2. Enforce rules in the API/domain service and reinforce invariants with database constraints.
3. Implement acceptance as one transactional domain operation.
4. Keep deal stage separate from quotation status.
5. Store the accepted quotation ID on the Won deal to support reporting.
6. Decide and record the acceptance evidence/channel before implementation.
7. Keep invoices, payments, delivery, stock, discounts and taxes out of this project.


### C.5 Detailed business scenarios (1.0 section 14)

### Scenario 1 — Create a deal and quotation

Mr Hasan contacts Acme Furniture. Rahim creates a deal, assigns himself as salesperson and enters expected amount ৳80,000. He creates a Draft quotation with one sofa at ৳60,000 and two cushions at ৳1,500 each.

Calculation:
- Sofa: 1 × ৳60,000 = ৳60,000
- Cushions: 2 × ৳1,500 = ৳3,000
- Total: ৳63,000

Expected result: the deal and Draft quotation are saved, with the total calculated by the system.

### Scenario 2 — Price changes after quotation creation

Version 1 saves the sofa at ৳60,000. The price list later changes to ৳65,000. Opening version 1 must still show ৳60,000. A new quotation may use the new price.

### Scenario 3 — Customer requests a revision

Mr Hasan rejects version 1 as too expensive. Rahim creates version 2 as a new Draft, changes the sofa selection and saves a new total (for example, ৳48,000). Version 1 remains unchanged and visible as Rejected.

### Scenario 4 — High-value approval

Rahim prepares a quotation for ৳120,000. The system blocks sending and requests Director approval. The Director reviews the exact version and approves it. Only then can Rahim send it. Approval and send events are audited.

### Scenario 5 — Expiry

A quotation is sent. After its 15-day validity period, it is Expired. An acceptance attempt is refused and the deal does not become Won. Expiry must be checked synchronously even if a scheduled expiry task is delayed.

### Scenario 6 — Acceptance

Mr Hasan accepts version 2. In one transaction, the system marks version 2 Accepted, marks the deal Won, cancels the other quotations for that deal and writes audit events. Either all changes commit or none do.

### Scenario 7 — Unauthorized salesperson access

Rahim changes a deal ID in an API request to access Karim's deal. The API checks tenant and ownership and denies access. The same restriction applies to quotations and search results.

### Scenario 8 — Lost deal

A salesperson selects Mark Lost. A blank reason is rejected. With a reason, the deal becomes Lost and the actor, timestamp and reason are recorded.

### Scenario 9 — Director monthly view

The Director's dashboard shows an example month with 7 deals won, total won value ৳420,000 and 7 accepted out of 18 sent quotations. These figures must be calculated from persisted events using documented definitions.


### C.6 Source limitations (1.0 Appendix B)


The supplied question paper is a short brief. It does not provide the detailed specification referenced by its local file URL, UI mockups, existing API conventions, authentication contracts, physical database technology, customer acceptance method, intermediate deal stages, exact 15-day boundary semantics, currency precision, multi-currency behavior, quotation delivery requirements, or performance/availability targets.

These have therefore been marked as recommendations or open decisions rather than presented as facts from the source.

---


---

## Appendix Z. Archived Revision 1.0 (Verbatim)

This is the complete uploaded revision 1.0, reproduced unchanged for traceability. Where it differs from revision 0.2, revision 0.2 governs.

---

# CRM Quotations & Deal Management — Full Requirements Specification

**Project:** Project 3 — Quotations  
**Module:** CRM  
**Primary users:** Salespeople and Sales Director  
**Business example:** Acme Furniture  
**Currency baseline:** Bangladeshi Taka (৳ / BDT)  
**Document status:** Requirements baseline derived from the supplied Project 3 question paper, expanded with clearly labelled recommendations.

---

## 1. Purpose

This document specifies the CRM Quotations and Deal Management submodule. It defines how salespeople create deals, prepare quotations from a price list, preserve offered prices, manage quotation versions and outcomes, and ensure that a deal is recorded as Won only after a quotation is accepted. It also defines Director approval for high-value quotations, expiry enforcement, monthly reporting, access control and audit history.

The supplied brief asks for a quotation tool with an API, a database and a simple screen.

## 2. Source baseline and requirement labels

### 2.1 Mandatory requirements from the supplied file

The following are explicitly required:

1. A deal records a customer, salesperson and expected amount.
2. A quotation for a deal lists products from a price list, with quantities and a total.
3. Quantity must be at least 1.
4. A quotation preserves the price used when it was created, even if the price list later changes.
5. Quotation lifecycle: Draft → Sent → Accepted, Rejected or Expired.
6. A sent quotation cannot be edited; changes require a new version.
7. Users can list deals by stage and customer and view every quotation version for a deal.
8. A salesperson can work only on their own deals.
9. A quotation above ৳100,000 requires Director approval before it can be sent.
10. A sent quotation is valid for 15 days and cannot be accepted after expiry.
11. The Director can see deals won this month, their total value and accepted quotations compared with sent quotations.
12. Accepting a quotation makes the deal Won and cancels the deal's other quotations atomically.
13. A deal cannot be marked Won manually.
14. A deal may be marked Lost with a required reason.
15. Every change is recorded with who made it and when.

### 2.2 Scope interpretation

The attached file is a focused quotation project, not a complete specification for every CRM capability. It does not define lead generation, marketing campaigns, customer service, invoicing or order fulfilment. This document therefore specifies the quotation and deal capabilities needed for Project 3; it does not silently assume a full CRM suite.

### 2.3 Labels

- **[MANDATORY]** Explicitly stated in the question paper.
- **[RECOMMENDED]** Additional technical or operational detail recommended to implement the mandatory behavior reliably. Confirm recommendations that affect business policy.

## 3. Goals and success criteria

### 3.1 Goals

- Prevent deals being marked Won merely because a customer sounds interested.
- Make acceptance of a quotation the event that wins a deal.
- Prevent sent quotations being changed after the customer has seen them.
- Preserve the exact prices offered at quotation time.
- Ensure high-value quotations are approved before sending.
- Prevent acceptance after quotation expiry.
- Give the Director reliable monthly sales and quotation-conversion visibility.
- Maintain traceable records of changes and decisions.

### 3.2 Success criteria

The solution is acceptable when users can create deals and quotations; totals are calculated correctly; price-list changes do not rewrite existing quotations; sent quotations are immutable; new versions can be created; approval, expiry, ownership and Lost-reason rules are enforced; acceptance atomically wins the deal and cancels other quotations; manual Won updates are blocked; and the Director can view the required monthly metrics.

## 4. Scope

### 4.1 In scope

- Deal creation and management
- Customer and salesperson association
- Expected deal amount and deal stage/outcome
- Product selection from a price list
- Quotation header and lines
- Quantity validation and total calculation
- Unit-price snapshot preservation
- Quotation lifecycle and versioning
- Director approval for high-value quotations
- 15-day validity and expiry
- Quotation acceptance and rejection
- Atomic deal win and cancellation of other quotations
- Lost deal reason
- Deal and quotation search/listing
- Quotation version history
- Director dashboard metrics
- Salesperson ownership and role-based access
- Audit history
- API, database and simple user interface

### 4.2 Explicitly out of scope

The question paper explicitly excludes:
- Invoices
- Payments
- Delivery
- Stock
- Discounts
- Taxes

The module must not implement these capabilities as part of Project 3. It may calculate a simple quotation total from product prices and quantities, but it must not introduce discount or tax calculations.

### 4.3 Dependencies

The brief assumes customers, salespeople, products and price lists are available but does not define their maintenance.

**[RECOMMENDED]** Integrate with the ERP's authoritative Customer, Employee/User, Product and Price List masters where available. Avoid duplicate master records. If those modules are not yet available, use controlled reference data for development and testing.

## 5. Actors and permissions

### 5.1 Salesperson

A salesperson can:
- Create deals assigned to themselves.
- View and update their own deals, subject to lifecycle rules.
- Create and edit Draft quotations for their own deals.
- Select products from the applicable price list.
- Submit high-value quotations for Director approval.
- Send quotations when all conditions are satisfied.
- Create a new version when a sent quotation needs revision.
- Record rejection where permitted.
- Mark their own deal Lost with a reason.
- View all quotation versions belonging to their own deals.

A salesperson cannot:
- View or modify another salesperson's deals or quotations.
- Approve a high-value quotation as Director unless separately authorized.
- Send a quotation awaiting approval or rejected for approval.
- Edit a Sent quotation.
- Manually mark a deal Won.
- Accept an expired quotation.

### 5.2 Sales Director

The Director can:
- View deals and quotations within the Director's authorized scope.
- Approve or reject quotations above the threshold.
- View monthly won-deal and quotation acceptance metrics.
- Review quotation and deal history.

**[RECOMMENDED]** Separate Director approval permission from ordinary salesperson permissions. If one person holds both roles, approval must still be attributable to the Director permission and should follow the agreed separation-of-duties policy.

### 5.3 System

The system calculates totals, preserves price snapshots, enforces transitions and expiry, prevents manual Won transitions, performs atomic acceptance, and records audit events.

### 5.4 Permission matrix

| Capability | Salesperson | Sales Director | System |
|---|---|---|---|
| Create deal | Own deals | As authorized | — |
| View deal | Own deals only | Authorized scope | — |
| Update deal | Own deals, subject to rules | Authorized scope | Validate |
| Mark Lost with reason | Own deal | As authorized | Validate |
| Mark Won manually | No | No manual override by default | Acceptance only |
| Create/edit Draft quotation | Own deals | As authorized | Validate |
| Send normal quotation | Own deals | As authorized | Validate |
| Approve high-value quotation | No | Yes | Enforce |
| Accept quotation | Authorized process | Authorized process | Enforce |
| View monthly metrics | If granted | Yes | Calculate |
| View audit history | Authorized records | Authorized scope | Record |

**Open decision:** The brief does not define who performs customer acceptance. Decide whether acceptance is submitted by the customer through a secure mechanism, recorded by a salesperson, or entered by another authorized internal user. Whichever method is selected must be verifiable and audited.

## 6. Core concepts and data definitions

### 6.1 Deal

A deal represents a potential sale being pursued with a customer.

| Field | Description | Rule |
|---|---|---|
| Deal ID | Unique identifier | Required |
| Customer ID | Customer reference | Required |
| Salesperson ID | Deal owner | Required |
| Expected Amount | Estimated deal value | Required, non-negative |
| Stage | Current deal stage/outcome | Required |
| Created At / By | Creation audit fields | System-generated |
| Updated At / By | Last update audit fields | System-generated |

**[RECOMMENDED]** Add a deal reference number, currency code, title/description, expected close date and Lost Reason. The full list of intermediate deal stages is not defined by the source.

### 6.2 Deal stage versus quotation status

Deal stage describes the progress/outcome of the sales opportunity. Quotation status describes the state of one quotation version. A deal may have several quotation versions with different statuses.

The brief requires listing deals by stage but does not define all stages.

**[RECOMMENDED]** Start with Open, Won and Lost, and make intermediate stages configurable if required. The system must reserve Won for the quotation-acceptance process.

### 6.3 Product and price list

The quotation process needs a product reference, product name/description, price-list reference, unit price and currency. The source does not define price-list administration, effective dates, variants or multiple currencies.

**[RECOMMENDED]** Snapshot the product identifier, description and unit price on each quotation line so that later master-data changes do not alter the customer-facing historical quotation.

### 6.4 Quotation

| Field | Description | Rule |
|---|---|---|
| Quotation ID | Unique identifier | Required |
| Deal ID | Parent deal | Required |
| Version Number | Version within deal | Required, sequential |
| Status | Draft/Sent/Accepted/Rejected/Expired; cancellation outcome also needed | Required |
| Total Amount | Sum of line totals | System-calculated |
| Currency | Quotation currency | BDT baseline |
| Sent At | Send timestamp | Required once Sent |
| Valid Until | Expiry timestamp/date | Derived from send time and policy |
| Approval Status | Approval state where applicable | System-controlled |
| Created/Updated At and By | Audit fields | System-generated |

### 6.5 Quotation line

| Field | Description | Rule |
|---|---|---|
| Quotation Line ID | Unique identifier | Required |
| Quotation ID | Parent quotation | Required |
| Product ID | Product reference | Required |
| Product Description Snapshot | Description shown in quotation | Recommended |
| Quantity | Number of units | At least 1 |
| Unit Price Snapshot | Price used at creation | Required |
| Line Total | Quantity × unit price | System-calculated |

**[RECOMMENDED]** Agree currency precision and rounding rules before implementation. The examples use BDT but do not specify precision.

### 6.6 Version

A version is a separate quotation record within the same deal. A sent quotation is not edited; a revision is represented by a new version. Version numbers are unique within a deal and never reused.

## 7. Functional requirements

### 7.1 Deal management

- **FR-DEAL-001 [MANDATORY]:** Allow an authorized salesperson to create a deal with customer, salesperson and expected amount.
- **FR-DEAL-002 [MANDATORY]:** Store a salesperson owner on every deal.
- **FR-DEAL-003 [MANDATORY]:** Store the expected deal amount.
- **FR-DEAL-004 [MANDATORY]:** Allow authorized users to list deals by stage.
- **FR-DEAL-005 [MANDATORY]:** Allow authorized users to find deals by customer.
- **FR-DEAL-006 [MANDATORY]:** Restrict salesperson access to their own deals. Enforce this in the API, not merely by hiding records in the UI.
- **FR-DEAL-007 [MANDATORY]:** Allow an authorized salesperson to mark their deal Lost only when a reason is supplied.
- **FR-DEAL-008 [MANDATORY]:** Do not provide a normal manual operation to set a deal to Won. Only successful quotation acceptance may set Won.
- **FR-DEAL-009 [RECOMMENDED]:** Expose deal status and ownership history to authorized users.
- **FR-DEAL-010 [RECOMMENDED]:** Validate customer and owner references and prevent unauthorized reassignment.

### 7.2 Quotation creation and calculation

- **FR-QUO-001 [MANDATORY]:** Allow an authorized salesperson to create a Draft quotation for their deal.
- **FR-QUO-002 [MANDATORY]:** Allow selection of products from an applicable price list.
- **FR-QUO-003 [MANDATORY]:** Allow a quantity to be specified for each line.
- **FR-QUO-004 [MANDATORY]:** Reject any line quantity below 1.
- **FR-QUO-005 [MANDATORY]:** Store the unit price used for each quotation line; later price-list changes must not alter it.
- **FR-QUO-006 [MANDATORY, derived]:** Calculate each line total as quantity × saved unit price.
- **FR-QUO-007 [MANDATORY]:** Calculate quotation total as the sum of line totals.
- **FR-QUO-008 [RECOMMENDED]:** Calculate and validate totals server-side; do not trust browser-submitted totals.
- **FR-QUO-009 [MANDATORY]:** Allow authorized users to edit Draft quotations.
- **FR-QUO-010 [MANDATORY]:** Reject all attempts to edit a Sent quotation.
- **FR-QUO-011 [RECOMMENDED]:** Prevent sending a quotation with no product lines.
- **FR-QUO-012 [RECOMMENDED]:** Record the price-list reference used for each line for traceability.

### 7.3 Lifecycle and versioning

- **FR-QUO-020 [MANDATORY]:** New quotations start as Draft.
- **FR-QUO-021 [MANDATORY]:** A Draft can become Sent only after send validations and required approvals.
- **FR-QUO-022 [MANDATORY]:** A Sent quotation can be accepted only while valid and while its deal is eligible.
- **FR-QUO-023 [MANDATORY]:** A Sent quotation can be marked Rejected.
- **FR-QUO-024 [MANDATORY]:** A Sent quotation becomes Expired after its validity period.
- **FR-QUO-025 [MANDATORY]:** A Sent quotation is immutable, including lines, quantities, prices and customer-facing content.
- **FR-QUO-026 [MANDATORY]:** A revision to a Sent quotation must be a new version under the same deal.
- **FR-QUO-027 [MANDATORY]:** Show every quotation version for a deal, including version number and status.
- **FR-QUO-028 [RECOMMENDED]:** Assign sequential version numbers automatically and enforce uniqueness per deal.
- **FR-QUO-029 [RECOMMENDED]:** Provide a “Create new version” action that copies prior lines into a new editable Draft without changing the old version.
- **FR-QUO-030 [RECOMMENDED]:** Enforce status transitions in the API/domain layer; do not allow arbitrary status changes through a generic update request.

### 7.4 High-value approval

- **FR-APP-001 [MANDATORY]:** A quotation with total above ৳100,000 requires Sales Director approval before it can be sent.
- **FR-APP-002 [MANDATORY]:** Block sending while required approval is pending.
- **FR-APP-003 [MANDATORY, approval implied]:** Allow the Sales Director to approve or reject a quotation requiring approval.
- **FR-APP-004 [RECOMMENDED]:** Record approver, decision, timestamp and comment.
- **FR-APP-005 [RECOMMENDED]:** Revalidate the exact quotation version and total at send time.
- **FR-APP-006 [RECOMMENDED]:** If an approved Draft changes, invalidate the approval and require approval again if the revised total exceeds the threshold.
- **FR-APP-007 [RECOMMENDED]:** Store the approval threshold as controlled configuration, initially BDT 100,000, rather than hardcoding it.

**Boundary interpretation:** The brief says “above ৳1,00,000”. Literally, exactly ৳100,000 does not exceed the threshold. Confirm whether the intended rule is `> 100,000` or `>= 100,000`.

### 7.5 Validity and expiry

- **FR-EXP-001 [MANDATORY]:** A sent quotation is valid for 15 days.
- **FR-EXP-002 [MANDATORY]:** Calculate expiry from the send date/time.
- **FR-EXP-003 [MANDATORY]:** Refuse acceptance after expiry.
- **FR-EXP-004 [MANDATORY]:** Set the quotation status to Expired after the validity period.
- **FR-EXP-005 [RECOMMENDED]:** Enforce expiry in both scheduled processing and synchronously during acceptance. Correctness must not depend on a scheduled job running on time.
- **FR-EXP-006 [RECOMMENDED]:** Store timestamps consistently (preferably UTC) and display in tenant time zone. Confirm whether 15 days means 15 × 24 hours or through the end of the 15th calendar day.

### 7.6 Acceptance, deal win and cancellation

- **FR-ACC-001 [MANDATORY]:** Allow an eligible Sent, unexpired quotation to be accepted through an authorized process.
- **FR-ACC-002 [MANDATORY]:** Successful acceptance automatically changes the parent deal to Won.
- **FR-ACC-003 [MANDATORY]:** Acceptance cancels all other quotations belonging to the same deal.
- **FR-ACC-004 [MANDATORY]:** Acceptance, deal win and cancellation of other quotations are one all-or-nothing operation.
- **FR-ACC-005 [MANDATORY]:** Users cannot bypass acceptance by manually setting a deal to Won.
- **FR-ACC-006 [MANDATORY]:** Check validity at the time of acceptance.
- **FR-ACC-007 [RECOMMENDED]:** Prevent two quotations for the same deal being accepted concurrently. At most one may succeed.
- **FR-ACC-008 [RECOMMENDED]:** Make acceptance idempotent or otherwise protect against duplicate requests after network retries.
- **FR-ACC-009 [RECOMMENDED]:** Record who/what accepted, when, channel and evidence reference where available.
- **FR-ACC-010 [RECOMMENDED]:** Reject acceptance if the deal is already Won or Lost, or another quotation has already been accepted.

### 7.7 Rejection and Lost deal

- **FR-REJ-001 [MANDATORY]:** Allow an authorized actor/process to record a Sent quotation as Rejected.
- **FR-REJ-002 [RECOMMENDED]:** Keep rejected quotations immutable; a revised offer is a new version.
- **FR-REJ-003 [MANDATORY]:** Allow an authorized salesperson to mark a deal Lost with a reason.
- **FR-REJ-004 [MANDATORY]:** Reject a Lost transition if the reason is blank.
- **FR-REJ-005 [RECOMMENDED]:** Preserve Lost Reason, actor and timestamp.
- **FR-REJ-006 [RECOMMENDED]:** Block acceptance under a Lost deal unless the deal is explicitly reopened through an authorized, audited process.

### 7.8 Search and history

- **FR-FIND-001 [MANDATORY]:** List deals filtered by stage.
- **FR-FIND-002 [MANDATORY]:** List deals filtered by customer.
- **FR-FIND-003 [MANDATORY]:** Display every quotation version for a selected deal.
- **FR-FIND-004 [RECOMMENDED]:** Show each version's lines, saved prices, total, status, sent date, expiry, approval and outcome.
- **FR-FIND-005 [MANDATORY]:** Apply salesperson ownership restrictions to search results as well as direct record access.
- **FR-FIND-006 [RECOMMENDED]:** Support server-side pagination and sorting.

### 7.9 Director dashboard

- **FR-DASH-001 [MANDATORY]:** Show number of deals won in the current month.
- **FR-DASH-002 [MANDATORY]:** Show total value of deals won in the current month.
- **FR-DASH-003 [MANDATORY]:** Show accepted quotation count compared with sent quotation count.
- **FR-DASH-004 [RECOMMENDED]:** Define “won this month” by the deal's Won timestamp. Use the accepted quotation total as won value unless the business approves another definition. Define accepted and sent counts by their respective event timestamps.
- **FR-DASH-005 [RECOMMENDED]:** Show raw accepted/sent counts and optionally the percentage. Do not mislabel a same-month ratio as a matched-cohort conversion rate.
- **FR-DASH-006 [RECOMMENDED]:** Do not add unlike currencies without an approved conversion policy. Use BDT for the initial implementation.
- **FR-DASH-007 [RECOMMENDED]:** Allow Director drill-down to underlying deals and quotations.

### 7.10 Audit

- **FR-AUD-001 [MANDATORY]:** Record every deal and quotation change with actor and timestamp.
- **FR-AUD-002 [MANDATORY, derived]:** Audit deal creation/update, owner and stage changes, Lost decisions, quotation creation and Draft edits, send, approval decisions, rejection, expiry, acceptance, deal win and cancellation of other quotations.
- **FR-AUD-003 [RECOMMENDED]:** Capture before/after values for material changes.
- **FR-AUD-004 [RECOMMENDED]:** Make audit records append-only for ordinary application users.
- **FR-AUD-005 [MANDATORY]:** Identify the acting user or system process; distinguish system events from user actions.
- **FR-AUD-006 [MANDATORY]:** Record a reliable timestamp for every audit event.

## 8. Business rules

| ID | Rule |
|---|---|
| BR-001 | Every deal has a customer, salesperson and expected amount. |
| BR-002 | A salesperson can access only their own deals. |
| BR-003 | A quotation belongs to one deal. |
| BR-004 | Every quotation line quantity is at least 1. |
| BR-005 | Totals are calculated from quantity × saved unit price. |
| BR-006 | Existing quotation prices are not changed by price-list updates. |
| BR-007 | Draft quotations may be edited by authorized users. |
| BR-008 | Sent quotations are immutable. |
| BR-009 | Revisions to sent quotations create new versions. |
| BR-010 | New quotations start as Draft. |
| BR-011 | Amounts above ৳100,000 require Director approval before sending. |
| BR-012 | Sent quotations are valid for 15 days, subject to agreed boundary semantics. |
| BR-013 | Expired quotations cannot be accepted. |
| BR-014 | Acceptance makes the parent deal Won. |
| BR-015 | Acceptance cancels all other quotations for the deal. |
| BR-016 | Acceptance, deal win and cancellation are atomic. |
| BR-017 | A deal cannot be manually marked Won. |
| BR-018 | A deal can be marked Lost only with a reason. |
| BR-019 | Every change records actor and timestamp. |
| BR-020 | Director dashboard shows current-month won deals, won value and accepted-versus-sent counts. |

## 9. Status models and workflows

### 9.1 Quotation statuses

Mandatory statuses are Draft, Sent, Accepted, Rejected and Expired. The brief also requires cancelling other quotations after acceptance but does not specify the status label.

**[RECOMMENDED]** Add a terminal `Cancelled` status (or equivalent) for those other quotations. Do not label them Rejected, because the customer may not have rejected them.

### 9.2 Proposed transition matrix

| Current | Action | Next | Conditions |
|---|---|---|---|
| — | Create | Draft | Valid deal and owner |
| Draft | Send | Sent | Valid lines and required approval |
| Draft | Edit | Draft | Authorized owner |
| Sent | Accept | Accepted | Unexpired; deal eligible |
| Sent | Reject | Rejected | Authorized rejection |
| Sent | Expire | Expired | Validity elapsed |
| Sent | Other quotation accepted | Cancelled | Same deal; same transaction |
| Accepted | Normal edit/transition | Not allowed | Terminal |
| Rejected | Normal edit/transition | Not allowed | New version required |
| Expired | Normal edit/transition | Not allowed | New version required |
| Cancelled | Normal edit/transition | Not allowed | Terminal |

### 9.3 Deal outcomes

- **Open:** Still being pursued.
- **Won:** Set only by successful quotation acceptance.
- **Lost:** Set by an authorized user with a required reason.

Intermediate pipeline stages are not defined in the source and should be configured only after the sales process is agreed.

### 9.4 Quotation lifecycle diagram

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Sent: Send after required approval
    Sent --> Accepted: Customer accepts before expiry
    Sent --> Rejected: Rejected
    Sent --> Expired: 15-day validity ends
    Sent --> Cancelled: Another quotation is accepted
    Accepted --> [*]
    Rejected --> [*]
    Expired --> [*]
    Cancelled --> [*]
```

### 9.5 High-value approval diagram

```mermaid
flowchart TD
    A[Salesperson prepares Draft] --> B[System calculates total]
    B --> C{Total above ৳100,000?}
    C -- No --> F[Eligible to send]
    C -- Yes --> D[Director approval requested]
    D --> E{Director decision}
    E -- Rejected --> G[Sending remains blocked]
    E -- Approved --> F
    F --> H[Send quotation]
    H --> I[Start 15-day validity]
```

### 9.6 Atomic acceptance diagram

```mermaid
flowchart TD
    A[Receive acceptance request] --> B[Validate actor and access]
    B --> C[Check Sent status and expiry]
    C --> D[Check deal eligibility]
    D --> E[Begin database transaction]
    E --> F[Mark selected quotation Accepted]
    F --> G[Mark parent deal Won]
    G --> H[Cancel other quotations for the deal]
    H --> I[Write audit events]
    I --> J[Commit transaction]
    J --> K[Return success]
    C --> X[Reject request]
    D --> X
    F --> Y[Rollback transaction]
    G --> Y
    H --> Y
    I --> Y
    Y --> Z[Return failure; no partial changes]
```

## 10. User interface requirements

The brief asks for a simple screen. The following is a practical minimum set.

### 10.1 Deal list

Display deal reference, customer, salesperson, expected amount, stage and last-updated date. Provide stage and customer filters. A salesperson sees only their own deals; the Director sees their authorized scope.

### 10.2 Deal detail

Display deal/customer/owner information, expected amount, stage and quotation version list. Provide actions to create a quotation, open a version and mark Lost (requiring a reason). Do not provide a manual Mark Won action.

### 10.3 Quotation editor

For a Draft, show deal/customer, version, product selector, quantity, saved unit price, line total and quotation total. Provide Save Draft, Submit for Approval (when needed) and Send (when eligible). Validation messages must identify the affected field or line.

### 10.4 Quotation detail

For a Sent quotation, show quotation reference/version, deal/customer, product lines, saved prices, quantities, total, status, sent date, valid-until date and approval/outcome information. It must be read-only.

### 10.5 Director approval screen

Show pending quotations with deal/customer, salesperson, version, total, submission date and line details. Provide Approve and Reject actions. **[RECOMMENDED]** Capture a decision comment.

### 10.6 Director dashboard

At minimum display:
1. Deals won this month.
2. Total value of deals won this month.
3. Accepted quotations.
4. Sent quotations.

**[RECOMMENDED]** Show accepted/sent as raw counts (for example, 7 of 18) and optionally a percentage, with drill-down.

## 11. API requirements

The brief requires an API but does not prescribe protocol or route names.

**[RECOMMENDED]** Use a versioned REST API with JSON over HTTPS. These route examples are illustrative and may be adapted to platform conventions.

### 11.1 Deal endpoints

| Method | Example endpoint | Purpose |
|---|---|---|
| POST | `/api/v1/crm/deals` | Create deal |
| GET | `/api/v1/crm/deals` | List/filter deals by stage/customer |
| GET | `/api/v1/crm/deals/{dealId}` | Get deal |
| PATCH | `/api/v1/crm/deals/{dealId}` | Update permitted fields |
| POST | `/api/v1/crm/deals/{dealId}/mark-lost` | Mark Lost with reason |
| GET | `/api/v1/crm/deals/{dealId}/quotations` | List quotation versions |

There must be no ordinary endpoint that permits manual Won status assignment.

### 11.2 Quotation endpoints

| Method | Example endpoint | Purpose |
|---|---|---|
| POST | `/api/v1/crm/deals/{dealId}/quotations` | Create Draft |
| GET | `/api/v1/crm/quotations/{quotationId}` | Get quotation |
| PATCH | `/api/v1/crm/quotations/{quotationId}` | Update Draft only |
| POST | `/api/v1/crm/quotations/{quotationId}/submit-for-approval` | Request approval |
| POST | `/api/v1/crm/quotations/{quotationId}/approve` | Approve |
| POST | `/api/v1/crm/quotations/{quotationId}/reject-approval` | Reject approval |
| POST | `/api/v1/crm/quotations/{quotationId}/send` | Send eligible quotation |
| POST | `/api/v1/crm/quotations/{quotationId}/accept` | Accept eligible quotation |
| POST | `/api/v1/crm/quotations/{quotationId}/reject` | Record rejection |
| POST | `/api/v1/crm/quotations/{quotationId}/create-version` | Create new Draft version |
| GET | `/api/v1/crm/quotations/{quotationId}/history` | Get history |

### 11.3 Dashboard and audit endpoints

| Method | Example endpoint | Purpose |
|---|---|---|
| GET | `/api/v1/crm/dashboard/director/monthly` | Monthly Director metrics |
| GET | `/api/v1/crm/deals/{dealId}/audit` | Deal audit history |
| GET | `/api/v1/crm/quotations/{quotationId}/audit` | Quotation audit history |

### 11.4 API enforcement

The API must:
- Validate required fields.
- Enforce tenant and salesperson ownership on every read/write.
- Enforce permissions independently of UI controls.
- Recalculate totals server-side.
- Reject quantities below 1.
- Reject edits to non-Draft quotations.
- Block sending when approval is pending/rejected.
- Reject acceptance of expired or otherwise ineligible quotations.
- Reject manual Won updates.
- Require Lost Reason.
- Return stable error codes and understandable messages.

**[RECOMMENDED]** Use consistent HTTP status codes and error payloads. Example:

```json
{
  "code": "QUOTATION_EXPIRED",
  "message": "This quotation has expired and cannot be accepted."
}
```

Suggested error codes: `DEAL_ACCESS_DENIED`, `QUOTATION_ACCESS_DENIED`, `QUANTITY_MUST_BE_AT_LEAST_ONE`, `QUOTATION_NOT_EDITABLE`, `DIRECTOR_APPROVAL_REQUIRED`, `APPROVAL_PENDING`, `APPROVAL_REJECTED`, `QUOTATION_EXPIRED`, `QUOTATION_NOT_ACCEPTABLE`, `DEAL_ALREADY_CLOSED`, `LOST_REASON_REQUIRED`, `DEAL_WON_BY_ACCEPTANCE_ONLY`, `CONCURRENT_ACCEPTANCE`.

## 12. Database and data integrity

The source requires a database but does not prescribe its engine or physical schema. The following is a logical model.

### 12.1 Suggested entities

**`CrmDeal`**
- `Id`
- `DealNumber`
- `CustomerId`
- `SalespersonId`
- `ExpectedAmount`
- `CurrencyCode`
- `Stage`
- `LostReason`
- `WonAt`
- `WonQuotationId`
- `CreatedAt`, `CreatedBy`
- `UpdatedAt`, `UpdatedBy`
- `TenantId` (for multi-tenant ERP)

**`CrmQuotation`**
- `Id`
- `DealId`
- `VersionNumber`
- `Status`
- `TotalAmount`
- `CurrencyCode`
- `PriceListId`
- `ApprovalStatus`
- `ApprovedBy`, `ApprovedAt`, `ApprovalComment`
- `SentAt`, `ValidUntil`
- `AcceptedAt`, `AcceptedBy`
- `RejectedAt`
- `CreatedAt`, `CreatedBy`
- `UpdatedAt`, `UpdatedBy`
- `TenantId`

**`CrmQuotationLine`**
- `Id`
- `QuotationId`
- `ProductId`
- `ProductCodeSnapshot`
- `ProductNameSnapshot`
- `Quantity`
- `UnitPriceSnapshot`
- `LineTotal`
- `CreatedAt`, `CreatedBy`
- `TenantId`

**`CrmQuotationApproval`**
- `Id`
- `TenantId`
- `QuotationId`
- `Decision`
- `ApproverUserId`
- `DecisionAt`
- `Comment`

**`CrmAuditEvent`**
- `Id`
- `TenantId`
- `EntityType`
- `EntityId`
- `Action`
- `FieldName` (where applicable)
- `OldValue`
- `NewValue`
- `ActorUserId`
- `ActorType` (User/System)
- `OccurredAt`
- `CorrelationId`

### 12.2 Relationships

- One customer has many deals.
- One salesperson owns many deals.
- One deal has many quotation versions.
- One quotation has many lines.
- One quotation may have approval records.
- Deals and quotations have many audit events.

### 12.3 Constraints and indexes

- Primary keys on all entities.
- Foreign keys between deals, quotations and lines.
- Unique `(DealId, VersionNumber)`.
- Quantity check constraint: quantity ≥ 1.
- Non-negative amount constraints where appropriate.
- Required customer and salesperson references on deals.
- Required deal reference on quotations.
- Tenant-aware relationship validation.
- Indexes for tenant, stage, customer, salesperson, quotation status, deal/version and reporting timestamps.

**[RECOMMENDED]** Use database transactions and concurrency controls for acceptance. Prevent two concurrent acceptance requests from producing two accepted quotations for one deal.

### 12.4 Price snapshot integrity

Example:
1. Sofa price is ৳60,000 when version 1 is prepared.
2. Version 1 stores unit price snapshot ৳60,000.
3. The price list is later changed to ৳65,000.
4. Version 1 continues to show and calculate using ৳60,000.
5. A newly prepared quotation may use ৳65,000.

Never recalculate a historical quotation from the current price list when displaying, sending, accepting or reporting its amount.

## 13. Non-functional requirements

The brief does not set measurable performance, availability or security targets. These are baseline recommendations for the ERP implementation and should align with platform-wide standards.

### 13.1 Security

- Require authentication for API access.
- Enforce authorization server-side.
- Apply salesperson ownership restrictions to IDs, lists, exports and nested resources.
- Require Director permission for approval.
- Audit sensitive actions.
- Use HTTPS.
- Prevent insecure direct object reference (IDOR) vulnerabilities by checking tenant and record access on every request.

### 13.2 Multi-tenancy

**[RECOMMENDED for the ERP platform]**
- Scope every deal, quotation, line, approval and audit event to a tenant.
- Prevent cross-tenant reads and writes.
- Establish tenant context from trusted authentication/session context, not an untrusted client field.
- Preserve tenant isolation in background expiry jobs and reporting.

### 13.3 Performance

**[RECOMMENDED]**
- Use server-side filtering and pagination.
- Index common filters and joins.
- Avoid unbounded dashboard scans as data grows.
- Do not recalculate historical prices from live master data.

Numeric response-time targets should follow the approved ERP platform baseline rather than being invented for this brief.

### 13.4 Reliability

- Acceptance must be transactional.
- Failed acceptance must not leave partial changes.
- Duplicate requests must not create duplicate outcomes.
- Expiry processing must be retryable.
- Timestamps must be consistent.

### 13.5 Auditability

- Audit events identify actor and timestamp.
- Material changes capture before/after values.
- Authorized reviewers can inspect history.
- Ordinary users cannot alter audit history.

### 13.6 Usability and localization

**[RECOMMENDED for Bangladesh-focused ERP]**
- Format currency as BDT (for example, ৳63,000).
- Follow the ERP's Bangla/English localization approach.
- Display dates/times in tenant locale and time zone.
- Explain why blocked actions cannot proceed.
- Make pending Director approvals easy to identify.

## 14. Detailed business scenarios

### Scenario 1 — Create a deal and quotation

Mr Hasan contacts Acme Furniture. Rahim creates a deal, assigns himself as salesperson and enters expected amount ৳80,000. He creates a Draft quotation with one sofa at ৳60,000 and two cushions at ৳1,500 each.

Calculation:
- Sofa: 1 × ৳60,000 = ৳60,000
- Cushions: 2 × ৳1,500 = ৳3,000
- Total: ৳63,000

Expected result: the deal and Draft quotation are saved, with the total calculated by the system.

### Scenario 2 — Price changes after quotation creation

Version 1 saves the sofa at ৳60,000. The price list later changes to ৳65,000. Opening version 1 must still show ৳60,000. A new quotation may use the new price.

### Scenario 3 — Customer requests a revision

Mr Hasan rejects version 1 as too expensive. Rahim creates version 2 as a new Draft, changes the sofa selection and saves a new total (for example, ৳48,000). Version 1 remains unchanged and visible as Rejected.

### Scenario 4 — High-value approval

Rahim prepares a quotation for ৳120,000. The system blocks sending and requests Director approval. The Director reviews the exact version and approves it. Only then can Rahim send it. Approval and send events are audited.

### Scenario 5 — Expiry

A quotation is sent. After its 15-day validity period, it is Expired. An acceptance attempt is refused and the deal does not become Won. Expiry must be checked synchronously even if a scheduled expiry task is delayed.

### Scenario 6 — Acceptance

Mr Hasan accepts version 2. In one transaction, the system marks version 2 Accepted, marks the deal Won, cancels the other quotations for that deal and writes audit events. Either all changes commit or none do.

### Scenario 7 — Unauthorized salesperson access

Rahim changes a deal ID in an API request to access Karim's deal. The API checks tenant and ownership and denies access. The same restriction applies to quotations and search results.

### Scenario 8 — Lost deal

A salesperson selects Mark Lost. A blank reason is rejected. With a reason, the deal becomes Lost and the actor, timestamp and reason are recorded.

### Scenario 9 — Director monthly view

The Director's dashboard shows an example month with 7 deals won, total won value ৳420,000 and 7 accepted out of 18 sent quotations. These figures must be calculated from persisted events using documented definitions.

## 15. Acceptance criteria and test cases

| ID | Test | Expected result |
|---|---|---|
| AT-001 | Create deal with customer, salesperson and expected amount | Saved |
| AT-002 | Create deal without customer | Validation error |
| AT-003 | Create quotation | Status Draft |
| AT-004 | Add line with quantity 1 | Accepted |
| AT-005 | Add line with quantity 0 | Rejected |
| AT-006 | Add line with negative quantity | Rejected |
| AT-007 | Sofa ৳60,000 × 1 plus cushions ৳1,500 × 2 | Total ৳63,000 |
| AT-008 | Change price list from ৳60,000 to ৳65,000 after quotation creation | Existing quotation remains ৳60,000 |
| AT-009 | Edit Sent quotation | Rejected |
| AT-010 | Create new version | New Draft; old version unchanged |
| AT-011 | List versions for a deal | All versions and statuses shown |
| AT-012 | Send quotation exactly ৳100,000 | No approval under literal `>` interpretation |
| AT-013 | Send quotation ৳100,001 | Director approval required |
| AT-014 | Send while approval pending | Blocked |
| AT-015 | Director approves; salesperson sends | Quotation becomes Sent |
| AT-016 | Accept valid Sent quotation | Acceptance proceeds if other rules pass |
| AT-017 | Accept after expiry | Refused |
| AT-018 | Accept a valid quotation | Quotation Accepted; deal Won |
| AT-019 | Accept one version when other versions exist | Other quotations Cancelled |
| AT-020 | Inject failure during acceptance | Transaction rolls back all changes |
| AT-021 | Concurrently accept two versions of one deal | At most one succeeds |
| AT-022 | Set deal Won through generic update API | Rejected |
| AT-023 | Mark Lost without reason | Rejected |
| AT-024 | Mark Lost with reason | Saved with reason |
| AT-025 | Salesperson requests another salesperson's deal | Access denied |
| AT-026 | Salesperson requests another salesperson's quotation | Access denied |
| AT-027 | Director opens monthly dashboard | Required metrics displayed |
| AT-028 | Update deal or quotation | Actor and timestamp audited |
| AT-029 | Expiry process runs | Sent expired quotation becomes Expired |
| AT-030 | Accept after expiry while expiry job is delayed | Acceptance still refused |

### 15.1 Atomic acceptance test detail

Initial state: Deal D-100 is Open; quotations V1 and V2 are Sent and unexpired.

Accept V2. Expected committed state:
- V2 = Accepted
- Deal D-100 = Won
- V1 = Cancelled

Failure injection: force an error after V2 is updated but before other quotations are cancelled. The transaction must roll back. Final state must remain Deal Open, V1 Sent and V2 Sent.

## 16. Reporting definitions

### 16.1 Deals won this month

Count deals whose `WonAt` timestamp falls within the current calendar month in the tenant's configured reporting time zone.

### 16.2 Total won value this month

**[RECOMMENDED]** Sum the total of the quotation that caused each deal to become Won, for deals whose `WonAt` falls within the month. The accepted quotation total is the closest defined “what was really sold” value in this scope. Do not substitute Expected Amount unless the business explicitly chooses that definition.

### 16.3 Accepted quotations

Count quotations whose `AcceptedAt` falls within the reporting month.

### 16.4 Sent quotations

For the simple monthly dashboard, count quotations whose `SentAt` falls within the reporting month.

**Reporting caveat:** Accepted in month divided by sent in month is a simple period ratio, not necessarily a matched-cohort conversion rate. Some quotations sent this month may be accepted later; some accepted this month may have been sent earlier. A true cohort conversion report needs a defined observation window and grouping by send date.

## 17. Validation and edge cases

Explicitly handle:
1. Missing or invalid customer reference.
2. Inactive salesperson.
3. Quotation with no lines.
4. Product removed from an active price list after Draft creation.
5. Price-list change while a Draft is being edited.
6. API attempt to manipulate a saved unit price.
7. Draft changed after approval.
8. Director approval of a stale/different version.
9. Quotation expires while acceptance page is open.
10. Two users attempt to accept different versions concurrently.
11. Deal marked Lost while acceptance is in progress.
12. Acceptance request retried after network timeout.
13. Expiry job runs more than once.
14. Guessed quotation/deal identifier.
15. Cross-tenant access attempt.
16. Month boundary or reporting time-zone difference.
17. Exactly ৳100,000 versus ৳100,001.
18. Manual Won update through a generic endpoint.

The system must fail safely: no inconsistent states, unauthorized disclosure or silent changes to historical prices.

## 18. Configuration

The source defines initial values of approval above ৳100,000 and validity of 15 days.

**[RECOMMENDED]** Store these as controlled settings:

| Setting | Initial value | Notes |
|---|---:|---|
| High-value approval threshold | BDT 100,000 | Applies to amounts strictly above threshold, pending confirmation |
| Quotation validity | 15 days | Exact date-boundary semantics to be agreed |
| Default currency | BDT | Based on source examples |
| Basic deal outcomes | Open, Won, Lost | Further stages configurable |
| Other quotation outcome | Cancelled | Recommended status after another version is accepted |

Only authorized administrators should change settings. Changes should be audited. A policy change must not silently rewrite expiry or approval history for quotations already sent.

## 19. Implementation recommendations

1. Treat sent quotations as immutable customer-facing records.
2. Enforce rules in the API/domain service and reinforce invariants with database constraints.
3. Implement acceptance as one transactional domain operation.
4. Keep deal stage separate from quotation status.
5. Store the accepted quotation ID on the Won deal to support reporting.
6. Decide and record the acceptance evidence/channel before implementation.
7. Keep invoices, payments, delivery, stock, discounts and taxes out of this project.

## 20. Open business decisions

| ID | Decision | Recommended starting point |
|---|---|---|
| OQ-001 | Who records customer acceptance? | Controlled acceptance action with actor, timestamp and evidence; decide if customer self-service is needed |
| OQ-002 | What does 15 days mean? | Document calendar-day or elapsed-hour rule and tenant time zone |
| OQ-003 | Is threshold `>` or `>=` ৳100,000? | Literal source wording: strictly greater than |
| OQ-004 | Status of other quotations after acceptance? | Distinct Cancelled status |
| OQ-005 | Intermediate deal stages? | Start with Open/Won/Lost; add configurable stages if required |
| OQ-006 | Can Lost deals reopen? | Disallow by default; if needed, permission-controlled and audited |
| OQ-007 | Can a Director approve their own quotation? | Prefer separation of duties; confirm policy |
| OQ-008 | Is BDT the only currency? | Start with BDT |
| OQ-009 | How is a quotation delivered? | Send state is required; channel/PDF/email delivery is not specified |
| OQ-010 | Can a sent quotation be withdrawn? | Not specified; define before adding a transition |

## 21. Delivery plan

### Phase 1 — Core records and calculation
- Deal create/list/detail
- Customer and salesperson references
- Draft quotation and lines
- Price-list lookup
- Quantity validation
- Server-side calculation
- Price snapshot persistence

### Phase 2 — Lifecycle and versions
- Send quotation
- Sent immutability
- New version creation
- Rejected and Expired states
- Version history

### Phase 3 — Approval and access
- Salesperson ownership restrictions
- Director role and approval queue
- Threshold enforcement
- Approval history
- Send blocking until approval

### Phase 4 — Acceptance and audit
- 15-day validity
- Acceptance validation
- Atomic deal win and cancellation
- Lost reason
- Audit history and concurrency tests

### Phase 5 — Dashboard and acceptance
- Director monthly dashboard
- Reporting definitions
- End-to-end, security and tenant-isolation tests
- Failure-injection and concurrent-acceptance tests

## 22. Definition of done

Project 3 is ready for acceptance when:
- All mandatory functional requirements are implemented.
- Business rules and status transitions are enforced.
- Salesperson ownership is enforced by the API.
- High-value approval is required before sending.
- Sent quotations are immutable and revisions create new versions.
- Price snapshots survive price-list changes.
- Expired quotations cannot be accepted.
- Acceptance, deal win and cancellation are atomic.
- Manual Won updates are blocked.
- Lost deals require a reason.
- Director dashboard shows the required monthly figures using documented definitions.
- Material changes record actor and timestamp.
- Acceptance tests pass.
- Explicitly excluded features remain out of scope.

## Appendix A — Traceability to the supplied question paper

| Source item | Coverage |
|---|---|
| 01 Record | Deal requirements; quotation creation and calculation |
| 02 Check | Quantity validation; price snapshot integrity |
| 03 Flow | Quotation lifecycle and versioning |
| 04 Find | Deal filters and quotation version history |
| 05 Access | Salesperson ownership and Director approval |
| 06 Time | 15-day validity and expiry |
| 07 Numbers | Director dashboard and reporting definitions |
| 08 History | Atomic acceptance, Won/Lost rules and audit |

## Appendix B — Source limitations

The supplied question paper is a short brief. It does not provide the detailed specification referenced by its local file URL, UI mockups, existing API conventions, authentication contracts, physical database technology, customer acceptance method, intermediate deal stages, exact 15-day boundary semantics, currency precision, multi-currency behavior, quotation delivery requirements, or performance/availability targets.

These have therefore been marked as recommendations or open decisions rather than presented as facts from the source.

---

**End of document**
