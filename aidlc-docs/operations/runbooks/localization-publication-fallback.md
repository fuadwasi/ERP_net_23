# Runbook: Localization Resource/Template Publication and Fallback

**Controls**: bn-BD and English (`en`) are first-class; resolution order request locale -> user preference -> tenant default -> English fallback (unsupported locale falls back along chain). Errors use stable codes plus localized messages.
1. Create/update draft resource `POST /api/v1/localization/resources` for both `bn-BD` and `en` with module/key/text (UTF-8 Bangla preserved).
2. Publish each: `POST /api/v1/localization/resources/{id}/publish`; writes invalidate localization cache namespace.
3. Run completeness check `GET /api/v1/localization/check`; it must report `complete=true` (fails if any baseline key lacks a published locale). CI/Playwright tests include missing-key check.
4. Templates: create with `{{placeholder}}` only (plural token `{{plural}}` invalid -> 422 stable `TEMPLATE_PLACEHOLDER_INVALID`), publish `POST /api/v1/communications/templates/{id}/publish` (cache invalidation); email queue snapshots locale at enqueue.
5. Retire obsolete resources `POST .../{id}/retire` (audited, cache invalidated); keep fallback resource until new key published.
6. Rollback: re-publish previous version/content or revert resource to published state; verify via `GET /api/v1/localization/resolve?key=...&locale=bn-BD|en` and UI Playwright language smoke.
7. Static guard: no hardcoded user-visible strings (architecture test); Bangla PDF uses embedded Noto Sans Bengali font.

BMAD agent: Winston
