using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public sealed record CrmCustomerRequest(string? Code, string? Name, string? ContactName, string? Email, string? Phone, string? City, string? Address, bool? IsActive = null);
public sealed record CrmProductRequest(string? Code, string? Name, bool? IsActive = null);
public sealed record CrmPriceListRequest(string? Code, string? Name, string? Currency, bool? IsActive = null);
public sealed record CrmPriceListItemRequest(Guid PriceListId, int? Version, Guid ProductId, decimal? UnitPrice, bool? IsActive = null, DateTime? EffectiveFromUtc = null, DateTime? EffectiveToUtc = null);
public sealed record CrmSalespersonRequest(string? Code, string? DisplayName, string? EmployeeReference, Guid? UserId, Guid? MembershipId, bool? IsActive = null);

public sealed record CrmDealCreateRequest(Guid CustomerId, Guid? OwnerSalespersonId, decimal? ExpectedAmount, string? Title, DateTime? ExpectedCloseDate, string? Notes);
public sealed record CrmDealUpdateRequest(Guid? CustomerId, decimal? ExpectedAmount, string? Title, DateTime? ExpectedCloseDate, string? Notes, string? Stage, string? LostReasonCode = null, string? LostReasonText = null);
public sealed record CrmDealLostRequest(string? ReasonCode, string? ReasonText);
public sealed record CrmDealReassignRequest(Guid OwnerSalespersonId, string? Reason);

public sealed record CrmLineAddRequest(Guid ProductId, Guid? PriceListId, int? PriceListVersion, decimal? Quantity, decimal? UnitPrice = null);
public sealed record CrmLineUpdateRequest(decimal? Quantity, decimal? UnitPrice = null);
public sealed record CrmQuotationSubmitRequest(string? Comment = null);
public sealed record CrmApprovalDecisionRequest(string? Comment = null, string? ExpectedContentHash = null);
public sealed record CrmAcceptRequest(string? EvidenceType, string? EvidenceReference, Guid? DocumentId, string? Channel, string? ExpectedContentHash = null);
public sealed record CrmRejectQuotationRequest(string? Note);
public sealed record CrmWithdrawRequest(string? Reason);

public sealed record CrmSettingsUpdateRequest(
    decimal? ApprovalThreshold = null,
    int? ValidityDays = null,
    string? DefaultCurrency = null,
    string? DealStages = null,
    string? CancelReasons = null,
    int? ExpiringSoonDays = null,
    int? IdempotencyLifetimeDays = null,
    string? TimeZone = null,
    string? PdfTermsText = null,
    bool? AllowSelfApprovalForSoleDirector = null,
    Dictionary<string, string>? Settings = null);

public sealed record CrmDemoSeedRequest(string? Profile, bool Reset = false);

