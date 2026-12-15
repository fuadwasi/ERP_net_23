# Architecture Test Instructions

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Suite**: `tests/Erp.ArchitectureTests` (xUnit + reflection/source scanning)
**Command**: `dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj`
**Verified result**: **13 passed, 0 failed, 0 skipped** (1s)

## Guardrails enforced
1. Dependency direction: `Erp.Domain`/`Erp.Application` have no references to Infrastructure/API/EF Core/SqlServer/AspNetCore; Application assembly references neither EF Core nor Infrastructure/API.
2. No `DbContext` leakage into API types/members or API source files; no `DbContext`/EF/`IMemoryCache` in Application source.
3. No direct SMTP/provider SDK references (`SmtpClient`, `MailKit`, `System.Net.Mail`, `FluentEmail`) anywhere in `src/` except the approved adapter `EmailInfrastructure.cs`.
4. SQL Server/database access is confined to Infrastructure; repositories do not leak generic `IRepository<T>`/`IQueryable`.
5. Direct `IMemoryCache` usage is confined to the caching implementation (`MemoryCacheService`/DI registration) and no hardcoded user-visible strings/labour-law constants are found by source scan.
6. Repository/Unit of Work boundaries present; module manifest includes localization locales (including `bn-BD`/`en`) and legal-policy hooks.
7. Unit tests touch no external dependency (reference and source scan).
8. Secret model screening: no plaintext secret/password/value properties on secret reference/provider/queue model surfaces; hashed/protected/masked fields only.
9. Data model inventory check: email queue, delivery attempts, localization resources, legal rule sets/versions/calendars, cache version stamps and support access tables exist.
10. Module contract and SOLID/repository rules; no module registration bypass of core manifest.
11. Legal contract interfaces (`IStatutoryCalendarProvider`, `IStatutoryTemplateProvider`, `ILegalMinimumPolicyValidator`) implemented by `LegalService`, and required cache candidates reference `ICacheService.GetOrCreateAsync`.

## Source scanning exclusions
- `bin/`, `obj/` and EF `Migrations/` are excluded from source scans as generated/build artifacts.

BMAD agent: Amelia
