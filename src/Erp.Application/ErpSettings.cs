using Erp.Domain.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace Erp.Application;

public static class ErpSettings
{
    public const string MinimumPasswordLength = "Security:MinimumPasswordLength";
    public const string DefaultLanguage = "Localization:DefaultLanguage";
    public const string DefaultPageSize = "Pagination:DefaultPageSize";
    public const string EmailDispatchIntervalSeconds = "Communication:EmailQueue:DispatchIntervalSeconds";
    public const string DefaultCountry = "Platform:Jurisdiction:DefaultCountry";
    public const string DefaultCurrency = "Platform:Jurisdiction:DefaultCurrency";
    public const string DefaultTimeZone = "Platform:Jurisdiction:DefaultTimeZone";
    public const string PlatformDefaultLanguage = "Platform:Localization:DefaultLanguage";
    public const string FallbackLanguage = "Platform:Localization:FallbackLanguage";
    public const string SupportedLanguages = "Platform:Localization:SupportedLanguages";

    public static readonly (string Key, string DefaultValue)[] Definitions =
    [
        (MinimumPasswordLength, "8"),
        (DefaultLanguage, "bn-BD"),
        (DefaultPageSize, "20"),
        (EmailDispatchIntervalSeconds, "60"),
        (DefaultCountry, "BD"),
        (DefaultCurrency, "BDT"),
        (DefaultTimeZone, "Asia/Dhaka"),
        (PlatformDefaultLanguage, "bn-BD"),
        (FallbackLanguage, "en"),
        (SupportedLanguages, "bn-BD,en")
    ];

    public static IReadOnlySet<string> Keys { get; } = Definitions.Select(d => d.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Publishes the existing ERP configuration keys in ABP's setting catalog.
/// The ERP effective-dated configuration engine remains the source of values.
/// </summary>
public sealed class ErpSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        foreach (var (key, defaultValue) in ErpSettings.Definitions)
        {
            context.Add(new SettingDefinition(key, defaultValue)
            {
                DisplayName = L("Setting:" + key),
                Description = L("Setting:" + key + ".desc"),
                IsVisibleToClients = true,
                IsInherited = true
            });
        }
    }

    private static LocalizableString L(string name) => LocalizableString.Create<ErpResource>(name);
}

/// <summary>
/// ABP setting value provider adapter that resolves values through the
/// existing five-level, effective-dated ConfigurationService.
/// </summary>
public sealed class ErpConfigurationSettingValueProvider : ISettingValueProvider, ITransientDependency
{
    public const string ProviderName = "ErpConfiguration";
    public string Name => ProviderName;

    private readonly ConfigurationService _configuration;
    private readonly ITenantContext _tenantContext;

    public ErpConfigurationSettingValueProvider(ConfigurationService configuration, ITenantContext tenantContext)
    {
        _configuration = configuration;
        _tenantContext = tenantContext;
    }

    public async Task<string?> GetOrNullAsync(SettingDefinition setting)
    {
        if (!ErpSettings.Keys.Contains(setting.Name)) return null;
        try
        {
            var resolved = await _configuration.ResolveAsync(_tenantContext.TenantId, setting.Name);
            return resolved.Value;
        }
        catch (ErpException)
        {
            return null;
        }
    }

    public async Task<List<SettingValue>> GetAllAsync(SettingDefinition[] settings)
    {
        var result = new List<SettingValue>();
        foreach (var setting in settings)
        {
            var value = await GetOrNullAsync(setting);
            if (value is not null)
            {
                result.Add(new SettingValue(setting.Name, value));
            }
        }
        return result;
    }
}
