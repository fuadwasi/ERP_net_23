using System.ComponentModel.DataAnnotations;

namespace Erp.Domain.Entities;

public sealed class Tenant : EntityBase
{
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    [MaxLength(256)] public string LegalName { get; set; } = string.Empty;
    [MaxLength(32)] public string Status { get; set; } = "PendingProvisioning";
    [MaxLength(8)] public string Country { get; set; } = DomainConstants.DefaultCountry;
    [MaxLength(8)] public string Currency { get; set; } = DomainConstants.DefaultCurrency;
    [MaxLength(64)] public string TimeZone { get; set; } = DomainConstants.DefaultTimeZone;
    [MaxLength(16)] public string DefaultLanguage { get; set; } = DomainConstants.DefaultLanguage;
    [MaxLength(64)] public string SupportedLanguages { get; set; } = DomainConstants.SupportedLanguages;
    [MaxLength(64)] public string PlanCode { get; set; } = "Standard";
    public int MaxUsers { get; set; } = 100;
    public string? RegistrationDetails { get; set; }
    public string ProvisioningHistoryJson { get; set; } = "[]";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Plan : EntityBase
{
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    [MaxLength(128)] public string Name { get; set; } = string.Empty;
    public int MaxUsers { get; set; } = 100;
    public string FeaturesJson { get; set; } = "[]";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TenantSubscription : TenantEntity
{
    [MaxLength(64)] public string PlanCode { get; set; } = "Standard";
    public int MaxUsers { get; set; } = 100;
    public string FeaturesJson { get; set; } = "[]";
    [MaxLength(32)] public string Status { get; set; } = "Active";
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TenantDomain : TenantEntity
{
    [MaxLength(256)] public string Domain { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TenantLegalDocumentRequirement : TenantEntity
{
    [MaxLength(64)] public string Category { get; set; } = "General";
    [MaxLength(256)] public string DocumentName { get; set; } = string.Empty;
    public bool IsRequired { get; set; } = true;
}

public sealed class SupportAccessGrant : TenantEntity
{
    public Guid SupportEngineerUserId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    [MaxLength(512)] public string Purpose { get; set; } = string.Empty;
    [MaxLength(512)] public string ScopePermissionsCsv { get; set; } = string.Empty;
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddHours(2);
    [MaxLength(32)] public string Status { get; set; } = "Pending";
    public DateTime? RevokedAtUtc { get; set; }
    [MaxLength(512)] public string? RevocationReason { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class RetentionPolicy : TenantCatalogEntity
{
    [MaxLength(64)] public string DataCategory { get; set; } = string.Empty;
    public int RetentionDays { get; set; } = 365;
    public Guid? UpdatedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CacheVersionStamp : TenantCatalogEntity
{
    [MaxLength(64)] public string Namespace { get; set; } = string.Empty;
    public long Version { get; set; } = 1;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class IdempotencyRecord : TenantCatalogEntity
{
    [MaxLength(256)] public string Key { get; set; } = string.Empty;
    [MaxLength(128)] public string RequestHash { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public string ResponseJson { get; set; } = "{}";
    public DateTime ExpiresAtUtc { get; set; } = DateTime.UtcNow.AddHours(24);
}
