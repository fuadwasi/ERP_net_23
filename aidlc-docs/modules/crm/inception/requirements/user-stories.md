# User Stories & Acceptance Criteria - CRM Quotations & Deal Management (`crm.quotations`)

**Module:** CRM Quotations & Deal Management  
**Program:** ERP_net_23  
**Author:** Sofia (Product Owner, BMAD)  
**Date:** 2026-12-19  
**Status:** Story batch draft ready for `bmad-review` and mandatory `agy` verification (pending Story gate approval)  
**Sources:** CRM BRD/PRD/SRS/decisions/trace matrix; spec Revision 0.2; personas/epics.

**Conventions:** each story is vertical with strict Given/when/then acceptance criteria (at least three), named tests (`At*`/`Edge*`/`Method_WhenCondition_ExpectOutcome`) and explicit `AT-*`/`E-*` IDs. Every one of 88 ATs and 25 edge cases appears in its owning story criteria below and in `inception/plans/trace-matrix.md`. Full FR/BR/NFR/settings/scenario/AMD mappings are in `inception/plans/trace-matrix.md`.

## Epic EP-CRM-01 - Module Foundation, Reference Masters & Settings (U-CRM-01)

### US-CRM-001 - have CRM available as module `crm.quotations` with permissions/roles and tenant enablement

**As** a Tenant Administrator, **I want** have CRM available as module `crm.quotations` with permissions/roles and tenant enablement, **so that** only authorized enabled tenants use CRM while existing ERP behavior stays intact.

**Acceptance criteria:**
- **Given** an active DEMO tenant and registered `crm.quotations` manifest, **when** I enable the module and query `/api/app/crm/customers` as an entitled CRM Admin, **then** the API returns 200 and existing ERP health/module tests remain green. (`Module_WhenEnabledForTenant_ExpectCrmRoutesAccessibleAndCoreIntact`)
- **Given** a tenant without `module:crm.quotations` entitlement, **when** any `/api/app/crm/...` route is called, **then** the API returns 403 `ENTITLEMENT_REQUIRED`. (`Module_WhenTenantNotEntitled_Expect403ENTITLEMENTREQUIRED`)
- **Given** an authenticated request with no tenant context (or no token), **when** a CRM route is called, **then** the API returns 403 `TENANT_CONTEXT_REQUIRED` (or 401 for no token). (`Module_WhenNoTenantOrToken_Expect403Or401`)
- **Given** the module is disabled after data exists and then re-enabled, **when** CRM is queried again, **then** existing CRM data remains intact. (`Module_WhenDisabledThenReenabled_ExpectDataPreserved`)

**Unit/Epic:** EP-CRM-01 / U-CRM-01. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

### US-CRM-002 - maintain customers, products, price lists/versions/items and salespeople mappings

**As** a CRM Admin, **I want** maintain customers, products, price lists/versions/items and salespeople mappings, **so that** sales quotations use controlled current reference data without changing history.

**Acceptance criteria:**
- **Given** a CRM Admin, **when** I create/update/inactivate customer/product/price-list/salesperson records with unique codes, **then** records persist within my tenant and are listed. (`CrmReference_WhenValidCrudByAdmin_ExpectPersistedAndListed`)
- **Given** an existing tenant customer code, **when** another customer with the same code is created, **then** the API returns 409 conflict and no duplicate is created. (`CrmReference_WhenDuplicateCode_Expect409Conflict`)
- **Given** a salesperson mapped to existing ERP user/membership, **when** the record is created, **then** no duplicate credential/password is stored and mapping is tenant-scoped. (`CrmSalesperson_WhenLinkedToMembership_ExpectNoDuplicateCredentials`)
- **Given** a Salesperson/non-CRM-Admin, **when** admin reference write is submitted (or cross-tenant access attempted), **then** the API returns 403 (or 404 for cross-tenant). (`CrmReference_WhenUnauthorizedOrCrossTenant_Expect403Or404`)

**Unit/Epic:** EP-CRM-01 / U-CRM-01. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

### US-CRM-003 - configure controlled CRM settings with audit/history

**As** a CRM Admin, **I want** configure controlled CRM settings with audit/history, **so that** policies are auditable and never rewrite sent-quotation history.

**Acceptance criteria:**
- **Given** Setting changed (threshold, validity), **when** this scenario occurs, **then** Applies only to quotations created or sent after the change (BR-22). (`Edge24_WhenSettingChanged_ExpectAppliesOnlyToNewQuotationsBR22`, E-24).
- **Given** default CRM settings, **when** settings are read, **then** threshold=100000 BDT, validity=15 days, currency=BDT, stages=Open/Won/Lost, cancel reasons=AcceptedOtherVersion/DiscardedDraft/DealLost, expiring window=3 days, idempotency lifetime=30 days, timezone=Asia/Dhaka, PDF terms empty. (`CrmSettings_WhenDefaultRead_ExpectSpecInitialValues`)
- **Given** a CRM Admin changes approval threshold/validity, **when** the change is saved and audited, **then** new values apply to new/edited/sent quotes while already-sent quotations keep prior expiry/approval/history (BR-22). (`CrmSettings_WhenChanged_ExpectAuditAndNoHistoricalRewrite`)
- **Given** a non-CRM-Admin or invalid value, **when** settings update is submitted, **then** API returns 403 or 422 with fields. (`CrmSettings_WhenUnauthorizedOrInvalid_Expect403Or422`)
- **Given** safe reference/settings cache entries, **when** reference/settings change, **then** tenant-scoped cache invalidates/version-bumps and no deal/quotation data is cached. (`CrmCache_WhenReferenceOrSettingsChanged_ExpectInvalidatedAndNoDealCache`)

**Unit/Epic:** EP-CRM-01 / U-CRM-01. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** E-24.

### US-CRM-004 - enforce EF filters and SQL Server RLS with strict 404 on every CRM table

**As** a Security owner, **I want** enforce EF filters and SQL Server RLS with strict 404 on every CRM table, **so that** CRM data never leaks across tenants or owners.

**Acceptance criteria:**
- **Given** Salesperson A, **when** Requests a quotation of B, **then** 404. (`AtSec01_WhenRequestsAQuotationOfB_Expect404`, AT-SEC-01)
- **Given** Salesperson A, **when** Lists quotations, including B's, **then** B's not returned. (`AtSec02_WhenListsQuotationsIncludingBS_ExpectBSNotReturned`, AT-SEC-02)
- **Given** Salesperson A, **when** Downloads PDF of B's quotation, **then** 404. (`AtSec03_WhenDownloadsPDFOfBSQuotation_Expect404`, AT-SEC-03)
- **Given** Any user, **when** Calls any route without a token, **then** 401. (`AtSec04_WhenCallsAnyRouteWithoutAToken_Expect401`, AT-SEC-04)
- **Given** Salesperson, **when** Calls Director dashboard, **then** 403. (`AtSec05_WhenCallsDirectorDashboard_Expect403`, AT-SEC-05)
- **Given** Guessed IDs, **when** Sequential ID probing, **then** Always 404 for missing and not-owned records alike. (`AtSec07_WhenSequentialIDProbing_ExpectAlways404ForMissingAndNotOwnedRecordsAlike`, AT-SEC-07)
- **Given** Guessed quotation or deal ID, **when** this scenario occurs, **then** 404, identical to a missing record. (`Edge14_GuessedQuotationOrDealID_Expect404IdenticalToAMissingRecord`, E-14).
- **Given** Cross-owner or cross-tenant access, **when** this scenario occurs, **then** 404. (`Edge15_CrossOwnerOrCrossTenantAccess_Expect404`, E-15).

