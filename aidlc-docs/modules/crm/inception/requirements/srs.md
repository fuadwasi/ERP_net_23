# Software Requirements Specification (SRS) - CRM Quotations & Deal Management (`crm.quotations`)

**Module:** CRM Quotations & Deal Management  
**Program:** ERP_net_23  
**Author:** John (Product Manager, BMAD)  
**Date:** 2026-12-19  
**Status:** Ready for Requirements gate review and verification (pending Product Owner gate approval; no CRM application code before Design/Units gates)  
**Governing source:** `docs/CRM_Quotations_Deal_Management_Complete.md` Revision 0.2 (Appendix Z traceability only). Where the spec and this SRS differ, Revision 0.2 plus confirmed D-CRM-01 ERP module integration wins; deviations are recorded in `decisions.md`.

## 1. Purpose, Scope and Integration

This SRS specifies the CRM Quotations & Deal Management module (`crm.quotations`) as a tenant-scoped module inside the existing `ERP_net_23` platform. It covers 99 functional requirements (73 MANDATORY + 26 RECOMMENDED), 22 business rules, 16 non-functional requirements, 25 edge cases, 88 acceptance tests, 9 settings, 9 business scenarios and platform integration requirements.

**Out of scope:** invoices, payments, delivery, stock, discounts, taxes, per-line price overrides, multi-currency, customer self-service portal, payroll, lead generation, marketing, customer service, reopening Lost deals in v1, intermediate deal stages unless OQ-09 changes, and manual Won actions.

**Platform integration requirements (D-CRM-01):**
- Module ID `crm.quotations`; entitlement `module:crm.quotations`; manifest permissions/navigation/config/localization/jobs/events/migrations/data-ownership; enable/disable per tenant without data loss; additive migrations only.
- Every CRM table/entity has `TenantId` + EF query filter + strict SQL Server RLS filter/block predicates; cross-tenant reads/writes return 404 and tenant context comes from authenticated session/membership, never an untrusted client field.
- Reuse core identity (`User`/`TenantMembership`, MFA/session), RBAC/resource permissions/data scopes/ABAC/SoD, localization (`bn-BD`/`en`), hash-chained append-only audit (`AuditEvents`), database email queue + configurable 60-second dispatcher (no direct SMTP), PDF/documents, numbering, configuration/settings, tenant-safe cache (`ICacheService`; never cache deals/quotes/approvals/secrets), and shared CSV/XLSX bulk import/export framework.
- Roles: `CrmSalesperson` (own deals/quotes), `CrmSalesDirector` (all tenant deals/quotes, approvals, dashboard, reassign), `CrmAdmin` (reference data/settings/import/demo-seed management, no deal access by default unless also assigned sales role).
- Error/status rules: 401 unauthenticated, 403 role/permission denied, 404 missing/not-owned/cross-tenant (anti-enumeration), 422 field-level validation, 409 business conflict with stable code; totals server-computed; AUTH/HTTPS/input validation/no stack traces; paging default 50/max 200 for deal/quotation lists; audit/PDF/evidence/export routes authorized.
- **AMD-01..AMD-05 applicability:** AMD-01 Bangladesh jurisdiction/labour-law framework applies as platform context (CRM uses BD/BDT/Asia/Dhaka defaults; labour-law rule packs are out of CRM business scope), AMD-02 bilingual bn-BD/en + BDT/Dhaka is directly binding, AMD-03 queued-only email + 60s configurable dispatcher is binding, AMD-04 tenant-safe cache/no secrets is binding, AMD-05 mandatory `agy` verification/issue-log/gate rule is binding.

## 2. Actors and Permission Matrix

