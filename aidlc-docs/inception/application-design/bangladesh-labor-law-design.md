# Bangladesh Jurisdiction and Labour-Law Framework Design

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)
**Requirements**: BR-19, F-19, FR-LGL-01..10, NFR-LGL-01, D-13, D-27, AMD-01
**Legal notice**: This design defines a configurable legal-rule framework; it is not legal advice. Rule content requires qualified Bangladesh legal/compliance review and sign-off before production.

## 1. Scope and Defaults

- New tenants default to jurisdiction country `BD`, currency `BDT`, timezone `Asia/Dhaka` (Bangladesh Standard Time, UTC+6), languages `bn-BD` and `en`; jurisdiction is explicit versioned configuration. Tenants may configure branch operational calendars while the legal jurisdiction remains explicit. Onboarding/legal-document checklists are tenant/category-configurable in `TenantLegalDocumentRequirements` (not one universal hardcoded checklist for all Bangladesh organization types).
- Legal rule domain covers, as configurable versioned data: Bangladesh Labour Act, 2006 (Act No. XLII of 2006) as amended; Bangladesh Labour Rules, 2015 as amended; applicable minimum-wage determinations; sector-specific rules (for example Bangladesh EPZ Labour Act, 2019 where applicable). Rule-pack coverage frames working hours/overtime, weekly/festival holidays, leave/maternity benefits, wages/payment timing/minimum wage/deductions, employment records/registers/notices/forms, termination/separation, child-labour prohibitions, occupational safety/welfare, workers' compensation and industrial-relations/trade-union obligations relevant to an employer's HR system. This is coverage framing, not legal advice or exhaustive statutory text.

## 2. Data Model

- `BangladeshLegalRuleSets`: `Code`, `Jurisdiction` (BD), `LegalSourceTitle`, `Name`, `Status`, `CreatedAtUtc`; optional `TenantId` for tenant-scoped variants (platform default NULL).
- `BangladeshLegalRuleVersions`: `RuleSetId`, `Version`, `EffectiveFrom` date, `EffectiveTo` nullable, `Status` (`Draft`, `PendingLegalReview`, `Approved`, `Retired`), `LegalReviewReference`, `ApprovedByUserId`, `ApprovedAtUtc`, `ParametersJson` (structured rule key/value parameters), `LabelsJson` (bn-BD/en labels/descriptions), `CreatedByUserId`, `RetiredAtUtc`; unique `RuleSetId+Version`; index `RuleSetId+EffectiveFrom+Status`.
- `StatutoryCalendars`: `Jurisdiction`, `Version`, `EffectiveFrom`, `EffectiveTo`, `Status`, `LegalReviewReference`, `ApprovedByUserId`, `ApprovedAtUtc`.
- `StatutoryHolidays`: `StatutoryCalendarId`, `Date`, `NameBn`, `NameEn`, `Type` (`Festival`, `Statutory`, `WeeklyRest`), `IsRestDay`.
- `StatutoryTemplates`: `Jurisdiction`, `TemplateKey`, `Locale` (`bn-BD`/`en`), `Version`, `Title`, `BodyTemplate`, `Status`, `EffectiveFrom`, `EffectiveTo`, `LegalReviewReference`; covers statutory registers/notices/forms/payslips/letters with placeholder validation.
- `LegalReviewSignoffs`: `RuleVersionId` or `StatutoryCalendarId`, `ReviewerName`, `ReviewerOrganization`, `SignoffReference`, `SignedAtUtc`, `Scope`, `Status`; recorded before approval/production.

## 3. Approval, Versioning and Historical Resolution

