# Security Review

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)
**Scope**: Architecture, API, data, background workers, cache, email, bulk files, legal rules, support access, audit, localization and secrets.
**References**: OWASP Multi-Tenant/Authorization/Authentication/Secrets Cheat Sheets, NIST RBAC, Security Baseline (enabled), AMD-01..AMD-05.

## 1. Threat Model and Trust Boundaries

Trust boundaries: browser/mobile/external API client ↔ API edge; API ↔ SQL Server 2022; API ↔ secret store/vault; dispatcher/worker ↔ database queue/provider adapter; file upload ↔ storage; tenant A ↔ tenant B; platform support ↔ tenant data; module ↔ core contracts; `agy` verifier ↔ official artifacts.

| Threat | Impact | Mitigation | Verification |
|---|---|---|---|
| Client spoofs TenantId header/payload | Cross-tenant read/write | Resolve tenant from authenticated membership/support grant; validate header match; EF filter + SQL Server RLS; 404 cross-tenant; cache/queue/storage/audit tenant-scoped | Unit/API integration tests, RLS tests, architecture review |
| Tenant A reads tenant B cache data | Data leakage | TenantId in every tenant cache key; platform namespace no tenant-private data; scoped loaders; tests | Cache unit/integration tests |
| Authorization bypass via UI/hidden routes or direct API | Privilege escalation | Every API/job/report/export enforces permission + 9 scopes + ABAC + approval limits/SoD/self-approval; route guards UI only | Authorization unit/API tests; admin boundary Playwright/API |
| Stolen/brute-forced credentials or refresh token replay | Account takeover | PBKDF2-HMAC-SHA256 with unique salt/high iterations; min 8-char password policy/common password block; lockout; short-lived JWT; rotating hashed refresh tokens with reuse detection/revocation; mandatory admin MFA; recovery anti-enumeration/hashed expiry tokens | Auth unit/API tests |
| Plaintext secret exposure (SMTP/API keys/MFA) | Provider compromise | DB stores only SecretReference metadata/masked hint; secret material in ISecretStore/vault only; never in logs/responses/cache/queue rows/git; rotation/revocation; redaction | Secret tests, secret scan, architecture tests |
| SQL injection | Database compromise | EF Core parameterized queries/validated LINQ; no raw concatenated input; migrations static | Code review/security tests |
| Stored/reflected XSS or template injection in admin/messages | Session compromise | Output encoding/security CSP; Angular escaping; templates validated placeholders/plural, no arbitrary code execution; CSP/X-Content-Type-Options/X-Frame-Options/Referrer-Policy/HSTS | Header tests, template tests |
| CSRF on bearer API | Unauthorized state change | Bearer tokens not cookies; strict CORS allowlist no wildcard on authenticated routes; SameSite guidance if cookies added | Header/CORS tests |
| Upload malware/oversized/disallowed file | Server compromise/storage abuse | MIME/extension allowlist, size limits, filename sanitization, tenant-scoped storage, malware-scan hook, safe content-disposition, authorization/audit | API tests |
| Bulk import file injection/DoS/tenant escalation | Data corruption/leak | 10MB/10,000-row limits, streaming, dry run, validation, idempotency, permission/tenant row checks, background thresholds, scan hook, error reports scoped | Bulk tests |
| Export download leakage | Data exposure | Permission/tenant/data-scope filtering, projection excludes secrets, hashed expiring one-time token, consumed/expiry, 404/403, audit; download token supported via `X-Download-Token` header and query-string `token` is redacted from access logs (`token=[REDACTED]`) with short one-time expiry | Export tests |
| Email duplicate/spoofing/provider cross-tenant credential use | Spam/embarrassment/credential leak | Queue-only, tenant/provider isolation, per-tenant secret reference, locks/leases/no duplicates, idempotency, rate limits, suppression, audited admin retry/cancel, redacted errors | Queue integration/architecture tests |
| Cache staleness serves stale authorization/legal/config | Security/compliance breach | Explicit TTL/invalidation/security stamps; never cache secrets/tokens; short auth TTL; multi-instance version checks/outbox; failure fallback not caching failures | Cache unit/integration/architecture tests |
| Audit tampering/repudiation | Compliance failure | Append-only hash-chained audit; restricted update/delete; chain verification; ≥90-day retention/legal hold; no secrets/PII minimization | Audit tests/tamper test |
| Legal rule tamper/undercut mandatory minimum | Regulatory/legal risk | Legal rule versions approval/legal-review control, immutable history, effective dating, mandatory-minimum validation naming rule/version, audit, qualified legal sign-off, disclaimer; no hardcoded rules | Legal tests/UAT |
| Support engineer permanent/broad access | Insider data exposure | Explicit purpose-scoped time-limited SupportAccessGrant approved and revocable; least privilege; grant-ID audit tagging; tenant history review; expiry/revocation 403 | Support access tests |
| Secrets/keys in git history/logs/images | Supply-chain exposure | `.gitignore`/`.env.example` placeholders, secret scanning, `.dockerignore` beside Dockerfiles, redacted structured logs, no real credentials; rotate if exposed | Secret scan/CI checks |
| Injection via webhook target URL/headers | SSRF/abuse | Validate HTTPS/allowlist/private IP restrictions at adapter; queued delivery/retry/audit; secrets by reference | Webhook tests/design review |
| Dependency vulnerabilities | Exploit | Pinned dependencies, `dotnet list package --vulnerable`, npm audit in CI/security evidence | CI/scanner evidence |
| Rate limit/auth brute-force/DoS | Availability | Login/recovery throttles/lockout; API/tenant/client rate limits 429 + Retry-After; payload limits; async bulk/queue; health | Tests/load notes |

