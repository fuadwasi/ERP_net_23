# U-10b Functional Design - API, integrations, entitlements, search, notifications and governance ops

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-10b - API, integrations, entitlements, search, notifications and governance ops
**Stories**: US-039, US-040, US-041, US-046, US-047, US-049, US-053, US-054
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
ApiClient, WebhookSubscription, WebhookDelivery, Entitlement, InAppNotification, IdempotencyRecord

## Business Rules and Validation
OpenAPI/REST contract with consistent error contract/correlation; API clients with scoped permissions and hashed secrets, secret shown once, rotation; idempotency key replay returns identical response and different body with same key conflicts; webhooks enqueue deliveries with event filter/history; entitlements per tenant feature key/limits with expiration; search filters tenant and supports Bangla/English text; in-app notifications localized/read/archive and cross-tenant access returns 404; rate limiting returns 429; security headers/CORS; health/readiness/metrics; architecture guardrails no direct SMTP/no DbContext leakage/no hardcoded secrets; US-054 FR-IMP-04 bulk user import exercised through shared U-12 framework.

## API Surface
POST/GET /api/v1/api-clients, POST /api-clients/{id}/rotate, POST/GET /webhook-subscriptions, POST /webhook-subscriptions/{id}/deliveries, GET /{id}/deliveries, PUT/GET /api/v1/entitlements, GET /api/v1/search, POST/GET /api/v1/notifications, POST /notifications/{id}/read, /archive, GET /health, /health, /health/ready, /metrics, GET /openapi/v1.json

## Acceptance Mapping
DocumentsBulkIntegrationsApiTests.Integrations_WhenClientCreatedAndRotated_SecretReturnedOnceAndHashedInDb; Integrations_WhenWebhookEntitlementAndNotificationsUsed_WorkAndAreAudited; CoverageApiTests.EmailAdmin_WhenQueueInspectedAndIdempotencyReplayed_WorksAndConflictsOnDifferentBody; BulkImport_WhenPartialSuccessAndAllOrNothing_CommitsAccordingToModeAndBanglaPreserved (US-054); CoreSmokeTests.Ops_WhenRunning_HealthReadinessAndMetricsReportServiceState; CoreSmokeTests.Demo_WhenSignedIn_CanReadDashboardData; ArchitectureTests (all 12 tests); all endpoint negative/401/403/404/409/422 tests across suites

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
