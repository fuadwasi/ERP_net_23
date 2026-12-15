# ADR-0005: Independent `agy` Verification and Module Extension Governance

**Status**: Accepted and locked by AMD-05 (D-31) and D-22/D-26
**Date**: 2026-12-15
**Decider**: Product Owner (binding amendment AMD-05) with Winston (Architect)

## Context
BMAD authoring alone can miss cross-document contradictions, placeholders, trace gaps or amendment drift. AMD-05 mandates independent antigravity-cli (`agy`) verification after every BMAD batch before its AI-DLC gate, with evidence, issue log, owning-specialist fixes and standardized gate rule. Module extensibility similarly requires contract enforcement so core stays stable.

## Decision
- **D-31 `agy` verification**: `agy` is installed (`agy` 1.5.31/print mode returns `AGY_OK`) and is the independent document verifier. After each BMAD batch (requirements, stories, workflow planning, design, units, pre-release sweep), run read-only print-mode verification against source requirements/amendments/work plan/pipeline and AI-DLC rules. Save command, full prompt and raw output under `aidlc-docs/reviews/agy/{yyyyMMdd-HHmm}-{batch}.md`.
- Every finding is logged in `aidlc-docs/reviews/agy/issue-log.md` as `AGY-xxx` with source evidence file, severity (`Blocking`/`Major`/`Minor`), file/section, issue summary, disposition (`valid`/`false positive`/`out of scope` with reason), owner BMAD specialist, fix reference, re-verified date and status.
- Valid Blocking/Major findings are fixed by the owning specialist and re-verified before gate approval; valid Minor findings fixed or explicitly Product Owner accepted with rationale in log; false positives require cited evidence; an unresolved valid finding requires an evidence-backed Product Owner waiver in audit/state. No gate may be approved with unresolved valid finding.
- Evidence/issue log links are recorded in `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`; standardized gate rule applies to all documents; mandatory pre-release sweep before Build and Test/Release Readiness; `agy` never authors official artifacts or replaces `bmad-review`, AI-DLC gates or legal review.
- **D-22/D-26 module governance**: manifests validated (identity/version/compatibility, permissions, config, bn-BD/en localization metadata, legal-policy metadata, jobs/events/migrations/entitlements/data ownership); duplicate IDs/invalid locales/incompatible core versions fail; tenant enablement requires entitlement; ordered module migrations with contract tests; disable preserves data; no core switch edits.

## Consequences
Every BMAD batch has dated evidence and issue-log rows; gates are blocked until valid findings resolved; release includes pre-release sweep evidence and closed issue log (or documented waivers); future modules plug through validated manifest/contract only.

BMAD agent: Winston
