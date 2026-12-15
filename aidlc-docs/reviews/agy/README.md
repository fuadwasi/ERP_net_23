# Independent Document Verification Evidence (`agy`)

This folder stores the mandatory antigravity-cli (`agy`) print-mode verification evidence required by AMD-05 and the full execution pipeline.

## Naming
`{yyyyMMdd-HHmm}-{batch}.md` where `batch` is one of: `phase0`, `requirements`, `stories`, `workflow-planning`, `design`, `units`, `pre-release`, or a targeted re-verification suffix such as `requirements-fix1`.

## Contents of each evidence file
- Command used
- Full verification prompt
- Raw `agy` output

## Issue log
Every finding is logged as `AGY-xxx` in `issue-log.md` with disposition, owner BMAD specialist, fix reference, re-verification date and status. Standardized gate rule: no gate is approved with any unresolved valid finding; Blocking/Major findings must be fixed and re-verified; Minor findings fixed or explicitly PO-accepted with rationale; false positives require cited evidence; any waiver must be documented in `audit.md` and `aidlc-state.md`.

## Tool availability
- `agy`: `C:\Users\BS01668\AppData\Local\agy\bin\agy.exe` (resolved via `Get-Command agy`)
- Version reported by `agy --version`: `1.5.31`
- Print-mode smoke check: `agy -p "Reply with exactly: AGY_OK" --output-format text` returned `AGY_OK`
