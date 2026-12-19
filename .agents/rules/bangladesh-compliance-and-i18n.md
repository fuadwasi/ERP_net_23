---
trigger: always_on
description: >-
  Enforces Bangladesh Labour Act compliance, Bangladesh regional defaults, and
  bilingual (Bangla and English) multi-language requirements across ERP_net_23.
---

# Bangladesh Labour Law, Regional & Multi-Language Rules

See `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 and AMD-02) for the binding detail.

## 1. Bangladesh Labour Law Compliance
- All workforce, HR, attendance, shift/working-hour, overtime, weekly holiday, statutory/festival holiday, casual/sick/earned leave, maternity benefit, notice/termination, final settlement, gratuity, and provident-fund rules MUST follow the **Bangladesh Labour Act, 2006 (as amended)** and **Bangladesh Labour Rules, 2015 (as amended)**, applicable minimum-wage determinations and sector-specific rules (e.g. Bangladesh EPZ Labour Act, 2019 where applicable). Qualified Bangladesh legal/compliance review sign-off is required before production; generated rule content is not legal advice.
- Statutory thresholds, accrual formulas, maximum carry-forward/encashment caps, overtime multipliers, and eligibility windows MUST be **configurable, effective-dated, approved/legally reviewed, and versioned** — never hardcoded as magic constants — so statutory amendments never retroactively corrupt historical calculations or payroll/approval records. Historical records resolve the legal rule version effective on their date. A tenant setting MUST NOT undercut a mandatory Bangladesh legal minimum.
- The Core Platform supplies jurisdiction metadata, versioned legal-rule metadata/approval, statutory calendars/holidays, statutory templates/registers/notices in Bangla and English, statutory numbering/gap hooks, document storage/retention/legal hold, audit and policy-evaluation contracts. Detailed HR/Payroll rules execute in a future module via those contracts without editing core internals.
- Legal/registration document checklists during tenant onboarding or employee onboarding MUST be tenant/category-configurable (do not hardcode one universal checklist for all Bangladesh organization types).
- Defaults for a new tenant: country `BD`, currency `BDT`, timezone `Asia/Dhaka`, languages `bn-BD` and `en`; keep the Bangladesh hosting/data-residency preference in design and production readiness.

## 2. Regional & Formatting Standards
- **Timezone:** Persist all instants in **UTC**; render UI, reports, notifications, and exports in `Asia/Dhaka` (Bangladesh Standard Time, UTC+6) by default or the configured tenant/user timezone.
- **Currency & Locale:** Support `BDT` as the default currency and Bangladesh phone-number normalization/validation (e.g., `+8801XXXXXXXXX`) without treating unverified phone numbers as sufficient proof for sensitive account recovery; display BDT with lakh grouping (e.g. `৳1,00,000`) and optional Bangla numerals per locale rules. Stored amounts remain numeric/decimal, never locale-derived.
- **Historical Integrity:** Localization and user display preferences MUST NOT alter stored monetary amounts, dates, or statutory/accounting semantics. Recalculate historical quotations/invoices from stored snapshots, never current price lists/settings.

## 3. Multi-Language Support (Bangla `bn-BD` & English `en`)
- Every user-facing surface — Angular UI labels, navigation, help, API validation/error messages (stable error codes + localized message), notification/email templates (subject/body/formatting), workflow messages, PDF/report outputs, documents, and bulk import/export templates/headers — MUST be localized through module-owned versioned resource keys/templates supporting **Bangla (`bn-BD`)** and **English (`en`)** as first-class languages, and extensible to additional locales. No hardcoded user-visible strings; missing required-locale keys fail build/tests.
- Resolve language in order: **User preference (overridden by explicit request/UI locale) -> Tenant default language -> Platform fallback English**. Email queue entries snapshot the recipient's resolved locale/template; locale never changes stored dates, amounts, legal values or accounting meaning.
- Templates are keyed by `TemplateKey + Locale + Version`, validated for placeholders/plurals, versioned/auditable and cached by locale/resource version with invalidation on publication.
- Support locale-aware date/number/currency formatting (optional Bangla numerals), Bangla Unicode normalization, Bangla-aware collation/search and Bangla-capable fonts/embedding for PDFs; all database collations (SQL Server `nvarchar`), API payloads, search indexing and CSV/XLSX imports/exports MUST preserve Unicode/UTF-8 Bangla text without corruption (including docs/exports/PDFs tests).
- Localization checks must pass in a clean clone (`make test`, `make lint`); never hide missing/placeholder keys by hardcoding fallback English in components. Keep browser e2e tests for key flows in both `en` and `bn-BD`.

## 4. Delivery & Common-Mistake Guards
- Follow `.agents/rules/delivery-hygiene-and-common-mistakes.md` and skill `erp-delivery-hygiene`.
- Keep requirement/design/QA documents complete: trace AMD-01/AMD-02 and every localization/legal scenario to named tests; no `<...>` placeholders; all `[Answer]:` filled; `BMAD agent:` line present; `Given/When/Then` acceptance criteria; update `aidlc-docs` state/audit and run `agy` after each BMAD batch.
- Never commit course material, transcripts, question papers, `.env`/secrets, credentials or local-only reports. Use small typed commits without AI co-author lines. Verify fresh-clone `make install && make test && make lint` and one-command Docker startup; do not rely on laptop-only steps or disabled linter rules.
