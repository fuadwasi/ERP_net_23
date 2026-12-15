# Build and Test Summary

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Date**: 2026-12-15
**Branch**: `release/erp-core-v1`
**Status**: Build and Test suites executed and passing on local environment; external legal sign-off and `agy` pre-release sweep tracked separately (see below).

## Results
| Suite | Command | Result |
|---|---|---|
| .NET build | `dotnet build Erp.slnx` | Build succeeded, **0 warnings, 0 errors** |
| Unit tests | `dotnet test tests/Erp.UnitTests/Erp.UnitTests.csproj` | **22 passed**, 0 failed, 0 skipped |
| Architecture tests | `dotnet test tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj` | **13 passed**, 0 failed, 0 skipped |
| API/integration tests | `dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj` | **92 passed**, 0 failed, 0 skipped (real SQL Server) |
| .NET format | `dotnet format Erp.slnx --verify-no-changes` | Clean (exit 0) |
| Backend coverage | `dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj --settings coverlet.runsettings --collect:"XPlat Code Coverage"` | API suite overall **92.93% line / 63.52% branch** (6,183 lines); Api 96.44%, Application 92.10%, Domain 99.20%, Infrastructure 89.09%. Excludes EF generated migrations and generated OpenAPI XML-comment source via `coverlet.runsettings` |
| Angular unit tests | `cd web && npm test -- --watch=false --coverage` | **18 passed**; statements 91.60%, branches 77.65%, functions 80.95%, lines 96.42% (3 test files) |
| Angular lint/format/build | `cd web && npm run lint`, `npm run format:check`, `npm run build` | All clean/passed |
| Playwright E2E | `cd e2e && npx playwright test` | **4 passed** Chromium (sign-in/dashboard, Bangla/English switch persisted, platform route denial, localized error) |
| E2E lint/format | `cd e2e && npm run lint`, `npm run format:check` | Clean |
| Dependency scan (.NET) | `dotnet list Erp.slnx package --vulnerable --include-transitive` | No vulnerable packages |
| Dependency scan (npm) | `npm audit --audit-level=high` in web and e2e | 0 vulnerabilities |
| Secret scan | `git ls-files` check for `.env`/key/cert files; grep private key/AWS key markers | 0 tracked secret files, 0 private-key hits |
| OpenAPI export | live `/openapi/v1.json` converted to `docs/api/openapi.yaml` | 134 paths committed; contract from running API |

## Coverage floor assessment
- Approved floor: API/domain line coverage >= 80%; console coverage >= 65%.
- API suite overall line coverage 92.93% and package line coverage Api 96.44% / Application 92.10% / Domain 99.20% / Infrastructure 89.09% -> **floor met**. Branch coverage is reported (63.52%) for transparency; the approved floor is on line coverage. Excluding only generated EF migrations and generated OpenAPI doc-comment source is documented in `coverlet.runsettings`; generated infrastructure migrations are not hand-written logic.
- Console lines 96.42%, statements 91.60%, branches 77.65%, functions 80.95% -> **floor met**.

## Evidence and artifacts
- Raw Cobertura XML generated under ignored `artifacts/coverage/` (not committed due size); summary numbers above and reproducible commands are recorded here.
- OpenAPI: `docs/api/openapi.yaml` (134 paths, including tenant legal-document-requirements endpoints).
- Runbooks and production readiness: `aidlc-docs/operations/`.
- `agy` evidence: `aidlc-docs/reviews/agy/` and `aidlc-docs/reviews/agy/issue-log.md`.
- BMAD review of test evidence: `aidlc-docs/reviews/bmad-review-build-and-test.md`.

## Known limitations / environment notes (honest)
1. **Docker/WSL unavailable locally**: `docker compose` SQL Server container could not run (stuck `Created`), and `make` is not installed on this Windows workstation. Dockerfiles/compose/Makefile/CI workflow are provided; local verification used the installed SQL Server 2025 Developer service via Windows auth and direct npm/dotnet commands. CI workflow uses a SQL Server 2022 service container on GitHub Actions.
2. **Email transport in this scope**: capture adapter (`CaptureEmailProviderAdapter`) is the provider adapter for local/tests; tenant provider configuration/secret resolution and dispatcher claim/retry logic are implemented/tested, but no real external SMTP gateway was contacted (by design, no real credentials supplied). SMTP/provider integration remains behind `IEmailProviderAdapter`.
3. **Legal sign-off**: qualified Bangladesh legal/compliance sign-off for production legal rule packs is an external human prerequisite and has not been provided here; seeded rules remain Draft/PendingLegalReview and disclaimers state rule content is not legal advice.
4. **Performance**: baseline health latency and suite timings measured locally; no production-scale load/soak/DR restore test was executed on this workstation (instructions provided in `performance-test-instructions.md`).

BMAD agent: Amelia
