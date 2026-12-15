# U-12 Code Generation Plan - Bulk import/export framework

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-12 - Bulk import/export framework
**Stories**: US-043, US-044
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/OperationsEntities.cs; src/Erp.Application/BulkAndModulesService.cs (BulkImportService); src/Erp.Infrastructure/Services/FileQueueAndPdfServices.cs (ImportExportCodec, ImportBackgroundService, LocalDocumentStorage); src/Erp.Infrastructure/Persistence/DbSeeder.cs (Bulgarian/Bangla/English error resources)

## Repository Interfaces and Unit of Work Boundaries
IImportRepository, IExportRepository, IUserRepository, IOrganizationUnitRepository, IAuditRepository
Bulk framework is built once and reused by module import types; request thread parses/validates small files synchronously and enqueues >500 rows via IBackgroundTaskQueue; batch state updates use Unit of Work; no module-specific infrastructure outside shared framework.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Templates and localized error labels cached tenant-scoped where appropriate; batch/progress/results not cached; export tokens are hashed/single-use and never cached; imports invalidate user/organization caches after commit.

## Legal Rule Handling
Bangla/English templates and error reports preserve UTF-8 and locale; users import supports normalized identity rules; legal-hold prevents deletion of held documents; imports/exports audited; no secrets included in templates or error output.

## Tests and Acceptance Links
DocumentsBulkIntegrationsApiTests.BulkImport_WhenDryRun_ValidatesAndCommitsNothingAndReportsLocalizedErrors; BulkImport_WhenPartialSuccessAndAllOrNothing_CommitsAccordingToModeAndBanglaPreserved; BulkImport_WhenXlsxUploaded_ValidatesRowsAndLocalizedTemplateAvailable; BulkImport_WhenBackgroundThresholdExceeded_RunsBackgroundJob; ExportDownload_WhenExpiredOrUnauthorized_ReturnsNotFoundOrForbiddenAndAudits; CoverageApiTests.BulkImport_WhenOrganizationUnitsCommitted_ImportsUnitsByCodeAndParent; BulkImport_WhenCancelBeforeProcessing_CancelsBatch; Document_WhenValidUpload...

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
