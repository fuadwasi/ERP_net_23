using System.ComponentModel.DataAnnotations;

namespace Erp.Domain.Entities;

public sealed class CrmCustomer : TenantEntity
{
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    [MaxLength(160)] public string? ContactName { get; set; }
    [MaxLength(256)] public string? Email { get; set; }
    [MaxLength(32)] public string? Phone { get; set; }
    [MaxLength(128)] public string? City { get; set; }
    [MaxLength(512)] public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmProduct : TenantEntity
{
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmPriceList : TenantEntity
{
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    [MaxLength(8)] public string Currency { get; set; } = "BDT";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmPriceListItem : TenantEntity
{
    public Guid PriceListId { get; set; }
    public int Version { get; set; } = 1;
    public Guid ProductId { get; set; }
    public decimal UnitPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? EffectiveFromUtc { get; set; }
    public DateTime? EffectiveToUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmSalesperson : TenantEntity
{
    public Guid? UserId { get; set; }
    public Guid? MembershipId { get; set; }
    [MaxLength(64)] public string? EmployeeReference { get; set; }
    [MaxLength(256)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmDeal : TenantEntity
{
    [MaxLength(64)] public string DealNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Guid OwnerSalespersonId { get; set; }
    [MaxLength(256)] public string? Title { get; set; }
    public decimal ExpectedAmount { get; set; }
    [MaxLength(32)] public string Stage { get; set; } = CrmConstants.DealStages.Open;
    public DateTime? WonAtUtc { get; set; }
    public Guid? WonQuotationId { get; set; }
    public DateTime? LostAtUtc { get; set; }
    public Guid? LostByUserId { get; set; }
    [MaxLength(64)] public string? LostReasonCode { get; set; }
    [MaxLength(512)] public string? LostReasonText { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    [Timestamp] public byte[]? RowVersion { get; set; }
}

public sealed class CrmQuotation : TenantEntity
{
    public Guid DealId { get; set; }
    public int VersionNumber { get; set; } = 1;
    public Guid? CreatedByUserId { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    [MaxLength(32)] public string Status { get; set; } = CrmConstants.QuotationStatuses.Draft;
    [MaxLength(32)] public string ApprovalStatus { get; set; } = CrmConstants.ApprovalStatuses.NotRequired;
    public bool LastApprovalInvalidated { get; set; }
    [MaxLength(32)] public string Currency { get; set; } = "BDT";
    public decimal TotalAmount { get; set; }
    [MaxLength(128)] public string? ContentHash { get; set; }
    public string? SnapshotJson { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public Guid? SentByUserId { get; set; }
    public DateTime? ValidUntilUtc { get; set; }
    public DateTime? AcceptedAtUtc { get; set; }
    public Guid? AcceptedByUserId { get; set; }
    [MaxLength(256)] public string? AcceptanceEvidenceRef { get; set; }
    [MaxLength(32)] public string? AcceptanceChannel { get; set; }
    [MaxLength(32)] public string? AcceptanceEvidenceType { get; set; }
    public Guid? AcceptanceDocumentId { get; set; }
    public DateTime? RejectedAtUtc { get; set; }
    public Guid? RejectedByUserId { get; set; }
    [MaxLength(1000)] public string? RejectionNote { get; set; }
    public DateTime? WithdrawnAtUtc { get; set; }
    public Guid? WithdrawnByUserId { get; set; }
    [MaxLength(1000)] public string? WithdrawalReason { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    [MaxLength(64)] public string? CancelReason { get; set; }
    public DateTime? ExpiredAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    [Timestamp] public byte[]? RowVersion { get; set; }
}

public sealed class CrmQuotationLine : TenantEntity
{
    public Guid QuotationId { get; set; }
    public Guid ProductId { get; set; }
    [MaxLength(64)] public string ProductCodeSnapshot { get; set; } = string.Empty;
    [MaxLength(256)] public string ProductNameSnapshot { get; set; } = string.Empty;
    public Guid PriceListId { get; set; }
    public int PriceListVersion { get; set; } = 1;
    public int Quantity { get; set; } = 1;
    public decimal UnitPriceSnapshot { get; set; }
    public decimal LineTotal { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmQuotationApproval : TenantEntity
{
    public Guid QuotationId { get; set; }
    [MaxLength(128)] public string ContentHash { get; set; } = string.Empty;
    public Guid RequestedByUserId { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(32)] public string Decision { get; set; } = "Pending";
    public Guid? DecidedByUserId { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    [MaxLength(1000)] public string? Comment { get; set; }
}

public sealed class CrmQuotationEvidence : TenantEntity
{
    public Guid QuotationId { get; set; }
    [MaxLength(32)] public string Type { get; set; } = "Other";
    [MaxLength(512)] public string Reference { get; set; } = string.Empty;
    public Guid? DocumentId { get; set; }
    public Guid RecordedByUserId { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmQuotationPdf : TenantEntity
{
    public Guid QuotationId { get; set; }
    [MaxLength(128)] public string ContentHash { get; set; } = string.Empty;
    [MaxLength(128)] public string? SourceContentHash { get; set; }
    [MaxLength(512)] public string? DocumentStorageKey { get; set; }
    [MaxLength(256)] public string FileName { get; set; } = "quotation.pdf";
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? GeneratedByUserId { get; set; }
}

public sealed class CrmIdempotencyKey : TenantEntity
{
    [MaxLength(128)] public string Key { get; set; } = string.Empty;
    [MaxLength(64)] public string OperationScope { get; set; } = string.Empty;
    public Guid ActorUserId { get; set; }
    [MaxLength(128)] public string RequestHash { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public string ResponseJson { get; set; } = "{}";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
}

public sealed class CrmNoticeLog : TenantEntity
{
    public Guid QuotationId { get; set; }
    [MaxLength(64)] public string NoticeType { get; set; } = string.Empty;
    [MaxLength(160)] public string DedupeKey { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CrmSetting : TenantEntity
{
    [MaxLength(128)] public string Key { get; set; } = string.Empty;
    [MaxLength(1000)] public string Value { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? UpdatedByUserId { get; set; }
}

public static class CrmConstants
{
    public const string ModuleId = "crm.quotations";
    public const string Entitlement = "module:crm.quotations";
    public static class RoleCodes { public const string Salesperson = "CrmSalesperson"; public const string SalesDirector = "CrmSalesDirector"; public const string Admin = "CrmAdmin"; }
    public static class DealStages { public const string Open = "Open"; public const string Won = "Won"; public const string Lost = "Lost"; }
    public static class QuotationStatuses { public const string Draft = "Draft"; public const string Sent = "Sent"; public const string Accepted = "Accepted"; public const string Rejected = "Rejected"; public const string Expired = "Expired"; public const string Withdrawn = "Withdrawn"; public const string Cancelled = "Cancelled"; }
    public static class ApprovalStatuses { public const string NotRequired = "NotRequired"; public const string Pending = "Pending"; public const string Approved = "Approved"; public const string Rejected = "Rejected"; }
    public static class CancelReasons { public const string AcceptedOtherVersion = "AcceptedOtherVersion"; public const string DiscardedDraft = "DiscardedDraft"; public const string DealLost = "DealLost"; }
    public static readonly string[] LostReasons = ["PriceTooHigh", "CustomerChoseCompetitor", "ProjectPostponed", "NoResponse", "Other"];
    public static readonly string[] AcceptanceChannels = ["SignedCopy", "Email", "PhoneNote", "Other"];
    public static readonly Dictionary<string, string> SettingDefaults = new()
    {
        ["Crm:Quotation:ApprovalThreshold"] = "100000",
        ["Crm:Quotation:ValidityDays"] = "15",
        ["Crm:Quotation:DefaultCurrency"] = "BDT",
        ["Crm:Quotation:DealStages"] = "Open,Won,Lost",
        ["Crm:Quotation:CancelReasons"] = "AcceptedOtherVersion,DiscardedDraft,DealLost",
        ["Crm:Quotation:ExpiringSoonDays"] = "3",
        ["Crm:Idempotency:LifetimeDays"] = "30",
        ["Crm:Quotation:TimeZone"] = "Asia/Dhaka",
        ["Crm:Quotation:PdfTermsText"] = "",
        ["Crm:Approval:AllowSelfApprovalForSoleDirector"] = "false"
    };
}
