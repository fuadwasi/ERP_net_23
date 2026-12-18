# CRM Story / Units Traceability Matrix

**Date:** 2026-12-19  
**Author:** Sofia (Product Owner, BMAD)  
**Status:** Story batch draft ready for `bmad-review` and mandatory `agy` verification (pending Story gate approval)  
**Source:** `user-stories.md`, `qa-checkpoints.md`, requirements `trace-matrix.md`, CRM spec Revision 0.2.

## 1. Coverage Summary

| Artifact | Count |
|---|---|
| Epics | 7 (EP-CRM-01..07) |
| Stories | 31 (US-CRM-001..031) |
| Functional requirements | 99 |
| Business rules (BR-01..22) + BRD BR-CRM-01..22 | 22 + 22 |
| Non-functional requirements | 16 |
| Acceptance tests | 88 |
| Edge cases | 25 |
| Settings | 9 (+1 optional audited guard) |
| Scenarios (spec C.5) | 9 |
| Amendments | AMD-01..05 |

## 2. Epics / Stories -> Units / Acceptance Tests / Edge Cases

| Epic | Story | Unit | Acceptance tests (AT IDs) | Edge cases (E IDs) |
|---|---|---|---|---|
| EP-CRM-01 | US-CRM-001 | U-CRM-01 | none (custom/quality tests) | none |
| EP-CRM-01 | US-CRM-002 | U-CRM-01 | none (custom/quality tests) | none |
| EP-CRM-01 | US-CRM-003 | U-CRM-01 | none (custom/quality tests) | E-24 |
| EP-CRM-01 | US-CRM-004 | U-CRM-01 | AT-SEC-01, AT-SEC-02, AT-SEC-03, AT-SEC-04, AT-SEC-05, AT-SEC-07 | E-14, E-15 |
| EP-CRM-02 | US-CRM-006 | U-CRM-02 | AT-DEAL-01, AT-DEAL-02, AT-DEAL-03, AT-DEAL-04, AT-DEAL-05, AT-DEAL-06 | E-01 |
| EP-CRM-02 | US-CRM-007 | U-CRM-02 | AT-DEAL-09 | E-18 |
| EP-CRM-02 | US-CRM-008 | U-CRM-02 | AT-DEAL-07, AT-DEAL-08 | none |
| EP-CRM-02 | US-CRM-009 | U-CRM-02 | AT-DEAL-10, AT-DEAL-11, AT-SEC-06 | E-02 |
| EP-CRM-02 | US-CRM-010 | U-CRM-02 | AT-QUO-01 | none |
| EP-CRM-02 | US-CRM-011 | U-CRM-02 | AT-QUO-02, AT-QUO-03, AT-QUO-04, AT-QUO-05, AT-QUO-06, AT-QUO-07, AT-QUO-10, AT-QUO-13, AT-QUO-14 | E-03, E-04, E-05, E-06, E-23 |
| EP-CRM-02 | US-CRM-012 | U-CRM-02 | AT-QUO-08, AT-QUO-09 | none |
| EP-CRM-02 | US-CRM-013 | U-CRM-02 | AT-QUO-11, AT-QUO-12, AT-LIFE-01, AT-LIFE-02, AT-LIFE-03, AT-LIFE-04, AT-LIFE-05 | none |
| EP-CRM-03 | US-CRM-014 | U-CRM-03 | AT-LIFE-06, AT-LIFE-07, AT-LIFE-08 | none |
| EP-CRM-03 | US-CRM-015 | U-CRM-03 | none (custom/quality tests) | none |
| EP-CRM-03 | US-CRM-016 | U-CRM-03 | AT-APP-01, AT-APP-02, AT-APP-03, AT-APP-04, AT-APP-07, AT-APP-09, AT-APP-10, AT-APP-12 | E-17, E-19 |
| EP-CRM-03 | US-CRM-017 | U-CRM-03 | AT-APP-05, AT-APP-06, AT-APP-08, AT-APP-11 | E-07, E-08, E-20 |
| EP-CRM-03 | US-CRM-018 | U-CRM-03 | AT-EXP-01, AT-EXP-02, AT-EXP-03, AT-EXP-04, AT-EXP-05, AT-EXP-06, AT-EXP-07, AT-EXP-08 | E-09, E-13 |
| EP-CRM-03 | US-CRM-019 | U-CRM-03 | AT-AUD-01, AT-AUD-02, AT-AUD-03 | none |
| EP-CRM-04 | US-CRM-020 | U-CRM-04 | AT-ACC-01, AT-ACC-02, AT-ACC-03, AT-ACC-04, AT-ACC-08, AT-ACC-09, AT-ACC-11, AT-ACC-12 | none |
| EP-CRM-04 | US-CRM-021 | U-CRM-04 | AT-ACC-05, AT-ACC-10, AT-LOST-01, AT-LOST-02, AT-LOST-03, AT-LOST-04 | E-10, E-11, E-21, E-22 |
| EP-CRM-04 | US-CRM-022 | U-CRM-04 | AT-ACC-06, AT-ACC-07 | E-12, E-25 |
| EP-CRM-05 | US-CRM-023 | U-CRM-05 | AT-DASH-01, AT-DASH-02, AT-DASH-03, AT-DASH-04, AT-DASH-05, AT-DASH-06 | E-02, E-16 |
| EP-CRM-05 | US-CRM-024 | U-CRM-05 | AT-PDF-01, AT-PDF-02, AT-PDF-03 | none |
| EP-CRM-05 | US-CRM-025 | U-CRM-05 | none (custom/quality tests) | none |
| EP-CRM-06 | US-CRM-026 | U-CRM-06 | none (custom/quality tests) | none |
| EP-CRM-06 | US-CRM-027 | U-CRM-06 | none (custom/quality tests) | none |
| EP-CRM-06 | US-CRM-028 | U-CRM-06 | none (custom/quality tests) | none |
| EP-CRM-07 | US-CRM-005 | U-CRM-07 | none (custom/quality tests) | none |
| EP-CRM-07 | US-CRM-029 | U-CRM-07 | none (custom/quality tests) | none |
| EP-CRM-07 | US-CRM-030 | U-CRM-07 | none (custom/quality tests) | none |
| EP-CRM-07 | US-CRM-031 | U-CRM-07 | none (custom/quality tests) | none |

## 3. Acceptance Tests AT-* -> Epic / Story / Unit / Named Test (88)

