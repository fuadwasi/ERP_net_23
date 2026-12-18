# CRM agy verification - stories final re-verify

## Command
agy -p "<verification prompt below>" --print-timeout 15m --output-format text

## Prompt
You are an independent document verifier for ERP_net_23 CRM module (crm.quotations). Do not modify any files.
Final re-verification of CRM Stories/QA batch after fixing AGY-CRM-026..030:
- aidlc-docs/modules/crm/inception/requirements/personas.md
- aidlc-docs/modules/crm/inception/requirements/epics.md
- aidlc-docs/modules/crm/inception/requirements/user-stories.md
- aidlc-docs/modules/crm/inception/requirements/qa-checkpoints.md
- aidlc-docs/modules/crm/inception/requirements/user-stories-assessment.md
- aidlc-docs/modules/crm/inception/plans/story-generation-plan.md
- aidlc-docs/modules/crm/inception/plans/trace-matrix.md
Verify specifically: FR-DEAL-011 expected-vs-accepted variance criterion/named test in US-CRM-006 and QA checkpoint; E-02 inactive-owner Director dashboard criterion/named test in US-CRM-023 + US-009 and QA checkpoint; stale non-canonical AtLife02/Edge04 identifiers removed from us-010/us-012; plans trace matrix has Epic columns in all sections, setting-specific QA focus (sole-director guard only on approval threshold), Scenario 7 US-CRM-004/006/009 U-CRM-01/02 and Scenario 9 includes E-16; epics includes AT-SEC-06 in EP-02 and E-15/E-24 in EP-01; US-027 heading complete; all prior AGY-CRM-017..025 resolved; all 99 FR/22 BR/22 BR-CRM/16 NFR/9 settings/9 scenarios/AMD-01..05/88 AT/25 E mapped; >=3 strict Given/when/then per story; no encoding corruption/placeholders; BMAD agent lines.
Return findings table (AGY-CRM-xxx, severity, file/section, issue, evidence, fix), then PASS/FAIL verdict and checks not possible.

## Output
### Verification Summary

All 7 CRM Stories/QA batch documents were verified read-only against the requested checks, CRM spec Revision 0.2, approved requirements trace matrix, and prior findings `AGY-CRM-017..030`:

