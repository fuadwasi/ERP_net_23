# U-10a Code Generation Plan - Localization and Bangladesh legal-rule foundation

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-10a - Localization and Bangladesh legal-rule foundation
**Stories**: US-009, US-010, US-011, US-012, US-013, US-014, US-015, US-052
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/CommunicationEntities.cs; src/Erp.Domain/Entities/ConfigurationEntities.cs; src/Erp.Domain/Entities/OperationsEntities.cs; src/Erp.Application/LocalizationService.cs; src/Erp.Application/LegalAndGovernanceService.cs; src/Erp.Application/Policies.cs; src/Erp.Infrastructure/Services/FileQueueAndPdfServices.cs; src/Erp.Infrastructure/Services/SecurityAndCacheServices.cs (LocaleFormatter); src/Erp.Infrastructure/Fonts/NotoSansBengali-Regular.ttf; src/Erp.Infrastructure/Persistence/DbSeeder.cs

## Repository Interfaces and Unit of Work Boundaries
ILocalizationResourceRepository, INotificationTemplateRepository, ILegalRepository
Localization and legal services live in Application and depend on repository interfaces and Unit of Work; PDF/file infrastructure stays in Infrastructure; seeded baseline resources include Bangla/English keys; legal-rule hooks are exposed via ILegalRuleProvider contract for future HR/Payroll modules.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Published localization resources and templates cached per tenant with versioned keys; publication/retirement invalidates localization/template versions; legal-rule resolution cached under legal feature and invalidated on approval/retirement.

## Legal Rule Handling
Bangladesh Labour Act, 2006 / Bangladesh Labour Rules, 2015 rule metadata is effective-dated and requires legal review reference for approval; seeded rule packs remain Draft/PendingLegalReview; tenant cannot undercut mandatory minimums; legal signoff records reviewer/reference/scope; disclaimer displayed in resolved rules/templates.

## Tests and Acceptance Links
EmailLegalLocalizationApiTests.LegalRule_WhenApproved_ResolvesForEffectiveDateWithAuditAndDisclaimer; LegalRule_WhenTenantUndercutsMandatoryMinimum_RejectsWithRuleKeyAndVersion; StatutoryCalendar_WhenResolvedAsOf_ReturnsVersionedHolidaysInBanglaAndEnglish; StatutoryTemplate_WhenRendered_SupportsBanglaAndEnglishWithPlaceholders; LegalSignoff_WhenRecorded_IsListedWithReviewerAndReference; Localization_WhenResourcesPublished_ServesBanglaAndEnglishAndPassesCompleteness; Localization_WhenBaselineKeyMissing_FailsCompletenessCheckUntilBothLocalesPublished; Template_WhenInvalidPlaceholder_IsRejectedWithStableCode; Pdf_WhenBanglaTextRendered_PreservesUnicodeAndFontEmbedding; CoreSmokeTests.Localization_WhenErrorRequested_ReturnsStableCodeAndLocalizedMessage; PolicyTests localization/template/legal tests; CoverageApiTests.ConfigLegalAndLocalizationAdmin_WhenListsAndRetirementsRequested_Work

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