- **Salesperson:** creates own deals; views/edits own deals and own Draft quotations; sends/rejects/withdraws/records acceptance for own eligible quotations; marks own open deals Lost with reason.
- **Sales Director:** all salesperson capabilities in tenant scope where allowed; approves/rejects high-value quotations (cannot approve own creations by default); reassigns owner with reason; views all tenant deals/quotations/audit; Director dashboard/drill-down; PDF download for tenant deals.
- **CRM Admin:** reference masters/settings/import/demo-data management; no deal/quotation access by role default.
- **System:** computes totals/hashes, enforces transitions, expiry job/notices, writes `System` audit events.
- **Tenant governance:** enables module/entitlement and assigns CRM roles; generic tenant owner/admin does not automatically gain deal access.
- **Platform admin/support:** platform module metadata/support access only; no tenant deal data without approved audited support grant.

## 3. Functional Requirements (99 = 73 MANDATORY + 26 RECOMMENDED)

Each FR ID below is normative and must be mapped to code and named tests. MANDATORY items are non-waivable; RECOMMENDED items are implemented or explicitly PO-deferred with rationale.



### 3.1 Deals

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

### 3.2 Quotation creation and calculation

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

### 3.3 Lifecycle and versioning

| ID | Label | Requirement |
|---|---|---|
| FR-LIFE-001 | MANDATORY | New quotations start as Draft. |
| FR-LIFE-002 | MANDATORY | A Draft becomes Sent only after send checks and any required approval. |
| FR-LIFE-003 | MANDATORY | A Sent quotation is immutable: lines, quantities, prices, totals and customer-facing content. |
| FR-LIFE-004 | MANDATORY | A revision is a new version under the same deal. |
| FR-LIFE-005 | MANDATORY | Show every version of a deal with its number and status. |
| FR-LIFE-006 | MANDATORY | A Sent quotation can be marked Rejected by the salesperson with a rejection note, or by the Director. |
| FR-LIFE-007 | MANDATORY | A Sent quotation becomes Expired after 15 days (section 3.5). |
| FR-LIFE-008 | MANDATORY | Status changes happen only through named actions; there is no generic status update. |
| FR-LIFE-009 | RECOMMENDED | "Create new version" copies lines from a chosen version into a new Draft. The old version is unchanged. |
| FR-LIFE-010 | RECOMMENDED | Version numbers are assigned by the system and are never reused. |
| FR-LIFE-011 | RECOMMENDED | Discard a Draft that was never sent. It becomes Cancelled with reason DiscardedDraft; it is never hard-deleted. |
| FR-LIFE-012 | RECOMMENDED | Withdraw a Sent quotation before acceptance, with a required reason. It becomes Withdrawn and can no longer be accepted. |

### 3.4 Approval (high-value)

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

### 3.5 Validity and expiry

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

### 3.6 Acceptance, win and cancellation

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

### 3.7 Rejection, Lost and withdrawal

| ID | Label | Requirement |
|---|---|---|
| FR-REJ-001 | MANDATORY | Record a Sent quotation as Rejected, with a note. |
| FR-REJ-002 | MANDATORY | Mark a deal Lost with a reason from the controlled list. "Other" requires text. |
| FR-REJ-003 | MANDATORY | Refuse Lost with a blank or missing reason. |
| FR-REJ-004 | MANDATORY | Lost is final in v1. Reopening is not available (D-04). |
| FR-REJ-005 | MANDATORY | When a deal becomes Lost, its Sent quotations become Withdrawn with reason DealLost, in the same transaction. Draft quotations become Cancelled with reason DealLost. |
| FR-REJ-006 | RECOMMENDED | Preserve Lost reason, actor and time. |

### 3.8 Search and history

| ID | Label | Requirement |
|---|---|---|
| FR-FIND-001 | MANDATORY | Filter deals by stage. |
| FR-FIND-002 | MANDATORY | Filter deals by customer. |
| FR-FIND-003 | MANDATORY | Show every quotation version of a deal with its status. |
| FR-FIND-004 | MANDATORY | Ownership applies to search results as well as to single records. |
| FR-FIND-005 | RECOMMENDED | Each version shows lines, saved prices, total, status, sent date, expiry, approval and outcome. |
| FR-FIND-006 | RECOMMENDED | Server-side paging and sorting. |

