# U-05 Functional Design - Configuration and secrets

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-05 - Configuration and secrets
**Stories**: US-026, US-027, US-028
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
ConfigurationDefinition, ConfigurationValue, ConfigurationVersion, SecretReference, EmailProviderConfiguration metadata

## Business Rules and Validation
Scoped configuration precedence (platform default -> tenant default -> module/role/user overrides as applicable); effective-dated versioned values with history; mandatory legal minimum enforcement rejects undercut with stable code; configuration writes invalidate cache versions; secrets stored in ISecretStore/secret references only, masked in API/list/audit, never cached/logged; rotation updates store and audit.

## API Surface
GET /api/v1/config/definitions, GET/PUT /api/v1/config/values, POST /api/v1/secrets, GET /api/v1/secrets, PUT /api/v1/email/providers

## Acceptance Mapping
TenantAuthApiTests.Config_WhenScopesSet_ResolvesInPrecedenceOrderAndRejectsMandatoryUndercut; Config_WhenMandatoryMinimumUndercut_RejectedWithStableCode; Config_WhenVersioned_CreatesHistoryAndEffectiveResolutionAndInvalidatesCache; Secret_WhenSaved_StoredOnlyInSecretStoreAndMaskedEverywhere; EmailLegalLocalizationApiTests.EmailQueue_WhenProviderConfiguredWithSecret_DispatchesWithoutExposingSecret; PolicyTests.Security_WhenModelHasSecretColumn_OnlyHashOrProtectedFieldNamesAllowed; CoverageApiTests.ConfigLegalAndLocalizationAdmin_WhenListsAndRetirementsRequested_Work

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
