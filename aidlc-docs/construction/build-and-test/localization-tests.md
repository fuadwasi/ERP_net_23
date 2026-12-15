# Localization Test Evidence (Bangla bn-BD / English en)

**Date**: 2026-12-15
**Suites**: Unit, API integration, Angular unit and Playwright E2E

## Automated evidence
| Area | Test(s) | Result |
|---|---|---|
| Resource resolution/fallback chain, unsupported locale fallback to bn-BD/en | `PolicyTests.Localization_WhenRequestLocaleProvided_OverridesUserPreference`, `Localization_WhenUnsupportedLocale_AppliesFallbackChain` | Passed |
| Bangla numerals/date/currency formatting, stored UTC/amount values unchanged, timezone Asia/Dhaka | `PolicyTests.Localization_WhenFormattingDisplay_LocaleDoesNotChangeStoredValues` | Passed |
| Bangla Unicode search normalization | `PolicyTests.Localization_WhenBanglaSearchNormalized_PreservesUnicodeAndTrimsSpace` | Passed |
| Weighted Accept-Language, X-Locale precedence, user preference and tenant default fallback | `SecurityAndCacheIsolationTests.Localization_WhenHeaderTagsWeightedAndUserPreferenceSet_ResolvesInPrecedenceOrder` | Passed |
| Template rendering with Bangla and stable placeholder errors | `PolicyTests.Template_WhenRenderedBangla_RendersLocalizedTextAndPlaceholders`, `Localization_WhenPluralTemplateRendered_ValidatesAndLocalizes`; API `Template_WhenInvalidPlaceholder_IsRejectedWithStableCode` | Passed |
| Published resources completeness (both locales), missing-key check fails until both locales published/published resource retired | `EmailLegalLocalizationApiTests.Localization_WhenResourcesPublished_ServesBanglaAndEnglishAndPassesCompleteness`, `Localization_WhenBaselineKeyMissing_FailsCompletenessCheckUntilBothLocalesPublished`, `CoverageApiTests.ConfigLegalAndLocalizationAdmin_WhenListsAndRetirementsRequested_Works` | Passed |
| Localized stable error contract (all `ErrorCodes` fallback seeded as `error.*` bn/en resources, validation/password/import/simulation/UI strings routed through localized service) | `CoreSmokeTests.Localization_WhenErrorRequested_ReturnsStableCodeAndLocalizedMessage`; bulk import error report in Bangla contains `সারি` and stable `VALIDATION_REQUIRED` code; `ApiTests` localization/header tests; seeded via `DbSeeder.EnsureErrorLocalizationAsync` | Passed |
| Bangla PDF rendering with embedded Unicode font and text integrity | `EmailLegalLocalizationApiTests.Pdf_WhenBanglaTextRendered_PreservesUnicodeAndFontEmbedding` (PDF magic `%PDF-`, >1500 bytes, PdfPig extracts Bangla Unicode text `প্রাপক` + regex Bangla range + >5 Bangla letters + English `Statutory`; QuestPDF registers embedded Noto Sans Bengali font) | Passed |
| Localized email templates & invitation/recovery | `TenantAuthApiTests.Invitation_WhenCreated_QueuesLocalizedEmailAndStoresHashedToken`, `Recovery_WhenRequested_IsAntiEnumerationAndQueuesEmailOnly`, `EmailLegalLocalizationApiTests` queue tests | Passed |
| XLSX/CSV UTF-8 round-trip, Bangla preserved, localized templates | `DocumentsBulkIntegrationsApiTests.BulkImport_WhenDryRun_...`, `BulkImport_WhenPartialSuccessAndAllOrNothing_...`, `BulkImport_WhenXlsxUploaded_...` | Passed |
| Statutory template Bangla/English placeholders | `EmailLegalLocalizationApiTests.StatutoryTemplate_WhenRendered_SupportsBanglaAndEnglishWithPlaceholders` | Passed |
| Angular UI bilingual resources from backend, switch, persisted preference (`PUT /users/me/preferences`), localized API errors | `web/src/app/i18n.service.spec.ts` includes remote resource load from `/localization/resources` and preference persistence; `app.spec.ts`, `behavior.spec.ts` (18 Angular tests passed); Playwright `language switch persists Bangla and English preferences across reload`, `invalid credentials show localized sign-in error` | Passed |
| Static no-hardcoded-string guard | `ArchitectureTests.Architecture_WhenDirectCacheOrHardcodedStringUsed_Detected`; source scan checks | Passed |

## Console localization evidence
- Angular coverage: statements 91.60%, branches 77.65%, functions 80.95%, lines 96.42% (above 65% floor).
- Angular `npm run lint`, `npm run format:check`, `npm run build` pass.
- Playwright 4/4 Chromium flows pass: dashboard data in English, language switch persisted across reloads in bn-BD and en, tenant admin denied platform route, localized invalid-credential error in Bangla and English.

BMAD agent: Amelia
