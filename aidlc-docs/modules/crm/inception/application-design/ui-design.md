# CRM UI Design (Angular Console)

**Author:** Winston/Sally (BMAD)  **Date:** 2026-12-19
**Status:** Design batch draft for `bmad-review`/`agy` verification

## Routes & Navigation
- `/crm/deals` - Deal list: reference/customer/owner/expected BDT/stage/updated; filters stage/customer, create deal, server paging/sorting/search; Salesperson own deals only; Director all tenant; Admin no deal access. `/crm/deals/:id` - Deal detail: customer/owner/expected/stage/Won/Lost details, quotation versions with statuses, create draft/version, mark Lost with reason, Director reassign with reason, history/audit, expected-vs-accepted variance for Won deals, inactive-owner reassignment flag; no manual Won.
- `/crm/deals/:id/quotations/:quotationId` - Quotation editor/detail: Draft product selector/quantity/saved unit price/line total/quotation total/add-edit-remove/refresh prices preview/submit approval/send/discard; Sent/final read-only lines/snapshots/totals/status/sent/valid-until/approval/outcome with accept evidence/reject/withdraw/create version/PDF per role; blocked actions show localized stable code/message; inline validation/success banners no blocking ABP error overlay.
- `/crm/approvals` - Director approval queue: pending high-value quotes with deal/customer/salesperson/version/total/submission/lines; approve/reject with comment; permission-gated.
- `/crm/dashboard` - Director dashboard: month selector (`YYYY-MM`, label Asia/Dhaka), KPI cards for deals won count/total BDT/accepted/sent raw `7 of 18`/optional labelled same-month ratio/outstanding pipeline/lost by reason/needs reassignment; drill-down links to filtered lists.
- `/crm/reference` - CRM Admin reference & settings: tabs customers/products/price lists/items/salespeople CRUD; CSV/XLSX template download/import dry-run/error report; guarded demo data seed control for test env; settings editor (9 settings + optional self-approval guard); no deal routes.
- Navigation entries in `erp-route.provider.ts`/layout permission-filtered; routes guarded by auth/tenant/permission; CRM menu hidden when module disabled/unauthorized; browser back/forward/tenant switch preserve state safely.

## Interaction, Accessibility, Localization
- Responsive/mobile 390x844/tablet 768x1024/desktop 1440x900; no page horizontal overflow; tables scroll inside container if needed; headers wrap; real labels/ARIA; keyboard-usable buttons/tabs/focus visible; readable error/success states.
- All visible labels/errors/notifications localized through i18n keys (bn-BD/en), switch updates UI and restores English labels; BDT lakh grouping (`৳1,00,000`), Asia/Dhaka date formatting, optional Bangla numerals; no hardcoded user-visible strings.
- Inline errors from `ApiError`/API envelope; never render `[object Object]`/stack traces; blocked action messages explain why (`APPROVAL_REQUIRED`, `QUOTATION_EXPIRED`, `QUOTATION_NOT_EDITABLE`, etc.); loading/empty states; success feedback.
- Accessibility checklist: semantic headings/forms, labels for inputs, focus order, contrast/theme, keyboard submit/escape modals, Playwright scenarios for bilingual/roles/mobile.

BMAD agent: Sally/Winston
