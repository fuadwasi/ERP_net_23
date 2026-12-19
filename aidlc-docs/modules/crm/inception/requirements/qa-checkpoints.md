# QA Checkpoints - CRM Quotations & Deal Management (`crm.quotations`)

**Module:** CRM Quotations & Deal Management  
**Author:** Sofia (Product Owner, BMAD)  
**Date:** 2026-12-19  
**Status:** Story batch draft ready for `bmad-review` and mandatory `agy` verification (pending Story gate approval)  
**Sources:** `brd.md`, `prd.md`, `srs.md`, `decisions.md`, `user-stories.md`, `personas.md`, `epics.md`, requirements trace matrix.

## 1. How to Use

Every acceptance criterion and edge case maps to a named regression checkpoint below. Named tests use `Method_WhenCondition_ExpectOutcome` or the concrete `At*`/`Edge*` names in the trace matrix; implementation must keep 1:1 trace to automated tests (unit, real SQL API/integration, Angular, or Playwright) and QA evidence. Every checkpoint must pass before Build and Test gate; live test-server checks repeat the black-box subset with evidence in the gitignored CRM report.

## 2. Functional & Non-Functional QA Themes

| Theme | Required checkpoints |
|---|---|
| Auth/tenant isolation | 401 unauthenticated, 403 role/permission, 404 ownership/tenant/missing identical anti-enumeration, RLS filter/block per table, module entitlement gate, support grant boundaries |
| Validation/errors | 422 field-level errors (`LINE_QUANTITY_INVALID`, `QUOTATION_NO_LINES`, `EVIDENCE_REQUIRED`, `LOST_REASON_REQUIRED`, `OWNER_INACTIVE`, `PRICE_LIST_ITEM_UNAVAILABLE`), 409 conflicts (`QUOTATION_NOT_EDITABLE`, `APPROVAL_REQUIRED/PENDING/REJECTED/STALE`, `APPROVER_IS_CREATOR`, `QUOTATION_EXPIRED`, `DEAL_ALREADY_CLOSED`, `IDEMPOTENCY_KEY_REUSED`, `DEAL_WON_BY_ACCEPTANCE_ONLY`, `REOPEN_NOT_ALLOWED`), 404 `RESOURCE_NOT_FOUND`, no stack traces |
| Pricing/calculation | server totals, integer quantity, snapshots immutable after price-list change, explicit Draft refresh preview/apply, snapshot PDF, server ignores client totals/prices |
| Lifecycle/approval | named transitions only, Draft-only edit, immutable Sent/final, version sequence never reused, >100,000 strict approval/hash/SOD, rejection/resubmission, discard/withdraw/reject |
| Expiry | 15×24h exact boundary, synchronous acceptance refusal, idempotent expiry job rerun, expiring-soon 3-day list/notice, UTC->Asia/Dhaka |
| Acceptance/concurrency | evidence requirement, atomic Won+cancel others, deal row lock, concurrent accept one winner, Lost race, rollback injection, manual Won refusal, Lost final |
| Idempotency | send/accept/approve replay same key+same request, 409 same key different request/resource, scope `(TenantId,Key,OperationScope,ActorUserId)`, 30-day expiry |
| Dashboard/PDF | Dhaka-month definitions exact seed 7 won/BDT 420,000/7 of 18, boundary cases, drill-down auth, expected-vs-accepted variance display (`FR-DEAL-011`), dashboard flags open deals with inactive owners as needing reassignment (`E-02`), PDF snapshot/hash/DRAFT watermark/auth |
| Audit/email/cache | same-UoW append-only hash-chain audit with correlation/System actor, no update/delete route, queued-only email via `ICommunicationService` + localized templates/dedupe, configurable 60-second dispatcher (`Communication:EmailQueue:DispatchIntervalSeconds=60`), retry/dead-letter, no direct SMTP, safe cache metrics/invalidation/no deals/secrets |
| Localization/UI/accessibility | bn-BD/en completeness/fallback/switch, BDT lakh/Dhaka formatting, no hardcoded strings, inline non-blocking validation/success, 390/768/1440 responsive, keyboard/focus, no horizontal overflow |
| Bulk/demo/deploy/quality | CSV/XLSX import dry-run/errors/UTF-8, guarded idempotent AcmeScenario/BulkVolume seed, no duplicates/cross-tenant, pre-seed seat-capacity check via `GET /api/app/tenants/current/usage`, clean-clone make/docker/coverage/security scans, test-server backups/health/rollback/live report |

