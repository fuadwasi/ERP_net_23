# U-06 Functional Design - Communication, email queue and dispatcher

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-06 - Communication, email queue and dispatcher
**Stories**: US-029, US-030, US-031, US-032, US-051
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
EmailProviderConfiguration, EmailQueueMessage, EmailDeliveryAttempt, EmailSuppression, NotificationMessage

## Business Rules and Validation
Every outbound email is persisted to EmailQueueMessages in the same transaction, never sent inline; hosted dispatcher runs every 60 seconds by default, configurable and validated via Communication:EmailQueue:*; due/scheduled/priority selection; lease/lock safe multi-instance claiming; attempts recorded with transient retry/backoff/jitter, permanent failure dead-letter; suppression/bounce handling; admin inspect/cancel/retry audited; provider per tenant, credentials via secret reference only; idempotency enforcement; localized template snapshot at enqueue time.

## API Surface
POST /api/v1/email/test, POST /api/v1/communications/enqueue, GET /api/v1/email-queue, GET /email-queue/{id}, GET /{id}/attempts, POST /{id}/cancel, POST /{id}/retry, POST/GET /email-queue/suppressions, POST/GET /email/providers, GET/POST /communications/templates, /{id}/publish

## Acceptance Mapping
EmailLegalLocalizationApiTests.Dispatcher_WhenUnset_DefaultsTo60SecondsAndConfigurationOverrides; EmailQueue_WhenEnqueued_PersistsRowAndNeverSendsInlineThenDispatcherSends; EmailQueue_WhenScheduledFutureAndAdminCancels_AuditedAndNotDispatched; EmailQueue_WhenTransientFailure_RetriesWithBackoffAndRecordsAttempt; EmailQueue_WhenPermanentFailureAndAdminRetries_DeadLettersThenSendsAudited; EmailQueue_WhenSuppressed_IsNotSentAndMarksSuppressed; EmailQueue_WhenProviderConfiguredWithSecret_DispatchesWithoutExposingSecret; CoverageApiTests.EmailAdmin_WhenQueueInspectedAndIdempotencyReplayed_WorksAndConflictsOnDifferentBody; TenantAuthApiTests.Invitation_WhenCreated_QueuesLocalizedEmailAndStoresHashedToken; Recovery_WhenRequested_IsAntiEnumerationAndQueuesEmailOnly; PolicyTests email retry/backoff tests; ArchitectureTests.Architecture_WhenSmtpReferenceOutsideAdapter_Detected

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
