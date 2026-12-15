# U-09 Code Generation Plan - Documents, numbering and scheduled jobs

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-09 - Documents, numbering and scheduled jobs
**Stories**: US-036, US-037, US-038
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/OperationsEntities.cs; src/Erp.Application/OperationsService.cs; src/Erp.Infrastructure/Services/FileQueueAndPdfServices.cs (LocalDocumentStorage, ImportExportCodec, PDF); src/Erp.Infrastructure/Persistence/Repositories.cs

## Repository Interfaces and Unit of Work Boundaries
IDocumentRepository, INumberSequenceRepository, IJobRepository, IAuditRepository
File bytes stored via IDocumentStorage abstraction (local storage path in config); metadata and allocations in DB through Unit of Work; sequence allocation uses serializable/transactional read-modify-write; job executions persist history.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Sequences and documents are not cached; numbering statutory hook resolution may use cached legal rules with invalidation on legal publication; no document bytes cached.

## Legal Rule Handling
Statutory numbering hook key connects numbering to legal rule sets; gap policy configurable (AllowGaps/NoGaps); document retention/legal hold supports legal evidence; audit on document upload/delete/hold.

## Tests and Acceptance Links
DocumentsBulkIntegrationsApiTests.Document_WhenValidUpload_StoresMetadataAuditAndSupportsVersionAndLegalHold; Document_WhenDisallowedType_RejectsUpload; Numbering_WhenConcurrent_AllocatesUniqueSequentialNumbersAndHonorsGapPolicy; Job_WhenTransientFailure_RetriesWithHistoryAndCanBeCancelled; CoverageApiTests.Document_WhenNotHeld_CanBeDeletedAndTenantDomainAddedAndRetired; CoverageApiTests.WorkflowAndJobs_WhenListedAndCancelled_CoverAdminManagementPaths

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
