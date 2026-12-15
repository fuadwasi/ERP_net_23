using System.ComponentModel.DataAnnotations;

namespace Erp.Domain.Entities;

public sealed class EmailProviderConfiguration : TenantEntity
{
    [MaxLength(256)] public string Host { get; set; } = "capture.local";
    public int Port { get; set; } = 587;
    public bool UseTls { get; set; } = true;
    [MaxLength(256)] public string Username { get; set; } = string.Empty;
    [MaxLength(256)] public string FromAddress { get; set; } = "no-reply@example.test";
    [MaxLength(256)] public string FromName { get; set; } = "ERP Core Platform";
    [MaxLength(256)] public string ReplyTo { get; set; } = "no-reply@example.test";
    public Guid? SecretReferenceId { get; set; }
    public int MaxPerCycle { get; set; } = 50;
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EmailQueueMessage : TenantEntity
{
    [MaxLength(320)] public string ToAddress { get; set; } = string.Empty;
    [MaxLength(256)] public string? ToDisplayName { get; set; }
    [MaxLength(1024)] public string? Cc { get; set; }
    [MaxLength(1024)] public string? Bcc { get; set; }
    [MaxLength(320)] public string FromAddress { get; set; } = "no-reply@example.test";
    [MaxLength(256)] public string? FromName { get; set; }
    [MaxLength(320)] public string? ReplyTo { get; set; }
    [MaxLength(512)] public string Subject { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;
    public string TextBody { get; set; } = string.Empty;
    [MaxLength(128)] public string TemplateKey { get; set; } = string.Empty;
    [MaxLength(16)] public string Locale { get; set; } = DomainConstants.DefaultLanguage;
    public int TemplateVersion { get; set; } = 1;
    public string? TemplateDataProtected { get; set; }
    public Guid? ProviderConfigurationId { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Queued";
    public int Priority { get; set; } = 5;
    public DateTime? ScheduledForUtc { get; set; }
    public DateTime AvailableAtUtc { get; set; } = DateTime.UtcNow;
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 5;
    public DateTime? NextAttemptAtUtc { get; set; }
    [MaxLength(128)] public string? LockOwner { get; set; }
    public DateTime? LockLeaseExpiresAtUtc { get; set; }
    [MaxLength(128)] public string? LastErrorCode { get; set; }
    [MaxLength(1024)] public string? LastErrorMessageMasked { get; set; }
    [MaxLength(256)] public string? ProviderMessageId { get; set; }
    [MaxLength(256)] public string? IdempotencyKey { get; set; }
    [MaxLength(128)] public string? CorrelationId { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SentAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class EmailDeliveryAttempt : TenantEntity
{
    public Guid EmailQueueMessageId { get; set; }
    public int AttemptNumber { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    [MaxLength(32)] public string Outcome { get; set; } = "Sent";
    [MaxLength(64)] public string? ProviderResponseCode { get; set; }
    [MaxLength(1024)] public string? ProviderResponseMasked { get; set; }
    public long DurationMs { get; set; }
}

public sealed class EmailSuppression : TenantEntity
{
    [MaxLength(320)] public string EmailAddress { get; set; } = string.Empty;
    [MaxLength(128)] public string Reason { get; set; } = "Manual";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class NotificationTemplate : TenantCatalogEntity
{
    [MaxLength(64)] public string Module { get; set; } = "Core";
    [MaxLength(128)] public string TemplateKey { get; set; } = string.Empty;
    [MaxLength(16)] public string Locale { get; set; } = DomainConstants.DefaultLanguage;
    public int Version { get; set; } = 1;
    [MaxLength(512)] public string SubjectTemplate { get; set; } = string.Empty;
    public string HtmlTemplate { get; set; } = string.Empty;
    public string TextTemplate { get; set; } = string.Empty;
    public string PlaceholdersJson { get; set; } = "[]";
    [MaxLength(32)] public string Status { get; set; } = "Draft";
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class NotificationMessage : TenantEntity
{
    public Guid RecipientUserId { get; set; }
    [MaxLength(128)] public string TemplateKey { get; set; } = string.Empty;
    [MaxLength(16)] public string Locale { get; set; } = DomainConstants.DefaultLanguage;
    public int TemplateVersion { get; set; } = 1;
    [MaxLength(512)] public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    [MaxLength(512)] public string? LinkUrl { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Unread";
    public DateTime? ReadAtUtc { get; set; }
    public DateTime? ArchivedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class LocalizationResource : TenantCatalogEntity
{
    [MaxLength(64)] public string Module { get; set; } = "Core";
    [MaxLength(256)] public string ResourceKey { get; set; } = string.Empty;
    [MaxLength(16)] public string Locale { get; set; } = DomainConstants.DefaultLanguage;
    public int Version { get; set; } = 1;
    public string Text { get; set; } = string.Empty;
    [MaxLength(32)] public string Status { get; set; } = "Draft";
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