**Unit/Epic:** EP-CRM-01 / U-CRM-01. **Mapped ATs:** AT-SEC-01, AT-SEC-02, AT-SEC-03, AT-SEC-04, AT-SEC-05, AT-SEC-07. **Mapped Edges:** E-14, E-15.

## Epic EP-CRM-02 - Deals & Draft Quotations (U-CRM-02)

### US-CRM-006 - create and find my own deals with filters/paging and see expected-vs-accepted variance for Won deals

**As** a Salesperson, **I want** create and find my own deals with filters/paging and see expected-vs-accepted variance for Won deals, **so that** I can manage customer opportunities securely.

**Acceptance criteria:**
- **Given** Active customer and salesperson, **when** Deal created with expected 80,000, **then** 201; stage Open; deal number generated. (`AtDeal01_WhenDealCreatedWithExpected80000_Expect201StageOpenDealNumberGenerated`, AT-DEAL-01)
- **Given** No customer, **when** Deal created, **then** 422 naming customerId. (`AtDeal02_WhenDealCreated_Expect422NamingCustomerId`, AT-DEAL-02)
- **Given** Salesperson A's deal, **when** Salesperson B requests it, **then** 404. (`AtDeal03_WhenSalespersonBRequestsIt_Expect404`, AT-DEAL-03)
- **Given** Deals in Open, Won and Lost, **when** Filter stage=Open, **then** Only Open deals returned. (`AtDeal04_WhenFilterStageOpen_ExpectOnlyOpenDealsReturned`, AT-DEAL-04)
- **Given** Deals for two customers, **when** Filter by customer, **then** Only that customer's deals. (`AtDeal05_WhenFilterByCustomer_ExpectOnlyThatCustomerSDeals`, AT-DEAL-05)
- **Given** Salesperson B lists deals, **when** Searching with another owner's ID in the query, **then** Only own deals; no other rows. (`AtDeal06_WhenSearchingWithAnotherOwnerSIDInTheQuery_ExpectOnlyOwnDealsNoOtherRows`, AT-DEAL-06)
- **Given** Customer reference missing or inactive, **when** this scenario occurs, **then** Deal create refused, 422 naming customerId. (`Edge01_CustomerReferenceMissingOrInactive_ExpectDealCreateRefused422NamingCustomerId`, E-01).
- **Given** a Won deal whose accepted quotation total differs from expected amount, **when** an authorized user views the deal detail/read model, **then** the variance between expected amount and accepted quotation total is displayed (FR-DEAL-011; `CrmDeal_WhenWonExpectedVaries_ExpectVarianceShown`).

**Unit/Epic:** EP-CRM-02 / U-CRM-02. **Mapped ATs:** AT-DEAL-01, AT-DEAL-02, AT-DEAL-03, AT-DEAL-04, AT-DEAL-05, AT-DEAL-06. **Mapped Edges:** E-01.

### US-CRM-007 - update Open deal fields while manual Won is impossible

**As** a Salesperson/Director, **I want** update Open deal fields while manual Won is impossible, **so that** only quotation acceptance can win a deal.

**Acceptance criteria:**
- **Given** Deal Open, **when** PATCH with stage=Won, **then** 409 DEAL_WON_BY_ACCEPTANCE_ONLY; no change. (`AtDeal09_WhenPATCHWithStageWon_Expect409DEALWONBYACCEPTANCEONLYNoChange`, AT-DEAL-09)
- **Given** Generic update attempts to set Won, **when** this scenario occurs, **then** Refused (DEAL_WON_BY_ACCEPTANCE_ONLY). (`Edge18_GenericUpdateAttemptsToSetWon_ExpectRefusedDEALWONBYACCEPTANCEONLY`, E-18).

- **Given** a Won/Lost deal, **when** PATCH attempts reopen/stage change, **then** the API refuses with 409 `REOPEN_NOT_ALLOWED`/`DEAL_WON_BY_ACCEPTANCE_ONLY` (`CrmDeal_WhenClosedUpdated_Expect409`).
- **Given** a deal with immutable ownership/stage/customer fields, **when** a non-authorized update is attempted, **then** no unauthorized mutation occurs and audit records the refusal (`CrmDeal_WhenImmutableFieldChanged_ExpectValidationRefusal`).

**Unit/Epic:** EP-CRM-02 / U-CRM-02. **Mapped ATs:** AT-DEAL-09. **Mapped Edges:** E-18.

### US-CRM-008 - mark an Open deal Lost only with a reason

**As** a Authorized salesperson/Director, **I want** mark an Open deal Lost only with a reason, **so that** lost business is explained and final.

**Acceptance criteria:**
- **Given** Deal Open, **when** Mark Lost with empty reason, **then** 422 LOST_REASON_REQUIRED; stage unchanged. (`AtDeal07_WhenMarkLostWithEmptyReason_Expect422LOSTREASONREQUIREDStageUnchanged`, AT-DEAL-07)
- **Given** Deal Open, **when** Mark Lost with reason PriceTooHigh, **then** Lost; LostAt, LostBy, reason saved; audited. (`AtDeal08_WhenMarkLostWithReasonPriceTooHigh_ExpectLostLostAtLostByReasonSavedAudited`, AT-DEAL-08)

- **Given** a Lost deal, **when** any reopen or new-version attempt is made, **then** the API refuses with 409 `REOPEN_NOT_ALLOWED`/deal-not-Open and audit records no mutation (`CrmDealLost_WhenReopenOrVersionRequested_ExpectRefusedFinal`).
- **Given** a Lost deal, **when** audit/history is read, **then** actor, UTC timestamp, reason code/Other text and before/after state are present and immutable (`CrmDealLost_WhenAuditRead_ExpectActorTimeReasonAndHistory`).

**Unit/Epic:** EP-CRM-02 / U-CRM-02. **Mapped ATs:** AT-DEAL-07, AT-DEAL-08. **Mapped Edges:** none.

### US-CRM-009 - reassign a deal to an active salesperson with reason

**As** a Sales Director, **I want** reassign a deal to an active salesperson with reason, **so that** ownership stays accurate and inactive-owner deals are flagged.

**Acceptance criteria:**
- **Given** Deal Open, **when** Director reassigns to an active salesperson, with reason, **then** Owner changed; audit row. (`AtDeal10_WhenDirectorReassignsToAnActiveSalespersonWithReason_ExpectOwnerChangedAuditRow`, AT-DEAL-10)
- **Given** Deal Open, **when** Reassign to an inactive salesperson, **then** 422 OWNER_INACTIVE. (`AtDeal11_WhenReassignToAnInactiveSalesperson_Expect422OWNERINACTIVE`, AT-DEAL-11)
- **Given** Salesperson, **when** Calls reassign, **then** 403. (`AtSec06_WhenCallsReassign_Expect403`, AT-SEC-06)
- **Given** Owner inactive, **when** this scenario occurs, **then** Cannot create or reassign to them (OWNER_INACTIVE). Existing open deals stay with them until the Director reassigns; the Director dashboard lists them as needing reassignment. (`Edge02_OwnerInactive_ExpectCannotCreateOrReassignToThemOWNERINACTIVEExistingOpenDealsStayWithThem`, E-02).

**Unit/Epic:** EP-CRM-02 / U-CRM-02. **Mapped ATs:** AT-DEAL-10, AT-DEAL-11, AT-SEC-06. **Mapped Edges:** E-02.

### US-CRM-010 - create a Draft quotation under my Open deal

**As** a Salesperson, **I want** create a Draft quotation under my Open deal, **so that** I can build customer pricing from the price list.

