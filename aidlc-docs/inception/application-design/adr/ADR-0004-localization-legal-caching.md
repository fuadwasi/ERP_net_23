# ADR-0004: Bangladesh Labour-Law Framework, Multilingual Localization and Tenant-Safe Caching

**Status**: Accepted and locked by AMD-01, AMD-02, AMD-04 (D-27, D-28, D-30)
**Date**: 2026-12-15
**Decider**: Product Owner (binding amendments) with Winston (Architect)

## Context
ERP_net_23 targets Bangladesh enterprises. Legal rules, statutory documents, language and cached reference data must remain correct across locales/tenants and historical dates, without hardcoding legal parameters or leaking cross-tenant state.

## Decisions

### D-27 / AMD-01 Bangladesh jurisdiction and labour-law framework
- Default jurisdiction: country `BD`, currency `BDT`, timezone `Asia/Dhaka`, languages `bn-BD`/`en`; explicit versioned jurisdiction config; branches may have operational calendars while legal jurisdiction stays explicit.
- Legal rule sets/versions are data: jurisdiction, legal source/title (Bangladesh Labour Act 2006, Labour Rules 2015 as amended, minimum-wage determinations and applicable sector rules such as EPZ Labour Act 2019 where applicable), effective from/to dates, version, status (`Draft`/`PendingLegalReview`/`Approved`/`Retired`), legal-review reference, approver/time, structured parameters and bn-BD/en labels/templates. Coverage frames working hours/overtime, weekly/festival holidays, leave/maternity, wages/payment timing/minimum wage/deductions, employment records/registers/notices/forms, termination/separation, child-labour prohibitions, occupational safety/welfare, workers' compensation and industrial-relations/trade-union obligations relevant to an employer's HR system. Not legal advice.
- Approval requires legal review reference; missing reference returns 422 `LEGAL_REVIEW_REQUIRED`; approved versions immutable; changes create new version and retire previous by effective date; audit all changes; as-of resolution returns the version effective on date; historical transactions not overwritten.
- Tenant policy cannot undercut mandatory minimum: validation returns 422 `LEGAL_MINIMUM_VIOLATION` naming rule key/version; stricter permitted values accepted/audited; no hardcoded labour-law constants in core.
- Statutory calendars/holidays and templates/registers/notices/forms supported in bn-BD/en; statutory numbering/gap hooks exposed; `LegalReviewSignoffs` required before production; data-residency preference (Bangladesh) recorded/verified; HR/Payroll executes detailed rules via contracts in future module; Core ships no payroll logic.
- Tests/UAT cover effective dating, approval/legal review, minimum refusal, statutory calendar/holidays, statutory templates bn/en, numbering gap policy, audit/contract boundary and labour-law UAT scenario; qualified legal sign-off mandatory before production.

### D-28 / AMD-02 Multilanguage and localization
- Bangla `bn-BD` and English `en` first-class, extensible to more locales through module-owned versioned resources/templates (`LocalizationResources`, `NotificationTemplates`).
- Fallback: explicit request/UI locale → user preferred language → tenant default → English `en`; request/UI locale override supported; locale never changes stored dates/currency/legal values/accounting semantics.
- Scope: UI/navigation/help, validation/error messages (stable code + localized text), notifications, email templates, PDFs, reports, exports, admin screens and system documents; user-entered data not auto-translated.
- Templates keyed `TemplateKey + Locale + Version`, validated placeholders/plural, never concatenate untranslated fragments; queue snapshots recipient locale/template; publication/retirement audited and cache invalidated.
- Bangla Unicode NFC normalization, Bangla-aware collation/search, Bangla-capable embedded fonts for PDFs, UTF-8 CSV/XLSX round-trip; optional Bangla numeral display; BDT/Asia/Dhaka formatting; missing baseline key fails tests/build check; no hardcoded user-visible strings; Playwright bilingual flows.

### D-30 / AMD-04 In-memory caching
- `ICacheService` cache-aside abstraction over `IMemoryCache`; direct `IMemoryCache` usage confined to caching implementation by architecture test; optional distributed adapter later without caller changes.
- Tenant keys `tenant:{tenantId}:{feature}:{key}:v{version}`; platform-global `platform:{feature}:{key}:v{version}` with no tenant-private data; cached queries preserve tenant/filter scope.
- Candidates: localization resources/templates, module manifests/navigation, tenant metadata/domains, resolved configuration, entitlements, permission catalog/roles/auth data, non-secret email metadata/templates, formatting/jurisdiction lookups, organization tree, static lookups. Never cache secrets/tokens/one-time tokens/mutable transactional state; auth decisions only with versioning/short TTL.
- Explicit TTL/toggles/`MaxEntries`/`DefaultTtlSeconds` canonical keys; invalidation service bumps `CacheVersionStamps`/clears keys on tenant lifecycle/config/role-permission/security-stamp/localization/template publication/org/entitlement changes; single-flight; failure fallback not caching failures; bounded size; metrics no sensitive payloads; multi-instance coherence via version-stamped keys + outbox/event invalidation or optional distributed adapter with documented staleness bound.
- Tests prove hit avoids repository/DB call, miss populates, TTL/toggle/invalidation, disabled/failure fallback, single-flight, size bound, tenant isolation, no secrets, metrics, multi-instance version check; integration/benchmark records ≥90% hit/zero repeated DB call.

## Consequences
Legal rules are data/contracts requiring qualified legal sign-off; localization resources/templates are versioned data; caching is safe by construction and never a source of truth for secrets or transactional state.

BMAD agent: Winston
