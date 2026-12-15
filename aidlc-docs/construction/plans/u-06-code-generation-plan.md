# U-06 Code Generation Plan - Communication, email queue and dispatcher

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-06 - Communication, email queue and dispatcher
**Stories**: US-029, US-030, US-031, US-032, US-051
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/CommunicationEntities.cs; src/Erp.Application/CommunicationService.cs; src/Erp.Infrastructure/Services/EmailInfrastructure.cs; src/Erp.Infrastructure/Services/FileQueueAndPdfServices.cs (template rendering); src/Erp.Infrastructure/ServiceCollectionExtensions.cs; src/Erp.Api/EndpointsOps.cs

## Repository Interfaces and Unit of Work Boundaries
IEmailProviderConfigurationRepository, IEmailQueueRepository, IEmailDeliveryAttemptRepository, IEmailSuppressionRepository, INotificationTemplateRepository
CommunicationService persists queue rows and returns; EmailDispatcher is the only component calling IEmailProviderAdapter (CaptureEmailProviderAdapter in this build; SMTP/provider SDK confined to EmailInfrastructure.cs); admin operations use Unit of Work and audit.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Email provider non-secret metadata and localized templates cached tenant-scoped; publication/provider changes invalidate respective namespaces; message content and credentials never cached in secret-like keys.

## Legal Rule Handling
Email locale/template snapshot resolved with Bangla/English fallback at enqueue; statutory notices can use approved statutory templates; dispatcher default 60s documented AMD-03; no direct SMTP outside adapter proven by architecture test.

## Tests and Acceptance Links
EmailLegalLocalizationApiTests.Dispatcher_WhenUnset_DefaultsTo60SecondsAndConfigurationOverrides; EmailQueue_WhenEnqueued_PersistsRowAndNeverSendsInlineThenDispatcherSends; EmailQueue_WhenScheduledFutureAndAdminCancels_AuditedAndNotDispatched; EmailQueue_WhenTransientFailure_RetriesWithBackoffAndRecordsAttempt; EmailQueue_WhenPermanentFailureAndAdminRetries_DeadLettersThenSendsAudited; EmailQueue_WhenSuppressed_IsNotSentAndMarksSuppressed; EmailQueue_WhenProviderConfiguredWithSecret_DispatchesWithoutExposingSecret; CoverageApiTests.EmailAdmin_WhenQueueInspectedAndIdempotencyReplayed_WorksAndConflictsOnDifferentBody; TenantAuthApiTests.Invitation_WhenCreated_QueuesLocalizedEmailAndStoresHashedToken; Recovery_WhenRequested_IsAntiEnumerationAndQueuesEmailOnly; PolicyTests email retry/backoff tests; ArchitectureTests.Architecture_WhenSmtpReferenceOutsideAdapter_Detected

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
