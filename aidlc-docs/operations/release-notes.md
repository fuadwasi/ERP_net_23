# Release Notes - ERP Core Platform v1.0.0

**Release date**: 2026-12-16
**Branch/tag**: `release/erp-core-v1` merged to `main` (`--no-ff`, merge commit `1ea6210`); release tag `v1.0.0`. Build and Test / Release Readiness gates approved 2026-12-16 after final pre-release `agy` closure PASS (`20261216-0005-prerelease-final3.md`).

## Highlights
- Multi-tenant ERP Core Platform (ASP.NET Core .NET 10, EF Core, SQL Server 2022 target) with 60-table schema, tenant query filters and SQL Server RLS, comprehensive service/API surface (134 OpenAPI paths) and seed data.
- Identity/authentication: PBKDF2, JWT/refresh session families, mandatory admin MFA, recovery/invitations queued via email, user lifecycle, tenant memberships.
- Organization/effective dating, roles/permissions/9 data scopes/approval limits/delegations/ABAC, configurations/versioning/secret references.
- Database-queued email with scheduled dispatcher (default 60 seconds configurable), SQL lease-safe claim/priority, retry/backoff/dead-letter/suppression/attempts/admin audit and provider credential isolation.
- Bangla (`bn-BD`) and English (`en`) localization resources/templates/errors/UI/PDF with embedded Noto Sans Bengali font and completeness checks.
- Bangladesh jurisdiction/labour-law framework: versioned effective-dated legal rule sets, legal review approval/signoff/disclaimer, mandatory minimum enforcement, statutory calendars/templates/numbering hooks; seeded rules remain Draft/PendingLegalReview pending qualified legal sign-off.
- Audit hash-chain/tamper verification, retention/legal hold/exports with single-use expiring download tokens, support access grants with expiry/revocation/audit.
- Workflow multi-level approvals/self-approval refusal, documents versioning/legal hold, concurrency-safe numbering, scheduled jobs with retry/history/cancel.
- API clients/scoped hashed secrets/rotation, webhooks, entitlements, Bangla/English search, in-app notifications, modules manifest registry, bulk CSV/XLSX import/export with dry-run/modes/background/idempotency/cancellation/localized error reports.
- Tenant-safe `ICacheService`/`IMemoryCache` versioned caching with per-feature toggles/TTL, single-flight, metrics, invalidation and no-secret guards.
- Angular standalone admin console with bilingual sign-in/dashboard/guards, unit tests, and Playwright E2E flows.

## Verification summary
- 22 unit + 13 architecture + 92 API/integration tests passed; 18 Angular tests; 4 Playwright tests passed; build 0 warnings/errors; coverage floors met (API suite 92.93% line, Angular lines 96.42%); lint/format/dependency scans clean.

## Known limitations / prerequisites
- Docker/WSL and `make` unavailable on build workstation: Dockerfiles, compose, Makefile and GitHub Actions CI are committed but not executed locally.
- Legal/compliance sign-off for production rule packs is an external prerequisite.
- In-memory secret store and capture email adapter are reference implementations; bind external secret manager and real SMTP/provider adapter for production.
- Backup/restore drill, production-scale load/DR test and pre-release `agy` sweep status are recorded in `release-checklist.md`/`issue-log.md`. Pre-release sweep findings AGY-063..AGY-083 were fixed and submitted to re-verification.

BMAD agent: Winston