**Acceptance criteria:**
- **Given** Own Open deal, **when** Draft created, **then** Status Draft; ApprovalStatus NotRequired; version 1. (`AtQuo01_WhenDraftCreated_ExpectStatusDraftApprovalStatusNotRequiredVersion1`, AT-QUO-01)

- **Given** a Won/Lost deal or another salesperson's deal, **when** creating a Draft quotation, **then** the API refuses with 409/404 and returns no data (`CrmQuote_WhenDealClosedOrNotOwned_ExpectRefusalNoLeak`).
- **Given** a Draft with a later version, **when** another version is created, **then** the next version number is assigned sequentially and never reused (`CrmQuote_WhenNextVersionRequested_ExpectSequentialNumberNeverReused`).
- **Given** an Open deal owned by the salesperson, **when** creating a Draft, **then** the Draft contains no lines initially and server totals are zero (`CrmQuoteDraft_WhenCreated_ExpectNoLinesZeroTotal`).

**Unit/Epic:** EP-CRM-02 / U-CRM-02. **Mapped ATs:** AT-QUO-01. **Mapped Edges:** none.

### US-CRM-011 - add/edit/remove Draft lines with integer quantity, price snapshots and server totals

**As** a Salesperson, **I want** add/edit/remove Draft lines with integer quantity, price snapshots and server totals, **so that** quotes are accurate and tamper-resistant.

**Acceptance criteria:**
- **Given** Draft, **when** Line added with quantity 1, **then** 201; line total equals unit price. (`AtQuo02_WhenLineAddedWithQuantity1_Expect201LineTotalEqualsUnitPrice`, AT-QUO-02)
- **Given** Draft, **when** Line quantity 0, **then** 422 LINE_QUANTITY_INVALID. (`AtQuo03_WhenLineQuantity0_Expect422LINEQUANTITYINVALID`, AT-QUO-03)
- **Given** Draft, **when** Line quantity -2, **then** 422 LINE_QUANTITY_INVALID. (`AtQuo04_WhenLineQuantityNegative2_Expect422LINEQUANTITYINVALID`, AT-QUO-04)
- **Given** Draft, **when** Line quantity 1.5, **then** 422 LINE_QUANTITY_INVALID. (`AtQuo05_WhenLineQuantityOnePointFive_Expect422LINEQUANTITYINVALID`, AT-QUO-05)
- **Given** Sofa 60,000 × 1; cushion 1,500 × 2, **when** Totals computed, **then** Line totals 60,000 and 3,000; quotation total 63,000. (`AtQuo06_WhenTotalsComputed_ExpectLineTotals60000And3000QuotationTotal63000`, AT-QUO-06)
- **Given** Client sends total 1, **when** Quotation saved, **then** Server total 63,000; client value ignored. (`AtQuo07_WhenQuotationSaved_ExpectServerTotal63000ClientValueIgnored`, AT-QUO-07)
- **Given** Draft with lines, **when** Salesperson sends unit price 1 in the API, **then** Refused or ignored; snapshot unchanged. (`AtQuo10_WhenSalespersonSendsUnitPrice1InTheAPI_ExpectRefusedOrIgnoredSnapshotUnchanged`, AT-QUO-10)
- **Given** Draft with no lines, **when** Send, **then** 422 QUOTATION_NO_LINES. (`AtQuo13_WhenSend_Expect422QUOTATIONNOLINES`, AT-QUO-13)
- **Given** Line added from price list version 3, **when** Quotation saved, **then** Line stores PriceListId and PriceListVersion 3. (`AtQuo14_WhenQuotationSaved_ExpectLineStoresPriceListIdAndPriceListVersion3`, AT-QUO-14)
- **Given** Quotation with no lines, **when** this scenario occurs, **then** Can be saved as Draft; cannot be sent (QUOTATION_NO_LINES). (`Edge03_QuotationWithNoLines_ExpectCanBeSavedAsDraftCannotBeSentQUOTATIONNOLINES`, E-03).
- **Given** Product removed from the price list after a Draft line was added, **when** this scenario occurs, **then** Line stays with its snapshot; quotation can still be sent; user is warned (FR-QUO-015). (`Edge04_ProductRemovedFromThePriceListAfterADraftLineWasAdded_ExpectLineStaysWithItsSnapshotQuotationCanStillBeSentUserIsWarnedFRQUO015`, E-04).
- **Given** Price list changed while a Draft is open, **when** this scenario occurs, **then** Draft keeps its prices. Refresh is explicit (FR-QUO-014). (`Edge05_PriceListChangedWhileADraftIsOpen_ExpectDraftKeepsItsPricesRefreshIsExplicitFRQUO014`, E-05).
- **Given** API attempts to set a unit price, **when** this scenario occurs, **then** Field ignored or refused with 422; price is never taken from the client. (`Edge06_APIAttemptsToSetAUnitPrice_ExpectFieldIgnoredOrRefusedWith422PriceIsNeverTakenFromTheClient`, E-06).
- **Given** Quantity given as a decimal, **when** this scenario occurs, **then** Refused (LINE_QUANTITY_INVALID). Integer only (D-05). (`Edge23_QuantityGivenAsADecimal_ExpectRefusedLINEQUANTITYINVALIDIntegerOnlyD05`, E-23).

**Unit/Epic:** EP-CRM-02 / U-CRM-02. **Mapped ATs:** AT-QUO-02, AT-QUO-03, AT-QUO-04, AT-QUO-05, AT-QUO-06, AT-QUO-07, AT-QUO-10, AT-QUO-13, AT-QUO-14. **Mapped Edges:** E-03, E-04, E-05, E-06, E-23.

### US-CRM-012 - keep snapshots unchanged when price lists change and explicitly preview/apply Draft refresh

**As** a Salesperson/auditor, **I want** keep snapshots unchanged when price lists change and explicitly preview/apply Draft refresh, **so that** customer-quoted prices never change silently.

**Acceptance criteria:**
- **Given** Draft line with sofa at 60,000, **when** Price list changed to 65,000, **then** Line still 60,000. (`AtQuo08_WhenPriceListChangedTo65000_ExpectLineStill60000`, AT-QUO-08)
- **Given** Draft line with sofa at 60,000, **when** Refresh prices previewed and applied, **then** Line 65,000; old and new shown before apply. (`AtQuo09_WhenRefreshPricesPreviewedAndApplied_ExpectLine65000OldAndNewShownBeforeApply`, AT-QUO-09)

- **Given** a Sent quotation with an old price snapshot, **when** refresh-prices is requested, **then** 409 `QUOTATION_NOT_EDITABLE` and the snapshot remains unchanged (`CrmQuote_WhenRefreshOnSent_Expect409`).
- **Given** a Draft with a product removed from the active price list, **when** read/sent, **then** the historical line snapshot stays and send warns while remaining allowed (`CrmQuoteDraft_WhenProductRemoved_ExpectSnapshotKeptWarningAndSendAllowed`).
- **Given** a new price-list version, **when** historical version rows/quotations are read, **then** they are unchanged and only new Drafts use the new version (`CrmPriceList_WhenNewVersionCreated_ExpectHistoricalRowsImmutable`).

**Unit/Epic:** EP-CRM-02 / U-CRM-02. **Mapped ATs:** AT-QUO-08, AT-QUO-09. **Mapped Edges:** none.

### US-CRM-013 - edit only Drafts, discard Drafts, and create new versions for final quotations

**As** a Salesperson, **I want** edit only Drafts, discard Drafts, and create new versions for final quotations, **so that** sent customer records stay immutable and versions are traceable.