### 3.9 Director dashboard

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

Definitions are in section 11.

### 3.10 Printable quotation

| ID | Label | Requirement |
|---|---|---|
| FR-PDF-001 | RECOMMENDED | Generate a PDF for any Sent or later-state version. Draft versions show a DRAFT watermark and cannot be sent to a customer. |
| FR-PDF-002 | RECOMMENDED | The PDF shows company name, deal reference, version, date, validity date, customer, lines, quantities, unit prices, totals, and terms text from settings. |
| FR-PDF-003 | MANDATORY | The PDF is generated from stored snapshots, never from the current price list. |
| FR-PDF-004 | RECOMMENDED | Store the generated PDF with its ContentHash so a later copy can be checked. |

### 3.11 Notifications

| ID | Label | Requirement |
|---|---|---|
| FR-NOT-001 | RECOMMENDED | In-app notifications for approval requested, approval decided, deal Won, and expiry approaching. |
| FR-NOT-002 | RECOMMENDED | Email for the same events through an outbox table, with retry and dead-letter handling. |

### 3.12 Audit

| ID | Label | Requirement |
|---|---|---|
| FR-AUD-001 | MANDATORY | Record every deal and quotation change with actor, timestamp and action. |
| FR-AUD-002 | MANDATORY | Audit: deal create and update; owner and stage changes; Lost; quotation create and Draft edits; send; approval requests and decisions; rejection; withdrawal; discard; expiry; acceptance; win; cancellation of other quotations. |
| FR-AUD-003 | MANDATORY | Identify the acting user or system process. |
| FR-AUD-004 | MANDATORY | Audit rows are append-only for application users. |
| FR-AUD-005 | RECOMMENDED | Before and after values for material fields. |
| FR-AUD-006 | RECOMMENDED | A correlation ID links all audit rows from one request. |

---


## 4. Business Rules (22)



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
| BR-20 | The Director dashboard shows current-month won deals, won value and accepted versus sent counts, using the definitions in section 11. |
| BR-21 | Historical quotations are never recalculated from the current price list. |
| BR-22 | Settings changes never rewrite the expiry or approval history of quotations already sent. |

---


## 5. Non-Functional Requirements (16)



| ID | Area | Requirement |
|---|---|---|
| NFR-01 | Security | Authentication required on every route. Authorisation checked on the server for every request, including nested resources and search. |
| NFR-02 | Security | Ownership failures return 404 (section 7). Test every route for cross-owner access. |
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
| NFR-13 | Usability | Blocked actions explain why, using the error codes in section 7. Pending approvals are visible on the Director screen. |
| NFR-14 | Accessibility | Keyboard-usable screens, real labels, readable on a phone. |
| NFR-15 | Logging | No customer personal data beyond name and contact details in logs. |
| NFR-16 | Localisation (ERP option) | If D-01 changes to the ERP option, the UI follows the ERP's Bangla and English localisation approach, and dates and times use the tenant locale and time zone. |

---


## 6. Data Model and Persistence Requirements

