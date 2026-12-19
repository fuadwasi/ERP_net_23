# CRM agy verification - stories re-verify

## Command
agy -p "<verification prompt below>" --print-timeout 15m --output-format text

## Prompt
You are an independent document verifier for ERP_net_23 CRM module (crm.quotations). Do not modify any files.
Re-verify the CRM Stories/QA batch after fixes to AGY-CRM-017..025:
- aidlc-docs/modules/crm/inception/requirements/personas.md
- aidlc-docs/modules/crm/inception/requirements/epics.md
- aidlc-docs/modules/crm/inception/requirements/user-stories.md
- aidlc-docs/modules/crm/inception/requirements/qa-checkpoints.md
- aidlc-docs/modules/crm/inception/requirements/user-stories-assessment.md
- aidlc-docs/modules/crm/inception/plans/story-generation-plan.md
- aidlc-docs/modules/crm/inception/plans/trace-matrix.md
against CRM spec Revision 0.2, approved requirements (brd/prd/srs/decisions/trace-matrix), execution plan/pipeline, AGENTS/rules and AMD-01..05.
Verify: full traceability of all 99 FRs, 22 BRs + 22 BR-CRM, 16 NFRs, 9 settings, 9 C.5 scenarios, AMD-01..05 and all 88 AT/25 E mapped to epics/stories/units/QA in plans/trace-matrix.md; every AT and E explicitly cited in its owning story criteria with canonical names; SEC-01/02/04/05/07, ACC-11, LOST-02, E-02, FR-DEAL-011 variance covered; bidirectional Story/AT/Edge consistency; unit ownership consistent across epics/story plan/user-stories/QA/trace (US-005 U-CRM-07, US-014 U-CRM-03, AT-QUO-13 U-CRM-02, AT-LOST-01..04 U-CRM-04); epics include NFR-01..16, BR-01..22, BR-CRM-01..22, AT/E ranges; no encoding corruption/blank lines after table separators; all stories have >=3 strict Given/when/then criteria; policy/error/AMD-03 details (cancel reasons, 60s configurable dispatcher/ICommunicationService/retry/dead-letter, PRICE_LIST_ITEM_UNAVAILABLE, seat capacity precheck); typo fixed.
Return findings table (AGY-CRM-xxx, severity, file/section, issue, evidence, fix), then PASS/FAIL verdict and checks not possible.

## Output
### Re-Verification Summary (`AGY-CRM-017..025` & Stories/QA Batch)

Verified all 7 target documents (without modifying any files) against CRM spec Revision 0.2, approved requirements (`brd.md`, `prd.md`, `srs.md`, `decisions.md`, `requirements/trace-matrix.md`), execution plan/pipeline, `AGENTS.md`, `.agents/rules/`, and `AMD-01..05`.

**Status of `AGY-CRM-017..025`:**
- **Resolved:** `AGY-CRM-019` (bidirectional ┬º2 vs ┬º3/┬º4 consistency in `plans/trace-matrix.md`), `AGY-CRM-020` (unit ownership: `US-CRM-005`ΓåÆ`U-CRM-07`, `US-CRM-014`ΓåÆ`U-CRM-03`, `AT-QUO-13`ΓåÆ`U-CRM-02`, `AT-LOST-01..04`ΓåÆ`U-CRM-04`, `FR-LIFE-006..012`ΓåÆ`U-CRM-03`), `AGY-CRM-021` (`epics.md` covers `NFR-01..16`, `BR-01..22`, `BR-CRM-01..22`, `AT-*`, `E-01..25`), `AGY-CRM-022` (no `?` encoding corruption or blank lines after GFM table separators), `AGY-CRM-023` (cancel reasons, `ICommunicationService`, `Communication:EmailQueue:DispatchIntervalSeconds=60`, retry/dead-letter, `PRICE_LIST_ITEM_UNAVAILABLE`, and `GET /api/app/tenants/current/usage` seat-capacity precheck), `AGY-CRM-024` (all 31 stories have `>=3` strict `**Given** ... **when** ... **then** ...` criteria), and `AGY-CRM-025` (`stores`ΓåÆ`stories` fixed in `story-generation-plan.md`).
- **Confirmed present with canonical names:** `AT-SEC-01`, `AT-SEC-02`, `AT-SEC-04`, `AT-SEC-05`, `AT-SEC-07` (`US-CRM-004`), `AT-ACC-11` (`US-CRM-020`), `AT-LOST-02` (`US-CRM-021`), and all 88 `AT-*` / 25 `E-*` in their owning story criteria, `qa-checkpoints.md`, and `plans/trace-matrix.md` ┬º2ΓÇô┬º4. Zero `<...>` placeholders or missing `BMAD agent:` lines.
- **Partially unresolved / new findings (`AGY-CRM-026`ΓÇô`AGY-CRM-030`):**