## 3. Acceptance Test Checkpoints (88 ATs)

| AT ID | Unit | Named test / QA checkpoint |
|---|---|---|
| AT-DEAL-01 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal01_WhenDealCreatedWithExpected80000_Expect201StageOpenDealNumberGenerated` (asserts: 201; stage Open; deal number generated) |
| AT-DEAL-02 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal02_WhenDealCreated_Expect422NamingCustomerId` (asserts: 422 naming customerId) |
| AT-DEAL-03 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal03_WhenSalespersonBRequestsIt_Expect404` (asserts: 404) |
| AT-DEAL-04 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal04_WhenFilterStageOpen_ExpectOnlyOpenDealsReturned` (asserts: Only Open deals returned) |
| AT-DEAL-05 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal05_WhenFilterByCustomer_ExpectOnlyThatCustomerSDeals` (asserts: Only that customer's deals) |
| AT-DEAL-06 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal06_WhenSearchingWithAnotherOwnerSIDInTheQuery_ExpectOnlyOwnDealsNoOtherRows` (asserts: Only own deals; no other rows) |
| AT-DEAL-07 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal07_WhenMarkLostWithEmptyReason_Expect422LOSTREASONREQUIREDStageUnchanged` (asserts: 422 LOST_REASON_REQUIRED; stage unchanged) |
| AT-DEAL-08 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal08_WhenMarkLostWithReasonPriceTooHigh_ExpectLostLostAtLostByReasonSavedAudited` (asserts: Lost; LostAt, LostBy, reason saved; audited) |
| AT-DEAL-09 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal09_WhenPATCHWithStageWon_Expect409DEALWONBYACCEPTANCEONLYNoChange` (asserts: 409 DEAL_WON_BY_ACCEPTANCE_ONLY; no change) |
| AT-DEAL-10 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal10_WhenDirectorReassignsToAnActiveSalespersonWithReason_ExpectOwnerChangedAuditRow` (asserts: Owner changed; audit row) |
| AT-DEAL-11 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal11_WhenReassignToAnInactiveSalesperson_Expect422OWNERINACTIVE` (asserts: 422 OWNER_INACTIVE) |
| AT-QUO-01 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo01_WhenDraftCreated_ExpectStatusDraftApprovalStatusNotRequiredVersion1` (asserts: Status Draft; ApprovalStatus NotRequired; version 1) |
| AT-QUO-02 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo02_WhenLineAddedWithQuantity1_Expect201LineTotalEqualsUnitPrice` (asserts: 201; line total equals unit price) |
| AT-QUO-03 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo03_WhenLineQuantity0_Expect422LINEQUANTITYINVALID` (asserts: 422 LINE_QUANTITY_INVALID) |
| AT-QUO-04 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo04_WhenLineQuantityNegative2_Expect422LINEQUANTITYINVALID` (asserts: 422 LINE_QUANTITY_INVALID) |
| AT-QUO-05 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo05_WhenLineQuantityOnePointFive_Expect422LINEQUANTITYINVALID` (asserts: 422 LINE_QUANTITY_INVALID) |
| AT-QUO-06 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo06_WhenTotalsComputed_ExpectLineTotals60000And3000QuotationTotal63000` (asserts: Line totals 60,000 and 3,000; quotation total 63,000) |
| AT-QUO-07 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo07_WhenQuotationSaved_ExpectServerTotal63000ClientValueIgnored` (asserts: Server total 63,000; client value ignored) |
| AT-QUO-08 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo08_WhenPriceListChangedTo65000_ExpectLineStill60000` (asserts: Line still 60,000) |
| AT-QUO-09 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo09_WhenRefreshPricesPreviewedAndApplied_ExpectLine65000OldAndNewShownBeforeApply` (asserts: Line 65,000; old and new shown before apply) |
| AT-QUO-10 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo10_WhenSalespersonSendsUnitPrice1InTheAPI_ExpectRefusedOrIgnoredSnapshotUnchanged` (asserts: Refused or ignored; snapshot unchanged) |
| AT-QUO-11 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo11_WhenEditLineQuantity_Expect409QUOTATIONNOTEDITABLE` (asserts: 409 QUOTATION_NOT_EDITABLE) |
| AT-QUO-12 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo12_WhenEditViaPATCHOnQuotation_Expect409QUOTATIONNOTEDITABLE` (asserts: 409 QUOTATION_NOT_EDITABLE) |
| AT-QUO-13 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo13_WhenSend_Expect422QUOTATIONNOLINES` (asserts: 422 QUOTATION_NO_LINES) |
| AT-QUO-14 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo14_WhenQuotationSaved_ExpectLineStoresPriceListIdAndPriceListVersion3` (asserts: Line stores PriceListId and PriceListVersion 3) |
| AT-LIFE-01 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife01_WhenCreateNewVersion_ExpectNewDraftVersion2WithCopiedLinesVersion1Unchanged` (asserts: New Draft version 2 with copied lines; version 1 unchanged) |
| AT-LIFE-02 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife02_WhenCreateAnotherVersion_ExpectVersion3NumbersNeverReused` (asserts: Version 3; numbers never reused) |
| AT-LIFE-03 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife03_WhenListVersionsForDeal_ExpectBothShownWithStatuses` (asserts: Both shown with statuses) |
| AT-LIFE-04 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife04_WhenAnyGenericStatusUpdateAttempted_ExpectRefusedNoGenericRouteExists` (asserts: Refused; no generic route exists) |
| AT-LIFE-05 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife05_WhenDiscard_ExpectStatusCancelledWithReasonDiscardedDraftRowKept` (asserts: Status Cancelled with reason DiscardedDraft; row kept) |
| AT-LIFE-06 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife06_WhenWithdrawWithoutReason_Expect422` (asserts: 422) |
| AT-LIFE-07 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife07_WhenWithdrawWithReason_ExpectWithdrawnCannotBeAcceptedAfterwards` (asserts: Withdrawn; cannot be accepted afterwards) |
| AT-LIFE-08 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife08_WhenAcceptAttempted_Expect409QUOTATIONNOTACCEPTABLE` (asserts: 409 QUOTATION_NOT_ACCEPTABLE) |
| AT-APP-01 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp01_WhenSend_ExpectSentWithoutApproval` (asserts: Sent without approval) |
| AT-APP-02 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp02_WhenSendWithoutApproval_Expect409APPROVALREQUIRED` (asserts: 409 APPROVAL_REQUIRED) |
| AT-APP-03 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp03_WhenSend_Expect409APPROVALPENDING` (asserts: 409 APPROVAL_PENDING) |
| AT-APP-04 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp04_WhenDirectorApprovesSalespersonSends_ExpectSentApprovalRecordShowsApproverAndTime` (asserts: Sent; approval record shows approver and time) |
| AT-APP-05 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp05_WhenSalespersonLowersALineTotal90000_ExpectApprovalInvalidatedBR11SendRefusedUntilResubmitted` (asserts: Approval invalidated (BR-11); send refused until resubmitted) |
| AT-APP-06 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp06_WhenSalespersonRaisesTotalTo130000_ExpectApprovalInvalidatedSendRefused` (asserts: Approval invalidated; send refused) |
| AT-APP-07 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp07_WhenDirectorRejectsWithComment_ExpectDraftApprovalStatusRejectedSendRefused` (asserts: Draft; ApprovalStatus Rejected; send refused) |
| AT-APP-08 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp08_WhenSalespersonRevisesAndResubmits_ExpectNewApprovalRecordOldRecordKept` (asserts: New approval record; old record kept) |
| AT-APP-09 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp09_WhenDirectorRejectsWithNoComment_Expect422` (asserts: 422) |
| AT-APP-10 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp10_WhenDirectorApprovesOwn_Expect403APPROVERISCREATOR` (asserts: 403 APPROVER_IS_CREATOR) |
| AT-APP-11 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp11_WhenSend_Expect409APPROVALSTALE` (asserts: 409 APPROVAL_STALE) |
| AT-APP-12 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp12_WhenApproveCalled_Expect403` (asserts: 403) |
| AT-EXP-01 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp01_WhenValidUntilRead_Expect16Dec20261000Dhaka15x24H` (asserts: 16 Dec 2026 10:00 Dhaka (15 × 24 h)) |
| AT-EXP-02 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp02_WhenAcceptOn17Dec_Expect409QUOTATIONEXPIREDDealStaysOpen` (asserts: 409 QUOTATION_EXPIRED; deal stays Open) |
| AT-EXP-03 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp03_WhenAcceptAtTPlus15DaysMinusOneSecond_ExpectAccepted` (asserts: Accepted) |
| AT-EXP-04 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp04_WhenAcceptAtExactlyTPlus15Days_Expect409QUOTATIONEXPIRED` (asserts: 409 QUOTATION_EXPIRED) |
| AT-EXP-05 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp05_WhenAcceptAfterValidUntil_ExpectRefusedBecauseTheCheckIsSynchronous` (asserts: Refused, because the check is synchronous) |
| AT-EXP-06 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp06_WhenSecondRun_ExpectNoChangeNoDuplicateAudit` (asserts: No change; no duplicate audit) |
| AT-EXP-07 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp07_WhenExpiringSoonList_ExpectIncluded` (asserts: Included) |
| AT-EXP-08 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp08_WhenExpiringSoonListWithDays3_ExpectExcluded` (asserts: Excluded) |
| AT-ACC-01 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc01_WhenAcceptWithEvidence_ExpectVersion2AcceptedDealWonWonQuotationIdVersion2Version1CancelledAcceptedOtherVersion` (asserts: Version 2 Accepted; deal Won; WonQuotationId = version 2; version 1 Cancelled (AcceptedOtherVersion)) |
| AT-ACC-02 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc02_WhenAcceptVersion2_ExpectDraftVersion1AlsoCancelled` (asserts: Draft version 1 also Cancelled) |
| AT-ACC-03 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc03_WhenAccept_Expect422EVIDENCEREQUIRED` (asserts: 422 EVIDENCE_REQUIRED) |
| AT-ACC-04 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc04_WhenAccept_ExpectFullRollbackDealOpenVersion1SentVersion2Sent` (asserts: Full rollback; deal Open; version 1 Sent; version 2 Sent) |
| AT-ACC-05 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc05_WhenTwoAcceptsAtTheSameTime_ExpectExactlyOneSucceedsTheOther409DEALALREADYCLOSED` (asserts: Exactly one succeeds; the other 409 DEAL_ALREADY_CLOSED) |
| AT-ACC-06 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc06_WhenRetrySameRequestWithSameIdempotencyKey_ExpectOriginalSuccessReturnedNoSecondAuditWin` (asserts: Original success returned; no second audit win) |
| AT-ACC-07 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc07_WhenSameKeyUsedForVersion1_Expect409IDEMPOTENCYKEYREUSED` (asserts: 409 IDEMPOTENCY_KEY_REUSED) |
| AT-ACC-08 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc08_WhenAcceptAnotherVersion_Expect409DEALALREADYCLOSED` (asserts: 409 DEAL_ALREADY_CLOSED) |
| AT-ACC-09 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc09_WhenAccept_Expect409DEALALREADYCLOSED` (asserts: 409 DEAL_ALREADY_CLOSED) |
| AT-ACC-10 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc10_WhenBothSubmitted_ExpectOnlyOneCommitsTheOtherRefused` (asserts: Only one commits; the other refused) |
| AT-ACC-11 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc11_WhenAuditRead_ExpectActorTimeEvidenceReferenceChannelPresent` (asserts: Actor, time, evidence reference, channel present) |
| AT-ACC-12 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc12_WhenAcceptVersion2_ExpectAcceptedVersion1RemainsExpiredNotCancelled` (asserts: Accepted; version 1 remains Expired (not cancelled)) |
| AT-LOST-01 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost01_WhenMarkLostWithReason_ExpectLostVersion1WithdrawnDealLostVersion2CancelledDealLost` (asserts: Lost; version 1 Withdrawn (DealLost); version 2 Cancelled (DealLost)) |
| AT-LOST-02 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost02_WhenCreateVersion_ExpectRefusedDealNotOpen` (asserts: Refused (deal not Open)) |
| AT-LOST-03 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost03_WhenReopen_Expect409REOPENNOTALLOWED` (asserts: 409 REOPEN_NOT_ALLOWED) |
| AT-LOST-04 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost04_WhenMarkLost_Expect422` (asserts: 422) |
| AT-SEC-01 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec01_WhenRequestsAQuotationOfB_Expect404` (asserts: 404) |
| AT-SEC-02 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec02_WhenListsQuotationsIncludingBS_ExpectBSNotReturned` (asserts: B's not returned) |
| AT-SEC-03 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec03_WhenDownloadsPDFOfBSQuotation_Expect404` (asserts: 404) |
| AT-SEC-04 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec04_WhenCallsAnyRouteWithoutAToken_Expect401` (asserts: 401) |
| AT-SEC-05 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec05_WhenCallsDirectorDashboard_Expect403` (asserts: 403) |
| AT-SEC-06 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec06_WhenCallsReassign_Expect403` (asserts: 403) |
| AT-SEC-07 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec07_WhenSequentialIDProbing_ExpectAlways404ForMissingAndNotOwnedRecordsAlike` (asserts: Always 404 for missing and not-owned records alike) |
| AT-AUD-01 | U-CRM-03/U-CRM-04 + U-CRM-06 UI where applicable | `AtAud01_WhenAuditRead_ExpectRowWithActorUTCTimeBeforeAndAfter` (asserts: Row with actor, UTC time, before and after) |
| AT-AUD-02 | U-CRM-03/U-CRM-04 + U-CRM-06 UI where applicable | `AtAud02_WhenApplicationUserAttemptsUpdateOrDelete_ExpectRefused` (asserts: Refused) |
| AT-AUD-03 | U-CRM-03/U-CRM-04 + U-CRM-06 UI where applicable | `AtAud03_WhenAuditRead_ExpectRowsForAcceptedWonAndEachCancellationSharingOneCorrelationID` (asserts: Rows for accepted, won, and each cancellation, sharing one correlation ID) |
| AT-DASH-01 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash01_WhenDashboardForDecember_Expect74200007Of18` (asserts: 7; ৳4,20,000; 7 of 18) |
| AT-DASH-02 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash02_WhenDecemberDashboard_ExpectCountedInDecember` (asserts: Counted in December) |
| AT-DASH-03 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash03_WhenDecemberDashboard_ExpectCountedAsAcceptedInDecemberNotAsSent` (asserts: Counted as accepted in December, not as sent) |
| AT-DASH-04 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash04_WhenRequest_Expect403` (asserts: 403) |
| AT-DASH-05 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash05_WhenDashboard_ExpectCountByLostReasonCodeShown` (asserts: Count by LostReasonCode shown) |
| AT-DASH-06 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash06_WhenDashboard_ExpectOutstandingPipelineValueShown` (asserts: Outstanding pipeline value shown) |
| AT-PDF-01 | U-CRM-05 + U-CRM-06 UI where applicable | `AtPdf01_WhenPDFRequested_ExpectWatermarkedDRAFTCannotBeSent` (asserts: Watermarked DRAFT; cannot be sent) |
| AT-PDF-02 | U-CRM-05 + U-CRM-06 UI where applicable | `AtPdf02_WhenPDFGenerated_ExpectShowsSnapshotPricesAndTotal` (asserts: Shows snapshot prices and total) |
| AT-PDF-03 | U-CRM-05 + U-CRM-06 UI where applicable | `AtPdf03_WhenPDFHashStored_ExpectHashMatchesLaterRegenerationFromSnapshots` (asserts: Hash matches later regeneration from snapshots) |