public sealed record CrmCustomerDto(Guid Id, Guid TenantId, string Code, string Name, string? ContactName, string? Email, string? Phone, string? City, string? Address, bool IsActive, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record CrmProductDto(Guid Id, Guid TenantId, string Code, string Name, bool IsActive, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record CrmPriceListDto(Guid Id, Guid TenantId, string Code, string Name, string Currency, bool IsActive, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record CrmPriceListItemDto(Guid Id, Guid TenantId, Guid PriceListId, string? PriceListCode, string? PriceListName, int Version, Guid ProductId, string? ProductCode, string? ProductName, decimal UnitPrice, bool IsActive, DateTime? EffectiveFromUtc, DateTime? EffectiveToUtc, DateTime CreatedAtUtc);
public sealed record CrmSalespersonDto(Guid Id, Guid TenantId, string Code, string DisplayName, string? EmployeeReference, Guid? UserId, Guid? MembershipId, bool IsActive, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);

public sealed record CrmDealDto(Guid Id, Guid TenantId, string DealNumber, Guid CustomerId, string? CustomerName, Guid OwnerSalespersonId, string? OwnerName, bool? OwnerIsActive, string? Title, decimal ExpectedAmount, string Stage, DateTime? WonAtUtc, Guid? WonQuotationId, decimal? WonQuotationTotalAmount, decimal? Variance, DateTime? LostAtUtc, string? LostReasonCode, string? LostReasonText, DateTime? ExpectedCloseDate, string? Notes, bool NeedsReassignment, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record CrmQuotationLineDto(Guid Id, Guid QuotationId, Guid ProductId, string ProductCodeSnapshot, string ProductNameSnapshot, Guid PriceListId, int PriceListVersion, int Quantity, decimal UnitPriceSnapshot, decimal LineTotal);
public sealed record CrmApprovalDto(Guid Id, Guid QuotationId, string ContentHash, Guid RequestedByUserId, DateTime RequestedAtUtc, string Decision, Guid? DecidedByUserId, DateTime? DecidedAtUtc, string? Comment);
public sealed record CrmEvidenceDto(Guid Id, Guid QuotationId, string Type, string Reference, Guid? DocumentId, Guid RecordedByUserId, DateTime RecordedAtUtc);
public sealed record CrmQuotationDto(Guid Id, Guid TenantId, Guid DealId, string? DealNumber, Guid? CustomerId, string? CustomerName, Guid? OwnerSalespersonId, int VersionNumber, string Status, string ApprovalStatus, bool LastApprovalInvalidated, string Currency, decimal TotalAmount, string? ContentHash, DateTime? SentAtUtc, DateTime? ValidUntilUtc, DateTime? AcceptedAtUtc, DateTime? RejectedAtUtc, string? RejectionNote, DateTime? WithdrawnAtUtc, string? WithdrawalReason, DateTime? CancelledAtUtc, string? CancelReason, DateTime? ExpiredAtUtc, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, IReadOnlyList<CrmQuotationLineDto> Lines, IReadOnlyList<CrmApprovalDto> Approvals, IReadOnlyList<CrmEvidenceDto> Evidence, IReadOnlyList<string> Warnings);
public sealed record CrmQuotationSummaryDto(Guid Id, Guid DealId, string? DealNumber, string? CustomerName, Guid? OwnerSalespersonId, int VersionNumber, string Status, string ApprovalStatus, decimal TotalAmount, string Currency, DateTime? SentAtUtc, DateTime? ValidUntilUtc, DateTime? AcceptedAtUtc, DateTime? RejectedAtUtc, DateTime? ExpiredAtUtc, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, string? ContentHash);
public sealed record CrmQuotationVersionDto(Guid Id, Guid DealId, int VersionNumber, string Status, string ApprovalStatus, decimal TotalAmount, string Currency, DateTime? SentAtUtc, DateTime? ValidUntilUtc, DateTime? AcceptedAtUtc, DateTime? RejectedAtUtc, string? RejectionNote, DateTime? WithdrawnAtUtc, string? WithdrawalReason, DateTime? ExpiredAtUtc, DateTime? CancelledAtUtc, string? CancelReason, bool LastApprovalInvalidated, string? ContentHash);
public sealed record CrmRefreshPriceDifference(Guid LineId, Guid ProductId, string ProductName, decimal OldUnitPrice, decimal NewUnitPrice, int OldQuantity, int NewQuantity, decimal OldLineTotal, decimal NewLineTotal, string? Reason);
public sealed record CrmRefreshPricesResult(bool Applied, decimal TotalBefore, decimal TotalAfter, IReadOnlyList<CrmRefreshPriceDifference> Differences, IReadOnlyList<Guid> UnavailableProductIds, CrmQuotationDto? Quotation);
public sealed record CrmPdfResult(byte[] Content, string FileName, string ContentHash);
public sealed record CrmAuditDto(Guid Id, long SequenceNumber, string? Action, string ResourceType, string? ResourceId, string Outcome, Guid? ActorUserId, DateTime OccurredAtUtc, string? CorrelationId, string DetailsJson);
public sealed record CrmSettingsDto(decimal ApprovalThreshold, int ValidityDays, string DefaultCurrency, string DealStages, string CancelReasons, int ExpiringSoonDays, int IdempotencyLifetimeDays, string TimeZone, string PdfTermsText, bool AllowSelfApprovalForSoleDirector, Dictionary<string, string> Settings);
public sealed record CrmDashboardDto(string Month, int DealsWonCount, decimal TotalWonValue, int AcceptedCount, int SentCount, string AcceptedOfSent, decimal? SameMonthRatio, decimal OutstandingPipeline, Dictionary<string, int> LostByReason, int NeedsReassignment, int LostCount);
public sealed record CrmDashboardDrillDto(string Metric, string Month, IReadOnlyList<object> Items, int TotalCount);
public sealed record CrmDemoSeedResult(string Profile, Guid TenantId, bool AlreadySeeded, Dictionary<string, int> Created, Dictionary<string, int> Existing);
public sealed record CrmExpirySweepResult(int Expired, int NoticesQueued);