| AT ID | Epic | Story | Unit | Named test / QA checkpoint |
|---|---|---|---|---|
| AT-DEAL-01 | EP-CRM-02 | US-CRM-006 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal01_WhenDealCreatedWithExpected80000_Expect201StageOpenDealNumberGenerated` |
| AT-DEAL-02 | EP-CRM-02 | US-CRM-006 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal02_WhenDealCreated_Expect422NamingCustomerId` |
| AT-DEAL-03 | EP-CRM-02 | US-CRM-006 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal03_WhenSalespersonBRequestsIt_Expect404` |
| AT-DEAL-04 | EP-CRM-02 | US-CRM-006 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal04_WhenFilterStageOpen_ExpectOnlyOpenDealsReturned` |
| AT-DEAL-05 | EP-CRM-02 | US-CRM-006 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal05_WhenFilterByCustomer_ExpectOnlyThatCustomerSDeals` |
| AT-DEAL-06 | EP-CRM-02 | US-CRM-006 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal06_WhenSearchingWithAnotherOwnerSIDInTheQuery_ExpectOnlyOwnDealsNoOtherRows` |
| AT-DEAL-07 | EP-CRM-02 | US-CRM-008 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal07_WhenMarkLostWithEmptyReason_Expect422LOSTREASONREQUIREDStageUnchanged` |
| AT-DEAL-08 | EP-CRM-02 | US-CRM-008 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal08_WhenMarkLostWithReasonPriceTooHigh_ExpectLostLostAtLostByReasonSavedAudited` |
| AT-DEAL-09 | EP-CRM-02 | US-CRM-007 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal09_WhenPATCHWithStageWon_Expect409DEALWONBYACCEPTANCEONLYNoChange` |
| AT-DEAL-10 | EP-CRM-02 | US-CRM-009 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal10_WhenDirectorReassignsToAnActiveSalespersonWithReason_ExpectOwnerChangedAuditRow` |
| AT-DEAL-11 | EP-CRM-02 | US-CRM-009 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal11_WhenReassignToAnInactiveSalesperson_Expect422OWNERINACTIVE` |
| AT-QUO-01 | EP-CRM-02 | US-CRM-010 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo01_WhenDraftCreated_ExpectStatusDraftApprovalStatusNotRequiredVersion1` |
| AT-QUO-02 | EP-CRM-02 | US-CRM-011 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo02_WhenLineAddedWithQuantity1_Expect201LineTotalEqualsUnitPrice` |
| AT-QUO-03 | EP-CRM-02 | US-CRM-011 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo03_WhenLineQuantity0_Expect422LINEQUANTITYINVALID` |
| AT-QUO-04 | EP-CRM-02 | US-CRM-011 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo04_WhenLineQuantityNegative2_Expect422LINEQUANTITYINVALID` |
| AT-QUO-05 | EP-CRM-02 | US-CRM-011 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo05_WhenLineQuantityOnePointFive_Expect422LINEQUANTITYINVALID` |
| AT-QUO-06 | EP-CRM-02 | US-CRM-011 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo06_WhenTotalsComputed_ExpectLineTotals60000And3000QuotationTotal63000` |
| AT-QUO-07 | EP-CRM-02 | US-CRM-011 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo07_WhenQuotationSaved_ExpectServerTotal63000ClientValueIgnored` |
| AT-QUO-08 | EP-CRM-02 | US-CRM-012 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo08_WhenPriceListChangedTo65000_ExpectLineStill60000` |
| AT-QUO-09 | EP-CRM-02 | US-CRM-012 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo09_WhenRefreshPricesPreviewedAndApplied_ExpectLine65000OldAndNewShownBeforeApply` |
| AT-QUO-10 | EP-CRM-02 | US-CRM-011 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo10_WhenSalespersonSendsUnitPrice1InTheAPI_ExpectRefusedOrIgnoredSnapshotUnchanged` |
| AT-QUO-11 | EP-CRM-02 | US-CRM-013 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo11_WhenEditLineQuantity_Expect409QUOTATIONNOTEDITABLE` |
| AT-QUO-12 | EP-CRM-02 | US-CRM-013 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo12_WhenEditViaPATCHOnQuotation_Expect409QUOTATIONNOTEDITABLE` |
| AT-QUO-13 | EP-CRM-02 | US-CRM-011 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo13_WhenSend_Expect422QUOTATIONNOLINES` |
| AT-QUO-14 | EP-CRM-02 | US-CRM-011 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo14_WhenQuotationSaved_ExpectLineStoresPriceListIdAndPriceListVersion3` |
| AT-LIFE-01 | EP-CRM-02 | US-CRM-013 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife01_WhenCreateNewVersion_ExpectNewDraftVersion2WithCopiedLinesVersion1Unchanged` |
| AT-LIFE-02 | EP-CRM-02 | US-CRM-013 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife02_WhenCreateAnotherVersion_ExpectVersion3NumbersNeverReused` |
| AT-LIFE-03 | EP-CRM-02 | US-CRM-013 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife03_WhenListVersionsForDeal_ExpectBothShownWithStatuses` |
| AT-LIFE-04 | EP-CRM-02 | US-CRM-013 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife04_WhenAnyGenericStatusUpdateAttempted_ExpectRefusedNoGenericRouteExists` |
| AT-LIFE-05 | EP-CRM-02 | US-CRM-013 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife05_WhenDiscard_ExpectStatusCancelledWithReasonDiscardedDraftRowKept` |
| AT-LIFE-06 | EP-CRM-03 | US-CRM-014 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife06_WhenWithdrawWithoutReason_Expect422` |
| AT-LIFE-07 | EP-CRM-03 | US-CRM-014 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife07_WhenWithdrawWithReason_ExpectWithdrawnCannotBeAcceptedAfterwards` |
| AT-LIFE-08 | EP-CRM-03 | US-CRM-014 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife08_WhenAcceptAttempted_Expect409QUOTATIONNOTACCEPTABLE` |
| AT-APP-01 | EP-CRM-03 | US-CRM-016 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp01_WhenSend_ExpectSentWithoutApproval` |
| AT-APP-02 | EP-CRM-03 | US-CRM-016 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp02_WhenSendWithoutApproval_Expect409APPROVALREQUIRED` |
| AT-APP-03 | EP-CRM-03 | US-CRM-016 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp03_WhenSend_Expect409APPROVALPENDING` |
| AT-APP-04 | EP-CRM-03 | US-CRM-016 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp04_WhenDirectorApprovesSalespersonSends_ExpectSentApprovalRecordShowsApproverAndTime` |
| AT-APP-05 | EP-CRM-03 | US-CRM-017 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp05_WhenSalespersonLowersALineTotal90000_ExpectApprovalInvalidatedBR11SendRefusedUntilResubmitted` |
| AT-APP-06 | EP-CRM-03 | US-CRM-017 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp06_WhenSalespersonRaisesTotalTo130000_ExpectApprovalInvalidatedSendRefused` |
| AT-APP-07 | EP-CRM-03 | US-CRM-016 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp07_WhenDirectorRejectsWithComment_ExpectDraftApprovalStatusRejectedSendRefused` |
| AT-APP-08 | EP-CRM-03 | US-CRM-017 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp08_WhenSalespersonRevisesAndResubmits_ExpectNewApprovalRecordOldRecordKept` |
| AT-APP-09 | EP-CRM-03 | US-CRM-016 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp09_WhenDirectorRejectsWithNoComment_Expect422` |
| AT-APP-10 | EP-CRM-03 | US-CRM-016 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp10_WhenDirectorApprovesOwn_Expect403APPROVERISCREATOR` |
| AT-APP-11 | EP-CRM-03 | US-CRM-017 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp11_WhenSend_Expect409APPROVALSTALE` |
| AT-APP-12 | EP-CRM-03 | US-CRM-016 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp12_WhenApproveCalled_Expect403` |
| AT-EXP-01 | EP-CRM-03 | US-CRM-018 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp01_WhenValidUntilRead_Expect16Dec20261000Dhaka15x24H` |
| AT-EXP-02 | EP-CRM-03 | US-CRM-018 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp02_WhenAcceptOn17Dec_Expect409QUOTATIONEXPIREDDealStaysOpen` |
| AT-EXP-03 | EP-CRM-03 | US-CRM-018 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp03_WhenAcceptAtTPlus15DaysMinusOneSecond_ExpectAccepted` |
| AT-EXP-04 | EP-CRM-03 | US-CRM-018 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp04_WhenAcceptAtExactlyTPlus15Days_Expect409QUOTATIONEXPIRED` |
| AT-EXP-05 | EP-CRM-03 | US-CRM-018 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp05_WhenAcceptAfterValidUntil_ExpectRefusedBecauseTheCheckIsSynchronous` |
| AT-EXP-06 | EP-CRM-03 | US-CRM-018 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp06_WhenSecondRun_ExpectNoChangeNoDuplicateAudit` |
| AT-EXP-07 | EP-CRM-03 | US-CRM-018 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp07_WhenExpiringSoonList_ExpectIncluded` |
| AT-EXP-08 | EP-CRM-03 | US-CRM-018 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp08_WhenExpiringSoonListWithDays3_ExpectExcluded` |
| AT-ACC-01 | EP-CRM-04 | US-CRM-020 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc01_WhenAcceptWithEvidence_ExpectVersion2AcceptedDealWonWonQuotationIdVersion2Version1CancelledAcceptedOtherVersion` |
| AT-ACC-02 | EP-CRM-04 | US-CRM-020 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc02_WhenAcceptVersion2_ExpectDraftVersion1AlsoCancelled` |
| AT-ACC-03 | EP-CRM-04 | US-CRM-020 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc03_WhenAccept_Expect422EVIDENCEREQUIRED` |
| AT-ACC-04 | EP-CRM-04 | US-CRM-020 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc04_WhenAccept_ExpectFullRollbackDealOpenVersion1SentVersion2Sent` |
| AT-ACC-05 | EP-CRM-04 | US-CRM-021 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc05_WhenTwoAcceptsAtTheSameTime_ExpectExactlyOneSucceedsTheOther409DEALALREADYCLOSED` |
| AT-ACC-06 | EP-CRM-04 | US-CRM-022 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc06_WhenRetrySameRequestWithSameIdempotencyKey_ExpectOriginalSuccessReturnedNoSecondAuditWin` |
| AT-ACC-07 | EP-CRM-04 | US-CRM-022 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc07_WhenSameKeyUsedForVersion1_Expect409IDEMPOTENCYKEYREUSED` |
| AT-ACC-08 | EP-CRM-04 | US-CRM-020 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc08_WhenAcceptAnotherVersion_Expect409DEALALREADYCLOSED` |
| AT-ACC-09 | EP-CRM-04 | US-CRM-020 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc09_WhenAccept_Expect409DEALALREADYCLOSED` |
| AT-ACC-10 | EP-CRM-04 | US-CRM-021 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc10_WhenBothSubmitted_ExpectOnlyOneCommitsTheOtherRefused` |
| AT-ACC-11 | EP-CRM-04 | US-CRM-020 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc11_WhenAuditRead_ExpectActorTimeEvidenceReferenceChannelPresent` |
| AT-ACC-12 | EP-CRM-04 | US-CRM-020 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc12_WhenAcceptVersion2_ExpectAcceptedVersion1RemainsExpiredNotCancelled` |
| AT-LOST-01 | EP-CRM-04 | US-CRM-021 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost01_WhenMarkLostWithReason_ExpectLostVersion1WithdrawnDealLostVersion2CancelledDealLost` |
| AT-LOST-02 | EP-CRM-04 | US-CRM-021 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost02_WhenCreateVersion_ExpectRefusedDealNotOpen` |
| AT-LOST-03 | EP-CRM-04 | US-CRM-021 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost03_WhenReopen_Expect409REOPENNOTALLOWED` |
| AT-LOST-04 | EP-CRM-04 | US-CRM-021 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost04_WhenMarkLost_Expect422` |
| AT-SEC-01 | EP-CRM-01 | US-CRM-004 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec01_WhenRequestsAQuotationOfB_Expect404` |
| AT-SEC-02 | EP-CRM-01 | US-CRM-004 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec02_WhenListsQuotationsIncludingBS_ExpectBSNotReturned` |
| AT-SEC-03 | EP-CRM-01 | US-CRM-004 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec03_WhenDownloadsPDFOfBSQuotation_Expect404` |
| AT-SEC-04 | EP-CRM-01 | US-CRM-004 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec04_WhenCallsAnyRouteWithoutAToken_Expect401` |
| AT-SEC-05 | EP-CRM-01 | US-CRM-004 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec05_WhenCallsDirectorDashboard_Expect403` |
| AT-SEC-06 | EP-CRM-02 | US-CRM-009 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec06_WhenCallsReassign_Expect403` |
| AT-SEC-07 | EP-CRM-01 | US-CRM-004 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec07_WhenSequentialIDProbing_ExpectAlways404ForMissingAndNotOwnedRecordsAlike` |
| AT-AUD-01 | EP-CRM-03 | US-CRM-019 | U-CRM-03/U-CRM-04 + U-CRM-06 UI where applicable | `AtAud01_WhenAuditRead_ExpectRowWithActorUTCTimeBeforeAndAfter` |
| AT-AUD-02 | EP-CRM-03 | US-CRM-019 | U-CRM-03/U-CRM-04 + U-CRM-06 UI where applicable | `AtAud02_WhenApplicationUserAttemptsUpdateOrDelete_ExpectRefused` |
| AT-AUD-03 | EP-CRM-03 | US-CRM-019 | U-CRM-03/U-CRM-04 + U-CRM-06 UI where applicable | `AtAud03_WhenAuditRead_ExpectRowsForAcceptedWonAndEachCancellationSharingOneCorrelationID` |
| AT-DASH-01 | EP-CRM-05 | US-CRM-023 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash01_WhenDashboardForDecember_Expect74200007Of18` |
| AT-DASH-02 | EP-CRM-05 | US-CRM-023 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash02_WhenDecemberDashboard_ExpectCountedInDecember` |
| AT-DASH-03 | EP-CRM-05 | US-CRM-023 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash03_WhenDecemberDashboard_ExpectCountedAsAcceptedInDecemberNotAsSent` |
| AT-DASH-04 | EP-CRM-05 | US-CRM-023 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash04_WhenRequest_Expect403` |
| AT-DASH-05 | EP-CRM-05 | US-CRM-023 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash05_WhenDashboard_ExpectCountByLostReasonCodeShown` |
| AT-DASH-06 | EP-CRM-05 | US-CRM-023 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash06_WhenDashboard_ExpectOutstandingPipelineValueShown` |
| AT-PDF-01 | EP-CRM-05 | US-CRM-024 | U-CRM-05 + U-CRM-06 UI where applicable | `AtPdf01_WhenPDFRequested_ExpectWatermarkedDRAFTCannotBeSent` |
| AT-PDF-02 | EP-CRM-05 | US-CRM-024 | U-CRM-05 + U-CRM-06 UI where applicable | `AtPdf02_WhenPDFGenerated_ExpectShowsSnapshotPricesAndTotal` |
| AT-PDF-03 | EP-CRM-05 | US-CRM-024 | U-CRM-05 + U-CRM-06 UI where applicable | `AtPdf03_WhenPDFHashStored_ExpectHashMatchesLaterRegenerationFromSnapshots` |