## 2. Security Controls Implemented / Planned

- **Tenant isolation**: server membership validation, `TenantId` on tenant tables, EF global filter, SQL Server RLS session context, tenant-scoped cache/queue/storage/audit/export; cross-tenant 404.
- **Authentication**: PBKDF2-HMAC-SHA256; password min 8 chars/common blocklist; lockout/attempt counting; JWT access token expiry; rotating hashed refresh token sessions with reuse revocation; mandatory TOTP MFA for platform admin and tenant owner/administrator (tenant MFA policy applies standard users only); hashed single-use recovery/invitation tokens with expiry; generic recovery response; security event audit.
- **Authorization**: default-deny; explicit permissions; 9 data scopes; ABAC; approval limits/effective delegations; SoD/self-approval refusal; server-side checks on API/background/report/export; hidden UI not authorization; tests for 401/403/404/409/422/423/429.
- **Secrets**: `ISecretStore` abstraction; DB only SecretReferences; dev env/user secrets/in-memory dev store; production vault adapter; masked hint; rotation/revocation; no secrets in logs/cache/tests/prompts.
- **Email/content**: queue-only, data-protection for sensitive template data, masked error messages, safe preview, no secrets/credential logging; template placeholders validated; suppression/bounce.
- **API/web**: CSP, HSTS max-age >=31536000 on HTTPS, X-Content-Type-Options nosniff, X-Frame-Options DENY, Referrer-Policy, CORS allowlist (no wildcard authenticated), input validation, request size limits, upload validation, rate limiting, correlation IDs, safe error envelope with no stack traces.
- **Audit/observability**: hash-chained append-only events; redacted structured logs; ≥90-day retention; alerts on lockout, auth denial spikes, dispatcher stalled/backlog/dead-letter, cache anomalies; no sensitive payload logs.
- **Data governance**: retention policies, legal hold blocks deletion, tenant export packages exclude secrets/tokens, controlled audited deletion, Bangladesh data-residency preference.
- **Module/bulk security**: module manifest validation/permissions/entitlements; shared bulk framework limits/validation/idempotency/audit; upload scan hook; expiring download token hash.
- **Encryption at rest and TLS (SECURITY-01)**: SQL Server 2022 uses TDE/volume encryption for database, backups encrypted at rest, `IDocumentStorage`/object storage encrypted at rest, protected template/MFA data encrypted via data-protection/column protection, and cache never stores secrets. TLS 1.2+ is enforced in transit for HTTPS, SQL connections (`Encrypt=True` with TLS 1.2+ in non-development environments) and SMTP STARTTLS/TLS; production infrastructure checklist verifies TDE/backup encryption settings.
- **Supply chain (SECURITY-10)**: generate and retain SBOM/package inventory (`dotnet list package --include-transitive`, npm dependency tree), run dependency vulnerability scans (`dotnet list package --vulnerable`, `npm audit`), pin container base images to explicit version/digest tags (never `:latest`), add `.dockerignore` beside each Dockerfile and run secret scan in CI.
- **Secure development**: no secrets committed; `.env.example` placeholders; `.gitignore`/`.dockerignore`; typed commits/no AI co-author; dependency/secret scan; security tests in CI.