**Acceptance criteria:**
- **Given** Sent quotation, **when** Edit line quantity, **then** 409 QUOTATION_NOT_EDITABLE. (`AtQuo11_WhenEditLineQuantity_Expect409QUOTATIONNOTEDITABLE`, AT-QUO-11)
- **Given** Sent quotation, **when** Edit via PATCH on quotation, **then** 409 QUOTATION_NOT_EDITABLE. (`AtQuo12_WhenEditViaPATCHOnQuotation_Expect409QUOTATIONNOTEDITABLE`, AT-QUO-12)
- **Given** Sent version 1, **when** Create new version, **then** New Draft version 2 with copied lines; version 1 unchanged. (`AtLife01_WhenCreateNewVersion_ExpectNewDraftVersion2WithCopiedLinesVersion1Unchanged`, AT-LIFE-01)
- **Given** Version 1 Sent, version 2 Draft, **when** Create another version, **then** Version 3; numbers never reused. (`AtLife02_WhenCreateAnotherVersion_ExpectVersion3NumbersNeverReused`, AT-LIFE-02)
- **Given** Versions 1 (Rejected) and 2 (Sent), **when** List versions for deal, **then** Both shown with statuses. (`AtLife03_WhenListVersionsForDeal_ExpectBothShownWithStatuses`, AT-LIFE-03)
- **Given** Sent quotation, **when** Any generic status update attempted, **then** Refused; no generic route exists. (`AtLife04_WhenAnyGenericStatusUpdateAttempted_ExpectRefusedNoGenericRouteExists`, AT-LIFE-04)
- **Given** Draft, **when** Discard, **then** Status Cancelled with reason DiscardedDraft; row kept. (`AtLife05_WhenDiscard_ExpectStatusCancelledWithReasonDiscardedDraftRowKept`, AT-LIFE-05)

**Unit/Epic:** EP-CRM-02 / U-CRM-02. **Mapped ATs:** AT-QUO-11, AT-QUO-12, AT-LIFE-01, AT-LIFE-02, AT-LIFE-03, AT-LIFE-04, AT-LIFE-05. **Mapped Edges:** none.

## Epic EP-CRM-03 - Lifecycle, Approval & Expiry (U-CRM-03)

### US-CRM-014 - withdraw or reject a Sent quotation with required reason/note

**As** a Salesperson/Director, **I want** withdraw or reject a Sent quotation with required reason/note, **so that** outcomes are explicit, auditable and final.

**Acceptance criteria:**
- **Given** Sent, **when** Withdraw without reason, **then** 422. (`AtLife06_WhenWithdrawWithoutReason_Expect422`, AT-LIFE-06)
- **Given** Sent, **when** Withdraw with reason, **then** Withdrawn; cannot be accepted afterwards. (`AtLife07_WhenWithdrawWithReason_ExpectWithdrawnCannotBeAcceptedAfterwards`, AT-LIFE-07)
- **Given** Rejected version, **when** Accept attempted, **then** 409 QUOTATION_NOT_ACCEPTABLE. (`AtLife08_WhenAcceptAttempted_Expect409QUOTATIONNOTACCEPTABLE`, AT-LIFE-08)

**Unit/Epic:** EP-CRM-03 / U-CRM-03. **Mapped ATs:** AT-LIFE-06, AT-LIFE-07, AT-LIFE-08. **Mapped Edges:** none.

### US-CRM-015 - send an eligible Draft and lock its content forever

**As** a Salesperson, **I want** send an eligible Draft and lock its content forever, **so that** customer-facing terms are fixed.

**Acceptance criteria:**
- **Given** a Draft with no lines, **when** send is requested, **then** API returns 422 `QUOTATION_NO_LINES`. (`CrmSend_WhenNoLines_Expect422QUOTATIONNOLINES`)
- **Given** an eligible Draft (NotRequired or Approved matching hash, Open deal, lines present), **when** send with valid Idempotency-Key, **then** status Sent with SentAt/SentBy/ValidUntil=SentAt+15x24h and audit; replay returns original without second send/audit. (`CrmSend_WhenEligible_ExpectSentValidUntilAndIdempotentReplay`)
- **Given** a Sent/final quotation or stale approval hash, **when** edit/send again is attempted, **then** refused immutable/`APPROVAL_STALE` with content unchanged. (`CrmSend_WhenAlreadySentOrStaleApproval_ExpectRefusedImmutable`)

**Unit/Epic:** EP-CRM-03 / U-CRM-03. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

### US-CRM-016 - approve or reject submitted high-value quotations in a queue with strict threshold

**As** a Sales Director, **I want** approve or reject submitted high-value quotations in a queue with strict threshold, **so that** high-value offers are controlled.

**Acceptance criteria:**
- **Given** Draft total 1,00,000 exactly, **when** Send, **then** Sent without approval. (`AtApp01_WhenSend_ExpectSentWithoutApproval`, AT-APP-01)
- **Given** Draft total 1,00,001, **when** Send without approval, **then** 409 APPROVAL_REQUIRED. (`AtApp02_WhenSendWithoutApproval_Expect409APPROVALREQUIRED`, AT-APP-02)
- **Given** Draft 1,00,001 pending, **when** Send, **then** 409 APPROVAL_PENDING. (`AtApp03_WhenSend_Expect409APPROVALPENDING`, AT-APP-03)
- **Given** Draft 1,20,000, **when** Director approves; salesperson sends, **then** Sent; approval record shows approver and time. (`AtApp04_WhenDirectorApprovesSalespersonSends_ExpectSentApprovalRecordShowsApproverAndTime`, AT-APP-04)
- **Given** Pending approval, **when** Director rejects with comment, **then** Draft; ApprovalStatus Rejected; send refused. (`AtApp07_WhenDirectorRejectsWithComment_ExpectDraftApprovalStatusRejectedSendRefused`, AT-APP-07)
- **Given** Pending approval, **when** Director rejects with no comment, **then** 422. (`AtApp09_WhenDirectorRejectsWithNoComment_Expect422`, AT-APP-09)
- **Given** Director created the quotation, **when** Director approves own, **then** 403 APPROVER_IS_CREATOR. (`AtApp10_WhenDirectorApprovesOwn_Expect403APPROVERISCREATOR`, AT-APP-10)
- **Given** Salesperson calls approve, **when** Approve called, **then** 403. (`AtApp12_WhenApproveCalled_Expect403`, AT-APP-12)
- **Given** Exactly 1,00,000 versus 1,00,001, **when** this scenario occurs, **then** 1,00,000: no approval. 1,00,001: approval required. (`Edge17_Exactly100000Versus100001_Expect100000NoApproval100001ApprovalRequired`, E-17).
- **Given** Director approves own quotation, **when** this scenario occurs, **then** Refused (APPROVER_IS_CREATOR). Another Director approves, if one exists. If none exists, the setting in OQ-07 applies. (`Edge19_WhenDirectorApprovesOwn_ExpectRefusedApproverIsCreatorOrOq07SettingApplies`, E-19).

**Unit/Epic:** EP-CRM-03 / U-CRM-03. **Mapped ATs:** AT-APP-01, AT-APP-02, AT-APP-03, AT-APP-04, AT-APP-07, AT-APP-09, AT-APP-10, AT-APP-12. **Mapped Edges:** E-17, E-19.

### US-CRM-017 - have approved Draft edits invalidate approval and preserve resubmission history

**As** a Salesperson, **I want** have approved Draft edits invalidate approval and preserve resubmission history, **so that** approvals always match exact content.