---

### Findings Table (`AGY-CRM-026`ΓÇô`AGY-CRM-030`)

| ID | Severity | File / Section | Issue | Evidence | Recommended Fix |
|---|---|---|---|---|---|
| AGY-CRM-026 | Major | [user-stories.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L69-L82), [#L322-L335](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L322-L335); [qa-checkpoints.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/qa-checkpoints.md#L13-L28) | Residual of `AGY-CRM-018`: `FR-DEAL-011` (expected-vs-accepted variance) and `E-02`'s Director-dashboard inactive-owner listing still have no acceptance criteria, named tests, or QA checkpoints. | `US-CRM-006` (`L69`, `L71`) states `see expected-vs-accepted variance for Won deals` and `US-CRM-023` (`L322`, `L324`) states `including inactive-owner flag`, but `US-CRM-006` (`L74-80`) only lists `AT-DEAL-01..06` and `E-01` (zero criteria/tests for variance/`FR-DEAL-011`), and `US-CRM-023` (`L327-333`) only lists `AT-DASH-01..06` and `E-16` (zero criteria/tests for listing inactive-owner open deals as needing reassignment). `qa-checkpoints.md` has zero mentions of `FR-DEAL-011`, `variance`, `inactive-owner`, or `needing reassignment`. | Add a `Given/when/then` criterion + named test in `US-CRM-006` for `FR-DEAL-011` expected-vs-accepted variance on Won deals; add a `Given/when/then` criterion + named test in `US-CRM-023` for the Director dashboard listing open deals with an inactive owner as needing reassignment (`E-02`); add corresponding checkpoints to `qa-checkpoints.md` ┬º2. |
| AGY-CRM-027 | Major | [user-stories.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L130), [#L166](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L166) | Residual of `AGY-CRM-018`: stale non-canonical `AtLife02_*` and `Edge04_*` test identifiers appear in non-owning stories (`US-CRM-010`, `US-CRM-012`) without `AT-LIFE-02`/`E-04` mappings. | `US-CRM-010` (`L130`) cites `` `AtLife02_WhenCreateAnotherVersion_ExpectVersion3NeverReused` `` while `Mapped ATs:` (`L133`) is `AT-QUO-01` only and `AT-LIFE-02` is owned by `US-CRM-013` (`L179`) as `` `AtLife02_WhenCreateAnotherVersion_ExpectVersion3NumbersNeverReused` ``. `US-CRM-012` (`L166`) cites `` `Edge04_WhenProductRemoved_ExpectSnapshotKeptWarningAndSendAllowed` `` while `Mapped Edges:` (`L169`) is `none` and `E-04` is owned by `US-CRM-011` (`L150`) as `` `Edge04_ProductRemovedFromThePriceListAfterADraftLineWasAdded_ExpectLineStaysWithItsSnapshotQuotationCanStillBeSentUserIsWarnedFRQUO015` ``. | Remove the stale non-canonical `AtLife02_*` and `Edge04_*` bullets/names from `US-CRM-010` `L130` and `US-CRM-012` `L166` (or rename them to distinct story-scoped `CrmQuote*` custom tests if intended as supplemental checks). |
| AGY-CRM-028 | Major | [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L23-L393) | Residual of `AGY-CRM-017`: `plans/trace-matrix.md` omits `Epic` (`EP-CRM-01..07`) mappings across ┬º2ΓÇô┬º10, copy-pastes the sole-director guard note across all 9 settings in ┬º8, and mismatches unit/story in ┬º9 Scenario 7. | (1) ┬º1 (`L12`) counts `Epics | 7`, yet zero `EP-CRM-*` IDs or `Epic` columns appear anywhere in ┬º2ΓÇô┬º10. (2) ┬º8 (`L360-368`) repeats `default/audit/history test; optional Crm:Approval:AllowSelfApprovalForSoleDirector default false separate guard` identically on every setting, including `Default currency`, `Deal stages`, `Cancel reasons`, `Idempotency key lifetime`, `Default business time zone`, and `PDF terms text`. (3) ┬º9 Scenario 7 (`L380`) maps `US-CRM-004/009` and `AT-SEC-01..07, AT-DEAL-03` only to `U-CRM-01`, omitting `U-CRM-02` and `US-CRM-006` (`US-CRM-009` and `AT-DEAL-03`/`US-CRM-006` belong to `U-CRM-02`). | Add an `Epic` (`EP-CRM-01..07`) column to ┬º2ΓÇô┬º10 of `plans/trace-matrix.md`; give each of the 9 settings in ┬º8 an accurate setting-specific QA focus (keeping `AllowSelfApprovalForSoleDirector` only on the approval-threshold/note row); update ┬º9 Scenario 7 to `US-CRM-004/006/009` and `U-CRM-01/U-CRM-02` (and include `E-16` in Scenario 9). |
| AGY-CRM-029 | Minor | [user-stories.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/user-stories.md#L372) | Truncated heading in `US-CRM-027`. | `L372` reads `### US-CRM-027 - complete Deal, quotation, approval, dashboard and reference/admin screens with inline errors and blocked-actio`. | Complete the heading to `... and blocked-action explanations`. |
| AGY-CRM-030 | Minor | [epics.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/epics.md#L14-L16), [#L51-L52](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/epics.md#L51-L52); [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/plans/trace-matrix.md#L184-L354) | Minor AT/Edge epic-attribution inconsistencies in `epics.md` and generic verification text in `plans/trace-matrix.md` ┬º5ΓÇô┬º7. | In `epics.md`, `EP-CRM-02` (`L15`) omits `AT-SEC-06` (`US-CRM-009` in `EP-CRM-02`), while `L52` omits `E-15` (contradicting `L14`) and `E-24` (`US-CRM-003`) from `EP-CRM-01`. In `plans/trace-matrix.md` ┬º5ΓÇô┬º7 (`L186-354`), verification cells use generic strings (`+ mapped AT/QA checkpoint`, `named BR/AT test + QA checkpoint`, `named QA checkpoint/automated test`). | Add `AT-SEC-06` to `EP-CRM-02` (`L15`) and `E-15`/`E-24` to `EP-CRM-01` in `epics.md` `L52`; optionally replace generic verification placeholders in `plans/trace-matrix.md` ┬º5ΓÇô┬º7 with concrete AT/QA checkpoint references. |

---

### Verdict

**FAIL** ΓÇö Do not approve the CRM Story gate yet. Resolve the 3 Major findings (`AGY-CRM-026`, `AGY-CRM-027`, `AGY-CRM-028`) and fix or PO-accept the 2 Minor findings (`AGY-CRM-029`, `AGY-CRM-030`) with Sofia, update `aidlc-docs/modules/crm/reviews/agy/issue-log.md`, and re-verify before Story gate approval.

---

### Checks Not Possible

- **Executable build/test/lint/clean-clone/deployment checks:** Pure unit, architecture, real SQL Server API/integration, Angular tests/lint/build, Playwright bilingual E2E, coverage floors, clean-clone `make install && make test && make lint`, and test-server deployment/black-box checks cannot run because CRM application code, migrations, and tests do not exist yet (prohibited before Design and Units gates).
- **Stories `bmad-review` cross-check:** No `bmad-review` artifact for the Stories/QA batch exists yet under [reviews](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/reviews).

