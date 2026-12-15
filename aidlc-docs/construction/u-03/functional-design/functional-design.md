# U-03 Functional Design - Organization and effective dating

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-03 - Organization and effective dating
**Stories**: US-020, US-021, US-022
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
OrganizationUnit, Position, EmployeeAssignment, ReportingRelationship

## Business Rules and Validation
Hierarchical organization units with unique code per tenant; positions linked to units; effective-dated employee assignments/transfers close previous assignment and open new one without overwriting history; reporting relationships support multiple types and reject invalid effective ranges/overlaps; as-of historical queries; in-use organization unit deletion rejected; org cache invalidated on writes.

## API Surface
POST/GET/DELETE /api/v1/org/units, POST/GET /api/v1/org/positions, POST /api/v1/org/transfers, POST /api/v1/org/reporting, GET /api/v1/org/units (tree)

## Acceptance Mapping
TenantAuthApiTests.Organization_WhenHierarchyCreated_ReturnsTenantScopedTreeAndRejectsDuplicate; Transfer_WhenEffectiveDateSet_ClosesPreviousAndOpensNewAssignmentAndPreservesHistory; Reporting_WhenMultipleTypes_ReturnsAllActiveRelationshipsAndRejectsInvalidRange; CoverageApiTests.Organization_WhenPositionsUnitsAndDeletionRequested_HandlesInUseAndReportsInvalidType

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
