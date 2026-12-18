---
name: erp-bangladesh-compliance
description: >-
  Guides requirements, schema, business-rule, and localization implementation for
  Bangladesh Labour Act, 2006 (as amended) compliance, regional defaults (Asia/Dhaka,
  BDT, phone validation), and Bangla/English multi-language support in ERP_net_23.
  Use when designing or building HR, attendance, leave, overtime, holiday, payroll,
  onboarding, localization, or bilingual template/export features.
---

# ERP Bangladesh Compliance & Multi-Language Skill

Use this skill whenever designing, reviewing, or implementing features affected by Bangladesh statutory labor requirements, regional conventions, or Bangla/English localization. See `docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md` (AMD-01 and AMD-02) for binding requirements: default `BD`/`BDT`/`Asia/Dhaka`/`bn-BD`+`en`; versioned effective-dated legally reviewed legal rule sets covering Bangladesh Labour Act 2006, Bangladesh Labour Rules 2015 as amended, minimum-wage/sector rules; statutory calendars/templates/registers/notices in Bangla and English; no tenant override below mandatory legal minimum; qualified legal review sign-off; Core Platform framework/contracts vs future HR/Payroll execution; Bangla/English first-class localization across UI, validation/errors, templates, PDFs, reports and exports with English/tenant fallback; no hardcoded user-visible strings; Bangla Unicode/collation/search/fonts; locale never changes stored legal/financial meaning. Legal content is not legal advice without qualified review.

## 1. Bangladesh Labour Law Checklist
When specifying or implementing workforce, HR, attendance, leave, or payroll behavior, verify against the **Bangladesh Labour Act, 2006 (as amended)** and **Bangladesh Labour Rules**:

1. **Configurable Statutory Policies (Never Hardcode):**
   - Model statutory parameters (daily/weekly normal hours, weekly rest day, overtime rate/ceiling, casual/sick/earned leave accrual & encashment/carry-forward limits, festival holidays, maternity leave eligibility & benefit windows, notice periods, termination/retrenchment/gratuity/provident-fund rules, minimum wage & permitted deductions) as **versioned, effective-dated configuration rules** rather than hardcoded constants.
   - Ensure historical calculations (past payroll runs, leave balances, approved overtime, separation settlements) retain the rule version and organizational assignment effective on the transaction date.
2. **Worker Classification & Onboarding:**
   - Support configurable legal/registration document requirements (NID, TIN, trade license, factory/establishment registration, etc.) per organization type and worker category rather than a single hardcoded checklist.
   - Keep `User` (login identity) separate from `Employee` (HR record) so non-login workers (e.g., factory staff without email) and external non-employees are modeled cleanly.
3. **Auditability:**
   - Record who changed any labor/statutory policy parameter, when it became effective, approval history, and calculation inputs for statutory inspection readiness.

## 2. Regional & Temporal Integrity Checklist
- Store all timestamps in **UTC**; convert and display in `Asia/Dhaka` (BST, UTC+6) by default or the resolved tenant/user timezone.
- Keep `BDT` as default currency; support multi-currency without altering stored accounting amounts when a user changes display language.
- Normalize and validate Bangladesh phone numbers consistently (e.g., `+8801XXXXXXXXX`).

## 3. Multi-Language (`bn-BD` / `en`) Implementation Steps
1. **Resource Keys Everywhere:** Route all UI labels, navigation, help, API validation/error messages (stable error codes + localized message), workflow prompts, notification/email templates (subject/body/formatting), PDF/report headings, labels, documents, and bulk import/export templates/column headers through module-owned versioned localization keys/templates; no hardcoded user-visible strings and missing required-locale keys fail build/tests.
2. **Resolution Order:** Resolve active culture via `User preference (overridden by explicit request/UI locale) → Tenant default language → Platform fallback English (en)`; email queue entries snapshot the recipient locale, and locale never changes stored dates, amounts, legal values or accounting meaning.
3. **Unicode & Export Safety:** Verify SQL Server collations/types (`nvarchar`), API JSON serialization, search indexing, and CSV/XLSX UTF-8 encoding preserve Bangla script cleanly in both unit and integration tests.

## 4. Verification
- Write pure unit tests (`Method_WhenCondition_ExpectOutcome`) for effective-dated statutory rule calculations, legal-rule version/approval enforcement, minimum-rule enforcement, statutory calendar resolution, statutory numbering gap policy, boundary dates in `Asia/Dhaka`, and language fallback/placeholder/plural rules.
- Verify Bangla/English resource completeness (missing keys fail build/tests), Bangla UTF-8 round-trip in CSV/XLSX bulk import/export, Bangla search/collation, Bangla font/PDF rendering and localized email template rendering (locale snapshot).
- Record qualified Bangladesh legal/compliance sign-off for legal rule packs before production; tests must not invent legal rules without cited source/review.
- Support independent `agy` document verification and `AGY-xxx` issue resolution after BMAD document batches (AMD-05).

## 5. Delivery Hygiene & Common-Mistake Guards
- Follow `.agents/rules/delivery-hygiene-and-common-mistakes.md` and skill `erp-delivery-hygiene`.
- Keep compliance/localization requirement, design, QA and trace documents complete (no `<...>` placeholders; all `[Answer]:` filled; `BMAD agent:` lines; Given/When/Then acceptance criteria; update `aidlc-docs` state/audit and run `agy` after every BMAD batch).
- Run linters, unit/integration/UI tests and coverage before push; verify a fresh clone with `make install && make test && make lint` and one-command Docker startup. Never disable a linter rule or skip tests.
- Never commit course material, `.env`/secrets/credentials, local AI locks/caches or reports; use small typed commits (`docs:`, `feat:`, `fix:`, `test:`) with no AI co-author line.
- Keep legal/localization functions and tests short, focused and non-duplicated; check dependency vulnerabilities before release.
