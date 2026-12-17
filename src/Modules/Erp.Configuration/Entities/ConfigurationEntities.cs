using System.ComponentModel.DataAnnotations;

namespace Erp.Domain.Entities;

public sealed class ConfigurationDefinition : EntityBase
{
    [MaxLength(256)] public string Key { get; set; } = string.Empty;
    [MaxLength(256)] public string DisplayNameKey { get; set; } = string.Empty;
    [MaxLength(256)] public string DescriptionKey { get; set; } = string.Empty;
    [MaxLength(32)] public string DataType { get; set; } = "string";
    [MaxLength(1024)] public string DefaultValue { get; set; } = string.Empty;
    [MaxLength(256)] public string AllowedScopesCsv { get; set; } = "Platform,Tenant,Branch,Module,User";
    public bool IsOverridable { get; set; } = true;
    public bool IsMandatoryMinimum { get; set; }
    [MaxLength(256)] public string? ValidationPattern { get; set; }
    [MaxLength(32)] public string Sensitivity { get; set; } = "Public";
}

public sealed class ConfigurationValue : TenantCatalogEntity
{
    [MaxLength(256)] public string Key { get; set; } = string.Empty;
    [MaxLength(32)] public string Scope { get; set; } = "Tenant";
    [MaxLength(128)] public string ScopeReference { get; set; } = string.Empty;
    [MaxLength(2048)] public string Value { get; set; } = string.Empty;
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveToUtc { get; set; }
    public int Version { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ConfigurationVersion : TenantCatalogEntity
{
    [MaxLength(256)] public string Key { get; set; } = string.Empty;
    [MaxLength(32)] public string Scope { get; set; } = "Tenant";
    [MaxLength(128)] public string ScopeReference { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    [MaxLength(2048)] public string? PreviousValue { get; set; }
    [MaxLength(2048)] public string NewValue { get; set; } = string.Empty;
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(512)] public string? ApprovalMetadata { get; set; }
}

public sealed class SecretReference : TenantEntity
{
    [MaxLength(128)] public string Name { get; set; } = string.Empty;
    [MaxLength(128)] public string ProviderKey { get; set; } = string.Empty;
    [MaxLength(64)] public string MaskedHint { get; set; } = "****";
    public int Version { get; set; } = 1;
    public DateTime? LastRotatedAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
