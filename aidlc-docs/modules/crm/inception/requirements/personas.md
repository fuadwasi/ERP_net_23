# Personas - CRM Quotations & Deal Management (`crm.quotations`)

**Module:** CRM Quotations & Deal Management
**Program:** ERP_net_23
**Author:** Sally (UX Designer, BMAD)
**Date:** 2026-12-19
**Status:** Story batch draft ready for `bmad-review` and mandatory `agy` verification (pending Story gate approval)
**Sources:** `aidlc-docs/modules/crm/inception/requirements/{brd,prd,srs,decisions}.md`, `docs/CRM_Quotations_Deal_Management_Complete.md` Revision 0.2, execution plan/pipeline.

## 1. Rahim - Salesperson (own deals)
- **Role/context:** Furniture salesperson at Acme Furniture; works on desktop and occasionally phone; uses Bangla (`bn-BD`) or English (`en`) preference.
- **Goals:** Quickly create deals for customers, prepare accurate Draft quotations from the current price list without typing prices, get high-value quotes approved and sent without surprises, track expiry and outcomes, revise via new versions, and avoid errors.
- **Pains:** Manual spreadsheets cause wrong totals/stale prices; unclear why a button is blocked; losing track of which version expired/rejected; seeing another salesperson's deal would be a trust/privacy breach.
- **Key journeys:** sign in/select tenant -> dashboard/CRM Deals -> create Deal for active customer `Mr Hasan` expected BDT 80,000 -> create Draft -> add Sofa quantity 1 (snapshot 60,000) and Cushion quantity 2 (snapshot 1,500) -> see server total BDT 63,000 -> explicit refresh-prices preview/apply if needed -> send (or submit for approval if total > BDT 100,000) -> create new version if rejected -> record acceptance with evidence or reject/withdraw -> mark Lost with reason if lost -> download PDF -> view expiring-soon notifications.
- **Accessibility/localization:** keyboard operable forms, clear labels/errors, Bangla/English labels, BDT lakh display, Asia/Dhaka dates; never sees Director/Admin actions.

## 2. Karim - Salesperson (peer for ownership/isolation tests)
- **Role/context:** Peer salesperson at Acme Furniture (DEMO tenant); represents the "other owner" for ownership 404, list filtering, PDF/audit protection, and reassignment/rejoin cases.
- **Goals/pains/journeys:** Same as Rahim for his own deals; must not see Rahim's deals, quotations, PDFs, evidence, audit or dashboard; when a deal is reassigned he sees only newly owned deals and history as authorized.

## 3. Director - Sales Director
- **Role/context:** Sales Director at Acme Furniture; uses desktop dashboard and approval queue; accountable for high-value approvals, reassignment and monthly results.
- **Goals:** See all tenant deals/quotations; review pending high-value quotes with exact line details/current content hash; approve/reject with comment without approving own creations; reassign inactive-owner deals with reason; see trustworthy Dhaka-month KPIs (`7 won`, BDT 420,000, `7 of 18` accepted/sent), pipeline/lost reasons, drill-down; download authorized PDFs/audit.
- **Pains:** Approvals on stale/changed content; unclear monthly counts/cohort confusion; blocked-by-role configuration errors; overlapping duties (creator/approver).
- **Key journeys:** open `/crm/approvals` -> inspect pending quote -> approve/reject with comment -> salesperson sends -> view `/crm/dashboard` month `2026-12` -> drill into won deals/accepted/sent counts; mark Lost/reassign; download PDF.
- **Localization/accessibility:** bilingual labels, keyboard navigable approval queue/dashboard, BDT lakh formatting, Asia/Dhaka business month label.

## 4. CRM Administrator (Admin)
- **Role/context:** CRM operations administrator; maintains master data and settings; not a sales role.
- **Goals:** Maintain active/inactive customers, products, price lists and versions with historical snapshots, salesperson mappings to existing ERP users/memberships; configure threshold/validity/currency/stages/cancel reasons/expiring window/idempotency lifetime/timezone/PDF terms; import reference data via CSV/XLSX templates with dry run/errors; run guarded synthetic demo/bulk seed for test verification.
- **Pains:** Duplicate master data/credential stores, silent historical price changes, accidental access to deals, unvalidated imports, production seed risk.
- **Key journeys:** `/crm/reference` customers/products/price lists/salespeople -> create/update/inactivate records -> download template -> dry-run/import -> view error report -> update CRM settings -> view audit history. **Cannot** view/edit deals/quotations by default.

## 5. System / Expiry & Notification Worker
- **Role/context:** Background scheduler/worker (non-human actor `System`).
- **Goals:** Expire Sent quotations at/after `ValidUntil` idempotently; queue 3-day expiring-soon/approval/deal-won notifications/emails via outbox; never double-transition/double-notify; write audit with `System` actor and correlation ID; block nothing in request path if worker is late (acceptance checks expiry synchronously).
- **Pains/risks:** Duplicate runs, missed notices, cross-tenant config/credentials leaks, direct SMTP misuse.
- **Key journeys:** periodic cycle finds due Sent quotes -> transitions `Sent -> Expired` once -> audit -> queue localized notice once; retry/run again produces no changes/duplicates.

## 6. Tenant Owner / Tenant Administrator (governance)
- **Role/context:** Tenant governance user of ERP_net_23 console.
- **Goals:** Enable/disable `crm.quotations` module for the tenant, assign CRM roles (`CrmSalesperson`, `CrmSalesDirector`, `CrmAdmin`) to memberships, manage platform integration permissions; preserve audit/security.
- **Constraints:** Does not automatically see deals/quotations/dashboard unless explicitly assigned a CRM sales role; module disable hides/blocks CRM routes/jobs/reports without deleting data.

## 7. Platform Administrator / Support Engineer
- **Role/context:** Platform operator of ERP_net_23.
- **Goals:** Ensure module metadata/plan entitlement availability, monitor health/integration, provide audited support access only per governance; never access tenant deal data without explicit approved support grant.
- **Constraints:** Platform admin setup requires MFA; support access is time-limited, scoped and audited.

## 8. Product Owner / Reviewer
- **Role/context:** Reviews AI-DLC/BMAD artifacts, gates, tests, live test-server black-box report, seed counts and acceptance.
- **Goals:** Verify complete traceability (99 FRs/22 BRs/16 NFRs/88 ATs/25 edge cases/9 settings), clean-clone reproducibility, no secrets/reports/course material committed, evidence-backed gate approvals and live deployment acceptance.

## 9. Accessibility & Localization Considerations (all personas)
- Keyboard-only navigation, visible focus, real labels/ARIA, readable on 390px phone/tablet/desktop, no horizontal page overflow; inline errors/success (no blocking overlay).
- Bangla `bn-BD` and English `en` first-class; user/request -> tenant default -> English fallback; BDT lakh grouping (`৳1,00,000`), optional Bangla numerals; UTC storage shown in Asia/Dhaka; locale never changes stored amounts/dates.
- Empty/loading/error states explain blocked actions with stable error code/message (e.g. `APPROVAL_REQUIRED`, `QUOTATION_EXPIRED`) and offer next step; audit/history screens readable.

BMAD agent: Sally
