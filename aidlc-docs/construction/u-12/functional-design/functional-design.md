# U-12 Functional Design - Bulk import/export framework

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-12 - Bulk import/export framework
**Stories**: US-043, US-044
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
ImportBatch, ImportRow, ImportError, ExportRequest; shared template and row mapper contracts

## Business Rules and Validation
Shared CSV/XLSX templates and parser/encoder; streaming validation with localized error messages; dry run reports rows without committing; AllOrNothing rolls back any error; PartialSuccess commits valid rows and reports errors; background processing above 500 rows with status polling; idempotency key replay with same payload returns same batch; same key with different payload 409; cancellation; UTF-8 Bangla round-trip; users and organization-units import types; export authorization, expiring single-use download token, audit.

## API Surface
POST /api/v1/imports (multipart; fields importType/mode/dryRun/locale), GET /imports/{id}, GET /imports/{id}/errors?locale=, POST /imports/{id}/cancel, GET /imports/templates/{type}?format=csv|xlsx&locale=, POST /api/v1/exports, GET /exports/{id}/download?token=, POST/GET /api/v1/retention-policies

## Acceptance Mapping
DocumentsBulkIntegrationsApiTests.BulkImport_WhenDryRun_ValidatesAndCommitsNothingAndReportsLocalizedErrors; BulkImport_WhenPartialSuccessAndAllOrNothing_CommitsAccordingToModeAndBanglaPreserved; BulkImport_WhenXlsxUploaded_ValidatesRowsAndLocalizedTemplateAvailable; BulkImport_WhenBackgroundThresholdExceeded_RunsBackgroundJob; ExportDownload_WhenExpiredOrUnauthorized_ReturnsNotFoundOrForbiddenAndAudits; CoverageApiTests.BulkImport_WhenOrganizationUnitsCommitted_ImportsUnitsByCodeAndParent; BulkImport_WhenCancelBeforeProcessing_CancelsBatch; Document_WhenValidUpload...

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
