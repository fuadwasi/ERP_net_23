using System.ComponentModel.DataAnnotations;

namespace Erp.Domain.Entities;

public sealed class Country : EntityBase
{
    [MaxLength(2)] public string Code { get; set; } = string.Empty;
    [MaxLength(128)] public string Name { get; set; } = string.Empty;
    [MaxLength(128)] public string NameBn { get; set; } = string.Empty;
    [MaxLength(8)] public string ThreeLetterCode { get; set; } = string.Empty;
    public int NumericCode { get; set; }
    public bool Published { get; set; } = true;
    public int DisplayOrder { get; set; }
}

public sealed class StateProvince : EntityBase
{
    public Guid CountryId { get; set; }
    [MaxLength(160)] public string Name { get; set; } = string.Empty;
    [MaxLength(160)] public string NameEn { get; set; } = string.Empty;
    [MaxLength(160)] public string NameBn { get; set; } = string.Empty;
    [MaxLength(32)] public string Abbreviation { get; set; } = string.Empty;
    public bool Published { get; set; } = true;
    public int DisplayOrder { get; set; }
}

public sealed class LanguagePack : EntityBase
{
    [MaxLength(16)] public string Code { get; set; } = string.Empty;
    [MaxLength(128)] public string Name { get; set; } = string.Empty;
    [MaxLength(128)] public string NativeName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsRtl { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Address : TenantCatalogEntity
{
    [MaxLength(32)] public string OwnerType { get; set; } = "User";
    public Guid OwnerId { get; set; }
    [MaxLength(64)] public string Label { get; set; } = "Primary";
    [MaxLength(160)] public string RecipientName { get; set; } = string.Empty;
    [MaxLength(32)] public string PhoneNumber { get; set; } = string.Empty;
    [MaxLength(256)] public string Line1 { get; set; } = string.Empty;
    [MaxLength(256)] public string? Line2 { get; set; }
    [MaxLength(128)] public string City { get; set; } = string.Empty;
    public Guid? CountryId { get; set; }
    public Guid? StateProvinceId { get; set; }
    [MaxLength(32)] public string? PostalCode { get; set; }
    public bool IsDefault { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EventLog : TenantCatalogEntity
{
    [MaxLength(32)] public string Severity { get; set; } = "Info";
    [MaxLength(64)] public string Source { get; set; } = "api";
    [MaxLength(128)] public string EventType { get; set; } = string.Empty;
    [MaxLength(1024)] public string Message { get; set; } = string.Empty;
    public string DetailsJson { get; set; } = "{}";
    [MaxLength(128)] public string? CorrelationId { get; set; }
    public Guid? UserId { get; set; }
    [MaxLength(64)] public string? IpAddress { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PlatformMfaCode : EntityBase
{
    [MaxLength(256)] public string CodeHash { get; set; } = string.Empty;
    [MaxLength(128)] public string Label { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
