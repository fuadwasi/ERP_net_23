# U-07 Functional Design - Audit, governance and support access

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-07 - Audit, governance and support access
**Stories**: US-033, US-034, US-048
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
AuditEvent (hash chain), RetentionPolicy, TenantDataExport/ExportRequest, SupportAccessGrant

## Business Rules and Validation
Append-only audit chain per tenant/platform with previous/event hash and sequence verification; tamper detection; audit write on security/business events; retention policies with legal hold protection; controlled deletion; tenant data export produces secure expiring token-bound download, expired/unauthorized/cross-tenant denied and audited; support access grants require request/approval, tenant+engineer scope+permission list+expiry, are audited, revocable, and expire.

## API Surface
GET /api/v1/audit, /audit/verify, POST/GET /api/v1/retention-policies, POST /api/v1/retention/cleanup-documents, POST /api/v1/exports, GET /api/v1/exports/{id}/download?token=, POST /api/v1/platform/support-access/grants, /{id}/approve, /{id}/assume, /{id}/revoke, GET /support-access/history

## Acceptance Mapping
EmailLegalLocalizationApiTests.Audit_WhenChainIntact_VerificationPassesAndTamperDetectionFails; DocumentsBulkIntegrationsApiTests.ExportDownload_WhenExpiredOrUnauthorized_ReturnsNotFoundOrForbiddenAndAudits; Retention_WhenLegalHoldActive_SkipsDeletionAndUpdatesPolicies; TenantAuthApiTests.SupportAccess_WhenApproved_CreatesTimeLimitedScopedGrantAndAuditAndRevocationBlocks; TenantAuthApiTests.TenantLifecycle_WhenSuspended_InvalidatesCachesRevokesSessionsAndAudits

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
