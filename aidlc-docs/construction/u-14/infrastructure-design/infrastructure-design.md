# U-14 Infrastructure Design - In-memory caching foundation

**Unit**: U-14 - In-memory caching foundation
**Date**: 2026-12-15

## Persistence and Schema
- EF Core SQL Server DbContext with table-per-entity mapping, tenant global query filters, SQL Server RLS policies, and an initial migration (`20261215155955_InitialCreate`) covering all 60 tables.
- Repositories implement Application interfaces and use `IUnitOfWork`/`ErpDbContext` boundary rules; generic repositories or `IQueryable` leakage are not used.
- Seeding (`DbSeeder`) creates platform roles, permissions, Bangladesh jurisdiction defaults, `bn-BD`/`en` localization resources and templates, plans, and baseline reference data; seeded legal rule packs remain Draft/PendingLegalReview until approved with a legal review reference.

## Files and Components
src/Erp.Infrastructure/Services/SecurityAndCacheServices.cs; src/Erp.Application/Policies.cs (CacheKeyPolicy); src/Erp.Application/Abstractions.cs; src/Erp.Infrastructure/Persistence/Repositories.cs (CacheVersionRepository)

## Configuration and Deployment
- Required configuration via environment/secret references: connection string (`ConnectionStrings:Default` or `ERPNET_DB_CONNECTION`), `Jwt:SigningKey`/`ERPNET_JWT_SIGNING_KEY`, `Seed:*`, `Communication:EmailQueue:*` (`DispatchIntervalSeconds` default 60), `Platform:Cache:*`, `Platform:Jurisdiction:*`, `Platform:Localization:*`, `Storage:LocalPath`.
- API and web are container-ready (`src/Erp.Api/Dockerfile`, `web/Dockerfile`, `docker-compose.yml` with pinned SQL Server 2022 image); local/test execution may use an installed SQL Server instance when Docker Linux containers are unavailable.
- Deployment evidence: `docs/api/openapi.yaml` (committed OpenAPI 3 contract), `Makefile` single-command interface, CI workflow `.github/workflows/ci.yml`.

BMAD agent: Amelia
