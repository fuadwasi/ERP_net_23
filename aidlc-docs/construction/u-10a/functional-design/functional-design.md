# U-10a Functional Design - Localization and Bangladesh legal-rule foundation

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-10a - Localization and Bangladesh legal-rule foundation
**Stories**: US-009, US-010, US-011, US-012, US-013, US-014, US-015, US-052
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
LocalizationResource, NotificationTemplate, BangladeshJurisdiction, BangladeshLegalRuleSet, BangladeshLegalRuleVersion, StatutoryCalendar, StatutoryHoliday, StatutoryTemplate, LegalReviewSignoff

## Business Rules and Validation
Versioned bn-BD/en localization resources and templates; fallback chain request/user -> tenant default -> English; template placeholder validation with stable errors; Bangla Unicode/numerals/date/currency formatting without mutating stored values; PDF renders embedded Noto Sans Bengali Unicode; legal rule sets versioned and effective-dated; Draft/PendingLegalReview cannot resolve; approval requires non-empty legal review reference and records signoff; tenant value below mandatory legal minimum rejected with rule key/version/minimum; statutory calendars/holidays resolve as-of with both languages; disclaimer states rule content is not legal advice.

## API Surface
POST/GET /api/v1/localization/resources, /{id}/publish, /{id}/retire, GET /resolve, GET /check; POST /api/v1/localization/pdf; POST/GET /api/v1/communications/templates, /{id}/publish; POST/GET /api/v1/legal/rule-sets, /{id}/versions, /rule-versions/{id}/approve, /retire, GET /legal/rules/resolve, POST /legal/tenant-policy/validate, POST/GET /legal/calendars, /{id}/approve, /legal/templates, /render, /legal/signoffs

## Acceptance Mapping
EmailLegalLocalizationApiTests.LegalRule_WhenApproved_ResolvesForEffectiveDateWithAuditAndDisclaimer; LegalRule_WhenTenantUndercutsMandatoryMinimum_RejectsWithRuleKeyAndVersion; StatutoryCalendar_WhenResolvedAsOf_ReturnsVersionedHolidaysInBanglaAndEnglish; StatutoryTemplate_WhenRendered_SupportsBanglaAndEnglishWithPlaceholders; LegalSignoff_WhenRecorded_IsListedWithReviewerAndReference; Localization_WhenResourcesPublished_ServesBanglaAndEnglishAndPassesCompleteness; Localization_WhenBaselineKeyMissing_FailsCompletenessCheckUntilBothLocalesPublished; Template_WhenInvalidPlaceholder_IsRejectedWithStableCode; Pdf_WhenBanglaTextRendered_PreservesUnicodeAndFontEmbedding; CoreSmokeTests.Localization_WhenErrorRequested_ReturnsStableCodeAndLocalizedMessage; PolicyTests localization/template/legal tests; CoverageApiTests.ConfigLegalAndLocalizationAdmin_WhenListsAndRetirementsRequested_Work

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