**Acceptance criteria:**
- **Given** Approved draft 1,20,000, **when** Salesperson lowers a line; total 90,000, **then** Approval invalidated (BR-11); send refused until resubmitted. (`AtApp05_WhenSalespersonLowersALineTotal90000_ExpectApprovalInvalidatedBR11SendRefusedUntilResubmitted`, AT-APP-05)
- **Given** Approved draft 1,20,000, **when** Salesperson raises total to 1,30,000, **then** Approval invalidated; send refused. (`AtApp06_WhenSalespersonRaisesTotalTo130000_ExpectApprovalInvalidatedSendRefused`, AT-APP-06)
- **Given** Rejected approval, **when** Salesperson revises and resubmits, **then** New approval record; old record kept. (`AtApp08_WhenSalespersonRevisesAndResubmits_ExpectNewApprovalRecordOldRecordKept`, AT-APP-08)
- **Given** Approval for hash H1; content now H2, **when** Send, **then** 409 APPROVAL_STALE. (`AtApp11_WhenSend_Expect409APPROVALSTALE`, AT-APP-11)
- **Given** Draft changed after approval, **when** this scenario occurs, **then** Approval invalidated (BR-11). Must be submitted again. (`Edge07_DraftChangedAfterApproval_ExpectApprovalInvalidatedBR11MustBeSubmittedAgain`, E-07).
- **Given** Director approves a stale version, **when** this scenario occurs, **then** Refused (APPROVAL_STALE): approval is for the ContentHash, and the content has changed. (`Edge08_DirectorApprovesAStaleVersion_ExpectRefusedAPPROVALSTALEApprovalIsForTheContentHashAndTheContentHasChanged`, E-08).
- **Given** Salesperson's approval was rejected and they do not resubmit, **when** this scenario occurs, **then** Quotation stays Draft and can be discarded or resubmitted. Nothing is sent. (`Edge20_SalespersonSApprovalWasRejectedAndTheyDoNotResubmit_ExpectQuotationStaysDraftAndCanBeDiscardedOrResubmittedNothingIsSent`, E-20).

**Unit/Epic:** EP-CRM-03 / U-CRM-03. **Mapped ATs:** AT-APP-05, AT-APP-06, AT-APP-08, AT-APP-11. **Mapped Edges:** E-07, E-08, E-20.

### US-CRM-018 - enforce 15x24h validity and expiry even if the job is late

**As** a Business owner, **I want** enforce 15x24h validity and expiry even if the job is late, **so that** expired quotations can never be accepted.

**Acceptance criteria:**
- **Given** Quotation sent 1 Dec 2026 10:00 Dhaka, **when** ValidUntil read, **then** 16 Dec 2026 10:00 Dhaka (15 × 24 h). (`AtExp01_WhenValidUntilRead_Expect16Dec20261000Dhaka15x24H`, AT-EXP-01)
- **Given** Sent 1 Dec, **when** Accept on 17 Dec, **then** 409 QUOTATION_EXPIRED; deal stays Open. (`AtExp02_WhenAcceptOn17Dec_Expect409QUOTATIONEXPIREDDealStaysOpen`, AT-EXP-02)
- **Given** Sent at T, **when** Accept at T + 15 days minus one second, **then** Accepted. (`AtExp03_WhenAcceptAtTPlus15DaysMinusOneSecond_ExpectAccepted`, AT-EXP-03)
- **Given** Sent at T, **when** Accept at exactly T + 15 days, **then** 409 QUOTATION_EXPIRED. (`AtExp04_WhenAcceptAtExactlyTPlus15Days_Expect409QUOTATIONEXPIRED`, AT-EXP-04)
- **Given** Sent, expiry job not run, **when** Accept after ValidUntil, **then** Refused, because the check is synchronous. (`AtExp05_WhenAcceptAfterValidUntil_ExpectRefusedBecauseTheCheckIsSynchronous`, AT-EXP-05)
- **Given** Expiry job runs twice, **when** Second run, **then** No change; no duplicate audit. (`AtExp06_WhenSecondRun_ExpectNoChangeNoDuplicateAudit`, AT-EXP-06)
- **Given** Sent, 2 days left, **when** Expiring-soon list, **then** Included. (`AtExp07_WhenExpiringSoonList_ExpectIncluded`, AT-EXP-07)
- **Given** Sent, 4 days left, **when** Expiring-soon list with days=3, **then** Excluded. (`AtExp08_WhenExpiringSoonListWithDays3_ExpectExcluded`, AT-EXP-08)
- **Given** Quotation expires while the acceptance page is open, **when** this scenario occurs, **then** Acceptance refused at submit time by the synchronous check (FR-EXP-005). (`Edge09_QuotationExpiresWhileTheAcceptancePageIsOpen_ExpectAcceptanceRefusedAtSubmitTimeByTheSynchronousCheckFREXP005`, E-09).
- **Given** Expiry job runs twice or late, **when** this scenario occurs, **then** Idempotent. Acceptance does not depend on it. (`Edge13_ExpiryJobRunsTwiceOrLate_ExpectIdempotentAcceptanceDoesNotDependOnIt`, E-13).

**Unit/Epic:** EP-CRM-03 / U-CRM-03. **Mapped ATs:** AT-EXP-01, AT-EXP-02, AT-EXP-03, AT-EXP-04, AT-EXP-05, AT-EXP-06, AT-EXP-07, AT-EXP-08. **Mapped Edges:** E-09, E-13.

### US-CRM-019 - write every change to core append-only hash-chained audit with correlation

**As** a Auditor/Director, **I want** write every change to core append-only hash-chained audit with correlation, **so that** all actions are traceable and tamper-evident.

**Acceptance criteria:**
- **Given** Deal updated, **when** Audit read, **then** Row with actor, UTC time, before and after. (`AtAud01_WhenAuditRead_ExpectRowWithActorUTCTimeBeforeAndAfter`, AT-AUD-01)
- **Given** Any audit row, **when** Application user attempts update or delete, **then** Refused. (`AtAud02_WhenApplicationUserAttemptsUpdateOrDelete_ExpectRefused`, AT-AUD-02)
- **Given** Acceptance, **when** Audit read, **then** Rows for accepted, won, and each cancellation, sharing one correlation ID. (`AtAud03_WhenAuditRead_ExpectRowsForAcceptedWonAndEachCancellationSharingOneCorrelationID`, AT-AUD-03)

**Unit/Epic:** EP-CRM-03 / U-CRM-03. **Mapped ATs:** AT-AUD-01, AT-AUD-02, AT-AUD-03. **Mapped Edges:** none.

## Epic EP-CRM-04 - Acceptance, Lost Race, Idempotency & Concurrency (U-CRM-04)

### US-CRM-020 - record customer acceptance with evidence that atomically wins the deal and cancels other versions

**As** a Salesperson/Director, **I want** record customer acceptance with evidence that atomically wins the deal and cancels other versions, **so that** outcomes are consistent all-or-nothing.

**Acceptance criteria:**
- **Given** Deal Open; version 2 Sent and valid, **when** Accept with evidence, **then** Version 2 Accepted; deal Won; WonQuotationId = version 2; version 1 Cancelled (AcceptedOtherVersion). (`AtAcc01_WhenAcceptWithEvidence_ExpectVersion2AcceptedDealWonWonQuotationIdVersion2Version1CancelledAcceptedOtherVersion`, AT-ACC-01)
- **Given** Deal Open; version 1 Draft, version 2 Sent, **when** Accept version 2, **then** Draft version 1 also Cancelled. (`AtAcc02_WhenAcceptVersion2_ExpectDraftVersion1AlsoCancelled`, AT-ACC-02)
- **Given** Acceptance without evidence, **when** Accept, **then** 422 EVIDENCE_REQUIRED. (`AtAcc03_WhenAccept_Expect422EVIDENCEREQUIRED`, AT-ACC-03)
- **Given** Failure injected after version 2 updated, before cancellations, **when** Accept, **then** Full rollback; deal Open; version 1 Sent; version 2 Sent. (`AtAcc04_WhenAccept_ExpectFullRollbackDealOpenVersion1SentVersion2Sent`, AT-ACC-04)
- **Given** Deal already Won, **when** Accept another version, **then** 409 DEAL_ALREADY_CLOSED. (`AtAcc08_WhenAcceptAnotherVersion_Expect409DEALALREADYCLOSED`, AT-ACC-08)
- **Given** Deal Lost, **when** Accept, **then** 409 DEAL_ALREADY_CLOSED. (`AtAcc09_WhenAccept_Expect409DEALALREADYCLOSED`, AT-ACC-09)
- **Given** Accepted, **when** Audit read, **then** Actor, time, evidence reference, channel present. (`AtAcc11_WhenAuditRead_ExpectActorTimeEvidenceReferenceChannelPresent`, AT-ACC-11)
- **Given** Expired version 1, Sent version 2, **when** Accept version 2, **then** Accepted; version 1 remains Expired (not cancelled). (`AtAcc12_WhenAcceptVersion2_ExpectAcceptedVersion1RemainsExpiredNotCancelled`, AT-ACC-12)

