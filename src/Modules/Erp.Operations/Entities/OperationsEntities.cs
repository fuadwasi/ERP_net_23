using System.ComponentModel.DataAnnotations;

namespace Erp.Domain.Entities;

public sealed class AuditEvent : TenantCatalogEntity
{
    public long SequenceNumber { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? ActorMembershipId { get; set; }
    public Guid? SupportGrantId { get; set; }
    [MaxLength(128)] public string Action { get; set; } = string.Empty;
    [MaxLength(128)] public string ResourceType { get; set; } = string.Empty;
    [MaxLength(128)] public string? ResourceId { get; set; }
    [MaxLength(32)] public string Outcome { get; set; } = "Success";
    [MaxLength(128)] public string? CorrelationId { get; set; }
    [MaxLength(64)] public string? IpAddress { get; set; }
    public string DetailsJson { get; set; } = "{}";
    [MaxLength(128)] public string PreviousHash { get; set; } = string.Empty;
    [MaxLength(128)] public string EventHash { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WorkflowDefinition : TenantCatalogEntity
{
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    public string StepsJson { get; set; } = "[]";
    public string ConditionsJson { get; set; } = "{}";
    [MaxLength(32)] public string Status { get; set; } = "Published";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WorkflowInstance : TenantEntity
{
    public Guid DefinitionId { get; set; }
    public int DefinitionVersion { get; set; } = 1;
    [MaxLength(64)] public string EntityType { get; set; } = string.Empty;
    [MaxLength(128)] public string EntityId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    [MaxLength(8)] public string Currency { get; set; } = DomainConstants.DefaultCurrency;
    public int CurrentStep { get; set; } = 1;
    [MaxLength(32)] public string Status { get; set; } = "Pending";
    public Guid SubmittedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WorkflowTransition : TenantEntity
{
    public Guid WorkflowInstanceId { get; set; }
    public int Step { get; set; }
    [MaxLength(32)] public string Decision { get; set; } = "Approved";
    public Guid ActorUserId { get; set; }
    [MaxLength(1024)] public string? Comment { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class DocumentMetadata : TenantEntity
{
    [MaxLength(256)] public string FileName { get; set; } = string.Empty;
    [MaxLength(128)] public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    [MaxLength(128)] public string Sha256 { get; set; } = string.Empty;
    [MaxLength(64)] public string Category { get; set; } = "General";
    public int Version { get; set; } = 1;
    public Guid? PreviousVersionId { get; set; }
    [MaxLength(512)] public string StorageKey { get; set; } = string.Empty;
    public Guid? UploadedByUserId { get; set; }
    public bool IsDeleted { get; set; }
    public bool LegalHold { get; set; }
    [MaxLength(128)] public string? RelatedResourceType { get; set; }
    [MaxLength(128)] public string? RelatedResourceId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class NumberSequence : TenantEntity
{
    [MaxLength(64)] public string Module { get; set; } = "Core";
    [MaxLength(64)] public string DocumentType { get; set; } = string.Empty;
    [MaxLength(64)] public string BranchReference { get; set; } = string.Empty;
    [MaxLength(16)] public string FinancialYear { get; set; } = string.Empty;
    [MaxLength(32)] public string Prefix { get; set; } = string.Empty;
    [MaxLength(128)] public string Pattern { get; set; } = "{PREFIX}-{YYYY}-{0000}";
    public int Padding { get; set; } = 4;
    public long NextValue { get; set; } = 1;
    [MaxLength(32)] public string GapPolicy { get; set; } = "AllowGaps";
    [MaxLength(32)] public string ResetPolicy { get; set; } = "Never";
    [MaxLength(128)] public string? StatutoryHookKey { get; set; }
    public bool IsActive { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SequenceAllocation : TenantEntity
{
    public Guid NumberSequenceId { get; set; }
    [MaxLength(128)] public string AllocatedNumber { get; set; } = string.Empty;
    public DateTime AllocatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(32)] public string Status { get; set; } = "Allocated";
    [MaxLength(256)] public string? Reason { get; set; }
}

public sealed class ScheduledJob : TenantCatalogEntity
{
    [MaxLength(128)] public string Name { get; set; } = string.Empty;
    [MaxLength(128)] public string JobType { get; set; } = string.Empty;
    [MaxLength(64)] public string? ScheduleCron { get; set; }
    public DateTime? NextRunAtUtc { get; set; }
    [MaxLength(64)] public string TimeZone { get; set; } = DomainConstants.DefaultTimeZone;
    public bool IsRecurring { get; set; }
    public bool IsEnabled { get; set; } = true;
    [MaxLength(32)] public string Status { get; set; } = "Scheduled";
    [MaxLength(256)] public string? IdempotencyKey { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class JobExecution : TenantCatalogEntity
{
    public Guid ScheduledJobId { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Succeeded";
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAtUtc { get; set; }
    public int AttemptNumber { get; set; } = 1;
    [MaxLength(1024)] public string? ErrorMasked { get; set; }
    [MaxLength(128)] public string? CorrelationId { get; set; }
}

public sealed class ApiClient : TenantEntity
{
    [MaxLength(128)] public string ClientId { get; set; } = string.Empty;
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    [MaxLength(512)] public string SecretHash { get; set; } = string.Empty;
    [MaxLength(512)] public string ScopesCsv { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime? LastUsedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WebhookSubscription : TenantEntity
{
    [MaxLength(512)] public string EventTypesCsv { get; set; } = string.Empty;
    [MaxLength(512)] public string TargetUrl { get; set; } = string.Empty;
    public Guid? SecretReferenceId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WebhookDelivery : TenantEntity
{
    public Guid WebhookSubscriptionId { get; set; }
    [MaxLength(128)] public string EventType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    [MaxLength(32)] public string Status { get; set; } = "Queued";
    public int Attempts { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    [MaxLength(32)] public string? LastStatusCode { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FeatureEntitlement : TenantEntity
{
    [MaxLength(128)] public string FeatureKey { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public int? LimitValue { get; set; }
    [MaxLength(32)] public string Source { get; set; } = "Plan";
    public DateTime? ExpiresAtUtc { get; set; }
}

public sealed class ModuleRegistration : EntityBase
{
    [MaxLength(128)] public string ModuleId { get; set; } = string.Empty;
    [MaxLength(256)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(32)] public string Version { get; set; } = "1.0.0";
    [MaxLength(64)] public string CoreCompatibilityRange { get; set; } = ">=1.0.0 <2.0.0";
    public string ManifestJson { get; set; } = "{}";
    public bool IsEnabledByDefault { get; set; } = true;
    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TenantModuleEnablement : TenantEntity
{
    [MaxLength(128)] public string ModuleId { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public DateTime EnabledAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ImportBatch : TenantEntity
{
    [MaxLength(64)] public string ImportType { get; set; } = string.Empty;
    [MaxLength(256)] public string FileName { get; set; } = string.Empty;
    [MaxLength(32)] public string Mode { get; set; } = "AllOrNothing";
    public bool IsDryRun { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Queued";
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int ErrorRows { get; set; }
    public int CommittedRows { get; set; }
    [MaxLength(256)] public string IdempotencyKey { get; set; } = string.Empty;
    [MaxLength(128)] public string RequestHash { get; set; } = string.Empty;
    public Guid? ErrorReportExportId { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}

public sealed class ImportRow : TenantEntity
{
    public Guid ImportBatchId { get; set; }
    public int RowNumber { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Valid";
    public string RawDataJson { get; set; } = "{}";
    public string ErrorsJson { get; set; } = "[]";
}

public sealed class ExportRequest : TenantEntity
{
    [MaxLength(64)] public string ExportType { get; set; } = string.Empty;
    [MaxLength(16)] public string Format { get; set; } = "csv";
    [MaxLength(32)] public string Status { get; set; } = "Queued";
    [MaxLength(256)] public string FileName { get; set; } = string.Empty;
    [MaxLength(512)] public string? StorageKey { get; set; }
    [MaxLength(128)] public string? DownloadTokenHash { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
}

public sealed class BangladeshLegalRuleSet : TenantCatalogEntity
{
    [MaxLength(128)] public string Code { get; set; } = string.Empty;
    [MaxLength(8)] public string Jurisdiction { get; set; } = DomainConstants.DefaultCountry;
    [MaxLength(512)] public string LegalSourceTitle { get; set; } = string.Empty;
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    [MaxLength(32)] public string Status { get; set; } = "Active";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class BangladeshLegalRuleVersion : TenantCatalogEntity
{
    public Guid RuleSetId { get; set; }
    public int Version { get; set; } = 1;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Draft";
    [MaxLength(256)] public string? LegalReviewReference { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string ParametersJson { get; set; } = "{}";
    public string LabelsJson { get; set; } = "{}";
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RetiredAtUtc { get; set; }
    public int? SupersededByVersion { get; set; }
}

public sealed class StatutoryCalendar : TenantCatalogEntity
{
    [MaxLength(8)] public string Jurisdiction { get; set; } = DomainConstants.DefaultCountry;
    public int Version { get; set; } = 1;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Draft";
    [MaxLength(256)] public string? LegalReviewReference { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class StatutoryHoliday : EntityBase
{
    public Guid StatutoryCalendarId { get; set; }
    public DateOnly Date { get; set; }
    [MaxLength(256)] public string NameBn { get; set; } = string.Empty;
    [MaxLength(256)] public string NameEn { get; set; } = string.Empty;
    [MaxLength(32)] public string Type { get; set; } = "Statutory";
    public bool IsRestDay { get; set; } = true;
}

public sealed class StatutoryTemplate : TenantCatalogEntity
{
    [MaxLength(8)] public string Jurisdiction { get; set; } = DomainConstants.DefaultCountry;
    [MaxLength(128)] public string TemplateKey { get; set; } = string.Empty;
    [MaxLength(16)] public string Locale { get; set; } = DomainConstants.DefaultLanguage;
    public int Version { get; set; } = 1;
    [MaxLength(256)] public string Title { get; set; } = string.Empty;
    public string BodyTemplate { get; set; } = string.Empty;
    [MaxLength(32)] public string Status { get; set; } = "Draft";
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    [MaxLength(256)] public string? LegalReviewReference { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class LegalReviewSignoff : TenantCatalogEntity
{
    public Guid? RuleVersionId { get; set; }
    public Guid? StatutoryCalendarId { get; set; }
    [MaxLength(256)] public string ReviewerName { get; set; } = string.Empty;
    [MaxLength(256)] public string ReviewerOrganization { get; set; } = string.Empty;
    [MaxLength(256)] public string SignoffReference { get; set; } = string.Empty;
    public DateTime SignedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(256)] public string Scope { get; set; } = string.Empty;
    [MaxLength(32)] public string Status { get; set; } = "Signed";
}