## 4. Edge Cases E-01..E-25 -> Epic / Story / Unit / Named Test (25)

| Edge | Epic | Story | Unit | Coverage | Named checkpoint |
|---|---|---|---|---|---|
| E-01 | EP-CRM-02 | US-CRM-006 | U-CRM-02 | Deal create refused, 422 naming customerId. | `Edge01_CustomerReferenceMissingOrInactive_ExpectDealCreateRefused422NamingCustomerId` |
| E-02 | EP-CRM-02/EP-CRM-05 | US-CRM-009/US-CRM-023 | U-CRM-02/U-CRM-05 | Cannot create or reassign to them (OWNER_INACTIVE). Existing open deals stay with them until the Director reassigns; the Director dashboard lists them as needing reassignment. | `Edge02_OwnerInactive_ExpectCannotCreateOrReassignToThemOWNERINACTIVEExistingOpenDealsStayWithThem` |
| E-03 | EP-CRM-02 | US-CRM-011 | U-CRM-02 | Can be saved as Draft; cannot be sent (QUOTATION_NO_LINES). | `Edge03_QuotationWithNoLines_ExpectCanBeSavedAsDraftCannotBeSentQUOTATIONNOLINES` |
| E-04 | EP-CRM-02 | US-CRM-011 | U-CRM-02 | Line stays with its snapshot; quotation can still be sent; user is warned (FR-QUO-015). | `Edge04_ProductRemovedFromThePriceListAfterADraftLineWasAdded_ExpectLineStaysWithItsSnapshotQuotationCanStillBeSentUserIsWarnedFRQUO015` |
| E-05 | EP-CRM-02 | US-CRM-011 | U-CRM-02 | Draft keeps its prices. Refresh is explicit (FR-QUO-014). | `Edge05_PriceListChangedWhileADraftIsOpen_ExpectDraftKeepsItsPricesRefreshIsExplicitFRQUO014` |
| E-06 | EP-CRM-02 | US-CRM-011 | U-CRM-02 | Field ignored or refused with 422; price is never taken from the client. | `Edge06_APIAttemptsToSetAUnitPrice_ExpectFieldIgnoredOrRefusedWith422PriceIsNeverTakenFromTheClient` |
| E-07 | EP-CRM-03 | US-CRM-017 | U-CRM-03 | Approval invalidated (BR-11). Must be submitted again. | `Edge07_DraftChangedAfterApproval_ExpectApprovalInvalidatedBR11MustBeSubmittedAgain` |
| E-08 | EP-CRM-03 | US-CRM-017 | U-CRM-03 | Refused (APPROVAL_STALE): approval is for the ContentHash, and the content has changed. | `Edge08_DirectorApprovesAStaleVersion_ExpectRefusedAPPROVALSTALEApprovalIsForTheContentHashAndTheContentHasChanged` |
| E-09 | EP-CRM-03 | US-CRM-018 | U-CRM-03 | Acceptance refused at submit time by the synchronous check (FR-EXP-005). | `Edge09_QuotationExpiresWhileTheAcceptancePageIsOpen_ExpectAcceptanceRefusedAtSubmitTimeByTheSynchronousCheckFREXP005` |
| E-10 | EP-CRM-04 | US-CRM-021 | U-CRM-04 | Deal lock serialises them. Winner is accepted; the other gets DEAL_ALREADY_CLOSED. | `Edge10_TwoUsersAcceptDifferentVersionsConcurrently_ExpectDealLockSerialisesThemWinnerIsAcceptedTheOtherGetsDEALALREADYCLOSED` |
| E-11 | EP-CRM-04 | US-CRM-021 | U-CRM-04 | Same deal lock. First commit wins; the other is refused (FR-ACC-010). | `Edge11_DealMarkedLostWhileAcceptanceIsInProgress_ExpectSameDealLockFirstCommitWinsTheOtherIsRefusedFRACC010` |
| E-12 | EP-CRM-04 | US-CRM-022 | U-CRM-04 | Same Idempotency-Key returns the original success. No second win. | `Edge12_AcceptanceRetriedAfterNetworkTimeout_ExpectSameIdempotencyKeyReturnsTheOriginalSuccessNoSecondWin` |
| E-13 | EP-CRM-03 | US-CRM-018 | U-CRM-03 | Idempotent. Acceptance does not depend on it. | `Edge13_ExpiryJobRunsTwiceOrLate_ExpectIdempotentAcceptanceDoesNotDependOnIt` |
| E-14 | EP-CRM-01 | US-CRM-004 | U-CRM-01 | 404, identical to a missing record. | `Edge14_GuessedQuotationOrDealID_Expect404IdenticalToAMissingRecord` |
| E-15 | EP-CRM-01 | US-CRM-004 | U-CRM-01 | 404. | `Edge15_CrossOwnerOrCrossTenantAccess_Expect404` |
| E-16 | EP-CRM-05 | US-CRM-023 | U-CRM-05 | Asia/Dhaka month. A quotation accepted at 23:30 UTC on the last day of a month is counted in the Dhaka month, which is the next day. | `Edge16_WhenAccepted2330UtcLastDay_ExpectCountedInNextDhakaMonth` |
| E-17 | EP-CRM-03 | US-CRM-016 | U-CRM-03 | 1,00,000: no approval. 1,00,001: approval required. | `Edge17_Exactly100000Versus100001_Expect100000NoApproval100001ApprovalRequired` |
| E-18 | EP-CRM-02 | US-CRM-007 | U-CRM-02 | Refused (DEAL_WON_BY_ACCEPTANCE_ONLY). | `Edge18_GenericUpdateAttemptsToSetWon_ExpectRefusedDEALWONBYACCEPTANCEONLY` |
| E-19 | EP-CRM-03 | US-CRM-016 | U-CRM-03 | Refused (APPROVER_IS_CREATOR). Another Director approves, if one exists. If none exists, the setting in OQ-07 applies. | `Edge19_WhenDirectorApprovesOwn_ExpectRefusedApproverIsCreatorOrOq07SettingApplies` |
| E-20 | EP-CRM-03 | US-CRM-017 | U-CRM-03 | Quotation stays Draft and can be discarded or resubmitted. Nothing is sent. | `Edge20_SalespersonSApprovalWasRejectedAndTheyDoNotResubmit_ExpectQuotationStaysDraftAndCanBeDiscardedOrResubmittedNothingIsSent` |
| E-21 | EP-CRM-04 | US-CRM-021 | U-CRM-04 | Sent quotations withdrawn with reason DealLost (FR-REJ-005). | `Edge21_LostDealWithSentQuotations_ExpectSentQuotationsWithdrawnWithReasonDealLostFRREJ005` |
| E-22 | EP-CRM-04 | US-CRM-021 | U-CRM-04 | Refused (REOPEN_NOT_ALLOWED) in v1. Create a new deal instead. | `Edge22_ReopenRequested_ExpectRefusedREOPENNOTALLOWEDInV1CreateANewDealInstead` |
| E-23 | EP-CRM-02 | US-CRM-011 | U-CRM-02 | Refused (LINE_QUANTITY_INVALID). Integer only (D-05). | `Edge23_QuantityGivenAsADecimal_ExpectRefusedLINEQUANTITYINVALIDIntegerOnlyD05` |
| E-24 | EP-CRM-01 | US-CRM-003 | U-CRM-01 | Applies only to quotations created or sent after the change (BR-22). | `Edge24_WhenSettingChanged_ExpectAppliesOnlyToNewQuotationsBR22` |
| E-25 | EP-CRM-04 | US-CRM-022 | U-CRM-04 | Refused (EVIDENCE_REQUIRED) unless a reference is typed. | `Edge25_EvidenceFileMissingAtAcceptance_ExpectRefusedEVIDENCEREQUIREDUnlessAReferenceIsTyped` |

