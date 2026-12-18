# CRM agy verification - requirements re-verify

## Command
agy -p "<verification prompt below>" --print-timeout 15m --output-format text

## Prompt
You are an independent document verifier for ERP_net_23 CRM module (crm.quotations). Do not modify any files.
Re-verify the CRM Requirements batch after fixes to prior findings AGY-CRM-001..008:
- aidlc-docs/modules/crm/inception/requirements/brd.md
- aidlc-docs/modules/crm/inception/requirements/prd.md
- aidlc-docs/modules/crm/inception/requirements/srs.md
- aidlc-docs/modules/crm/inception/requirements/requirement-verification-questions.md
- aidlc-docs/modules/crm/inception/requirements/decisions.md
- aidlc-docs/modules/crm/inception/requirements/trace-matrix.md
against:
- docs/CRM_Quotations_Deal_Management_Complete.md (Revision 0.2 governs)
- docs/CRM_Quotations_Deal_Management_Execution_Plan.md
- docs/CRM_Quotations_Deal_Management_Full_Execution_Pipeline.md
- AGENTS.md and .agents/rules/*.md
- docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (AMD-01..05)
- aidlc-docs/inception/application-design/
Verify specifically: (1) SRS section 8 includes populated deal stage/lifecycle/approval/acceptance/lost flows with Mermaid and text fallback and correct subsection numbering; (2) LostReasonCode enum matches revision 0.2 and AcceptanceChannel enum exists in SRS; (3) idempotency unique key semantics (TenantId, Key, OperationScope, ActorUserId) prevents reuse conflicts across quotations/requests per AT-ACC-07; (4) AMD-01..05 applicability/traceability appears in BRD/SRS/trace matrix with 9-settings trace table and all BR-CRM-01..22; (5) trace matrix unit mapping consistent and edge cases mapped to unit/tests; (6) no encoding corruption/typos; (7) demo-data ResetEnabled/default false/backup/seat capacity/D-CRM-19 guards in SRS; (8) status/authorship/approver metadata consistent and no contradictions on D-CRM-02/Q2 or optional self-approval setting. Also recheck completeness/traceability/placeholders/BMAD agent lines/all counts and security/CRM/platform constraints.
Return findings table (AGY-CRM-xxx, severity Blocking/Major/Minor, file/section, issue, evidence, recommended fix), then PASS/FAIL verdict and any checks not possible.

## Output
## Re-Verification Summary ΓÇö CRM Requirements Batch (`crm.quotations`)

**Checked documents (no files modified):**
- [brd.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/brd.md)
- [prd.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/prd.md)
- [srs.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/srs.md)
- [requirement-verification-questions.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/requirement-verification-questions.md)
- [decisions.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/decisions.md)
- [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/trace-matrix.md)

### Status of Targeted Checks (1)ΓÇô(8) & Baseline Counts
- **(1) SRS ┬º8 flows & numbering:** **Partially resolved** ΓÇö [srs.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/srs.md#L288-L421) now populates `┬º8.3`ΓÇô`┬º8.7` (Deal stage, Quotation lifecycle `stateDiagram-v2`, Approval/Acceptance/Lost `flowchart TD`) and fixes subsection numbering in `┬º3` (`3.1..3.12`), `┬º8` (`8.1..8.7`), and `┬º10` (`10.1..10.11`). Minor gap remains on explicit per-diagram `Text fallback:` labels and stale Rev 0.2 section numbers inside `srs.md` (`AGY-CRM-011`, `AGY-CRM-012`).
- **(2) `LostReasonCode` & `AcceptanceChannel` enums:** **Resolved** ΓÇö [srs.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/srs.md#L267) and [decisions.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/decisions.md#L43) match Revision 0.2 ┬º6.5 (`PriceTooHigh, CustomerChoseCompetitor, ProjectPostponed, NoResponse, Other`) and define `AcceptanceChannel` (`SignedCopy, Email, PhoneNote, Other`).
- **(3) Idempotency uniqueness semantics:** **Resolved** ΓÇö [srs.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/srs.md#L272) and [decisions.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/decisions.md#L26) define unique `(TenantId, Key, OperationScope, ActorUserId)` excluding `{quotationId}` from `OperationScope`, with `RequestHash` covering `method + path/resourceId + body` and 30-day expiry, enforcing `409 IDEMPOTENCY_KEY_REUSED` per `AT-ACC-07`.
- **(4) `AMD-01..05`, 9 settings, and `BR-CRM-01..22`:** **Partially resolved** ΓÇö `AMD-01..05` applicability appears in [brd.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/brd.md#L97-L105), [srs.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/srs.md#L647-L656), and [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/trace-matrix.md#L205-L213); all 9 settings (`┬º7`) and `BR-CRM-01..22` (`┬º4`) are present in `trace-matrix.md`. However, `trace-matrix.md` ┬º4 has columns 3 and 4 inverted across all 22 rows (`AGY-CRM-009`) and `AMD-04` cites `BR-CRM-16` (`AGY-CRM-013`).
- **(5) Trace matrix unit mapping & edge cases:** **Partially resolved** ΓÇö `FR-LIFE-001..005` (`U-CRM-02`), `FR-LIFE-006..012` (`U-CRM-03`), and `FR-FIND-001..006` (`U-CRM-02`) are now consistent in `trace-matrix.md` ┬º2/┬º8/┬º11, `prd.md` ┬º4, and `Execution_Plan.md` ┬º7. However, `trace-matrix.md` ┬º9 still uses `EdgeXX_WhenCondition_ExpectBehaviour` template stubs across all 25 edge cases, ┬º8 has misleading/truncated test names (`AGY-CRM-010`), and 7 Markdown tables in `trace-matrix.md` have broken header-body spacing (`AGY-CRM-009`).
- **(6) Encoding & typos:** **Partially resolved** ΓÇö `?` corruption for `├ù` in `srs.md` / `trace-matrix.md` and `why won` in `brd.md#L73` are fixed, but `brd.md#L86` still omits `BR-CRM-17` and cites `SRS section 5` instead of `SRS section 4` (`AGY-CRM-011`).
- **(7) Demo-data & `D-CRM-19` guards:** **Resolved** ΓÇö [srs.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/srs.md#L284) and [srs.md#L639-L645](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/srs.md#L639-L645) document `Crm__DemoData__Enabled` (default `false`), `Crm__DemoData__ResetEnabled` (default `false`), pre-reset verified backup, `GET /api/app/tenants/current/usage` capacity pre-check, and `D-CRM-19` test-server/backup/health/rollback constraints.
- **(8) Governance, authorship & decision consistency:** **Resolved** ΓÇö Statuses across all 6 docs reflect pending PO gate review; `requirement-verification-questions.md` has date, standing-directive responder metadata, all 20 `[Answer]: A` filled, and `BMAD agent: John`; `decisions.md` aligns `D-CRM-02` with `Q2=A` and distinguishes the 9 required settings from optional `Crm:Approval:AllowSelfApprovalForSoleDirector` (default `false`).
- **Counts, placeholders & code check:** Exact parity across Revision 0.2, `srs.md`, and `trace-matrix.md` for **99 FRs** (**73 MANDATORY + 26 RECOMMENDED**), **22 BRs**, **22 BR-CRMs**, **16 NFRs**, **88 ATs**, **25 Es**, **9 settings**, **9 C.5 scenarios**, and **19 error codes**. Zero `<...>` angle-bracket placeholders; `BMAD agent:` closing lines present on all 6 docs; zero CRM implementation files in `src/`, `web/`, or `tests/`.

---

## Findings Table (Remaining & Newly Identified Issues)

| Finding ID | Severity | File / Section | Issue | Evidence | Recommended Fix |
|---|---|---|---|---|---|
| **AGY-CRM-009** | **Major** | [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/trace-matrix.md#L157-L181) (┬º4; also ┬º2, ┬º3, ┬º5, ┬º7, ┬º8, ┬º9) | (1) In ┬º4 (`BR-CRM-01..22`), columns 3 (`Implementation unit`) and 4 (`Verification/test evidence`) are swapped across all 22 rows. (2) Seven Markdown tables (┬º2, ┬º3, ┬º4, ┬º5, ┬º7, ┬º8, ┬º9) have a blank line between the `\|---\|` separator row and the first data row, breaking CommonMark/GFM table rendering. | `trace-matrix.md#L157` header vs. `#L160-L181` (test evidence in col 3, `U-CRM-*` in col 4); blank lines at `#L26`, `#L131`, `#L159`, `#L187`, `#L220`, `#L238`, `#L332`. | Swap columns 3 and 4 across `BR-CRM-01..22` in ┬º4 so units are under `Implementation unit` and tests under `Verification/test evidence`, and remove the blank line after `\|---\|` in all 7 tables. |
| **AGY-CRM-010** | **Major** | [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/trace-matrix.md#L333-L357) (┬º9 `E-01..E-25` & ┬º8 `#L253-L254`, `#L264`, `#L292`, `#L317`) | (1) All 25 rows in ┬º9 still contain the unreplaced template stub `EdgeXX_WhenCondition_ExpectBehaviour` instead of concrete `Method_WhenCondition_ExpectOutcome` names. (2) In ┬º8, generated test names drop `-`/`.` (`AtQuo04_WhenLineQuantity2_...` for `-2`; `AtQuo05_WhenLineQuantity15_...` for `1.5`), making invalid inputs look like valid integers, and truncate `AtLife01`, `AtAcc01`, `AtAud03` mid-phrase. | `trace-matrix.md#L333-L357` (`Edge01_WhenCondition_ExpectBehaviour`..`Edge25_WhenCondition_ExpectBehaviour`); `#L253-L254`, `#L264`, `#L292`, `#L317`. | Replace `Edge01..25_WhenCondition_ExpectBehaviour` with concrete `Method_WhenCondition_ExpectOutcome` test names (or explicit cross-referenced AT/edge test names), fix `QuantityNegative2` / `QuantityDecimal1Point5` in `AT-QUO-04/05`, and complete truncated names in ┬º8. |
| **AGY-CRM-011** | **Minor** | [brd.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/brd.md#L86) (┬º6) & [srs.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/srs.md#L85) (`#L171`, `#L228`, `#L242`, `#L253`) | `brd.md#L86` was not updated per prior `AGY-CRM-006`: it still reads `BR-CRM-02..BR-CRM-14` (omitting `BR-CRM-17` for `BR-22`) and cites `SRS section 5` (NFRs) instead of `SRS section 4` (Business Rules). Similarly, `srs.md` retains verbatim Rev 0.2 internal section numbers that point to wrong sections in `srs.md`. | `brd.md#L86`; `srs.md#L85` (`section 8.5` should be `3.5`), `#L171`/`#L228` (`section 15` should be `11`), `#L242` (`section 10` should be `7`), `#L253` (`section 10.5` should be `7`). | Update `brd.md#L86` to `SRS section 4` and `BR-CRM-02..BR-CRM-14 and BR-CRM-17`, and update the 5 internal section references in `srs.md` to match `srs.md`'s section numbering. |
| **AGY-CRM-012** | **Minor** | [srs.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/srs.md#L333-L421) (┬º8.4ΓÇô┬º8.7) | `┬º8.4`ΓÇô`┬º8.7` include Mermaid state/flow diagrams and `┬º8.2` + `#L421` (`Canonical transition/guard rules`) summarize them in prose, but the four Mermaid diagrams lack explicit `**Text fallback:**` blocks directly beneath each diagram (unlike `architecture.md`). | `srs.md#L335-L416` vs. [architecture.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/inception/application-design/architecture.md#L46). | Add concise `**Text fallback:**` sentences immediately below each Mermaid diagram in `srs.md` `┬º8.4`ΓÇô`┬º8.7`. |
| **AGY-CRM-013** | **Minor** | [brd.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/brd.md#L104) (┬º7.1) & [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/trace-matrix.md#L176) (`#L212`, `#L382`) | (1) `brd.md#L104` and `trace-matrix.md#L176, #L212` link `AMD-04` (caching) to `BR-CRM-16` (search/paging/history, which does not cover caching) instead of `BR-CRM-01`/`BR-CRM-20`. (2) `trace-matrix.md#L382` (┬º11 `U-CRM-05`) lists `FR-EXP-007/008`, whereas ┬º2 (`#L81-L82`), ┬º8 (`#L290-L291`), and `Execution_Plan.md` ┬º7 (`#L284`) assign `FR-EXP-007/008` and `AT-EXP-07/08` to `U-CRM-03`. | `brd.md#L76`, `#L104`; `trace-matrix.md#L81-L82`, `#L176`, `#L212`, `#L290-L291`, `#L380-L382`. | Link `AMD-04` to `BR-CRM-01`/`BR-CRM-20` (and `BR-CRM-17` settings cache), and remove `FR-EXP-007/008` from `U-CRM-05` in `trace-matrix.md#L382` (or explicitly note shared UI/notification split). |

*(Prior findings `AGY-CRM-001`, `AGY-CRM-002`, `AGY-CRM-003`, `AGY-CRM-004`, `AGY-CRM-007`, and `AGY-CRM-008` are verified **Resolved**; `AGY-CRM-005` and `AGY-CRM-006` are partially resolved with remaining items captured in `AGY-CRM-009`ΓÇô`AGY-CRM-011` above.)*

---

## Verdict

**FAIL** ΓÇö Blocked by **2 Major** findings (`AGY-CRM-009`, `AGY-CRM-010`) in [trace-matrix.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/inception/requirements/trace-matrix.md) (plus 3 Minor findings `AGY-CRM-011`ΓÇô`AGY-CRM-013`). Per `AMD-05` and the pipeline gate rule, fix `AGY-CRM-009` and `AGY-CRM-010` via the owning BMAD specialists (`Sofia`/`John`/`Mary`), fix or PO-accept `AGY-CRM-011`ΓÇô`AGY-CRM-013`, record `AGY-CRM-001..013` in [issue-log.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/aidlc-docs/modules/crm/reviews/agy/issue-log.md), and re-verify before approving the Requirements gate.

---

## Checks Not Possible
- **Build, test, lint, coverage, and runtime SQL Server/RLS/API/UI execution:** Not applicable before Construction; confirmed via `git grep` that no CRM source, migration, or test files exist in `src/`, `web/`, or `tests/`.
- **Live test-server deployment, black-box report, and clean-clone verification:** Deferred to Build & Test / Test-Server Deployment phases.
- **Explicit PO gate sign-off & `bmad-review` closure:** No signed PO gate approval or `bmad-review` output file exists yet in `aidlc-docs/modules/crm/`.
- **Appendix Z of [CRM_Quotations_Deal_Management_Complete.md](file:///C:/00_WorkingDir/LnD/ERP_net_23/docs/CRM_Quotations_Deal_Management_Complete.md#L1172):** Excluded from normative comparison (Revision 0.2 governs; Appendix Z is traceability only).

