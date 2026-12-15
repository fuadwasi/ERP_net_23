# Engineering Standards

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)

## 1. SOLID and Layering Rules

- **Single Responsibility**: endpoints/controllers translate HTTP only; application services orchestrate one use case; repositories persist/query one aggregate root; domain entities/value objects hold domain invariants; infrastructure adapters implement one external concern (EF Core, IMemoryCache, email provider, secret store, storage, parser).
- **Open/Closed**: extend via module manifest contracts, new import types, provider adapters, legal-rule data and feature definitions—not by editing core switch statements or another module's internals.
- **Liskov**: adapters fully honor interfaces; no NotImplemented surprise paths on used contracts.
- **Interface Segregation**: focused interfaces (`ITenantRepository`, `ICommunicationService`, `ICacheService`, `ISecretStore`, `ILegalRuleProvider`, `IModuleRegistry`, `IBulkImportFramework`) rather than one broad service.
- **Dependency Inversion**: Domain and Application define abstractions; Infrastructure implements them; API wires composition root. Domain/Application projects must not reference EF Core, Infrastructure, API or HTTP types.
- **Dependency direction**: `Erp.Api -> Erp.Application -> Erp.Domain`; `Erp.Infrastructure -> Erp.Application -> Erp.Domain`; `Erp.Api -> Erp.Infrastructure` only at composition root (`Program.cs`/DI registration). No `DbContext` in API endpoints/controllers, domain entities or application services.

## 2. Repository Pattern and Unit of Work

- One repository interface per aggregate root with explicit methods returning domain aggregates/projections; no generic `IRepository<T>` exposing `IQueryable` or EF types; no business rules in repositories.
- EF Core implementations live only in `Erp.Infrastructure`; query filters + SQL Server RLS preserve tenant scope; repositories never bypass tenant context for tenant entities.
- Unit of Work owns transaction boundaries at the use-case level (`BeginTransaction`/`Commit`/`Rollback`/`SaveChanges`), including business change + `EmailQueueMessages` insert + `AuditEvents` append atomicity where consistency matters.
- Query projections/specifications are allowed for reads; repositories enforce tenant filters and avoid N+1.

## 3. Module Contract and Boundaries

- Every module (built-in or future) registers a manifest through `IModuleRegistry`: module ID, display name, version, core compatibility range, permissions, navigation, configuration definitions, versioned `bn-BD`/`en` localization metadata, legal-policy metadata where relevant, jobs, events, migrations, entitlement hooks and data ownership.
- Cross-module interaction uses contracts/events only; no direct `DbContext` or internal type access; module isolation verified by architecture tests.
- Module enablement requires tenant entitlement; feature flags never replace server-side authorization.

## 4. Testing and Quality Floors

- **Mandatory pure unit tests** for every story, business rule, edge case and acceptance criterion, named `Method_WhenCondition_ExpectOutcome`; use fakes/abstractions and time abstraction; unit tests never touch database, network, file system, SMTP or real clock.
- **Architecture tests** enforce: dependency direction (Domain/Application do not reference Infrastructure/API/EF Core); API does not depend on `DbContext`; repository implementations in Infrastructure; application services depend on repository/UoW interfaces; no generic `IRepository<T>` leaking `IQueryable`; only caching implementation references `IMemoryCache`; only email provider adapter references SMTP/provider libraries (`SmtpClient`, MailKit/provider SDK); module manifest completeness/no cross-module internals; no hardcoded user-visible strings in UI/API source where feasible.
- **Integration/API tests** run against real SQL Server 2022 via Docker Compose (never EF InMemory): migrations/seed, RLS, tenant isolation 404, REST auth 401/403/409/422/423/429, idempotency, email queue enqueue-not-sent/default 60s/override interval/due-priority/locks/no duplicates/retry-backoff/dead-letter/attempts/suppression/provider isolation/admin audit, cache hit avoids repository/DB call/invalidation/tenant isolation/no secrets/single-flight/TTL/toggles/multi-instance version check, legal rule effective dating/approval/minimum refusal/statutory calendar/templates/numbering hooks, bulk import/export modes/dry run/background/errors/expiring downloads/audit.
- **Angular unit tests** and **Playwright E2E** cover key admin/tenant flows in Bangla and English, route guards, language persistence and localized error display.
- **Coverage**: API/domain line coverage at least 80%; Angular console coverage at least 65% (stricter project floor allowed); every acceptance criterion/edge case mapped to a named passing test.
- **Quality**: zero compiler warnings; zero linter findings; never disable linter rules to hide findings; `dotnet format --verify-no-changes`, `npm run lint`, `npm run format:check` clean.

