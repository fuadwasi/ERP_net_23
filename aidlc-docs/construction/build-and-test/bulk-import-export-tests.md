# Bulk Import / Export Test Evidence

**Date**: 2026-12-15
**Suite**: `tests/Erp.ApiTests` (real SQL Server)

## Automated tests
| Requirement / Risk | Test | Result |
|---|---|---|
| CSV/XLSX templates, localized (bn-BD/en), UTF-8/Bangla preserved | `DocumentsBulkIntegrationsApiTests.BulkImport_WhenXlsxUploaded_ValidatesRowsAndLocalizedTemplateAvailable` | Passed |
| Dry run validates and commits nothing; localized error report (Bangla `সারি`, stable code) | `DocumentsBulkIntegrationsApiTests.BulkImport_WhenDryRun_ValidatesAndCommitsNothingAndReportsLocalizedErrors` | Passed |
| Idempotent replay returns same batch; same key with different payload returns 409 | `BulkImport_WhenDryRun_...` (replay and conflict assertions) | Passed |
| PartialSuccess commits valid rows and reports errors; AllOrNothing commits nothing on any error; Bangla preserved | `DocumentsBulkIntegrationsApiTests.BulkImport_WhenPartialSuccessAndAllOrNothing_CommitsAccordingToModeAndBanglaPreserved` | Passed |
| Background processing threshold >500 rows | `DocumentsBulkIntegrationsApiTests.BulkImport_WhenBackgroundThresholdExceeded_RunsBackgroundJob` (505 rows, `isBackground=true`, status Completed/PartiallyCompleted/Failed) | Passed |
| Organization-units import mapping (codes/parent) | `CoverageApiTests.BulkImport_WhenOrganizationUnitsCommitted_ImportsUnitsByCodeAndParent` | Passed |
| Cancellation | `CoverageApiTests.BulkImport_WhenCancelBeforeProcessing_CancelsBatch` | Passed |
| Export secure download, token expiry (replay 404), cross-tenant denial, audit | `DocumentsBulkIntegrationsApiTests.ExportDownload_WhenExpiredOrUnauthorized_ReturnsNotFoundOrForbiddenAndAudits` | Passed |
| Retention/legal hold cleanup protection | `DocumentsBulkIntegrationsApiTests.Retention_WhenLegalHoldActive_SkipsDeletionAndUpdatesPolicies` | Passed |
| Users import type (US-054 FR-IMP-04) | `CoverageApiTests.BulkImport_WhenPartialSuccessAndAllOrNothing...` + `BulkImport_WhenDryRun...` | Passed |
| Shared framework usage by module import types | `ImportExportCodec`/`BulkImportService`/`ImportBackgroundService` in Infrastructure; templates/validators/mappers centralized | Verified in code + tests |

## Limits and semantics verified
- Modes: `AllOrNothing`, `PartialSuccess`; dry-run prevents commit; background worker above 500 rows; cancellation; idempotency conflict 409; localized error report; CSV/XLSX; token-bound expiring export downloads; legal-hold protection; audit events (`data-export.download`, `data-export.download.denied`, document/import lifecycle events).
- Failure/edge paths: invalid email rows, duplicate/missing fields (required validation `VALIDATION_REQUIRED`), same idempotency key different payload (`IdempotencyConflict`), cancellation.

BMAD agent: Amelia
