# CRM Module Entity Relationship Design (ERD) & Migration Parity

**Author:** Winston (System Architect, BMAD)
**Date:** 2026-12-19
**Status:** Design batch draft for `bmad-review`/`agy` verification

## Mermaid ERD

```mermaid
erDiagram
  CrmCustomers ||--o{ CrmDeals : customer
  CrmSalespeople ||--o{ CrmDeals : owner
  CrmDeals ||--o{ CrmQuotations : versions
  CrmQuotations ||--o{ CrmQuotationLines : lines
  CrmQuotations ||--o{ CrmQuotationApprovals : approvals
  CrmQuotations ||--o{ CrmQuotationEvidence : evidence
  CrmQuotations ||--o| CrmQuotationPdf : pdf
  CrmPriceLists ||--o{ CrmPriceListItems : versions
  CrmProducts ||--o{ CrmPriceListItems : priced
  CrmPriceListItems ||--o{ CrmQuotationLines : snapshotted_from
  Users ||--o| CrmSalespeople : maps_to
  TenantMemberships ||--o| CrmSalespeople : maps_to
  CrmQuotations ||--o{ CrmNoticeLog : notices
```

**Text fallback:** CRM customers/salespeople own deals; deals have many quotations; quotations have lines, approval records, evidence and optional PDF snapshots; price lists have versioned items referencing products; salespeople map to ERP users/memberships; all tables carry TenantId and RLS predicates.

## Tables, Keys, Constraints, Indexes, RLS

All CRM tables derive `TenantEntity` (`Id` Guid PK, `TenantId` Guid NOT NULL), include audit metadata (`CreatedAtUtc`, `CreatedByUserId`, `UpdatedAtUtc`, `UpdatedByUserId`, optional `Version`/RowVersion) and strict SQL RLS filter/block predicates via `fn_TenantStrictPredicate(TenantId)`.

| Table | Key columns / constraints | Indexes |
|---|---|---|
| CrmCustomers | Code, Name, ContactName, Email, Phone, City, Address, IsActive; unique `(TenantId, Code)`; TenantId FK/RLS | `(TenantId, IsActive, Name)` |
| CrmProducts | Code, Name, IsActive; unique `(TenantId, Code)` | `(TenantId, IsActive, Name)` |
| CrmPriceLists | Code, Name, Currency="BDT", IsActive; unique `(TenantId, Code)` | `(TenantId, IsActive)` |
| CrmPriceListItems | PriceListId FK, Version >=1, ProductId FK, UnitPrice decimal(18,2) >=0, IsActive; unique `(TenantId, PriceListId, Version, ProductId)`; snapshots immutable | `(TenantId, PriceListId, Version)` |
| CrmSalespeople | UserId FK User, MembershipId FK TenantMembership optional, EmployeeReference, DisplayName, Code, IsActive; unique `(TenantId, UserId)`; no credentials | `(TenantId, IsActive)`, `(TenantId, UserId)` |
| CrmDeals | DealNumber unique `(TenantId, DealNumber)`, CustomerId FK, OwnerSalespersonId FK, ExpectedAmount decimal(18,2)>=0, Stage in Open/Won/Lost, WonAtUtc, WonQuotationId, LostAtUtc, LostById, LostReasonCode, LostReasonText, check Won pair both-or-none, Lost fields/Other text rule, RowVersion | `(TenantId, Stage, OwnerSalespersonId)`, `(TenantId, CustomerId)`, `(TenantId, WonAtUtc)`, `(TenantId, LostAtUtc)` |
| CrmQuotations | DealId FK, VersionNumber int, unique `(TenantId, DealId, VersionNumber)`, Status Draft/Sent/Accepted/Rejected/Expired/Withdrawn/Cancelled, ApprovalStatus NotRequired/Pending/Approved/Rejected, LastApprovalInvalidated bool default false, TotalAmount decimal(18,2), Currency BDT, ContentHash, SnapshotJson, SentAtUtc/SentByUserId, ValidUntilUtc, AcceptedAtUtc/AcceptedByUserId/AcceptanceEvidenceRef/AcceptanceChannel, RejectedAtUtc/RejectedByUserId/RejectionNote, WithdrawnAtUtc/WithdrawnByUserId/WithdrawalReason, CancelledAtUtc/CancelReason, ExpiredAtUtc, RowVersion; filtered unique index one Accepted per DealId | `(TenantId, DealId, VersionNumber)`, `(TenantId, Status, ValidUntilUtc)`, `(TenantId, Status, SentAtUtc)`, `(TenantId, Status, AcceptedAtUtc)`, filtered unique accepted per DealId |
| CrmQuotationLines | QuotationId FK, ProductId FK, ProductCodeSnapshot, ProductNameSnapshot, PriceListId, PriceListVersion, Quantity int CHECK >=1, UnitPriceSnapshot decimal(18,2)>=0, LineTotal decimal(18,2)>=0, Snapshot immutable after Sent | `(TenantId, QuotationId)` |
| CrmQuotationApprovals | QuotationId FK, ContentHash, RequestedByUserId/RequestedAtUtc, Decision Pending/Approved/Rejected, DecidedByUserId/DecidedAtUtc, Comment; append-only records per request/resubmission | `(TenantId, QuotationId, RequestedAtUtc)` |
| CrmQuotationEvidence | QuotationId FK, Type, Reference, FileRef/DocumentId optional, RecordedByUserId/RecordedAtUtc | `(TenantId, QuotationId)` |
| CrmQuotationPdf | QuotationId FK unique, ContentHash, DocumentStorageKey, FileName, GeneratedAtUtc, GeneratedByUserId | `(TenantId, QuotationId)` |
| CrmIdempotencyKeys | Key, OperationScope, ActorUserId, RequestHash, StatusCode, ResponseJson, CreatedAtUtc, ExpiresAtUtc; unique `(TenantId, Key, OperationScope, ActorUserId)`; 30-day lifetime | `(TenantId, ExpiresAtUtc)` |
| CrmNoticeLog | QuotationId, NoticeType, DedupeKey, CreatedAtUtc; unique `(TenantId, DedupeKey)` | `(TenantId, QuotationId)` |
| Core AuditEvents | CRM actions appended via `IAuditService.AppendAsync` (hash-chained append-only; no mutable CRM audit table) | existing audit indexes |