All CRM entities derive from `TenantEntity` (Guid Id + TenantId) with audit metadata (`CreatedAtUtc`, `CreatedByUserId`, `UpdatedAtUtc`, `UpdatedByUserId`, `RowVersion` where mutable) and EF Core UTC DateTime conversions. Planned tables/columns (detailed in Application Design ERD; migration parity mandatory):
- **Reference masters:** `CrmCustomers` (code, name, contact/email/phone/city/address, isActive, unique tenant+code); `CrmProducts` (code, name, isActive, unique tenant+code); `CrmPriceLists` (code, name, currency BDT, isActive); `CrmPriceListItems` (priceListId, version, productId, unitPrice decimal(18,2), effective/valid range, unique version+product; historical rows immutable); `CrmSalespeople` (TenantId, UserId/TenantMembershipId, optional employeeReference, displayName/code, isActive; unique tenant+user; no password/credential columns).
- **Deals:** `CrmDeals` (dealNumber unique per tenant, customerId FK, ownerSalespersonId FK, expectedAmount decimal(18,2)>=0, stage Open/Won/Lost, wonAt/wonQuotationId both-or-none, lostAt/lostBy/lostReasonCode/lostReasonText with Other requiring text, RowVersion).
- **Quotations:** `CrmQuotations` (dealId FK, versionNumber unique `(DealId, VersionNumber)` never reused, status/approvalStatus enums, totalAmount decimal(18,2), currency BDT, contentHash, sentAt/sentBy/validUntil, acceptedAt/acceptedBy/acceptanceEvidenceRef/acceptanceChannel, rejectedAt/rejectedBy/rejectionNote, withdrawnAt/withdrawnBy/withdrawalReason, cancelledAt/cancelReason, expiredAt, RowVersion, filtered unique index one Accepted per DealId).
- **Canonical enumerations (spec 6.5 + D-CRM-02):** QuotationStatus = `Draft, Sent, Accepted, Rejected, Expired, Withdrawn, Cancelled`; ApprovalStatus = `NotRequired, Pending, Approved, Rejected`; DealStage = `Open, Won, Lost`; CancelReason = `AcceptedOtherVersion, DiscardedDraft, DealLost`; LostReasonCode = `PriceTooHigh, CustomerChoseCompetitor, ProjectPostponed, NoResponse, Other` (free text required for Other); WithdrawalReason = required free text; AcceptanceChannel = `SignedCopy, Email, PhoneNote, Other`; EvidenceType = same acceptance/evidence channel set with optional reference/file.
- **Lines:** `CrmQuotationLines` (quotationId FK, productId, productCodeSnapshot, productNameSnapshot, priceListId/version, quantity int CHECK >=1, unitPriceSnapshot decimal(18,2)>=0, lineTotal decimal(18,2), immutable after Sent).
- **Approvals:** `CrmQuotationApprovals` (quotationId FK, contentHash, requestedBy/requestedAt, decision Pending/Approved/Rejected, decidedBy/decidedAt, comment; only approval store; multiple rows per resubmission).
- **Evidence:** `CrmQuotationEvidence` (quotationId, type, reference, optional fileRef/documentId, recordedBy/recordedAt).
- **PDF:** `CrmQuotationPdf` (quotationId, contentHash, stored PDF/document reference, generated metadata) or equivalent core document metadata reference.
- **Idempotency:** `CrmIdempotencyKeys` unique key `(TenantId, Key, OperationScope, ActorUserId)` where `OperationScope` is the named operation (`quotation.send`/`quotation.accept`/`quotation.approve`, excluding `{quotationId}`), `RequestHash` covers method+path/resourceId+body, response snapshot/status stored, createdAt/expiresAt 30 days. Same key for same request/quotation replays; same key for a different quotation/resource or payload under the same operation returns `409 IDEMPOTENCY_KEY_REUSED` (decisions D-CRM-17, AT-ACC-06/07).
- **Notice dedupe:** quotation notice log/idempotency keys prevent duplicate 3-day expiry notices per quotation/version.
- **Audit:** use core `AuditEvents` hash chain via `IAuditService.AppendAsync` in same transaction/UoW; spec `CrmAuditEvent` fields map to action/resourceType/resourceId/detailsJson/actor/correlation/occurredAt; no mutable CRM audit table; application users cannot update/delete audit rows.
- **Indexes/constraints:** Deal indexes on stage/owner/customer/wonAt/lostAt; Quotation indexes on deal/status/sentAt/acceptedAt/validUntil; Audit `(ResourceType, ResourceId, OccurredAt)`; entity CHECKs listed above; strict SQL Server RLS filter/block on every CRM table; EF global query filters.

## 7. API Surface Requirements

