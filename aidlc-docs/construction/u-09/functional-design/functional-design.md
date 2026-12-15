# U-09 Functional Design - Documents, numbering and scheduled jobs

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-09 - Documents, numbering and scheduled jobs
**Stories**: US-036, US-037, US-038
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
DocumentMetadata (versions/legal hold), NumberSequence, SequenceAllocation, JobDefinition, JobExecution

## Business Rules and Validation
Upload validates extension/content type, stores metadata plus bytes, supports version chaining and download; malware scan hook defined; legal hold prevents deletion; deletion refused for held docs; numbering concurrency-safe unique sequential allocation with prefix/year/padding/gap policy and statutory hook key; invalid gap policy rejected; jobs tenant-aware with next run timezone Asia/Dhaka, execution history, transient failure then success, cancel and refusal to execute cancelled jobs.

## API Surface
POST/GET /api/v1/documents, GET /{id}/download, /{id}/versions, POST /{id}/legal-hold, DELETE /{id}; POST/GET /api/v1/numbering/sequences, POST /{id}/allocate; POST/GET /api/v1/jobs, POST /{id}/cancel, /{id}/execute, GET /{id}/executions

## Acceptance Mapping
DocumentsBulkIntegrationsApiTests.Document_WhenValidUpload_StoresMetadataAuditAndSupportsVersionAndLegalHold; Document_WhenDisallowedType_RejectsUpload; Numbering_WhenConcurrent_AllocatesUniqueSequentialNumbersAndHonorsGapPolicy; Job_WhenTransientFailure_RetriesWithHistoryAndCanBeCancelled; CoverageApiTests.Document_WhenNotHeld_CanBeDeletedAndTenantDomainAddedAndRetired; CoverageApiTests.WorkflowAndJobs_WhenListedAndCancelled_CoverAdminManagementPaths

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
