# CRM Localization Design (bn-BD & en)

**Author:** Winston (System Architect, BMAD)  **Date:** 2026-12-19
**Status:** Design batch draft for `bmad-review`/`agy` verification

- Module-owned versioned localization resource keys under module `CRM`: UI labels/navigation/buttons/table headers/forms/validation/errors/success messages/approval queue/dashboard/reference/settings/bulk import; stable error codes mapped to localized messages via core `ILocalizationService.GetMessageAsync` / seeded `LocalizationResources` (bn-BD + en). No hardcoded user-visible strings in Angular/API/PDF/templates; missing required keys fail tests/build check.
- Resolution order: user/request explicit locale -> user preference -> tenant default -> platform English fallback (core `LocaleFormatter`/`ILocalizationService`). Email queue snapshots recipient locale/template; locale never changes stored dates/amounts/legal meaning.
- Number/currency/date: BDT decimal(18,2) stored; display with lakh grouping (`BDT 1,00,000`/`৳1,00,000`) and optional Bangla numerals per locale; UTC storage; Asia/Dhaka (UTC+6) display and calendar-month reporting. Bangla Unicode normalization/search/fonts/PDF embedding; CSV/XLSX UTF-8 round-trip.
- UI: `i18n.service.ts`/module dictionary supports CRM keys in en/bn-BD; language switch updates CRM labels/messages/formatted values and restores exact English labels when switching back; all CRM generated PDF/email templates/notifications localized with versioned content.
- Tests: unit formatting/fallback/placeholder validation; Angular bilingual specs; Playwright CRITICAL flows in en and bn-BD; PDF/export Bangla integrity; missing-key check.

BMAD agent: Winston