Platform convention prefix `/api/app/crm/...` (spec `/api/v1/crm/...` illustrative routes are mapped to platform conventions). All routes require authenticated session + tenant context + module entitlement + permission/ownership checks; client tenant IDs are ignored/untrusted; error envelope `{code,message,details,correlationId}`; `Idempotency-Key` honored on send/accept/approve.
- **Reference:** `GET /api/app/crm/customers?search=`, `GET /api/app/crm/products?priceList=`, `GET /api/app/crm/price-lists`, `GET /api/app/crm/salespeople`; Admin writes under `/api/app/crm/admin/customers|products|price-lists|price-list-items|salespeople`; `/api/app/crm/admin/settings` read/update; shared bulk import endpoint/templates for CRM reference types.
- **Deals:** `POST /api/app/crm/deals`; `GET /api/app/crm/deals?stage=&customerId=&page=&pageSize=&sortBy=&sortDir=&search=`; `GET /api/app/crm/deals/{dealId}`; `PATCH /api/app/crm/deals/{dealId}` (Open updates only; stage Won rejected `409 DEAL_WON_BY_ACCEPTANCE_ONLY`); `POST /api/app/crm/deals/{dealId}/mark-lost`; `POST /api/app/crm/deals/{dealId}/reassign`; `GET /api/app/crm/deals/{dealId}/quotations`; `GET /api/app/crm/deals/{dealId}/audit`.
- **Quotations:** `POST /api/app/crm/deals/{dealId}/quotations`; `GET /api/app/crm/quotations/{quotationId}`; lines add/patch quantity/delete; `POST .../refresh-prices` preview/apply; `POST .../submit-for-approval`; `POST .../approve` (Idempotency-Key); `POST .../reject-approval`; `POST .../send` (Idempotency-Key); `POST .../accept` (Idempotency-Key, evidence); `POST .../reject`; `POST .../withdraw`; `POST .../discard`; `POST .../create-version`; `GET .../pdf`; `GET .../history`; `GET .../audit`; `GET /api/app/crm/approvals/pending` (Director queue); `GET /api/app/crm/quotations/expiring?days=3`.
- **Dashboard:** `GET /api/app/crm/dashboard/director?month=YYYY-MM`; `GET /api/app/crm/dashboard/director/drill?metric=&month=`.
- **Demo/test data (guarded):** `POST /api/app/crm/admin/demo-data` body `{profile: "AcmeScenario"|"BulkVolume"|"Both", reset?: false}`; requires `crm.demo_data.manage` + test-env `Crm__DemoData__Enabled=true` (default false), `Crm__DemoData__ResetEnabled=true` required for any reset (default false), fresh verified backup before destructive reset, seed only synthetic data, idempotent, audited; optional `Erp.DbMigrator --crm-demo-seed`. Pre-seed capacity check via `GET /api/app/tenants/current/usage` (DEMO Standard cap vs users; DEMO2 Enterprise cap), and test-server/rollback constraints D-CRM-19 (Section 18 execution pipeline) must be followed: app-directory backup plus verified pre-migration SQL backup, health checks on all 3 domains, rollback via app backup/database restore/module-disable switch.
- **Validation/error codes:** SRS section 7 codes from spec 10.5 (`LINE_QUANTITY_INVALID`, `QUOTATION_NOT_EDITABLE`, `QUOTATION_NO_LINES`, `APPROVAL_REQUIRED`, `APPROVAL_PENDING`, `APPROVAL_REJECTED`, `APPROVAL_STALE`, `APPROVER_IS_CREATOR`, `PRICE_LIST_ITEM_UNAVAILABLE`, `QUOTATION_EXPIRED`, `QUOTATION_NOT_ACCEPTABLE`, `DEAL_ALREADY_CLOSED`, `EVIDENCE_REQUIRED`, `LOST_REASON_REQUIRED`, `DEAL_WON_BY_ACCEPTANCE_ONLY`, `IDEMPOTENCY_KEY_REUSED`, `OWNER_INACTIVE`, `REOPEN_NOT_ALLOWED`, `RESOURCE_NOT_FOUND`) + platform codes, with 422/409/403/404 statuses and Bangla/English localized messages.
- **Idempotency:** same key+same request replays original status/body including success without duplicate audit/send/win; same key different request/resource under same operation -> `409 IDEMPOTENCY_KEY_REUSED`; 30-day expiry.