## Enum Definitions
- `QuotationStatus`: Draft, Sent, Accepted, Rejected, Expired, Withdrawn, Cancelled.
- `ApprovalStatus`: NotRequired, Pending, Approved, Rejected.
- `DealStage`: Open, Won, Lost.
- `CancelReason`: AcceptedOtherVersion, DiscardedDraft, DealLost.
- `LostReasonCode`: PriceTooHigh, CustomerChoseCompetitor, ProjectPostponed, NoResponse, Other (free text required).
- `AcceptanceChannel`: SignedCopy, Email, PhoneNote, Other.
- **Currency & Scope:** No payment feature (out of scope); BDT only v1, decimal(18,2), all timestamps UTC. `CrmPriceLists` has CHECK `Currency='BDT'`; `CrmPriceListItems` has `EffectiveFromUtc`, `EffectiveToUtc` optional; `CrmDeals` has optional `Title`, `ExpectedCloseDate`, `Notes`, FK `WonQuotationId -> CrmQuotations(Id)`, explicit stage CHECKs; `CrmQuotations` has CHECKs for Status/ApprovalStatus/VersionNumber>=1/TotalAmount>=0/Currency='BDT'/CancelReason/AcceptanceChannel and index `(TenantId, SentAtUtc)`; `CrmQuotationLines` has FK PriceListId; `CrmQuotationApprovals` decision CHECK; `CrmQuotationEvidence` type CHECK; `CrmNoticeLog` FK QuotationId; `AuditEvents` has `(TenantId, ResourceType, ResourceId, OccurredAtUtc)` index. Mermaid ERD uses core `Users`/`TenantMemberships` not `CrmUsers` and includes CrmNoticeLog. Sent->Withdrawn DealLost sets `WithdrawalReason='DealLost'`; `CancelReason='DealLost'` only for Draft->Cancelled. Expired idempotency key rows are overwritten/upserted on same unique scope.

## Migration Parity Checklist
- [ ] Additive migration creates every table/index/constraint above, keeps existing core tables unchanged except additive module/permission/role/config/localization/template/sequence seed.
- [ ] Every CRM table has SQL RLS FILTER + BLOCK predicate `dbo.fn_TenantStrictPredicate(TenantId)` and is added to `dbo.TenantStrictPolicy`.
- [ ] EF `CrmModelConfiguration` matches unique keys, check constraints, indexes, global query filters and UTC DateTime converters.
- [ ] Migration applies to fresh `ErpNet_Test` and upgrades existing schema; existing core tests remain green.
- [ ] No EF InMemory used for persistence/RLS tests.

BMAD agent: Winston
