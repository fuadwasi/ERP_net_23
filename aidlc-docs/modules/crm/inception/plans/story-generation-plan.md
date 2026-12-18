# Story Generation Plan - CRM Module

**Author:** Sofia (Product Owner, BMAD)  
**Date:** 2026-12-19  
**Status:** Story batch draft for Story gate verification

## Approach
1. Derive 7 epics from U-CRM-01..07 and CRM spec sections; map all 99 FRs (73 mandatory + 26 recommended), 22 BRs, 16 NFRs, 88 ATs, 25 edge cases, 9 settings and 9 C.5 scenarios.
2. Generate 31 vertical user stories with persona/action/value, at least three Given/When/Then acceptance criteria, named tests (`At*`/`Edge*`/`Method_WhenCondition_ExpectOutcome`) and unit/epic mapping.
3. Build `inception/plans/trace-matrix.md` mapping every AT/edge/story/unit to QA checkpoints and planned test types (pure unit, real SQL API, Angular, Playwright).
4. Review via `bmad-review` and mandatory `agy` stories-batch verification; resolve all valid findings and re-verify; then request Story gate approval.

## Story Inventory
- EP-CRM-01/U-CRM-01: US-CRM-001..004 (module/RLS/reference/settings)
- EP-CRM-07/U-CRM-07: US-CRM-005, US-CRM-029..031 (bulk import, demo/bulk seed, deployment/quality)
- EP-CRM-02/U-CRM-02: US-CRM-006..013 (deals, Draft quotes, snapshots/refresh, versions/discard/immutability, Lost/reassign)
- EP-CRM-03/U-CRM-03: US-CRM-014..019 (withdraw/reject, send/approval/version invalidation/expiry/audit)
- EP-CRM-04/U-CRM-04: US-CRM-020..022 (acceptance/atomic win/Lost race/idempotency)
- EP-CRM-05/U-CRM-05: US-CRM-023..025 (dashboard/PDF/notifications)
- EP-CRM-06/U-CRM-06: US-CRM-026..028 (Angular screens/accessibility/localization)


## Exit Criteria
- All stories complete with no placeholders, BMAD agent line; Story gate artifacts `personas.md`, `epics.md`, `user-stories.md`, `qa-checkpoints.md`, this plan, assessment and trace matrix approved; no code before Design/Units gates.

BMAD agent: Sofia