## 4. Edge Case Checkpoints (25)

| Edge | Unit | Named checkpoint |
|---|---|---|
| E-01 | U-CRM-02 | `Edge01_CustomerReferenceMissingOrInactive_ExpectDealCreateRefused422NamingCustomerId` |
| E-02 | U-CRM-02 | `Edge02_OwnerInactive_ExpectCannotCreateOrReassignToThemOWNERINACTIVEExistingOpenDealsStayWithThem` |
| E-03 | U-CRM-02 | `Edge03_QuotationWithNoLines_ExpectCanBeSavedAsDraftCannotBeSentQUOTATIONNOLINES` |
| E-04 | U-CRM-02 | `Edge04_ProductRemovedFromThePriceListAfterADraftLineWasAdded_ExpectLineStaysWithItsSnapshotQuotationCanStillBeSentUserIsWarnedFRQUO015` |
| E-05 | U-CRM-02 | `Edge05_PriceListChangedWhileADraftIsOpen_ExpectDraftKeepsItsPricesRefreshIsExplicitFRQUO014` |
| E-06 | U-CRM-02 | `Edge06_APIAttemptsToSetAUnitPrice_ExpectFieldIgnoredOrRefusedWith422PriceIsNeverTakenFromTheClient` |
| E-07 | U-CRM-03 | `Edge07_DraftChangedAfterApproval_ExpectApprovalInvalidatedBR11MustBeSubmittedAgain` |
| E-08 | U-CRM-03 | `Edge08_DirectorApprovesAStaleVersion_ExpectRefusedAPPROVALSTALEApprovalIsForTheContentHashAndTheContentHasChanged` |
| E-09 | U-CRM-03/U-CRM-04 | `Edge09_QuotationExpiresWhileTheAcceptancePageIsOpen_ExpectAcceptanceRefusedAtSubmitTimeByTheSynchronousCheckFREXP005` |
| E-10 | U-CRM-04 | `Edge10_TwoUsersAcceptDifferentVersionsConcurrently_ExpectDealLockSerialisesThemWinnerIsAcceptedTheOtherGetsDEALALREADYCLOSED` |
| E-11 | U-CRM-04 | `Edge11_DealMarkedLostWhileAcceptanceIsInProgress_ExpectSameDealLockFirstCommitWinsTheOtherIsRefusedFRACC010` |
| E-12 | U-CRM-04 | `Edge12_AcceptanceRetriedAfterNetworkTimeout_ExpectSameIdempotencyKeyReturnsTheOriginalSuccessNoSecondWin` |
| E-13 | U-CRM-03 | `Edge13_ExpiryJobRunsTwiceOrLate_ExpectIdempotentAcceptanceDoesNotDependOnIt` |
| E-14 | U-CRM-01/U-CRM-02 | `Edge14_GuessedQuotationOrDealID_Expect404IdenticalToAMissingRecord` |
| E-15 | U-CRM-01..04 | `Edge15_CrossOwnerOrCrossTenantAccess_Expect404` |
| E-16 | U-CRM-05 | `Edge16_WhenAccepted2330UtcLastDay_ExpectCountedInNextDhakaMonth` |
| E-17 | U-CRM-03 | `Edge17_Exactly100000Versus100001_Expect100000NoApproval100001ApprovalRequired` |
| E-18 | U-CRM-02 | `Edge18_GenericUpdateAttemptsToSetWon_ExpectRefusedDEALWONBYACCEPTANCEONLY` |
| E-19 | U-CRM-03 | `Edge19_WhenDirectorApprovesOwn_ExpectRefusedApproverIsCreatorOrOq07SettingApplies` |
| E-20 | U-CRM-03 | `Edge20_SalespersonSApprovalWasRejectedAndTheyDoNotResubmit_ExpectQuotationStaysDraftAndCanBeDiscardedOrResubmittedNothingIsSent` |
| E-21 | U-CRM-04 | `Edge21_LostDealWithSentQuotations_ExpectSentQuotationsWithdrawnWithReasonDealLostFRREJ005` |
| E-22 | U-CRM-04 | `Edge22_ReopenRequested_ExpectRefusedREOPENNOTALLOWEDInV1CreateANewDealInstead` |
| E-23 | U-CRM-02 | `Edge23_QuantityGivenAsADecimal_ExpectRefusedLINEQUANTITYINVALIDIntegerOnlyD05` |
| E-24 | U-CRM-01/U-CRM-03 | `Edge24_WhenSettingChanged_ExpectAppliesOnlyToNewQuotationsBR22` |
| E-25 | U-CRM-04 | `Edge25_EvidenceFileMissingAtAcceptance_ExpectRefusedEVIDENCEREQUIREDUnlessAReferenceIsTyped` |

## 5. Cross-Cutting Gate Checkpoints

- [ ] `bmad-review` findings for CRM stories/QA closed; `agy` stories batch PASS with `AGY-CRM` issue log updated.
- [ ] Every story has at least 3 Given/When/Then criteria with named tests; every AT/E/BR/NFR/setting traced.
- [ ] Unit tests pure/fake-only; integration/RLS tests real SQL Server 2022 (never EF InMemory); Angular tests/lint/build; Playwright bilingual flows.
- [ ] Coverage floors met (API/domain >=80% line, Angular >=65%), zero warnings/lint errors, no disabled rules or skipped tests.
- [ ] Clean-clone `make install && make build && make test && make lint` and one-command `docker compose up` verified; dependency/secret scans clean.
- [ ] No secrets/credentials/reports/course material committed; small typed commits, no AI co-author lines.
- [ ] Test-server deployment backups (app dir + SQL DB), health/readiness all 3 domains, AcmeScenario/BulkVolume idempotent seed, live black-box report complete/PO accepted.

BMAD agent: Sofia

