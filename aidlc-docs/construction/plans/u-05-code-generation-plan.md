# U-05 Code Generation Plan - Configuration and secrets

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-05 - Configuration and secrets
**Stories**: US-026, US-027, US-028
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/ConfigurationEntities.cs; src/Erp.Application/ConfigurationAndSecretsService.cs; src/Erp.Infrastructure/Services/SecurityAndCacheServices.cs (AesSecretProtector, InMemorySecretStore); src/Erp.Infrastructure/Persistence/DbSeeder.cs

## Repository Interfaces and Unit of Work Boundaries
IConfigurationRepository, ISecretReferenceRepository, IEmailProviderConfigurationRepository, IAuditRepository
Configuration resolution returns typed values from definitions; writes create versions within a Unit of Work then invalidate cache; secret store is an abstraction with in-memory implementation for this scope; no secret value enters domain configuration rows or logs.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Configuration values cached per tenant with configuration feature TTL; versioned cache invalidation on save/version changes; secret references are not cacheable secret values.

## Legal Rule Handling
Mandatory minimum checks consult versioned approved Bangladesh legal rules before accepting tenant configuration; violations include rule key/version/required minimum.

## Tests and Acceptance Links
TenantAuthApiTests.Config_WhenScopesSet_ResolvesInPrecedenceOrderAndRejectsMandatoryUndercut; Config_WhenMandatoryMinimumUndercut_RejectedWithStableCode; Config_WhenVersioned_CreatesHistoryAndEffectiveResolutionAndInvalidatesCache; Secret_WhenSaved_StoredOnlyInSecretStoreAndMaskedEverywhere; EmailLegalLocalizationApiTests.EmailQueue_WhenProviderConfiguredWithSecret_DispatchesWithoutExposingSecret; PolicyTests.Security_WhenModelHasSecretColumn_OnlyHashOrProtectedFieldNamesAllowed; CoverageApiTests.ConfigLegalAndLocalizationAdmin_WhenListsAndRetirementsRequested_Work

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