## 8. Status Models, Workflows and Guards



### 8.1 Quotation status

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

### 8.2 Transition matrix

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

### 8.3 Deal stage

- **Open:** the default. Editing, sending and quoting are allowed.
- **Won:** set only by acceptance (BR-16).
- **Lost:** set by the Lost action with a reason. Final in v1 (FR-REJ-004).

### 8.4 Quotation lifecycle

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

**Text fallback:** Draft is editable; above-threshold Draft becomes PendingApproval on submit; Director approves to ApprovedDraft or rejects back to Draft with comment; content change invalidates approval; send moves Draft/ApprovedDraft to Sent (no approval needed below threshold); Sent moves to Accepted (before ValidUntil with evidence), Rejected, Expired, Withdrawn, or Cancelled; final states cannot be edited.

Approval status is stored separately from the quotation status. The diagram shows it as a state for clarity.

### 8.5 Approval flow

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

**Text fallback:** Salesperson prepares Draft; System computes total/ContentHash; total <= BDT 1,00,000 is eligible to send; total > threshold requires submit-for-approval (Pending); Director rejects back to Draft or approves bound to current ContentHash; content change invalidates approval and requires resubmission; send checks hash, Open deal, lines and sets Sent with `ValidUntil = SentAt + 15 days`.

### 8.6 Acceptance flow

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

**Text fallback:** Acceptance request with Idempotency-Key checks replay (same quotation returns original; different quotation/request returns 409 IDEMPOTENCY_KEY_REUSED); validates actor ownership/Director and evidence; begins transaction and locks deal row; refuses closed deals (`DEAL_ALREADY_CLOSED`) or non-Sent/expired quotes; marks quotation Accepted + evidence, deal Won + WonQuotationId, cancels other Draft/Sent versions, writes audit events, commits and stores idempotency result.

### 8.7 Lost deal flow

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

**Text fallback:** Valid Lost reason required (otherwise 422 LOST_REASON_REQUIRED); begin transaction and lock deal row; refuse non-Open deal; mark deal Lost; Sent versions become Withdrawn (DealLost), Draft versions become Cancelled (DealLost); audit and commit atomically.

---


**Canonical transition/guard rules:** Draft editable only; Sent/final immutable; Draft discard -> Cancelled (`DiscardedDraft`); Sent withdraw with reason -> Withdrawn; Sent reject with note/actor -> Rejected; submit-for-approval Pending when total > threshold; approve/reject only Pending + not creator; any content edit invalidates approved/pending approval (`APPROVAL_STALE`/resubmit); send requires Draft + lines + approval satisfied (NotRequired, or Approved matching ContentHash) + Open deal; send sets SentAt/By/ValidUntil=SentAt+15×24h; expiry job changes Sent -> Expired idempotently; acceptance requires Sent + now<ValidUntil + Open deal + no accepted version + evidence -> quotation Accepted + deal Won/WonQuotationId + other Drafts/Sent cancelled appropriately (`AcceptedOtherVersion`) atomically under deal row lock; Lost requires reason + marks deal Lost + Sent -> Withdrawn (`DealLost`) + Draft -> Cancelled (`DealLost`) under same deal lock; reopen -> `REOPEN_NOT_ALLOWED`; Cross-tenant/ownership -> 404; role/permission -> 403.

## 9. Edge Cases E-01..E-25 (25)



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


## 10. Acceptance Test Criteria AT-* (88)

The named acceptance tests below are normative; each must map to at least one automated test (unit, real SQL API/integration, Angular, or Playwright) and QA checkpoint. Test names follow `Method_WhenCondition_ExpectOutcome` and test IDs are referenced in trace/QA documents.



Each test is named after its ID. Expected values use the question paper's examples.

### 10.1 Deals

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

### 10.2 Quotation creation and calculation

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