## 2.1 Security Baseline Compliance Summary

| Rule | Status | Evidence / disposition |
|---|---|---|
| SECURITY-01 | Compliant (design); runtime infra verification in Production Readiness | TDE/volume encryption + encrypted backups + storage encryption at rest; TLS 1.2+ for HTTPS/SQL/SMTP; secret store; cache no secrets |
| SECURITY-02 Input validation | Compliant | DTO validation, allowlists, size/MIME limits, parameterized EF |
| SECURITY-03 Output encoding/injection prevention | Compliant | Angular escaping, CSP, template placeholder validation, parameterized SQL |
| SECURITY-04 Security headers | Compliant | CSP, HSTS >=31536000, nosniff, X-Frame-Options DENY, Referrer-Policy |
| SECURITY-05 Authentication/session | Compliant | PBKDF2, lockout, JWT/refresh rotation, hashed tokens, mandatory admin MFA |
| SECURITY-06 Authorization | Compliant | Server-side RBAC + 9 scopes + ABAC + approval limits/SoD; cross-tenant 404 |
| SECURITY-07 Secrets management | Compliant | SecretReference/vault boundary; no secrets in DB/log/cache/queue/git; rotation/revocation |
| SECURITY-08 Error handling | Compliant | Stable error envelope, correlation ID, no stack traces/secrets |
| SECURITY-09 Logging/redaction | Compliant | Structured logs redacted; download token query redaction; >=90-day retention |
| SECURITY-10 Dependency/supply chain | Compliant (design); CI artifacts in Build/Test/Release | SBOM, vulnerability scans, pinned container base images/digests, `.dockerignore`, secret scan |
| SECURITY-11 Audit | Compliant | Hash-chained append-only events; verify; tamper alert |
| SECURITY-12 Password/MFA | Compliant | Min 8-char policy/common block, admin MFA mandatory, recovery anti-enumeration |
| SECURITY-13 Data protection/privacy | Compliant | Minimization, no secrets/PII in logs, protected sensitive templates |
| SECURITY-14 Retention/monitoring/alerts | Compliant | Retention policies/legal hold, >=90-day logs, security/queue/cache alerts |
| SECURITY-15 Backup/recovery/incident response | Compliant (design); verified in production readiness | Warm Standby DR target, backup/restore runbook, incident runbook, game-day/retrospective plan |

## 3. Residual Risks and Decisions

| Residual risk | Treatment |
|---|---|
| Legal rule parameter accuracy (seed content illustrative) | Seed rules remain `Draft`/`PendingLegalReview` with not-legal-advice disclaimer; qualified Bangladesh legal/compliance review sign-off required before production; tests use synthetic fixtures for approval transitions |
| Multi-instance cache staleness (IMemoryCache process-local) | Version-stamp keys + outbox/event invalidation or optional distributed adapter; short TTL for authorization/config; documented bounded staleness and runbook; production may adopt distributed adapter later |
| Payment/billing integration and full HR/Payroll execution out of scope | Deferred via D-11/AMD-01 contract boundary; no sensitive payment/PII data handled in this build |
| Production vault/object storage/SMTP providers are adapters | Dev/test use env/in-memory secret store, local storage, capture email transport; production adapters documented with secret-reference-only behavior and must be configured before go-live |
| Rate limiting distributed | In-memory rate limiter for single instance baseline; production multi-instance should use shared store/gateway; documented in readiness runbook |

## 4. Security Verification Plan

- Unit: password policy/hashing/lockout/MFA/recovery/invitation token/session reuse/self-approval/scope/ABAC/secrets never cached or logged/error redaction.
- Architecture: no SMTP elsewhere, cache confinement, dependency direction, no plaintext secret fields, no hardcoded user strings where feasible.
- Integration (real SQL Server): tenant cross-access 404, RLS, role/permission/ABAC enforcement, secret reference masking, upload/download auth, export token expiry, audit tamper detection, security headers/CORS, rate limit 429, support grant expiry/revocation.
- Playwright: platform/tenant admin boundary, route guards, language switch, sensitive values masked.
- CI/ops: secret scan, dependency scan, no secrets in git history, `.env.example` only; production readiness checklist includes legal sign-off and security review closure.

BMAD agent: Winston
