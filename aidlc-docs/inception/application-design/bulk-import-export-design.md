# Bulk Import/Export Design

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)
**Requirements**: BR-21, F-21, F-23, FR-IMP-01..04, FR-DOC-02, D-24, D-25, AMD-02, AMD-04

## 1. Shared Framework Boundary

One shared bulk import/export framework serves all modules. A module supplies only its import type definition: localized CSV/XLSX template headers, row mapper, validators (field/row/business/permission/tenant rules), permission codes, export projection, and error messages (stable codes/localized text). Modules must not build separate file upload/parse/commit/export pipelines.

Core registers built-in import/export types:
- `users` (platform/tenant user invitation/creation import)
- `organization-units` (business units/branches/departments/teams import)

## 2. Formats, Limits and Parsing

| Aspect | Rule |
|---|---|
| Import formats | CSV (UTF-8, BOM-aware) and XLSX (OpenXML; UTF-8/Bangla text preserved) |
| Export formats | CSV (UTF-8 BOM optional) and XLSX |
| Max upload size | 10 MB default (configurable/validated; exceed returns 413/422) |
| Max rows | 10,000 rows per import default (exceed returns 413/422) |
| Background threshold | More than 500 rows runs as a background job with progress/status; <=500 validates/commits synchronously |
| Parsing | Streaming row iteration; locale-aware text/boolean/date/number parsing; required headers; unknown/missing columns reported; Bangla Unicode normalized/preserved |
| Dry run | `dryRun=true` validates all rows and returns counts/errors without writing business data or error export side effects (preview only) |
| Modes | `AllOrNothing` commits zero rows if any row invalid/unauthorized; `PartialSuccess` commits valid rows and records invalid row/field errors |
| Idempotency | `Idempotency-Key` required/recommended on import submit; same key+hash replays batch; same key different payload returns 409 |
| Cancellation | Authorized user can cancel queued/in-progress batch; committed rows remain only for PartialSuccess; status Cancelled audited |
| Retry | Background job retries transient infrastructure failures with backoff/idempotency; permanent validation failures do not retry business commit |

## 3. Import Flow

1. Authorized user downloads localized template for import type in chosen locale (`bn-BD`/`en`) via template endpoint.
2. User uploads CSV/XLSX with optional `dryRun`, `mode`, `Idempotency-Key`, `Accept-Language`/`X-Locale`.
3. API validates content type/extension/size, MIME allowlist and malware-scan hook, tenant context, permission `import.{type}` and operation authorization.
4. Framework creates `ImportBatches` row (tenant-scoped, status Validating/Queued/Processing/Completed/PartiallyCompleted/Failed/Cancelled) and streams parse rows into `ImportRows` with row number, raw data JSON (protected as needed) and validation errors (column/field/stable code/localized message).
5. Dry run returns preview summary + downloadable error report if errors; no business rows committed; audited.
6. For non-dry-run: valid rows map to module commands through `IBulkImportHandler` inside Unit of Work; AllOrNothing wraps entire batch in one transaction; PartialSuccess commits valid chunks and records committed/failed rows; cross-tenant row references rejected/not found; user import cannot create platform admins.
7. Background job processes >500-row batches in chunks with progress counters; worker establishes tenant context before resolving config/authorization; cancellation checked between chunks.
8. Error report downloadable as localized CSV/XLSX via `ExportRequests`/secure expiring token; row/column/field/stable code/localized message included; import audit records actor/tenant/type/mode/dry run/counts/outcome.

## 4. Export Flow and Security

1. Authorized user requests export type/format with filters; authorization checks tenant, permission and data scopes; export projections exclude secrets/tokens and sensitive fields not explicitly permitted.
2. `ExportRequests` row stores status, tenant, type, format, filename, storage key, hashed download token, expiry (default 15 minutes configurable) and creator; project data tenant/permission-filtered.
3. Response returns export id + one-time secure download token/link (raw token never stored; hash only).
4. Download validates token hash, expiry, tenant and permission; expired/unauthorized/cross-tenant returns 404/403; download audited and marks consumed/expiry handling.
5. Error report exports and tenant data exports share the secure expiring download mechanism and retention cleanup.
6. `IDocumentStorage` stores files tenant-scoped; malware scan hook invoked on upload; filenames sanitized; `Content-Disposition` safe.

## 5. Data Model and Observability

- Tables: `ImportBatches` (idempotency, type, mode, dry run, counters, status, error report export link, creator/timestamps), `ImportRows` (batch, row number, status, raw data JSON, errors JSON), `ExportRequests` (type, format, status, storage key, token hash, expiry, consumed timestamp).
- Metrics/logs: import batches by status/type, rows/errors, duration, background job failures; export requests/downloads/expired attempts; audit every upload, dry run, commit, cancel, export create/download, unauthorized/expired download denial.
- Localization: template headers/help text and error messages are localized resources (`bn-BD`/`en`); file content Unicode preserved; missing keys fail localization checks.

## 6. Tests

- Unit: validators/row mapper error codes/localization, mode semantics, idempotency replay/conflict, limits, template header validation.
- Integration against real SQL Server: CSV/XLSX dry run no commit; PartialSuccess commits valid rows and reports failed; AllOrNothing zero commits on any error; >500 rows background job progress/cancel/retry; tenant A cannot import tenant B rows; unauthorized import 403; error report localized CSV/XLSX downloadable; export token expiry/cross-tenant 404/403; audit records; Bangla UTF-8 round-trip.

BMAD agent: Winston