### 10.3 Lifecycle and versioning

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

### 10.4 Approval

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

### 10.5 Validity and expiry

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

### 10.6 Acceptance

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

### 10.7 Lost and withdrawal

| ID | Given | When | Then |
|---|---|---|---|
| AT-LOST-01 | Deal Open with Sent version 1 and Draft version 2 | Mark Lost with reason | Lost; version 1 Withdrawn (DealLost); version 2 Cancelled (DealLost) |
| AT-LOST-02 | Lost deal | Create version | Refused (deal not Open) |
| AT-LOST-03 | Lost deal | Reopen | 409 REOPEN_NOT_ALLOWED |
| AT-LOST-04 | Reason Other with no text | Mark Lost | 422 |

### 10.8 Access and security

| ID | Given | When | Then |
|---|---|---|---|
| AT-SEC-01 | Salesperson A | Requests a quotation of B | 404 |
| AT-SEC-02 | Salesperson A | Lists quotations, including B's | B's not returned |
| AT-SEC-03 | Salesperson A | Downloads PDF of B's quotation | 404 |
| AT-SEC-04 | Any user | Calls any route without a token | 401 |
| AT-SEC-05 | Salesperson | Calls Director dashboard | 403 |
| AT-SEC-06 | Salesperson | Calls reassign | 403 |
| AT-SEC-07 | Guessed IDs | Sequential ID probing | Always 404 for missing and not-owned records alike |

### 10.9 Audit

| ID | Given | When | Then |
|---|---|---|---|
| AT-AUD-01 | Deal updated | Audit read | Row with actor, UTC time, before and after |
| AT-AUD-02 | Any audit row | Application user attempts update or delete | Refused |
| AT-AUD-03 | Acceptance | Audit read | Rows for accepted, won, and each cancellation, sharing one correlation ID |

### 10.10 Director dashboard

| ID | Given | When | Then |
|---|---|---|---|
| AT-DASH-01 | Seed December: 7 deals won, ৳4,20,000 total, 7 of 18 quotations accepted | Dashboard for December | 7; ৳4,20,000; 7 of 18 |
| AT-DASH-02 | Deal won 30 Nov 23:30 UTC (1 Dec Dhaka) | December dashboard | Counted in December |
| AT-DASH-03 | Quotations sent in November, accepted in December | December dashboard | Counted as accepted in December, not as sent |
| AT-DASH-04 | Salesperson calls dashboard | Request | 403 |
| AT-DASH-05 | Lost deals in December | Dashboard | Count by LostReasonCode shown |
| AT-DASH-06 | Sent unexpired quotations | Dashboard | Outstanding pipeline value shown |

### 10.11 PDF

| ID | Given | When | Then |
|---|---|---|---|
| AT-PDF-01 | Draft | PDF requested | Watermarked DRAFT; cannot be sent |
| AT-PDF-02 | Sent version; price list later changed | PDF generated | Shows snapshot prices and total |
| AT-PDF-03 | Sent version | PDF hash stored | Hash matches later regeneration from snapshots |

---


## 11. Reporting Definitions (Asia/Dhaka Calendar Months)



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


**Additional reporting rules:** all source timestamps stored UTC and converted to Asia/Dhaka for month boundaries; `Deals won this month` = Stage=Won and WonAt in month; total won value = sum TotalAmount of WonQuotationId for those deals; accepted quotations = Status=Accepted and AcceptedAt in month; sent quotations = SentAt in month regardless later status; raw accepted/sent shown e.g. `7 of 18` (optional same-month ratio explicitly labelled not cohort); outstanding pipeline = sum TotalAmount of Sent quotes with ValidUntil > now; Lost this month grouped by LostReasonCode; all queries indexed, Director-role-only with drill-down.

## 12. Settings (9) and Decision/Open Question Resolution