## 5. Amendment-Specific Rules

- **No direct SMTP (AMD-03)**: no request path, module, controller, application service or domain type references `SmtpClient`, MailKit or provider SDK; all email uses `ICommunicationService` queue; only infrastructure email adapter may use provider libraries; architecture test enforces.
- **Queued email delivery**: all email rows include tenant/recipient/sender/template/locale/version/status/priority/schedule/attempts/locks/idempotency/correlation/rowversion; dispatcher default 60 seconds configurable via validated `Communication:EmailQueue:*`, runtime interval re-read; locks/leases prevent duplicates; retries/backoff/jitter/dead-letter; attempts/suppression; audited admin ops; metrics/alerts/retention cleanup.
- **Localization (AMD-02)**: all user-visible strings from module-owned versioned `bn-BD`/`en` resources/templates; resolution explicit request/UI locale → user preference → tenant default → English fallback; stable error code plus localized message; no hardcoded user-visible strings; placeholder/plural validation; Bangla Unicode normalization/collation/search/fonts; optional Bangla numerals; UTF-8 CSV/XLSX/PDF integrity; missing baseline key fails tests/build check; locale never changes stored meaning.
- **Bangladesh labour-law/jurisdiction (AMD-01)**: legal rules are data, versioned/effective-dated/approval/legal-review controlled (`Draft`/`PendingLegalReview`/`Approved`/`Retired`), never overwritten; historical resolution by effective date; tenant setting cannot undercut mandatory legal minimum (422 names rule/version); statutory calendars/templates/registers/notices in bn-BD/en; statutory numbering/gap hooks; qualified legal review sign-off required; not-legal-advice disclaimer; HR/Payroll executes detailed rules via contracts, core contains no hardcoded labour-law constants or payroll calculations.
- **Caching (AMD-04)**: application depends on `ICacheService`; direct `IMemoryCache` confined to caching implementation; tenant-scoped versioned keys and `platform:` namespace; explicit TTL/per-feature toggles/size bounds; invalidation service on writes/publications/security stamp/tenant lifecycle; single-flight; failure fallback; never cache secrets/tokens/transactional state; metrics without sensitive payloads; multi-instance coherence via version stamps/outbox invalidation/optional distributed adapter with documented staleness bound.
- **Support access**: explicit time-limited revocable purpose-scoped grant with approver/audit and tenant history; tenant admin never platform admin.
- **Audit**: append-only hash-chained events; no secrets/PII minimization; chain verification detects tamper; retention/legal hold/export/deletion audited.
- **`agy` verification (AMD-05)**: after each BMAD batch run print-mode `agy`, save command/prompt/raw output under `aidlc-docs/reviews/agy/`, log `AGY-xxx` in `issue-log.md`, fix valid Blocking/Major and re-verify; Minor fixed or PO-accepted with rationale; false positives cited; no gate with unresolved valid finding absent documented waiver; pre-release sweep mandatory.
- **Secrets**: no password, key, token or real SMTP credential in source, DB readable columns, logs, cache, images or git history; secret references only; dev/test placeholders/env; `.env.example` only.
- **Assessment/commit hygiene**: typed commits (`feat`/`fix`/`refactor`/`docs`/`test`/`chore`), no AI tool co-author, never commit `.env`, locks/caches; commit `.agents/rules/`/`.agents/skills/` per pipeline; `.dockerignore` beside Dockerfiles; no `docs/` extra docs in public release except `docs/api/openapi.yaml` after archival.

## 6. Naming and API/Error Conventions

- .NET/c# PascalCase types/members; async suffix `Async`; UTC fields end `Utc`; dates use `DateOnly` for effective dates; SQL tables plural `PascalCase`; indexes `IX_Table_Columns`; unique constraints `UQ_Table_Columns`.
- REST paths `/api/v1/{resource}`; JSON camelCase; paging `{items, page, pageSize, totalCount}`; stable error body `{code, message, details, correlationId}`; errors 400/401/403/404/409/413/415/422/423/429; idempotency header `Idempotency-Key`; correlation header `X-Correlation-Id`; locale headers `Accept-Language`/`X-Locale`.
- Migrations versioned and committed; seed uses deterministic IDs/keys and no real secrets.

BMAD agent: Winston
