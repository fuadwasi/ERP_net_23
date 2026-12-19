# CRM Security Review

**Author:** Winston (System Architect, BMAD)  **Date:** 2026-12-19
**Status:** Design batch draft for `bmad-review`/`agy` verification

## Threats & Controls
- **Cross-tenant leakage:** every CRM table TenantId + EF query filter + SQL Server RLS filter/block predicate; tenant context from authenticated session/membership, never untrusted client header/body; cross-tenant IDs return 404; background expiry/report/dashboard/demo seed explicitly sets per-record tenant context; tests DEMO vs DEMO2 across all routes/PDF/audit/dashboard/export.
- **Broken authorization/ownership:** server-side permission + ownership check on every route/job/report/export/PDF; Salesperson own only; Director all tenant; Admin reference/settings no deal access; ownership failures 404 anti-enumeration; role failures 403; generic tenant admin no automatic deal access; SoD no self-approval by default; module entitlement gate; no UI-only enforcement.
- **State/price tampering:** server computes totals/prices; client unit price/total ignored/rejected; snapshots immutable; sent/final immutable; approval bound to content hash; concurrent send/edit/accept/Lost protected by transaction/deal lock/RowVersion; atomic rollback; manual Won impossible.
- **Idempotency/replay:** 30-day scoped keys prevent double send/win/email/audit; same key different request 409 conflict; unique DB constraint; expired cleanup.
- **Input/validation/injection:** parameterized EF/SQL; strict validation 422 field-level; enum whitelist; length limits; no stack traces; CSV/XLSX import validation/file-size/type/UTF-8/Bangla safety; safe PDF rendering (no raw HTML injection); HTML encode template data; CORS allowlist/HTTPS/security headers/rate limits inherited from platform.
- **Secrets/privacy:** no SMTP passwords/tokens in source/config tables/logs/queue/cache; existing `SecretReference`/email queue; CRM doesn't handle SMTP credentials; logs include no customer PII beyond name/contact; no real personal data in seed; credentials only gitignored `CREDENTIALS.md`; demo endpoint guarded environment/permission/backup; no secrets/course material/reports committed.
- **PDF/evidence/audit authorization:** authorized owner/Director; cross-owner/tenant 404; evidence file via core document storage/authorized route; audit append-only via core chain; no update/delete endpoints; correlation ID; tamper-evident.
- **Cache risks:** tenant-scoped versioned keys only; safe low-churn metadata only; never deals/quotes/approvals/evidence/PDF/PII/secrets; explicit TTL/invalidation on writes; cross-tenant/no-stale tests; direct IMemoryCache confined.
- **Email/outbox:** queued-only in same transaction; no direct SMTP/provider references; dispatcher tenant-isolated/retry/dead-letter; localized templates/idempotency dedupe.
- **Dependency/supply chain & release:** dependency vulnerability checks (`dotnet list ... --vulnerable`, `npm audit`), no secrets in git history, clean-clone reproducibility, small typed commits/no AI co-author, guarded demo data disabled by default in production.

## Verification
Unit security policy tests; architecture tests (module/dependency/no-SMTP/cache confinement/RLS/migration parity/no hardcoded strings); real SQL API tests for 401/403/404/422/409/tenant/owner matrix on every route; concurrency/rollback/idempotency tests; PDF/audit/outbox authorization tests; dependency/secret scans; live test-server black-box report.

BMAD agent: Winston