## 5. Functional Requirements -> Epic / Story / Unit / QA & Tests (99)

| FR ID | Priority | Epic | Story | Unit | Planned verification |
|---|---|---|---|---|---|
| FR-DEAL-001 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_DEAL_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-002 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_DEAL_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-003 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_DEAL_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-004 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_DEAL_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-005 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_DEAL_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-006 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_DEAL_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-007 | MANDATORY | EP-CRM-02 | US-CRM-008 | U-CRM-02 | `FR_DEAL_007_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-008 | MANDATORY | EP-CRM-02 | US-CRM-008 | U-CRM-02 | `FR_DEAL_008_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-009 | MANDATORY | EP-CRM-02 | US-CRM-007 | U-CRM-02 | `FR_DEAL_009_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-010 | RECOMMENDED | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_DEAL_010_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DEAL-011 | RECOMMENDED | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_DEAL_011_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-001 | MANDATORY | EP-CRM-02 | US-CRM-010 | U-CRM-02 | `FR_QUO_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-002 | MANDATORY | EP-CRM-02 | US-CRM-011 | U-CRM-02 | `FR_QUO_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-003 | MANDATORY | EP-CRM-02 | US-CRM-011 | U-CRM-02 | `FR_QUO_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-004 | MANDATORY | EP-CRM-02 | US-CRM-011 | U-CRM-02 | `FR_QUO_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-005 | MANDATORY | EP-CRM-02 | US-CRM-011 | U-CRM-02 | `FR_QUO_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-006 | MANDATORY | EP-CRM-02 | US-CRM-011 | U-CRM-02 | `FR_QUO_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-007 | MANDATORY | EP-CRM-02 | US-CRM-011 | U-CRM-02 | `FR_QUO_007_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-008 | MANDATORY | EP-CRM-02 | US-CRM-012 | U-CRM-02 | `FR_QUO_008_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-009 | MANDATORY | EP-CRM-02 | US-CRM-012 | U-CRM-02 | `FR_QUO_009_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-010 | MANDATORY | EP-CRM-02 | US-CRM-013 | U-CRM-02 | `FR_QUO_010_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-011 | MANDATORY | EP-CRM-02 | US-CRM-013 | U-CRM-02 | `FR_QUO_011_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-012 | MANDATORY | EP-CRM-02 | US-CRM-013 | U-CRM-02 | `FR_QUO_012_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-013 | MANDATORY | EP-CRM-02 | US-CRM-011 | U-CRM-02 | `FR_QUO_013_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-014 | RECOMMENDED | EP-CRM-02 | US-CRM-012 | U-CRM-02 | `FR_QUO_014_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-QUO-015 | RECOMMENDED | EP-CRM-02 | US-CRM-011 | U-CRM-02 | `FR_QUO_015_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-001 | MANDATORY | EP-CRM-02 | US-CRM-013 | U-CRM-02 | `FR_LIFE_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-002 | MANDATORY | EP-CRM-02 | US-CRM-013 | U-CRM-02 | `FR_LIFE_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-003 | MANDATORY | EP-CRM-02 | US-CRM-013 | U-CRM-02 | `FR_LIFE_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-004 | MANDATORY | EP-CRM-02 | US-CRM-013 | U-CRM-02 | `FR_LIFE_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-005 | MANDATORY | EP-CRM-02 | US-CRM-013 | U-CRM-02 | `FR_LIFE_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-006 | MANDATORY | EP-CRM-03 | US-CRM-014 | U-CRM-03 | `FR_LIFE_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-007 | MANDATORY | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_LIFE_007_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-008 | MANDATORY | EP-CRM-03 | US-CRM-014 | U-CRM-03 | `FR_LIFE_008_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-009 | RECOMMENDED | EP-CRM-03 | US-CRM-014 | U-CRM-03 | `FR_LIFE_009_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-010 | RECOMMENDED | EP-CRM-03 | US-CRM-014 | U-CRM-03 | `FR_LIFE_010_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-011 | RECOMMENDED | EP-CRM-03 | US-CRM-014 | U-CRM-03 | `FR_LIFE_011_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-LIFE-012 | RECOMMENDED | EP-CRM-03 | US-CRM-014 | U-CRM-03 | `FR_LIFE_012_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-001 | MANDATORY | EP-CRM-03 | US-CRM-016 | U-CRM-03 | `FR_APP_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-002 | MANDATORY | EP-CRM-03 | US-CRM-016 | U-CRM-03 | `FR_APP_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-003 | MANDATORY | EP-CRM-03 | US-CRM-016 | U-CRM-03 | `FR_APP_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-004 | MANDATORY | EP-CRM-03 | US-CRM-016 | U-CRM-03 | `FR_APP_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-005 | MANDATORY | EP-CRM-03 | US-CRM-017 | U-CRM-03 | `FR_APP_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-006 | MANDATORY | EP-CRM-03 | US-CRM-017 | U-CRM-03 | `FR_APP_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-007 | MANDATORY | EP-CRM-03 | US-CRM-016 | U-CRM-03 | `FR_APP_007_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-008 | MANDATORY | EP-CRM-03 | US-CRM-017 | U-CRM-03 | `FR_APP_008_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-009 | RECOMMENDED | EP-CRM-03 | US-CRM-016 | U-CRM-03 | `FR_APP_009_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-APP-010 | RECOMMENDED | EP-CRM-03 | US-CRM-016 | U-CRM-03 | `FR_APP_010_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-EXP-001 | MANDATORY | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_EXP_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-EXP-002 | MANDATORY | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_EXP_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-EXP-003 | MANDATORY | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_EXP_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-EXP-004 | MANDATORY | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_EXP_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-EXP-005 | MANDATORY | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_EXP_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-EXP-006 | MANDATORY | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_EXP_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-EXP-007 | RECOMMENDED | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_EXP_007_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-EXP-008 | RECOMMENDED | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_EXP_008_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-EXP-009 | MANDATORY | EP-CRM-03 | US-CRM-018 | U-CRM-03 | `FR_EXP_009_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-001 | MANDATORY | EP-CRM-04 | US-CRM-020 | U-CRM-04 | `FR_ACC_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-002 | MANDATORY | EP-CRM-04 | US-CRM-020 | U-CRM-04 | `FR_ACC_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-003 | MANDATORY | EP-CRM-04 | US-CRM-020 | U-CRM-04 | `FR_ACC_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-004 | MANDATORY | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_ACC_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-005 | MANDATORY | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_ACC_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-006 | MANDATORY | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_ACC_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-007 | MANDATORY | EP-CRM-04 | US-CRM-020 | U-CRM-04 | `FR_ACC_007_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-008 | MANDATORY | EP-CRM-04 | US-CRM-022 | U-CRM-04 | `FR_ACC_008_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-009 | MANDATORY | EP-CRM-04 | US-CRM-020 | U-CRM-04 | `FR_ACC_009_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-ACC-010 | MANDATORY | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_ACC_010_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-REJ-001 | MANDATORY | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_REJ_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-REJ-002 | MANDATORY | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_REJ_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-REJ-003 | MANDATORY | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_REJ_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-REJ-004 | MANDATORY | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_REJ_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-REJ-005 | MANDATORY | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_REJ_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-REJ-006 | RECOMMENDED | EP-CRM-04 | US-CRM-021 | U-CRM-04 | `FR_REJ_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-FIND-001 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_FIND_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-FIND-002 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_FIND_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-FIND-003 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_FIND_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-FIND-004 | MANDATORY | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_FIND_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-FIND-005 | RECOMMENDED | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_FIND_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-FIND-006 | RECOMMENDED | EP-CRM-02 | US-CRM-006 | U-CRM-02 | `FR_FIND_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DASH-001 | MANDATORY | EP-CRM-05 | US-CRM-023 | U-CRM-05 | `FR_DASH_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DASH-002 | MANDATORY | EP-CRM-05 | US-CRM-023 | U-CRM-05 | `FR_DASH_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DASH-003 | MANDATORY | EP-CRM-05 | US-CRM-023 | U-CRM-05 | `FR_DASH_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DASH-004 | RECOMMENDED | EP-CRM-05 | US-CRM-023 | U-CRM-05 | `FR_DASH_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DASH-005 | RECOMMENDED | EP-CRM-05 | US-CRM-023 | U-CRM-05 | `FR_DASH_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DASH-006 | RECOMMENDED | EP-CRM-05 | US-CRM-023 | U-CRM-05 | `FR_DASH_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DASH-007 | RECOMMENDED | EP-CRM-05 | US-CRM-023 | U-CRM-05 | `FR_DASH_007_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-DASH-008 | MANDATORY | EP-CRM-05 | US-CRM-023 | U-CRM-05 | `FR_DASH_008_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-PDF-001 | RECOMMENDED | EP-CRM-05 | US-CRM-024 | U-CRM-05 | `FR_PDF_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-PDF-002 | RECOMMENDED | EP-CRM-05 | US-CRM-024 | U-CRM-05 | `FR_PDF_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-PDF-003 | MANDATORY | EP-CRM-05 | US-CRM-024 | U-CRM-05 | `FR_PDF_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-PDF-004 | RECOMMENDED | EP-CRM-05 | US-CRM-024 | U-CRM-05 | `FR_PDF_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-NOT-001 | RECOMMENDED | EP-CRM-05 | US-CRM-025 | U-CRM-05 | `FR_NOT_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-NOT-002 | RECOMMENDED | EP-CRM-05 | US-CRM-025 | U-CRM-05 | `FR_NOT_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-AUD-001 | MANDATORY | EP-CRM-03 | US-CRM-019 | U-CRM-03/U-CRM-04 | `FR_AUD_001_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-AUD-002 | MANDATORY | EP-CRM-03 | US-CRM-019 | U-CRM-03/U-CRM-04 | `FR_AUD_002_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-AUD-003 | MANDATORY | EP-CRM-03 | US-CRM-019 | U-CRM-03/U-CRM-04 | `FR_AUD_003_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-AUD-004 | MANDATORY | EP-CRM-03 | US-CRM-019 | U-CRM-03/U-CRM-04 | `FR_AUD_004_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-AUD-005 | RECOMMENDED | EP-CRM-03 | US-CRM-019 | U-CRM-03/U-CRM-04 | `FR_AUD_005_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |
| FR-AUD-006 | RECOMMENDED | EP-CRM-03 | US-CRM-019 | U-CRM-03/U-CRM-04 | `FR_AUD_006_UnitAndRealSqlApi` + mapped QA checkpoint in `qa-checkpoints.md` |

## 6. Business Rules & BR-CRM Requirements -> Epic / Story / Unit (22 + 22)

| Rule / BRD requirement | Epic | Story | Unit | Verification/QA checkpoint |
|---|---|---|---|---|
| BR-01 | EP-CRM-02 | US-CRM-006 | U-CRM-02 | AT-DEAL-01, AT-DEAL-02, validation tests |
| BR-02 | EP-CRM-01 | US-CRM-004 | U-CRM-01 | AT-DEAL-03, AT-SEC-01..03, AT-SEC-07 |
| BR-03 | EP-CRM-02 | US-CRM-010 | U-CRM-02 | AT-QUO-01 + deal/quotation FK schema test |
| BR-04 | EP-CRM-02 | US-CRM-011 | U-CRM-02 | AT-QUO-03..05, AT-QUO-14 |
| BR-05 | EP-CRM-02 | US-CRM-011 | U-CRM-02 | AT-QUO-02, AT-QUO-06, AT-QUO-07 |
| BR-06 | EP-CRM-02 | US-CRM-012 | U-CRM-02 | AT-QUO-08, AT-QUO-09, AT-QUO-10, AT-PDF-02 |
| BR-07 | EP-CRM-02 | US-CRM-013 | U-CRM-02 | AT-LIFE-04, AT-QUO-11, AT-QUO-12 |
| BR-08 | EP-CRM-02 | US-CRM-013 | U-CRM-02 | AT-LIFE-01, AT-LIFE-02 |
| BR-09 | EP-CRM-03 | US-CRM-016 | U-CRM-03 | AT-QUO-01, AT-APP-02 |
| BR-10 | EP-CRM-03 | US-CRM-016 | U-CRM-03 | AT-APP-01..04, AT-APP-11 |
| BR-11 | EP-CRM-03 | US-CRM-017 | U-CRM-03 | AT-APP-05, AT-APP-06, AT-APP-11 |
| BR-12 | EP-CRM-03 | US-CRM-018 | U-CRM-03 | AT-EXP-01..05, AT-EXP-07..08 |
| BR-13 | EP-CRM-03 | US-CRM-018 | U-CRM-03 | AT-QUO-11, AT-LIFE-07, AT-LIFE-08, AT-ACC-12 |
| BR-14 | EP-CRM-04 | US-CRM-020 | U-CRM-04 | AT-ACC-01, AT-ACC-02, AT-ACC-12 |
| BR-15 | EP-CRM-04 | US-CRM-020 | U-CRM-04 | AT-ACC-01..05, rollback/concurrency tests |
| BR-16 | EP-CRM-02 | US-CRM-007 | U-CRM-02 | AT-DEAL-09, AT-ACC-01 |
| BR-17 | EP-CRM-02 | US-CRM-008 | U-CRM-02 | AT-DEAL-07, AT-DEAL-08, AT-LOST-01 |
| BR-18 | EP-CRM-04 | US-CRM-021 | U-CRM-04 | AT-LOST-01..03, AT-ACC-09 |
| BR-19 | EP-CRM-03 | US-CRM-019 | U-CRM-03 | AT-AUD-01..03, audit tests |
| BR-20 | EP-CRM-05 | US-CRM-023 | U-CRM-05 | AT-DASH-01..06 |
| BR-21 | EP-CRM-02 | US-CRM-012 | U-CRM-02 | AT-QUO-08, AT-PDF-02 |
| BR-22 | EP-CRM-01 | US-CRM-003 | U-CRM-01 | Settings/BR-22 history test, AT-QUO-08 |
| BR-CRM-01 | EP-CRM-01 | US-CRM-001 | U-CRM-01 | Module manifest/entitlement + RLS/cross-tenant + architecture tests |
| BR-CRM-02 | EP-CRM-02 | US-CRM-006 | U-CRM-02 | AT-DEAL-01..05, AT-SEC-01..03/07 |
| BR-CRM-03 | EP-CRM-02 | US-CRM-011 | U-CRM-02 | AT-QUO-02..07 |
| BR-CRM-04 | EP-CRM-02 | US-CRM-012 | U-CRM-02 | AT-QUO-08..10, AT-PDF-02 |
| BR-CRM-05 | EP-CRM-02 | US-CRM-013 | U-CRM-02 | AT-LIFE-01..05, AT-QUO-11..13 |
| BR-CRM-06 | EP-CRM-03 | US-CRM-016 | U-CRM-03 | AT-APP-01..04,09,11..12 |
| BR-CRM-07 | EP-CRM-03 | US-CRM-017 | U-CRM-03 | AT-APP-05..10 |
| BR-CRM-08 | EP-CRM-03 | US-CRM-018 | U-CRM-03 | AT-EXP-01..08, AT-QUO-11..12, AT-LIFE-08 |
| BR-CRM-09 | EP-CRM-04 | US-CRM-020 | U-CRM-04 | AT-ACC-01..12, AT-LOST-01..04 |
| BR-CRM-10 | EP-CRM-04 | US-CRM-022 | U-CRM-04 | AT-ACC-06/07 + idempotency tests |
| BR-CRM-11 | EP-CRM-02 | US-CRM-008 | U-CRM-02 | AT-DEAL-07..11, AT-LOST-01..04 |
| BR-CRM-12 | EP-CRM-03 | US-CRM-019 | U-CRM-03 | AT-AUD-01..03 + audit chain tests |
| BR-CRM-13 | EP-CRM-05 | US-CRM-023 | U-CRM-05 | AT-DASH-01..06 |
| BR-CRM-14 | EP-CRM-05 | US-CRM-024 | U-CRM-05 | AT-PDF-01..03, AT-SEC-03 |
| BR-CRM-15 | EP-CRM-05 | US-CRM-025 | U-CRM-05 | email queue/outbox/architecture no-SMTP tests |
| BR-CRM-16 | EP-CRM-02 | US-CRM-006 | U-CRM-02 | AT-DEAL-04..06, paging/ownership/security tests (no caching of deal/quotation transactional data) |
| BR-CRM-17 | EP-CRM-01 | US-CRM-003 | U-CRM-01 | settings/BR-22 tests |
| BR-CRM-18 | EP-CRM-06 | US-CRM-028 | U-CRM-06 | Angular i18n/Playwright/PDF tests |
| BR-CRM-19 | EP-CRM-07 | US-CRM-005 | U-CRM-07 | reference/import/demo seed tests |
| BR-CRM-20 | EP-CRM-01 | US-CRM-004 | U-CRM-01 | RLS/cross-tenant/status matrix/cache isolation tests |
| BR-CRM-21 | EP-CRM-07 | US-CRM-031 | U-CRM-07 | build/test/agy/clean-clone evidence |
| BR-CRM-22 | EP-CRM-01 | US-CRM-001 | U-CRM-01 | module enable/disable + core regression tests |

## 7. Non-Functional Requirements -> Epic / Story / Unit (16)

| NFR | Epic | Story | Unit | QA checkpoint |
|---|---|---|---|---|
| NFR-01 | EP-CRM-01 | US-CRM-004 | U-CRM-01 | 401 auth checks every route; permission/role tests |
| NFR-02 | EP-CRM-01 | US-CRM-004 | U-CRM-01 | Ownership 404 matrix AT-SEC-01..03/07; cross-tenant RLS tests |
| NFR-03 | EP-CRM-06 | US-CRM-028 | U-CRM-06 | HTTPS headers/config; 422 validation; sanitized errors tests |
| NFR-04 | EP-CRM-05 | US-CRM-024 | U-CRM-05 | PDF/evidence authorization tests AT-SEC-03 + upload/download tests |
| NFR-05 | EP-CRM-04 | US-CRM-021 | U-CRM-04 | Rollback injection/atomic transaction tests AT-ACC-04 |
| NFR-06 | EP-CRM-04 | US-CRM-022 | U-CRM-04 | Idempotency replay/conflict tests AT-ACC-06..07 |
| NFR-07 | EP-CRM-03 | US-CRM-018 | U-CRM-03 | Expiry worker rerun idempotency tests AT-EXP-06 |
| NFR-08 | EP-CRM-03 | US-CRM-019 | U-CRM-03 | Same-transaction/append-only audit tests AT-AUD-02..03 |
| NFR-09 | EP-CRM-05 | US-CRM-023 | U-CRM-05 | Paging default 50/max 200; query/index review |
| NFR-10 | EP-CRM-05 | US-CRM-023 | U-CRM-05 | Measured CRM list/dashboard live baseline + p95 report |
| NFR-11 | EP-CRM-06 | US-CRM-028 | U-CRM-06 | BDT/lakh formatting unit + UI/PDF tests |
| NFR-12 | EP-CRM-03 | US-CRM-018 | U-CRM-03 | UTC storage + Asia/Dhaka conversion/month boundary tests |
| NFR-13 | EP-CRM-06 | US-CRM-027 | U-CRM-06 | Blocked action code/message + Director queue UI tests |
| NFR-14 | EP-CRM-06 | US-CRM-027 | U-CRM-06 | Responsive/keyboard/accessibility Playwright checks |
| NFR-15 | EP-CRM-07 | US-CRM-031 | U-CRM-07 | Log review no PII beyond name/contact; secret scan |
| NFR-16 | EP-CRM-06 | US-CRM-028 | U-CRM-06 | Bangla/English resources + UI/PDF/Playwright locale tests |

## 8. Settings -> Epic / Story / Unit (9 + optional guard)

| Setting | Epic | Story | Unit | Setting-specific QA focus |
|---|---|---|---|---|
| High-value approval threshold | EP-CRM-01 | US-CRM-003 | U-CRM-01 | Threshold strict >100000 vs exactly 100000; settings audit/history; optional Crm:Approval:AllowSelfApprovalForSoleDirector default false separate guard |
| Quotation validity | EP-CRM-01 | US-CRM-003 | U-CRM-01 | 15x24h boundary and expiry tests; settings audit/no historical rewrite |
| Default currency | EP-CRM-01 | US-CRM-003 | U-CRM-01 | BDT-only storage and lakh display formatting tests |
| Deal stages | EP-CRM-01 | US-CRM-003 | U-CRM-01 | Open/Won/Lost transitions; manual Won refused |
| Cancel reasons | EP-CRM-01 | US-CRM-003 | U-CRM-01 | AcceptedOtherVersion/DiscardedDraft/DealLost persisted and reported |
| Expiring-soon window | EP-CRM-01 | US-CRM-003 | U-CRM-01 | 3-day window includes 2-day/ excludes 4-day quotes + notice dedupe |
| Idempotency key lifetime | EP-CRM-04 | US-CRM-022 | U-CRM-04 | 30-day scoped idempotency replay/conflict/expiry tests |
| Default business time zone | EP-CRM-01 | US-CRM-003 | U-CRM-01 | Asia/Dhaka month boundary and report conversion tests |
| PDF terms text | EP-CRM-01 | US-CRM-003 | U-CRM-01 | PDF renders configured terms when supplied; empty default |

## 9. Business Scenarios C.5 -> Epic / Stories / Units / Tests

| Scenario | Epic | Stories | Units | Tests |
|---|---|---|---|---|
| 1 Create deal and quotation | EP-CRM-02 | US-CRM-006/010/011/012 | U-CRM-02 | AT-DEAL-01, AT-QUO-01..09 |
| 2 Price changes after creation | EP-CRM-02 | US-CRM-012 | U-CRM-02 | AT-QUO-08/09/10, AT-PDF-02 |
| 3 Customer revision/version | EP-CRM-02/EP-CRM-03 | US-CRM-013/014 | U-CRM-02/U-CRM-03 | AT-LIFE-01..03 |
| 4 High-value approval | EP-CRM-03 | US-CRM-016/017 | U-CRM-03 | AT-APP-01..12 |
| 5 Expiry | EP-CRM-03 | US-CRM-018 | U-CRM-03 | AT-EXP-01..08 |
| 6 Acceptance atomic win/cancel | EP-CRM-04 | US-CRM-020/021 | U-CRM-04 | AT-ACC-01..12 |
| 7 Unauthorized salesperson access | EP-CRM-01/EP-CRM-02 | US-CRM-004/006/009 | U-CRM-01/U-CRM-02 | AT-SEC-01..07, AT-DEAL-03 |
| 8 Lost deal | EP-CRM-02/EP-CRM-04 | US-CRM-008/021 | U-CRM-02/U-CRM-04 | AT-DEAL-07/08, AT-LOST-01..04 |
| 9 Director monthly view | EP-CRM-05 | US-CRM-023 | U-CRM-05 | AT-DASH-01..06, E-16, live AcmeScenario report |

## 10. AMD-01..05 Applicability -> Epic / Stories / Units

| AMD | Applicability | Epic | Stories/Units | Evidence |
|---|---|---|---|---|
| AMD-01 | BD/BDT/Asia/Dhaka platform defaults; CRM has no labour-law rule pack scope | EP-CRM-01/EP-CRM-06 | US-CRM-003/028 (U-CRM-01/06) + platform rules | decision/tests |
| AMD-02 | Bangla/English + BDT lakh/Asia-Dhaka UI/PDF/notifications | EP-CRM-05/EP-CRM-06 | US-CRM-025/028 (U-CRM-05/06) | localization/Playwright/PDF tests |
| AMD-03 | queued-only email/60s configurable dispatcher/no direct SMTP | EP-CRM-05 | US-CRM-025 (U-CRM-05) | email queue/architecture tests |
| AMD-04 | tenant-safe cache safe metadata only/no deals/secrets | EP-CRM-01 | US-CRM-003/004 (U-CRM-01) | cache/invalidation/architecture tests |
| AMD-05 | agy evidence/issue log/gate closure | EP-CRM-07/all | US-CRM-031 + all units | reviews/agy evidence |

## 11. Story / AT / Edge Bidirectional Consistency

- Every AT (88) appears in its owning story row in §2 and maps identically in §3 and `qa-checkpoints.md`; AT-SEC-06 is owned by US-CRM-009/EP-CRM-02.
- Every Edge (25) appears in §2 and §4; E-02 has primary owner US-CRM-009 and dashboard indicator in US-CRM-023.
- All 99 FRs (73 mandatory + 26 recommended), 22 BRs + 22 BR-CRM, 16 NFRs, 9 settings, 9 scenarios and AMD-01..05 appear in §5-§10 with Epic/Story/Unit/QA evidence.
- Unit ownership aligns with approved requirements trace matrix: U-CRM-01 foundation/reference/settings, U-CRM-02 deals/Draft quotes/FR-LIFE-001..005/AT-QUO-13, U-CRM-03 lifecycle/approval/expiry/FR-LIFE-006..012, U-CRM-04 acceptance/Lost/idempotency/concurrency/AT-LOST-01..04, U-CRM-05 dashboard/PDF/notifications, U-CRM-06 Angular, U-CRM-07 bulk/demo/ops.

BMAD agent: Sofia

