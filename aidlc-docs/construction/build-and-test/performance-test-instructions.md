# Performance and Resilience Test Instructions

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Date**: 2026-12-15

## Baseline targets (from SRS/design NFRs)
- Health liveness/readiness: low-millisecond readiness on local SQL Server; readiness must return non-200 when database is unavailable.
- Tenant-scoped reads and configuration/localization/legal resolution: cache hit path makes zero repository/database calls; misses populate with bounded TTL/eviction.
- Email queue enqueue/request path: database insert only, no SMTP/network wait in request path; dispatcher default 60-second interval configurable, lease/claim safe, retry/backoff/dead-letter with metrics.
- Bulk import/export: streaming validation, threshold >500 rows runs via background worker without blocking request; 505-row import reported as background and completes asynchronously.

## Measured local baseline (2026-12-15)
Environment: Windows 11, local .NET 10 API, local SQL Server Developer (Windows auth), sequential requests from PowerShell `HttpClient` against `http://localhost:5082`:
| Endpoint | Requests | Average | P95 | Max |
|---|---|---|---|---|
| `GET /health` (liveness) | 100 | 0.46 ms | 0.44 ms | 12.00 ms |
| `GET /health/ready` (DB readiness) | 100 | 2.02 ms | 1.94 ms | 49.74 ms |

Representative suite timings (single run on local machine):
- API/integration suite 92 tests (real SQL Server): ~22-70 s total (~0.24-0.76 s average per test including provisioning/emails/imports/PDF).
- Cache hit evidence: `SecurityAndCacheIsolationTests.Cache_WhenRealDbValueChanges_ReturnsCachedValueUntilVersionInvalidated` shows a cached localization read serves the old value after a direct DB update (zero repository/DB read on hit); publishing bumps the version and the next read reloads the new DB value. Repeated cached reads therefore avoid DB calls within TTL/version (observed cache hit/miss/eviction metrics in `CacheServiceTests`).
- Angular unit tests (18): ~1.9 s; production build ~1.9 s.
- Playwright E2E (4 tests, Chromium, full API + Angular startup): ~14.2 s.

## How to reproduce performance checks
```powershell
# Start API against a local/dev database (see build-instructions.md)
dotnet run --project src/Erp.Api --urls http://localhost:5080
# In another shell measure health/readiness or exercise endpoints with a load tool of choice
```
- Verify cache hit metrics via `GET /metrics` (`cache` counters) and email queue metrics (`emailQueue` counters / health payload).
- Run bulk import API tests to observe 505-row background threshold and localized error report timings.
- For production scale, run a dedicated load test (k6/JMeter) against staging with representative datasets, and execute backup/restore DR drills; these are not claimed as executed on this workstation.

## Resilience evidence
- Email dispatcher SQL claim query uses `UPDLOCK, READPAST` + lease expiry (`LockLeaseExpiresAtUtc`) and priority ordering (`Priority DESC, AvailableAtUtc ASC`); concurrent dispatcher test verifies no duplicate delivery and priority order.
- Cache failure path falls back to loader and records `fail` metric; version stamps provide multi-instance invalidation coherence on next read.
- Import background worker handles >500-row batches; cancellation endpoint transitions queued batch to `Cancelled`.
- Health/readiness and metrics endpoints verified in `CoreSmokeTests.Ops_WhenRunning_HealthReadinessAndMetricsReportServiceState`.

BMAD agent: Amelia