1. Compliance/Legal Reviewer or authorized user creates a Draft rule-set version with jurisdiction, legal source/title, effective dates, structured parameters and bn-BD/en labels/templates. Draft/PendingLegalReview seed content is clearly marked and not presented as legally approved.
2. Approval requires a non-empty `LegalReviewReference` and approved/legal-review status; missing reference returns 422 `LEGAL_REVIEW_REQUIRED`, status unchanged. Approval sets approver/time and appends audit; previous version's `EffectiveTo`/`Retired` is updated as of effective date without overwriting historical parameters.
3. Approved versions are immutable. Changes create a new version with new version number/effective dates. Retirement marks status/retired date; history remains queryable.
4. Resolution by rule key/code + as-of date selects the Approved version where `EffectiveFrom <= date` and (`EffectiveTo is null or date <= EffectiveTo`); if multiple/none, deterministic error (`LEGAL_RULE_NOT_FOUND`/`LEGAL_RULE_AMBIGUOUS`). Historical transactions/reports resolve the version applicable on their date.
5. All create/submit/approve/retire/signoff changes append hash-chained AuditEvents.

## 4. Mandatory-Minimum Enforcement

- Tenant configuration/policy requests targeting a legal rule key are validated against the active mandatory minimum from the approved legal version (parameter marked mandatory/minimum, e.g. `annualLeaveDaysMin`, `overtimeRateMultiplierMin`).
- A lower tenant value returns 422 `LEGAL_MINIMUM_VIOLATION` naming the violated rule key, legal version and required minimum; request is rejected and previous value retained. Equal/greater (stricter) permitted values are accepted and audited.
- Core entities do not hardcode labour-law constants; rules are data/contracts. Architecture/source test scans for hardcoded statutory constants.

## 5. Statutory Calendars, Templates, Numbering Hooks and Data Residency

- Statutory calendar resolution as-of date returns applicable holidays/rest days and calendar version, with Bangla/English names; branch operational calendars may differ while legal jurisdiction stays BD. Weekly rest/festival/statutory holidays are explicit data.
- Statutory templates for registers, notices, forms, payslips and letters are versioned/localized in `bn-BD`/`en`, placeholder-validated, rendered with Bangla-capable fonts for PDF and UTF-8 integrity for exports. Registers/forms/notices are supported types beyond simple notices.
- Number sequences expose statutory gap policy hooks (`GapPolicy` `AllowGaps`/`NoGaps`, statutory numbering hook metadata) and audit allocations; module legal rules can require no-gap sequences.
- Bangladesh hosting/data-residency preference is recorded in architecture/operations and verified in production readiness; data export/deletion respects legal hold and audit.
- Legal rule responses include not-legal-advice disclaimer metadata; legal review sign-off is required before production.

## 6. HR/Payroll Contract Boundary

Core owns jurisdiction configuration, legal-rule metadata/approval/effective dating, statutory calendars/holidays/templates, numbering hooks, documents, audit and policy-evaluation contracts (`ILegalRuleProvider`, `IStatutoryCalendarProvider`, `IStatutoryTemplateProvider`, `ILegalMinimumPolicyValidator`). A future HR/Payroll module owns detailed execution (overtime/leave/wages/minimum-wage/maternity/separation calculations and statutory forms) and consumes these contracts; Core ships no HR/payroll calculation logic or hardcoded labour rules. Module manifest `legalPolicy` metadata declares rule keys/schemas/template keys without editing core.

## 7. Tests, UAT and Legal Review

- Unit: approval requires legal review ref; approved versions immutable; as-of historical resolution (including date boundaries); tenant below minimum rejected naming rule/version; stricter accepted; statutory calendar resolution version/locale; template placeholder validation bn/en; gap policy/hook; contract boundary no hardcoded rules; disclaimer.
- API/integration against real SQL Server: rule set/version create/approve/retire/audit, as-of query, minimum enforcement, calendar/holidays, statutory templates bn/en, signoff metadata, audit hash chain, data residency metadata.
- Playwright/API localization: statutory templates/registers/notices render in Bangla and English; PDF text integrity tests; CSV/XLSX exports round-trip Bangla.
- UAT scenario (`US-052`, `FR-LGL-10`): effective-date resolution, minimum refusal, statutory calendar, statutory register/notice render, queued statutory notification, legal signoff checklist and disclaimer; recorded in production readiness evidence. Qualified Bangladesh legal/compliance reviewer sign-off on actual rule packs is mandatory before production release and is not replaced by tests.

BMAD agent: Winston