**Unit/Epic:** EP-CRM-04 / U-CRM-04. **Mapped ATs:** AT-ACC-01, AT-ACC-02, AT-ACC-03, AT-ACC-04, AT-ACC-08, AT-ACC-09, AT-ACC-11, AT-ACC-12. **Mapped Edges:** none.

### US-CRM-021 - serialize simultaneous acceptances, acceptance-vs-Lost races, rollback and Lost transitions

**As** a Business owner, **I want** serialize simultaneous acceptances, acceptance-vs-Lost races, rollback and Lost transitions, **so that** exactly one outcome commits and Lost is final.

**Acceptance criteria:**
- **Given** Two versions Sent, **when** Two accepts at the same time, **then** Exactly one succeeds; the other 409 DEAL_ALREADY_CLOSED. (`AtAcc05_WhenTwoAcceptsAtTheSameTime_ExpectExactlyOneSucceedsTheOther409DEALALREADYCLOSED`, AT-ACC-05)
- **Given** Deal Open; Lost and Accept run together, **when** Both submitted, **then** Only one commits; the other refused. (`AtAcc10_WhenBothSubmitted_ExpectOnlyOneCommitsTheOtherRefused`, AT-ACC-10)
- **Given** Deal Open with Sent version 1 and Draft version 2, **when** Mark Lost with reason, **then** Lost; version 1 Withdrawn (DealLost); version 2 Cancelled (DealLost). (`AtLost01_WhenMarkLostWithReason_ExpectLostVersion1WithdrawnDealLostVersion2CancelledDealLost`, AT-LOST-01)
- **Given** Lost deal, **when** Create version, **then** Refused (deal not Open). (`AtLost02_WhenCreateVersion_ExpectRefusedDealNotOpen`, AT-LOST-02)
- **Given** Lost deal, **when** Reopen, **then** 409 REOPEN_NOT_ALLOWED. (`AtLost03_WhenReopen_Expect409REOPENNOTALLOWED`, AT-LOST-03)
- **Given** Reason Other with no text, **when** Mark Lost, **then** 422. (`AtLost04_WhenMarkLost_Expect422`, AT-LOST-04)
- **Given** Two users accept different versions concurrently, **when** this scenario occurs, **then** Deal lock serialises them. Winner is accepted; the other gets DEAL_ALREADY_CLOSED. (`Edge10_TwoUsersAcceptDifferentVersionsConcurrently_ExpectDealLockSerialisesThemWinnerIsAcceptedTheOtherGetsDEALALREADYCLOSED`, E-10).
- **Given** Deal marked Lost while acceptance is in progress, **when** this scenario occurs, **then** Same deal lock. First commit wins; the other is refused (FR-ACC-010). (`Edge11_DealMarkedLostWhileAcceptanceIsInProgress_ExpectSameDealLockFirstCommitWinsTheOtherIsRefusedFRACC010`, E-11).
- **Given** Lost deal with Sent quotations, **when** this scenario occurs, **then** Sent quotations withdrawn with reason DealLost (FR-REJ-005). (`Edge21_LostDealWithSentQuotations_ExpectSentQuotationsWithdrawnWithReasonDealLostFRREJ005`, E-21).
- **Given** Reopen requested, **when** this scenario occurs, **then** Refused (REOPEN_NOT_ALLOWED) in v1. Create a new deal instead. (`Edge22_ReopenRequested_ExpectRefusedREOPENNOTALLOWEDInV1CreateANewDealInstead`, E-22).

**Unit/Epic:** EP-CRM-04 / U-CRM-04. **Mapped ATs:** AT-ACC-05, AT-ACC-10, AT-LOST-01, AT-LOST-02, AT-LOST-03, AT-LOST-04. **Mapped Edges:** E-10, E-11, E-21, E-22.

### US-CRM-022 - retry send/accept/approve safely with Idempotency-Key scoped and expired correctly

**As** a Caller, **I want** retry send/accept/approve safely with Idempotency-Key scoped and expired correctly, **so that** network retries never duplicate outcomes.

**Acceptance criteria:**
- **Given** Accept version 2 succeeded, **when** Retry same request with same Idempotency-Key, **then** Original success returned; no second audit win. (`AtAcc06_WhenRetrySameRequestWithSameIdempotencyKey_ExpectOriginalSuccessReturnedNoSecondAuditWin`, AT-ACC-06)
- **Given** Key used for version 2, **when** Same key used for version 1, **then** 409 IDEMPOTENCY_KEY_REUSED. (`AtAcc07_WhenSameKeyUsedForVersion1_Expect409IDEMPOTENCYKEYREUSED`, AT-ACC-07)
- **Given** Acceptance retried after network timeout, **when** this scenario occurs, **then** Same Idempotency-Key returns the original success. No second win. (`Edge12_AcceptanceRetriedAfterNetworkTimeout_ExpectSameIdempotencyKeyReturnsTheOriginalSuccessNoSecondWin`, E-12).
- **Given** Evidence file missing at acceptance, **when** this scenario occurs, **then** Refused (EVIDENCE_REQUIRED) unless a reference is typed. (`Edge25_EvidenceFileMissingAtAcceptance_ExpectRefusedEVIDENCEREQUIREDUnlessAReferenceIsTyped`, E-25).

**Unit/Epic:** EP-CRM-04 / U-CRM-04. **Mapped ATs:** AT-ACC-06, AT-ACC-07. **Mapped Edges:** E-12, E-25.

## Epic EP-CRM-05 - Director Dashboard, PDF & Notifications (U-CRM-05)

### US-CRM-023 - see accurate Asia/Dhaka-month dashboard KPIs and drill-down including inactive-owner flag

**As** a Sales Director, **I want** see accurate Asia/Dhaka-month dashboard KPIs and drill-down including inactive-owner flag, **so that** I can monitor wins, accepted/sent, pipeline and lost reasons.

