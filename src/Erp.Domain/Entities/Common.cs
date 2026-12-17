using Volo.Abp.MultiTenancy;

namespace Erp.Domain.Entities;

public abstract class EntityBase
{
    public Guid Id { get; set; } = Guid.NewGuid();
}

public abstract class TenantEntity : EntityBase, IMultiTenant
{
    public Guid TenantId { get; set; }

    // ABP's IMultiTenant contract uses a nullable tenant id for host records.
    // ERP tenant-owned rows always have a tenant id, so the explicit bridge
    // maps an empty value back to Guid.Empty and keeps EF mapping unchanged.
    Guid? IMultiTenant.TenantId => TenantId;
}

public abstract class TenantCatalogEntity : EntityBase, IMultiTenant
{
    public Guid? TenantId { get; set; }
}

public static class DomainConstants
{
    public const string SupportedLanguages = "bn-BD,en";
    public const string DefaultLanguage = "bn-BD";
    public const string FallbackLanguage = "en";
    public const string DefaultCountry = "BD";
    public const string DefaultCurrency = "BDT";
    public const string DefaultTimeZone = "Asia/Dhaka";
    public const string NotLegalAdviceDisclaimer = "This legal rule content is provided for configuration purposes only, is not legal advice, and requires qualified Bangladesh legal/compliance review and sign-off before production use.";
    public static readonly string[] BaselineLocales = ["bn-BD", "en"];
    public static readonly string[] DataScopes = ["Own", "Assigned", "DirectReports", "Team", "Department", "Branch", "BusinessUnit", "AllTenant", "Explicit"];
}
