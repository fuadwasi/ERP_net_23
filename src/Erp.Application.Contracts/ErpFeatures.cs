using Erp.Domain.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Localization;

namespace Erp.Application;

public static class ErpFeatures
{
    public static readonly string[] CoreModuleIds =
    [
        "core.tenant", "core.identity", "core.organization", "core.authorization", "core.configuration",
        "core.communication", "core.audit", "core.workflow", "core.documents", "core.api",
        "core.localization", "core.legal", "core.caching", "core.bulk", "core.modules"
    ];

    public const string HrEmployees = "module:hr.employees";
    public const string CrmQuotations = "module:crm.quotations";

    public static IEnumerable<(string Key, string DefaultValue)> Definitions()
    {
        foreach (var id in CoreModuleIds)
        {
            yield return ("module:" + id, "true");
        }
        yield return (HrEmployees, "false");
        yield return (CrmQuotations, "false");
    }
}

/// <summary>
/// Publishes module entitlement feature keys in ABP's feature catalog while
/// the existing FeatureEntitlement/ModuleRegistry policy remains authoritative.
/// </summary>
public sealed class ErpFeatureDefinitionProvider : FeatureDefinitionProvider
{
    public override void Define(IFeatureDefinitionContext context)
    {
        var group = context.AddGroup("ErpModules", L("Feature:ErpModules"));
        foreach (var (key, defaultValue) in ErpFeatures.Definitions())
        {
            group.AddFeature(key, defaultValue, L("Feature:" + key), L("Feature:" + key + ".desc"));
        }
    }

    private static LocalizableString L(string name) => LocalizableString.Create<ErpResource>(name);
}

/// <summary>
/// ABP feature value provider backed by the ERP tenant entitlement policy.
/// </summary>
public sealed class ErpFeatureValueProvider : IFeatureValueProvider, ITransientDependency
{
    public const string ProviderName = "ErpEntitlements";
    public string Name => ProviderName;

    private readonly ITenantContext _tenantContext;
    private readonly IModuleRegistry _moduleRegistry;

    public ErpFeatureValueProvider(ITenantContext tenantContext, IModuleRegistry moduleRegistry)
    {
        _tenantContext = tenantContext;
        _moduleRegistry = moduleRegistry;
    }

    public async Task<string?> GetOrNullAsync(FeatureDefinition feature)
    {
        if (!_tenantContext.TenantId.HasValue) return null;
        if (!feature.Name.StartsWith("module:", StringComparison.OrdinalIgnoreCase)) return null;
        var moduleId = feature.Name["module:".Length..];
        try
        {
            return await _moduleRegistry.IsModuleEnabledAsync(_tenantContext.TenantId.Value, moduleId)
                ? "true"
                : "false";
        }
        catch (ErpException)
        {
            return null;
        }
    }
}