**Acceptance criteria:**
- **Given** Seed December: 7 deals won, ৳4,20,000 total, 7 of 18 quotations accepted, **when** Dashboard for December, **then** 7; ৳4,20,000; 7 of 18. (`AtDash01_WhenDashboardForDecember_Expect74200007Of18`, AT-DASH-01)
- **Given** Deal won 30 Nov 23:30 UTC (1 Dec Dhaka), **when** December dashboard, **then** Counted in December. (`AtDash02_WhenDecemberDashboard_ExpectCountedInDecember`, AT-DASH-02)
- **Given** Quotations sent in November, accepted in December, **when** December dashboard, **then** Counted as accepted in December, not as sent. (`AtDash03_WhenDecemberDashboard_ExpectCountedAsAcceptedInDecemberNotAsSent`, AT-DASH-03)
- **Given** Salesperson calls dashboard, **when** Request, **then** 403. (`AtDash04_WhenRequest_Expect403`, AT-DASH-04)
- **Given** Lost deals in December, **when** Dashboard, **then** Count by LostReasonCode shown. (`AtDash05_WhenDashboard_ExpectCountByLostReasonCodeShown`, AT-DASH-05)
- **Given** Sent unexpired quotations, **when** Dashboard, **then** Outstanding pipeline value shown. (`AtDash06_WhenDashboard_ExpectOutstandingPipelineValueShown`, AT-DASH-06)
- **Given** Month boundary, **when** this scenario occurs, **then** Asia/Dhaka month. A quotation accepted at 23:30 UTC on the last day of a month is counted in the Dhaka month, which is the next day. (`Edge16_WhenAccepted2330UtcLastDay_ExpectCountedInNextDhakaMonth`, E-16).
- **Given** an Open deal owned by an inactive salesperson, **when** Director views dashboard, **then** the open deal is listed as needing reassignment without silently changing owner history (`CrmDashboard_WhenOwnerInactive_ExpectOpenDealFlaggedForReassignment`, E-02 dashboard indicator).

**Unit/Epic:** EP-CRM-05 / U-CRM-05. **Mapped ATs:** AT-DASH-01, AT-DASH-02, AT-DASH-03, AT-DASH-04, AT-DASH-05, AT-DASH-06. **Mapped Edges:** E-16, E-02 (dashboard indicator).

### US-CRM-024 - generate authorized printable PDF from stored snapshots with watermark and hash

**As** a Salesperson/Director, **I want** generate authorized printable PDF from stored snapshots with watermark and hash, **so that** customer documents cannot change with price lists.

**Acceptance criteria:**
- **Given** Draft, **when** PDF requested, **then** Watermarked DRAFT; cannot be sent. (`AtPdf01_WhenPDFRequested_ExpectWatermarkedDRAFTCannotBeSent`, AT-PDF-01)
- **Given** Sent version; price list later changed, **when** PDF generated, **then** Shows snapshot prices and total. (`AtPdf02_WhenPDFGenerated_ExpectShowsSnapshotPricesAndTotal`, AT-PDF-02)
- **Given** Sent version, **when** PDF hash stored, **then** Hash matches later regeneration from snapshots. (`AtPdf03_WhenPDFHashStored_ExpectHashMatchesLaterRegenerationFromSnapshots`, AT-PDF-03)

**Unit/Epic:** EP-CRM-05 / U-CRM-05. **Mapped ATs:** AT-PDF-01, AT-PDF-02, AT-PDF-03. **Mapped Edges:** none.

### US-CRM-025 - receive in-app and queued email notifications through the platform outbox

**As** a Salesperson/Director, **I want** receive in-app and queued email notifications through the platform outbox, **so that** reminders are reliable, localized and never sent inline.

**Acceptance criteria:**
- **Given** approval requested/decided, deal Won or 3-day expiry approaching, **when** the event occurs, **then** in-app notification and `EmailQueueMessages` row with template/locale/version/idempotency key are written in same transaction via `ICommunicationService`; no inline send occurs. (`CrmNotify_WhenEventTriggered_ExpectNotificationAndQueuedEmailNoInlineSend`)
- **Given** a duplicate event/retry with the same dedupe key, **when** processed, **then** no duplicate notification/email is created; recipient locale (`bn-BD`/`en`) and template snapshot are stored. (`CrmNotify_WhenDuplicateOrBilingual_ExpectIdempotentLocalizedQueue`)
- **Given** architecture scan of email delivery code, **when** checked, **then** no SMTP/provider references exist outside the email adapter; the configurable 60-second dispatcher (`Communication:EmailQueue:DispatchIntervalSeconds=60`) handles retry/dead-letter and queue admin can inspect. (`CrmNotify_WhenArchitectureChecked_ExpectNoDirectSmtp`)

**Unit/Epic:** EP-CRM-05 / U-CRM-05. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

## Epic EP-CRM-06 - Angular CRM UI & Localization (U-CRM-06)

### US-CRM-026 - see CRM routes/navigation filtered by permissions and tenant switch isolation

**As** a CRM user, **I want** see CRM routes/navigation filtered by permissions and tenant switch isolation, **so that** I see exactly screens I can use without data leaks.

**Acceptance criteria:**
- **Given** a role logs in to the CRM console, **when** the CRM layout renders, **then** nav shows permission-filtered screens: Salesperson sees Deals/Quotations but not approvals/reference admin; Director sees approvals/dashboard; CRM Admin sees reference/settings only (no deal screens). (`UiCrm_WhenRoleLogsIn_ExpectPermissionFilteredNavAndRoutes`)
- **Given** an unauthorized CRM user manually navigates to a restricted route/API, **when** the request is made, **then** route guard/API returns authorized denial (403/404) and no data leaks. (`UiCrm_WhenUnauthorizedRoute_ExpectBlocked`)
- **Given** tenant switch DEMO to DEMO2, **when** the switch completes, **then** CRM data/screens reload tenant-scoped; cross-tenant ids return 404; 390px/tablet/desktop have no page horizontal overflow. (`UiCrm_WhenTenantSwitchOrResponsive_ExpectIsolatedAndNoOverflow`)

**Unit/Epic:** EP-CRM-06 / U-CRM-06. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

### US-CRM-027 - complete Deal, quotation, approval, dashboard and reference/admin screens with inline errors and blocked-action explanations

**As** a CRM user, **I want** complete Deal, quotation, approval, dashboard and reference/admin screens with inline errors and blocked-action explanations, **so that** I can work without confusing overlays and inaccessible controls.

**Acceptance criteria:**
- **Given** Deal list filters by stage/customer with paging/sorting, **when** the filter/page changes, **then** results update via server paging (default 50/max 200) with empty/loading/error states. (`UiCrm_WhenDealListFiltersPaging_ExpectServerResultsAndStates`)
- **Given** Draft quotation editor add/edit/remove lines/refresh/submit/send/discard or Sent actions, **when** the user acts, **then** UI reflects server totals/snapshots/errors inline and never offers manual Won; Sent quote is read-only with authorized actions. (`UiCrm_WhenQuotationEditorActions_ExpectServerAuthoritativeInlineFeedback`)
- **Given** a validation/business error (422/409/403) or successful action, **when** submitted, **then** inline alert/banner explains code/message without blocking ABP overlay and correction/resubmit works. (`UiCrm_WhenValidationOrSuccess_ExpectInlineNonBlockingMessages`)
- **Given** mobile 390x844/tablet 768x1024/desktop 1440x900, **when** interacting with CRM screens, **then** header/actions/tables/modals usable, keyboard tab/focus visible, no horizontal overflow, labels accessible. (`UiCrm_WhenViewportsAndKeyboard_ExpectResponsiveAccessibleUi`)

**Unit/Epic:** EP-CRM-06 / U-CRM-06. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

### US-CRM-028 - use CRM in bn-BD or en with BDT lakh and Asia/Dhaka formatting

**As** a Bangla/English user, **I want** use CRM in bn-BD or en with BDT lakh and Asia/Dhaka formatting, **so that** the module works naturally in Bangladesh and restores exact English labels.

