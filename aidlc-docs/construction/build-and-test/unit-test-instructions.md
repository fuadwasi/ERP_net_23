# Unit Test Instructions

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Suite**: `tests/Erp.UnitTests` (xUnit, .NET 10)
**Command**: `dotnet test tests/Erp.UnitTests/Erp.UnitTests.csproj`
**Verified result**: **22 passed, 0 failed, 0 skipped** (1s)

## Purity guarantees
- Unit tests reference only `Erp.Domain` and `Erp.Application`; no EF Core/SQL Server/AspNetCore packages and no `HttpClient`, `SqlConnection`, `SmtpClient`, `ErpDbContext` or file I/O (enforced by `ArchitectureTests.UnitTests_WhenExecuted_TouchNoExternalDependency`).
- Deterministic domain/policy functions and pure services are tested directly with fakes/input values; no real clock dependency is used in business-rule assertions.

## Coverage of business rules (`tests/Erp.UnitTests/PolicyTests.cs`)
- Password policy validation (length/common password/digit requirements).
- Localization locale resolution and fallback chain (request -> user -> tenant -> English); Bangla formatting/numerals and stored value immutability; Bangla search normalization/Unicode; template placeholder/plural validation and Bangla rendering.
- Bangladesh legal-rule policy: approved/effective-dated version resolution, Draft/PendingLegalReview exclusion, mandatory minimum undercut rejection with rule key/version, stricter tenant values allowed, missing minimum caveat.
- Email retry policy: transient retry/backoff/max attempts computation with bounded jitter.
- Cache key policy: tenant-scoped versioned keys, platform namespace, tenant isolation, feature TTL resolution, secret-key rejection.
- Security policy: secret-like model property screening, admin MFA requirement, TOTP code generation/validation and wrong-code rejection.
- Domain defaults: nine data scopes and Bangladesh jurisdiction defaults (`BD`, `BDT`, `Asia/Dhaka`, `bn-BD`, `en`); idempotency conflict error code.

## Additional in-process cache behavior tests
`ApiTests.CacheServiceTests` (12 tests in `tests/Erp.ApiTests`) exercise `MemoryCacheService` in-process with `MemoryCache` + `ConfigurationBuilder` and no database/network/FS/SMTP: hit/miss/loader call count, tenant isolation, version invalidation, disabled/feature-toggle bypass, loader failure not cached, single-flight fill, max-entry eviction, secret key/value rejection, platform namespace separation, metrics.

BMAD agent: Amelia
