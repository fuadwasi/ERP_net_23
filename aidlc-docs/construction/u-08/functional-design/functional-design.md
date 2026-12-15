# U-08 Functional Design - Workflow and approval engine

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-08 - Workflow and approval engine
**Stories**: US-035
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
WorkflowDefinition, WorkflowInstance, WorkflowTransition

## Business Rules and Validation
Versioned workflow definitions per tenant; conditional/high-amount routing to configured step count; multi-level approvals advance step; self-approval refused with stable code; rejection/resubmission/cancellation supported; every transition audited; simulation endpoint previews route without creating instance.

## API Surface
POST/GET /api/v1/workflow/definitions, POST /workflow/simulate, POST/GET /workflow/instances, GET /instances/{id}, POST /instances/{id}/approve, /reject, /resubmit, /cancel

## Acceptance Mapping
EmailLegalLocalizationApiTests.Workflow_WhenSelfApprovalAttempted_RejectsAndMultiLevelApprovalRoutesAndAudits; CoverageApiTests.WorkflowAndJobs_WhenListedAndCancelled_CoverAdminManagementPaths

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