Settings are audited/versioned, changeable only by CRM Admin, never rewrite history of already-sent quotations (BR-22): high-value approval threshold `100000` BDT (strictly above), quotation validity days `15` (15×24h), default currency `BDT`, deal stages `Open,Won,Lost`, cancel reasons `AcceptedOtherVersion,DiscardedDraft,DealLost`, expiring-soon window days `3`, idempotency key lifetime days `30`, default business time zone `Asia/Dhaka`, PDF terms text empty until supplied.
D-01/OQ-02 superseded by D-CRM-01 ERP multi-tenant module; D-02/OQ-01 acceptance actor/evidence D-CRM-02; OQ-03 validity; OQ-04 Director scope; OQ-05 integer quantity; OQ-06 PDF terms; OQ-07 self-approval default false; OQ-08 Draft discard; OQ-09 stages; OQ-10 BDT; OQ-11 performance; OQ-01..OQ-11 resolved with rationale/status in `decisions.md`. D-CRM-19 test-server deployment/backup/rollback constraints are defined in `decisions.md` and the execution pipeline Section 18: existing test server, verified app-dir + SQL database backups before migration, health/readiness checks on all 3 domains, black-box report gitignored, rollback via app restore/DB restore/module-disable switch.

## 13. Traceability and Verification Requirements

- Every FR, BR, NFR, AT and edge case must appear in `trace-matrix.md` and be linked to an implementation unit/story and named automated test; counts: FR 99 (73 mandatory/26 recommended), BR 22, NFR 16, AT 88, E 25, settings 9, scenarios 9.
- Verification: pure unit tests (fakes only) for every BR/policy; architecture tests for layering/module boundary/repository/UoW/no direct SMTP/cache confinement/RLS parity/no hardcoded strings; real SQL Server API/integration tests covering all routes/statuses/tenant isolation/concurrency/rollback/idempotency/audit/outbox/cache/bulk/demo data; Angular tests/lint/build; Playwright bilingual flows; security/dependency/performance/clean-clone checks; `bmad-review` and mandatory `agy` evidence/issue log.
- Dev/test demo data: `AcmeScenario` in DEMO (exact Dec 2026: 7 won, BDT 420,000, 7 accepted of 18 sent per reporting definitions); `BulkVolume` in DEMO2 (~100-120 customers, 50 products, 500 deals, ~900 quotations etc) with guarded idempotent synthetic seeding; no real external email/credentials committed; DEMO/DEMO2 seat capacity checked before seed; reset disabled by default and requires flag+backup.

## 14. AMD-01..AMD-05 Applicability Trace

| Amendment | Applicability to CRM | Where satisfied/traced |
|---|---|---|
| AMD-01 Bangladesh jurisdiction/labour-law | Platform defaults BD/BDT/Asia/Dhaka apply; labour-law rule sets are out of CRM business scope (no HR/payroll features) | SRS §1/§12, BR-CRM-18, platform rule/skill `erp-bangladesh-compliance`, global rules |
| AMD-02 Bangla/English localization & regional formatting | Binding for CRM UI/errors/templates/notifications/PDF/exports; bn-BD/en fallback; BDT lakh; Dhaka dates | SRS §1/§12, FR-NOT/PDF/DASH, NFR-11/12/16, BR-CRM-18, localization design/tests |
| AMD-03 database email queue/60s configurable dispatcher/no direct SMTP | Binding for CRM approval/deal-won/expiry notifications/emails | SRS §1/§7, FR-NOT-001..002, BR-CRM-15, NFR, email queue architecture/design/tests |
| AMD-04 tenant-safe in-memory caching/no secrets | Binding for safe CRM metadata only; never deals/quotes/approvals/evidence/secrets | SRS §1/§14, BR-CRM-01/BR-CRM-17/BR-CRM-18/BR-CRM-19/BR-CRM-20, architecture tests/caching design |
| AMD-05 mandatory `agy` verification/issue log/gate rule | Binding for every CRM BMAD batch and gates; `AGY-CRM` issue log under module reviews | SRS §13, module audit/state/reviews/agy, requirements verification evidence |

BMAD agent: John