**Acceptance criteria:**
- **Given** `bn-BD` locale is active, **when** visiting CRM screens/errors/templates/PDF then switching to `en`, **then** labels/messages are Bangla with no raw English keys/mojibake and option values unchanged; switching back restores exact English labels. (`UiCrm_WhenSwitchBnAndEn_ExpectLocalizedLabelsAndRestoredEnglish`)
- **Given** BDT amounts and timestamps are displayed in UI/PDF, **when** rendered in either locale, **then** lakh grouping (`BDT 1,00,000`/4,20,000) and Asia/Dhaka local display are used; stored amounts/UTC remain unchanged and locale switch never changes values. (`UiCrm_WhenAmountsDatesDisplayed_ExpectBdtLakhDhakaAndStableStorage`)
- **Given** a required locale key is missing or Bangla Unicode text is rendered/searched/exported, **when** build/tests or PDF/export run, **then** missing keys fail build/tests and Bangla search/font/PDF/CSV/XLSX UTF-8 integrity is preserved. (`CrmLocalization_WhenKeyMissingOrBanglaText_ExpectFailOrPreserve`)

**Unit/Epic:** EP-CRM-06 / U-CRM-06. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

## Epic EP-CRM-07 - Bulk Import, Demo/Bulk Data, Deployment & Ops (U-CRM-07)

### US-CRM-005 - import customers/products/price lists/salespeople through shared CSV/XLSX bulk framework

**As** a CRM Admin, **I want** import customers/products/price lists/salespeople through shared CSV/XLSX bulk framework, **so that** onboarding data is validated, dry-run, auditable and Bangla UTF-8 safe.

**Acceptance criteria:**
- **Given** a valid CSV/XLSX CRM reference import, **when** submitted in dry-run mode, **then** valid/error rows are reported without committing data. (`CrmImport_WhenDryRunValidFile_ExpectReportedNoCommit`)
- **Given** invalid rows (duplicate code, missing name, invalid price), **when** imported, **then** row/field errors are returned/downloadable as error report and valid rows follow chosen all-or-nothing/partial mode. (`CrmImport_WhenInvalidRows_ExpectErrorReportAndModeBehaviour`)
- **Given** Bangla customer/product names in UTF-8, **when** imported and exported, **then** script round-trips intact and unauthorized/cross-tenant import returns 403/404. (`CrmImport_WhenBanglaUtf8_ExpectPreservedAndAuthorized`)

**Unit/Epic:** EP-CRM-07 / U-CRM-07. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

### US-CRM-029 - seed deterministic guarded idempotent demo/bulk data on the test server

**As** a QA/Product Owner, **I want** seed deterministic guarded idempotent demo/bulk data on the test server, **so that** exact dashboard and volume verification is reproducible with synthetic data only.

**Acceptance criteria:**
- **Given** test server `Crm__DemoData__Enabled=true` and CRM Admin in DEMO, **when** `POST /api/app/crm/admin/demo-data {profile:"AcmeScenario"}` is called, **then** deterministic reference/users/price lists/deals/quotations for Dec 2026 created (7 Won, BDT 420,000, 7 accepted of 18 sent, boundary/approval/Lost/Open cases); response counts only no secrets. (`DemoSeed_WhenAcmeScenarioSeeded_ExpectExactCountsAndDashboard`)
- **Given** DEMO2 `BulkVolume`, **when** seed is requested, **then** ~100-120 customers, 50 products, 500 deals, ~900 quotations etc generated via domain services in batches; DEMO exact dashboard unchanged and cross-tenant isolation verified. (`DemoSeed_WhenBulkVolumeSeeded_ExpectVolumeAndIsolation`)
- **Given** seed already applied or flag false/non-admin, **when** called again/attempted, **then** idempotent counts unchanged/no duplicates, or endpoint disabled/403 when disabled/unauthorized. (`DemoSeed_WhenRepeatedOrDisabledOrUnauthorized_ExpectIdempotentOrDenied`)
- **Given** DEMO/DEMO2 tenants, **when** demo seed requested, **then** seat capacity is checked via `GET /api/app/tenants/current/usage` and clear error returned rather than exceeding plan limits. (`DemoSeed_WhenSeatCapacityInsufficient_ExpectPrecheckRefusal`)
- **Given** reset requested with `Crm__DemoData__ResetEnabled=false`, **when** submitted, **then** refused; if enabled requires explicit PO approval + fresh verified DB/app backup and is audited. (`DemoSeed_WhenResetWithoutFlagOrBackup_ExpectRefused`)

**Unit/Epic:** EP-CRM-07 / U-CRM-07. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

### US-CRM-030 - deploy test server with backups, health checks, live verification and rollback

**As** a Delivery Lead/PO, **I want** deploy test server with backups, health checks, live verification and rollback, **so that** CRM is proven on the real server without breaking ERP.

**Acceptance criteria:**
- **Given** approved gates and build, **when** deployed to test server, **then** app-dir backup + pre-migration SQL backup exist; additive migration/seed runs; `/health/ready` returns 200 ready on all 3 domains; module enabled DEMO/DEMO2; existing ERP smoke passes. (`Deploy_WhenTestServerUpdated_ExpectBackupsReadyHealthAndCoreSmoke`)
- **Given** live seed/application, **when** black-box plan executed (API+Playwright), **then** all 88 ATs/edges/security/UI cases and exact Acme dashboard are verified with evidence in gitignored report; defects fixed/redeployed/retested. (`LiveQa_WhenBlackBoxPlanExecuted_ExpectEvidenceAndNoOpenDefects`)
- **Given** a failure occurs, **when** rollback invoked, **then** app backup/DB restore/module-disable switch works without data loss; `Crm__DemoData__Enabled` disabled after acceptance if not needed. (`Deploy_WhenRollbackTriggered_ExpectRecoveryAndAudit`)

**Unit/Epic:** EP-CRM-07 / U-CRM-07. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

### US-CRM-031 - have reproducible build/test/lint/clean-clone checks and complete AI-DLC/BMAD evidence

**As** a Reviewer, **I want** have reproducible build/test/lint/clean-clone checks and complete AI-DLC/BMAD evidence, **so that** the module passes independent review.

**Acceptance criteria:**
- **Given** a fresh clone, **when** `make install && make build && make test && make lint` and `docker compose up` run per README, **then** all pass with coverage printed, no hidden manual steps; vulnerability/secret scans clean. (`Quality_WhenFreshCloneVerified_ExpectReproduciblePassAndScans`)
- **Given** CRM implementation and docs, **when** QA gates run, **then** unit/architecture/real-SQL API/Angular/Playwright/security/performance suites pass with coverage floors (API/domain >=80%, Angular >=65%), zero compiler warnings/lint errors, no disabled rules/skipped tests, no secrets/course material/reports committed, no AI co-author lines. (`Quality_WhenQaGatesRun_ExpectAllPassAndHygieneClean`)
- **Given** all CRM BMAD batches/units, **when** `agy` verification/pre-release sweep runs, **then** evidence is saved and issue log `AGY-CRM-xxx` closed/waived; all gates approved with recorded approver/date/evidence. (`Quality_WhenAgyAndGatesReviewed_ExpectClosedEvidence`)

**Unit/Epic:** EP-CRM-07 / U-CRM-07. **Mapped ATs:** none (custom module/quality test). **Mapped Edges:** none.

## Traceability & Notes
- All 88 `AT-*` and 25 `E-*` appear explicitly under their owning stories above and in `inception/plans/trace-matrix.md`; full FR/BR/NFR/settings/scenario/AMD mappings are included there.
- MANDATORY FRs are non-negotiable; RECOMMENDED FRs implemented unless explicitly PO-deferred in writing. No manual Won, no direct SMTP, no caching of deals/quotes/approvals/secrets, no cross-tenant leaks.
- Cross-reference: `qa-checkpoints.md` holds the canonical QA checkpoints; `personas.md`, `epics.md`, `user-stories-assessment.md` and `story-generation-plan.md` complete the Story batch.

BMAD agent: Sofia

