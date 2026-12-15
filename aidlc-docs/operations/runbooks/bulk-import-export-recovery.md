# Runbook: Bulk Import/Export Recovery

## Import
1. Monitor batch: `GET /api/v1/imports/{batchId}` (status Queued/Processing/Completed/PartiallyCompleted/Failed/Cancelled, totalRows/validRows/errorRows/committedRows, isBackground).
2. Cancel while queued/processing: `POST /api/v1/imports/{batchId}/cancel` (idempotent; audited). Already committed rows in PartialSuccess are not rolled back automatically—review and correct using domain workflows/audit.
3. Download localized errors: `GET /api/v1/imports/{batchId}/errors?locale=bn-BD|en` (stable codes + localized messages; UTF-8 Bangla preserved). Fix CSV/XLSX using template `GET /api/v1/imports/templates/{type}?format=csv|xlsx&locale=...`.
4. Safe retry: reuse same idempotency key + identical payload to retrieve original batch; new key creates new batch. For AllOrNothing failures nothing is committed. Background threshold >500 rows requires worker running (`ImportBackgroundService` hosted; check health/process); if worker stalled restart instance and poll batch (idempotency prevents duplicate commit per batch).
5. Audit import lifecycle and errors; never import secrets or real production data into non-production.

## Export
1. Request `POST /api/v1/exports` (permission exports.manage); response contains exportId + short-lived single-use downloadToken + expiresAtUtc; never log/share token.
2. Download `GET /api/v1/exports/{exportId}/download?token=...` within expiry; replay/expired/wrong tenant returns 404 and is audited as denied. Generate a fresh export if expired.
3. Audit review for imports/exports; retention policies apply per data governance runbook.

BMAD agent: Winston
