# CRM Module Ticket Tree / Units Trace Closure

**Author:** Sofia (Product Owner, BMAD)  **Date:** 2026-12-19
**Status:** Units Generation batch draft for `bmad-review`/`agy` verification

## Ticket Tree
- **EP-CRM-01 / U-CRM-01:** US-CRM-001 module manifest/entitlement/roles, US-CRM-002 reference masters, US-CRM-003 settings/cache, US-CRM-004 isolation/RLS.
- **EP-CRM-02 / U-CRM-02:** US-CRM-006 deal create/list/filter/ownership/variance, US-CRM-007 update/manual-Won refusal, US-CRM-008 Lost reason, US-CRM-009 reassign/E-02, US-CRM-010 Draft create, US-CRM-011 lines/quantity/snapshots/totals/refresh removed warning, US-CRM-012 snapshot immutability/refresh, US-CRM-013 edit/immutability/versions/discard.
- **EP-CRM-03 / U-CRM-03:** US-CRM-014 withdraw/reject, US-CRM-015 send/immutability, US-CRM-016 approval threshold/queue, US-CRM-017 invalidation/resubmission/history, US-CRM-018 validity/expiry/notices, US-CRM-019 audit/history.
- **EP-CRM-04 / U-CRM-04:** US-CRM-020 acceptance/evidence/atomic win/cancel, US-CRM-021 concurrency/Lost race/rollback, US-CRM-022 idempotency.
- **EP-CRM-05 / U-CRM-05:** US-CRM-023 Director dashboard/drill-down, US-CRM-024 PDF, US-CRM-025 queued notifications/email.
- **EP-CRM-06 / U-CRM-06:** US-CRM-026 nav/guards/responsive, US-CRM-027 screens/actions/inline errors, US-CRM-028 bilingual/BDT/Dhaka.
- **EP-CRM-07 / U-CRM-07:** US-CRM-005 bulk reference import, US-CRM-029 guarded synthetic demo/bulk seed, US-CRM-030 deployment/backup/health/rollback/live QA, US-CRM-031 quality/clean-clone/AI-DLC hygiene.

## Trace Closure
- Stories: 31/31 assigned to exactly one unit; zero orphan stories.
- FR: 99/99 (73 mandatory + 26 recommended) mapped in trace matrix §5 to step/unit/QA; no mandatory FR unassigned.
- BR: 22/22 + BRD BR-CRM-01..22 mapped in §6; NFR: 16/16 in §7; settings 9 + optional self-approval guard in §8; scenarios 9/9 in §9; AMD-01..05 in §10.
- AT: 88/88 mapped to owning stories/units/QA; Edge: 25/25 mapped (E-02 primary US-009/dashboard indicator US-023); no orphan AT/edge.
- Unit dependencies: U-CRM-01 -> U-CRM-02 -> U-CRM-03 -> U-CRM-04 -> U-CRM-05 -> U-CRM-06; US-CRM-005 import foundation depends on U-CRM-01; Wave-7 U-CRM-07 demo/deploy/release exit depends on U-CRM-01..06 (no unit starts before its dependencies; import work may begin alongside U-CRM-01 once foundation APIs exist). Cross-cutting U-CRM-01 module/security foundation required by all; no later unit starts before dependencies/gates approved.
- Construction order/waves/exit criteria defined in `unit-plan.md`; each unit includes functional/NFR/infrastructure/code-generation plan, implementation, pure unit + arch + real SQL API/Angular/Playwright tests, code review and trace/state/audit updates.
- All work adheres to AGENTS/AMD rules (tenant RLS, authz, queued email, cache, bilingual, audit, hygiene/clean-clone/typed commits). No unit may waive mandatory requirements without Product Owner approval.

BMAD agent: Sofia
