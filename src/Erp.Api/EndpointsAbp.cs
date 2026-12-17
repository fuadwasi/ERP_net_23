using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Erp.Application;

namespace Erp.Api;

/// <summary>
/// ABP Angular compatibility endpoints. These provide the application
/// configuration and localization payloads expected by @abp/ng.core while the
/// existing /api/v1 endpoints and JWT/MFA flow remain the authoritative API.
/// </summary>
public static class EndpointsAbp
{
    public static void MapAbp(this WebApplication app)
    {
        app.MapGet("/api/abp/api-definition", () =>
        {
            static object Action(string name, string method, string url, object[]? parameters = null, object[]? parametersOnMethod = null) => new
            {
                uniqueName = name,
                name,
                httpMethod = method,
                url,
                supportedVersions = Array.Empty<string>(),
                parametersOnMethod = parametersOnMethod ?? Array.Empty<object>(),
                parameters = parameters ?? Array.Empty<object>(),
                returnValue = new { type = "System.Object", typeSimple = "any" },
                allowAnonymous = true
            };

            var localizationParametersOnMethod = new object[]
            {
                new
                {
                    name = "cultureName",
                    typeAsString = "System.String",
                    type = "System.String",
                    typeSimple = "string",
                    isOptional = true,
                    defaultValue = (object?)null
                }
            };
            var localizationParameters = new object[]
            {
                new
                {
                    nameOnMethod = "cultureName",
                    name = "cultureName",
                    jsonName = "cultureName",
                    type = "System.String",
                    typeSimple = "string",
                    isOptional = true,
                    defaultValue = (object?)null,
                    constraintTypes = Array.Empty<string>(),
                    bindingSourceId = "Query"
                }
            };

            return Results.Ok(new
            {
                modules = new Dictionary<string, object>
                {
                    ["app"] = new
                    {
                        rootPath = "app",
                        remoteServiceName = "default",
                        controllers = new Dictionary<string, object>
                        {
                            ["ErpCompatibility"] = new
                            {
                                controllerName = "ErpCompatibility",
                                controllerGroupName = "ErpCompatibility",
                                isRemoteService = true,
                                isIntegrationService = false,
                                apiVersion = "1.0",
                                type = "Erp.Api.EndpointsAbp",
                                interfaces = Array.Empty<object>(),
                                actions = new Dictionary<string, object>
                                {
                                    ["GetApplicationConfiguration"] = Action("GetApplicationConfiguration", "GET", "api/abp/application-configuration"),
                                    ["GetApplicationLocalization"] = Action("GetApplicationLocalization", "GET", "api/abp/application-localization", localizationParameters, localizationParametersOnMethod)
                                }
                            }
                        }
                    }
                },
                types = new Dictionary<string, object>()
            });
        });

        app.MapGet("/api/abp/application-configuration", (HttpContext ctx) =>
        {
            var culture = RequestedCulture(ctx);
            var texts = ErpAbpLocalizationCatalog.GetTexts(culture);
            var currentCulture = ErpAbpLocalizationCatalog.GetCurrentCulture(culture);
            var authenticated = ctx.User.Identity?.IsAuthenticated == true;
            var userId = ctx.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            var tenantId = ctx.User.FindFirstValue("tenant_id");
            var email = ctx.User.FindFirstValue(JwtRegisteredClaimNames.Email);
            var name = ctx.User.FindFirstValue("display_name");
            return Results.Ok(new
            {
                localization = new
                {
                    values = new Dictionary<string, Dictionary<string, string>>
                    {
                        [culture] = new(texts, StringComparer.OrdinalIgnoreCase)
                    },
                    resources = new Dictionary<string, object>
                    {
                        ["Erp"] = new { texts, baseResources = Array.Empty<string>() }
                    },
                    languages = ErpAbpLocalizationCatalog.GetLanguages(),
                    currentCulture,
                    defaultResourceName = "Erp",
                    languagesMap = new Dictionary<string, object>(),
                    languageFilesMap = new Dictionary<string, object>(),
                    useRouteBasedCulture = false
                },
                auth = new
                {
                    grantedPolicies = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                },
                setting = new
                {
                    values = new Dictionary<string, string>
                    {
                        ["Localization:DefaultLanguage"] = "bn-BD",
                        ["Platform:Jurisdiction:DefaultCountry"] = "BD",
                        ["Platform:Jurisdiction:DefaultCurrency"] = "BDT",
                        ["Platform:Jurisdiction:DefaultTimeZone"] = "Asia/Dhaka"
                    }
                },
                currentUser = new
                {
                    isAuthenticated = authenticated,
                    id = authenticated ? userId : null,
                    tenantId = authenticated ? tenantId : null,
                    userName = authenticated ? email : null,
                    name = authenticated ? name : null,
                    email = authenticated ? email : null,
                    emailVerified = authenticated,
                    phoneNumberVerified = false,
                    roles = Array.Empty<string>()
                },
                features = new { values = new Dictionary<string, string>() },
                globalFeatures = new { enabledFeatures = Array.Empty<string>() },
                multiTenancy = new { isEnabled = true },
                currentTenant = new
                {
                    id = authenticated ? tenantId : null,
                    name = (string?)null,
                    isAvailable = true
                },
                timing = new
                {
                    timeZone = new
                    {
                        iana = new { timeZoneName = "Asia/Dhaka" },
                        windows = new { timeZoneId = "Bangladesh Standard Time" }
                    }
                },
                clock = new { kind = "Utc" },
                objectExtensions = new
                {
                    modules = new Dictionary<string, object>(),
                    enums = new Dictionary<string, object>()
                },
                extraProperties = new Dictionary<string, object>()
            });
        });

        app.MapGet("/api/abp/application-localization", (HttpContext ctx, string? cultureName) =>
        {
            var culture = ErpAbpLocalizationCatalog.NormalizeCulture(cultureName ?? RequestedCulture(ctx));
            var texts = ErpAbpLocalizationCatalog.GetTexts(culture);
            return Results.Ok(new
            {
                resources = new Dictionary<string, object>
                {
                    ["Erp"] = new { texts, baseResources = Array.Empty<string>() }
                },
                currentCulture = ErpAbpLocalizationCatalog.GetCurrentCulture(culture)
            });
        });
    }

    private static string RequestedCulture(HttpContext ctx)
    {
        var explicitLocale = ctx.Request.Headers["X-Locale"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(explicitLocale)) return explicitLocale;
        return ctx.Request.Headers["Accept-Language"].FirstOrDefault() ?? "en";
    }
}