- **Verified resolved (`AGY-CRM-017..021`, `AGY-CRM-023..029`, and partial `AGY-CRM-022`/`AGY-CRM-030`):**
  - `FR-DEAL-011` expected-vs-accepted variance criterion and named test (`CrmDeal_WhenWonExpectedVaries_ExpectVarianceShown`) added in [user-stories.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L81) (`US-CRM-006`) and [qa-checkpoints.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/qa-checkpoints.md#L24).
  - `E-02` inactive-owner Director dashboard indicator criterion and named test (`CrmDashboard_WhenOwnerInactive_ExpectOpenDealFlaggedForReassignment`) present in [user-stories.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L335) (`US-CRM-023`), alongside primary `E-02` ownership in [US-CRM-009](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L119) and [qa-checkpoints.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/qa-checkpoints.md#L24).
  - Stale non-canonical `AtLife02_*` / `Edge04_*` identifiers removed from `US-CRM-010` ([L131](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L131): `CrmQuote_WhenNextVersionRequested_ExpectSequentialNumberNeverReused`) and `US-CRM-012` ([L167](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L167): `CrmQuoteDraft_WhenProductRemoved_ExpectSnapshotKeptWarningAndSendAllowed`). Canonical `Edge04_*` and `AtLife02_*` appear only in owning stories `US-CRM-011` and `US-CRM-013`.
  - [plans/trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L23-L392) includes `Epic` (`EP-CRM-01..07`) columns in all sections ┬º2ΓÇô┬º10; ┬º8 has setting-specific QA focus with `Crm:Approval:AllowSelfApprovalForSoleDirector` only on `High-value approval threshold` ([L360](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L360)); ┬º9 Scenario 7 maps `EP-CRM-01/EP-CRM-02 | US-CRM-004/006/009 | U-CRM-01/U-CRM-02` ([L380](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L380)) and Scenario 9 includes `E-16` ([L382](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L382)).
  - [epics.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/epics.md#L14-L15) includes `AT-SEC-06` in `EP-CRM-02` ([L15](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/epics.md#L15)) and `E-15`/`E-24` in `EP-CRM-01` ([L14](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/epics.md#L14), [L52](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/epics.md#L52)).
  - `US-CRM-027` heading is complete ([user-stories.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L374)).
  - Full coverage & structure verified: 31 stories (`>=3` strict `**Given** ... **when** ... **then** ...` criteria each with backticked test names), all 99 FRs, 22 BRs + 22 BR-CRMs, 16 NFRs, 9 settings (+1 guard), 9 scenarios, `AMD-01..05`, 88 canonical ATs, and 25 canonical Edge cases mapped with bidirectional consistency across ┬º2ΓÇô┬º4, zero `<...>` placeholders, zero blank lines after GFM table separators, and `BMAD agent:` lines present on all 7 files (`Sally` in [personas.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/personas.md#L59); `Sofia` in [epics.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/epics.md#L68), [user-stories.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L450), [qa-checkpoints.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/qa-checkpoints.md#L162), [user-stories-assessment.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories-assessment.md#L17), [story-generation-plan.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/story-generation-plan.md#L26), and [plans/trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L401)).

---

### Findings Table

| AGY-CRM ID | Severity | File / Section | Issue | Evidence | Fix |
|---|---|---|---|---|---|
| AGY-CRM-031 | Minor | [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L396-L398) (┬º11) | Residual of `AGY-CRM-022`: encoding corruption (`?` replacing `┬º`) in ┬º11 cross-references. | Lines 396ΓÇô398 contain `?2`, `?3`, `?4`, and `?5-?10` (`...in ?2 and maps identically in ?3...`, `...appears in ?2 and ?4...`, `...appear in ?5-?10...`). | Replace `?2`, `?3`, `?4`, `?5-?10` with UTF-8 `┬º2`, `┬º3`, `┬º4`, `┬º5-┬º10` (or `Section 2`, etc.). |
| AGY-CRM-032 | Minor | [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L286-L354) (┬º6ΓÇô┬º7) | Partial residual of `AGY-CRM-030`: ┬º6 and ┬º7 still use identical generic boilerplate verification text across all 60 rows, despite `issue-log.md` stating generic strings were replaced. | ┬º6 ([L290-L333](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L290-L333)) repeats `BR-specific unit/API test + QA/AT checkpoint` (all 22 `BR-*`) and `BRD requirement verification in qa-checkpoints.md / requirements trace` (all 22 `BR-CRM-*`); ┬º7 ([L339-L354](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L339-L354)) repeats `Dedicated NFR/QA checkpoint and automated verification` (all 16 `NFR-*`). | Populate ┬º6ΓÇô┬º7 verification cells with specific AT/Edge/QA references matching [requirements/trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/trace-matrix.md#L125-L195), or obtain explicit PO acceptance for the `AGY-CRM-030` Minor item. |

---

### Verdict

**FAIL** ΓÇö Zero Blocking and zero Major findings remain, and all prior `AGY-CRM-017..021`, `AGY-CRM-023..029` fixes are confirmed. However, two valid Minor residuals (`AGY-CRM-031` and `AGY-CRM-032`) remain in [plans/trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md). Per `AGENTS.md` gate policy, fix both Minor findings with Sofia and re-verify (or record explicit PO acceptance with rationale for `AGY-CRM-032` after fixing the `┬º` encoding corruption in `AGY-CRM-031`) and close [issue-log.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/reviews/agy/issue-log.md) before approving the CRM Story gate.

---

### Checks Not Possible

- **Executable build, test, lint, coverage, clean-clone, and deployment checks:** Pure unit, architecture, real SQL Server integration/RLS, Angular tests/lint/build, Playwright bilingual E2E, coverage floors, clean-clone `make install && make test && make lint`, and test-server deployment/black-box checks cannot run because CRM application code, EF Core migrations, and test suites do not exist yet (prohibited before Design and Units gates).
- **Stories `bmad-review` cross-check:** No `bmad-review` artifact for the CRM Stories/QA batch exists yet under `aidlc-docs/modules/crm/reviews/` (only [bmad-review-requirements.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/reviews/bmad-review-requirements.md) exists).

