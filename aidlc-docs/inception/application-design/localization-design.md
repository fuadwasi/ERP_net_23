# Localization Design (Bangla `bn-BD` and English `en`)

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)
**Requirements**: BR-18, F-10, F-17, F-18, FR-LOC-01..07, NFR-LOC-01, D-13, D-28, AMD-02

## 1. Baseline and Extensibility

- Baseline locales: `bn-BD` (Bangla) and `en` (English) are first-class and required for all module resources/templates and admin UI.
- `Platform:Localization:SupportedLanguages=bn-BD,en` (default) lists supported locales; new locales can be added by publishing resources/templates for that locale without schema/code rewrite.
- `Platform:Localization:DefaultLanguage=bn-BD` and `Platform:Localization:FallbackLanguage=en` are validated canonical keys; new tenants default to `bn-BD` supported `bn-BD,en`.

## 2. Resource and Template Model

- `LocalizationResources`: keyed by `Module + ResourceKey + Locale + Version` (optional TenantId for future tenant overrides; platform/module resources use NULL). Fields: `Text`, `Status` (`Draft`/`Published`/`Retired`), `UpdatedByUserId`, `UpdatedAtUtc`, `PublishedAtUtc`; indexes on module/locale/status. Publication/retirement audited and invalidates localization cache version.
- `NotificationTemplates`: keyed by `Module + TemplateKey + Locale + Version` with `SubjectTemplate`, `HtmlTemplate`, `TextTemplate`, `PlaceholdersJson`, `Status` (`Draft`/`Published`/`Retired`), timestamps. Templates validate placeholders, plural forms and HTML/text consistency for both locales.
- No hardcoded user-visible strings in API/UI/templates; source scans/architecture tests where feasible and missing-key tests enforce. User-entered business data is not auto-translated.
- Scope covered: UI labels/navigation/help, validation and API error messages (stable code + localized message), notifications/in-app messages, email subjects/bodies, PDFs/reports/statutory documents, exports/template headers, admin screens.
- Translation/resource governance: authorized localization reviewers import/export resource bundles (CSV/XLSX/JSON) through governed endpoints/jobs with validation, versioning, audit and Draft→Published publication; imports reject invalid locale/key formats and never auto-publish unreviewed content. Gregorian calendar is baseline and additional business/statutory calendars are supported through effective-dated configuration; layout principles remain compatible with right-to-left scripts where future locales require it (logical CSS properties, mirrored navigation safety).

## 3. Language Resolution and Fallback

Order: explicit request/UI locale (`Accept-Language` or `X-Locale`, supported locales) → user preferred language (`Users.PreferredLanguage`) → tenant default language (`Tenants.DefaultLanguage`/configuration) → platform fallback `en`. Unsupported/invalid locale falls through; response includes resolved locale header (`Content-Language` and/or `X-Resolved-Locale`). User preference never alters stored dates, currency, legal/financial values or accounting semantics.

## 4. Formatting, Bangla Unicode and Rendering

- `ILocaleFormatter` formats UTC timestamps to `Asia/Dhaka` (default) or configured user/tenant timezone; currency default `BDT`; locale-aware date/number/currency patterns; optional Bangla numeral display (`bn-BD` digit mapping 0-9 to ০-৯) without changing stored numeric values.
- Bangla Unicode normalization (`FormC`/NFC) for inputs/search keys; Bangla-aware collation/search normalization (strip/standardize whitespace/combining marks as configured); SQL Server `nvarchar` columns preserve Unicode.
- Templates validate placeholders/plural forms (`count`/plural categories) and reject malformed templates with 422 `TEMPLATE_PLACEHOLDER_INVALID`; templates never concatenate untranslated fragments.
- PDF generation strategy: embed a Bangla-capable Unicode font (for example Noto Sans Bengali/Nirmala-style TTF with conjunct support) and render Unicode properly; automated PDF text-integrity tests extract/verify normalized Bangla and English text; PDF rendering contract is mandatory and not exempted.
- CSV/XLSX imports/exports use UTF-8 with BOM-aware parsing and round-trip Bangla text without corruption; localized headers/help text.

## 5. Caching and Invalidation

Localization resource dictionaries/templates are cached via `ICacheService` with tenant-scoped/legal/module versioned keys (for example `tenant:{tenantId}:localization:{module}:{locale}:{version}` or platform keys for global module resources) and TTL from `Platform:Cache:Features:Localization:TtlSeconds` (default 3600). Publication/retirement/template updates bump localization version/cache stamp and invalidate relevant keys; missing keys are never cached as plain text fallback without logging.

## 6. API and Admin UX

- API accepts `Accept-Language`/`X-Locale`; error response always has language-neutral `code` plus localized `message` and `correlationId`; validation `details` have field + code + localized message.
- Admin console has persistent language switcher (bn-BD/en), persists user preference via API, reloads localized labels/messages, formats dates/currency per locale, and supports Bangla-aware search. Angular unit tests and Playwright E2E cover key flows in both languages and preference persistence.
- Admin localization screen lists resources by module/key/locale/status, supports Draft/Published/Retired publish workflow, template preview and missing-key completeness view.

## 7. Tests and CI

- Unit tests: key completeness for `bn-BD` and `en`, fallback chain (request override > user > tenant default > en), stable error code + localized message, placeholder/plural validation, locale formatting UTC→Asia/Dhaka/BDT, Bangla numerals display-only, Unicode normalization/search, template rendering both locales, stored values unchanged.
- Integration tests: localization resources/templates publication/audit/invalidation, API localization headers/errors, UTF-8 CSV/XLSX round-trip Bangla, PDF text integrity, missing baseline key failure check, cache invalidation on publication.
- Playwright: language switcher and key admin/employee flows in Bangla and English, persisted user preference and localized error display.

BMAD agent: Winston
