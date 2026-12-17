using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;

namespace Erp.Api;

/// <summary>
/// Builds the ABP API-definition document from the live ASP.NET Core endpoint
/// table. The ERP compatibility facade still serves the existing /api/v1
/// contracts, while the generated metadata groups them into logical ERP
/// controllers so ABP Angular proxies cover the full API surface.
/// </summary>
public static partial class ApiDefinitionBuilder
{
    private static readonly HashSet<Type> SimpleTypes =
    [
        typeof(string), typeof(bool), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort),
        typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal),
        typeof(char), typeof(Guid), typeof(DateTime), typeof(DateTimeOffset), typeof(DateOnly), typeof(TimeOnly),
        typeof(TimeSpan)
    ];

    public static Dictionary<string, object> BuildControllers(EndpointDataSource dataSource)
    {
        var controllers = new Dictionary<string, Dictionary<string, object>>(StringComparer.Ordinal);
        var usedActionNames = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (var endpoint in dataSource.Endpoints.OfType<RouteEndpoint>())
        {
            var raw = endpoint.RoutePattern.RawText;
            if (string.IsNullOrWhiteSpace(raw)
                || (!raw.StartsWith("/api/v1/", StringComparison.OrdinalIgnoreCase)
                    && !raw.StartsWith("/api/app/", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods;
            if (methods is null || methods.Count == 0)
            {
                continue;
            }

            var method = methods[0].ToUpperInvariant();
            var controllerName = ControllerNameFor(raw);
            var actionName = BuildActionName(method, raw);
            if (!usedActionNames.TryGetValue(controllerName, out var used))
            {
                used = new HashSet<string>(StringComparer.Ordinal);
                usedActionNames[controllerName] = used;
            }
            var uniqueActionName = actionName;
            var suffix = 2;
            while (!used.Add(uniqueActionName))
            {
                uniqueActionName = actionName + suffix++;
            }

            if (!controllers.TryGetValue(controllerName, out var controller))
            {
                controller = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["controllerName"] = controllerName,
                    ["controllerGroupName"] = controllerName,
                    ["isRemoteService"] = true,
                    ["isIntegrationService"] = false,
                    ["apiVersion"] = "1.0",
                    ["type"] = $"Erp.Api.{controllerName}",
                    ["interfaces"] = Array.Empty<object>(),
                    ["actions"] = new Dictionary<string, object>(StringComparer.Ordinal)
                };
                controllers[controllerName] = controller;
            }

            var actions = (Dictionary<string, object>)controller["actions"];
            actions[uniqueActionName] = BuildAction(endpoint, method, raw, uniqueActionName);
        }

        return controllers.ToDictionary(
            pair => pair.Key,
            pair => (object)pair.Value,
            StringComparer.Ordinal);
    }

    private static object BuildAction(RouteEndpoint endpoint, string method, string raw, string actionName)
    {
        var routeParameters = endpoint.RoutePattern.Parameters
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var url = NormalizeRoute(raw);
        var parametersOnMethod = new List<object>();
        var parameters = new List<object>();

        foreach (var binding in endpoint.Metadata.GetOrderedMetadata<IParameterBindingMetadata>())
        {
            var info = binding.ParameterInfo;
            var type = info.ParameterType;
            if (IsIgnored(type))
            {
                continue;
            }

            var name = info.Name ?? binding.Name;
            var bindingSource = routeParameters.Contains(name)
                ? "Path"
                : IsBodyType(type)
                    ? "Body"
                    : IsFormFile(type)
                        ? "FormFile"
                        : "Query";
            var typeSimple = TypeSimple(type, bindingSource);
            var optional = binding.IsOptional || IsNullable(type);
            var defaultValue = info.HasDefaultValue ? info.DefaultValue : null;

            parametersOnMethod.Add(new
            {
                name,
                typeAsString = type.FullName ?? type.Name,
                type = type.FullName ?? type.Name,
                typeSimple,
                isOptional = optional,
                defaultValue
            });
            parameters.Add(new
            {
                nameOnMethod = name,
                name,
                jsonName = name,
                type = type.FullName ?? type.Name,
                typeSimple,
                isOptional = optional,
                defaultValue,
                constraintTypes = Array.Empty<string>(),
                bindingSourceId = bindingSource
            });
        }

        var normalizedPath = "/" + NormalizeRoute(raw).TrimEnd('/');
        if (method == "GET"
            && normalizedPath.Equals("/api/app/exports/{id}/download", StringComparison.OrdinalIgnoreCase))
        {
            parametersOnMethod.Add(new
            {
                name = "token",
                typeAsString = "System.String",
                type = "System.String",
                typeSimple = "string",
                isOptional = false,
                defaultValue = (object?)null
            });
            parameters.Add(new
            {
                nameOnMethod = "token",
                name = "token",
                jsonName = "token",
                type = "System.String",
                typeSimple = "string",
                isOptional = false,
                defaultValue = (object?)null,
                constraintTypes = Array.Empty<string>(),
                bindingSourceId = "Query"
            });
        }
        if (method == "POST"
            && (normalizedPath.Equals("/api/app/documents", StringComparison.OrdinalIgnoreCase)
                || normalizedPath.Equals("/api/app/imports", StringComparison.OrdinalIgnoreCase)))
        {
            parametersOnMethod.Add(new
            {
                name = "form",
                typeAsString = "Microsoft.AspNetCore.Http.IFormCollection",
                type = "Microsoft.AspNetCore.Http.IFormCollection",
                typeSimple = "FormData",
                isOptional = false,
                defaultValue = (object?)null
            });
            parameters.Add(new
            {
                nameOnMethod = "form",
                name = "form",
                jsonName = "form",
                type = "Microsoft.AspNetCore.Http.IFormCollection",
                typeSimple = "FormData",
                isOptional = false,
                defaultValue = (object?)null,
                constraintTypes = Array.Empty<string>(),
                bindingSourceId = "FormFile"
            });
        }

        var allowAnonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
        return new
        {
            uniqueName = actionName,
            name = actionName,
            httpMethod = method,
            url,
            supportedVersions = Array.Empty<string>(),
            parametersOnMethod,
            parameters,
            returnValue = new { type = "System.Object", typeSimple = "any" },
            allowAnonymous
        };
    }

    private static string NormalizeRoute(string raw)
    {
        var url = raw.TrimStart('/');
        return RouteParameterRegex().Replace(url, match => "{" + match.Groups[1].Value + "}");
    }

    private static string BuildActionName(string method, string raw)
    {
        var withoutQuery = raw.Split('?')[0];
        var normalized = RouteParameterRegex().Replace(withoutQuery, match => "By" + Pascal(match.Groups[1].Value));
        var segments = normalized
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Where(s => !s.Equals("api", StringComparison.OrdinalIgnoreCase)
                && !s.Equals("v1", StringComparison.OrdinalIgnoreCase)
                && !s.Equals("app", StringComparison.OrdinalIgnoreCase));
        var name = method[..1] + method[1..].ToLowerInvariant() + string.Concat(segments.Select(Pascal));
        return string.IsNullOrWhiteSpace(name) ? method + "Root" : name;
    }

    private static string Pascal(string value)
    {
        var parts = Regex.Split(value, @"[^A-Za-z0-9]+").Where(p => p.Length > 0).ToArray();
        if (parts.Length == 0)
        {
            return string.Empty;
        }
        return string.Concat(parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
    }

    private static string ControllerNameFor(string raw)
    {
        var path = raw.ToLowerInvariant();
        if (path.StartsWith("/api/v1/auth", StringComparison.Ordinal)) return "Auth";
        if (path.StartsWith("/api/v1/platform/tenants", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/platform/audit", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/tenants", StringComparison.Ordinal)
            || path.StartsWith("/api/app/platform/tenants", StringComparison.Ordinal)
            || path.StartsWith("/api/app/platform/audit", StringComparison.Ordinal)
            || path.StartsWith("/api/app/tenants", StringComparison.Ordinal)) return "Tenants";
        if (path.StartsWith("/api/v1/platform/support-access", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/support-access", StringComparison.Ordinal)
            || path.StartsWith("/api/app/platform/support-access", StringComparison.Ordinal)
            || path.StartsWith("/api/app/support-access", StringComparison.Ordinal)) return "SupportAccess";
        if (path.StartsWith("/api/v1/users", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/invitations", StringComparison.Ordinal)
            || path.StartsWith("/api/app/users", StringComparison.Ordinal)
            || path.StartsWith("/api/app/invitations", StringComparison.Ordinal)) return "Users";
        if (path.StartsWith("/api/v1/org", StringComparison.Ordinal)
            || path.StartsWith("/api/app/org", StringComparison.Ordinal)) return "Organization";
        if (path.StartsWith("/api/v1/roles", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/permissions", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/approval-limits", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/delegations", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/data-access-policies", StringComparison.Ordinal)
            || path.StartsWith("/api/app/roles", StringComparison.Ordinal)
            || path.StartsWith("/api/app/permissions", StringComparison.Ordinal)
            || path.StartsWith("/api/app/approval-limits", StringComparison.Ordinal)
            || path.StartsWith("/api/app/delegations", StringComparison.Ordinal)
            || path.StartsWith("/api/app/data-access-policies", StringComparison.Ordinal)) return "Authorization";
        if (path.StartsWith("/api/v1/config", StringComparison.Ordinal)
            || path.StartsWith("/api/app/config", StringComparison.Ordinal)) return "Configuration";
        if (path.StartsWith("/api/v1/secrets", StringComparison.Ordinal)
            || path.StartsWith("/api/app/secrets", StringComparison.Ordinal)) return "Secrets";
        if (path.StartsWith("/api/v1/email", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/communications", StringComparison.Ordinal)
            || path.StartsWith("/api/app/email", StringComparison.Ordinal)
            || path.StartsWith("/api/app/communications", StringComparison.Ordinal)) return "Communication";
        if (path.StartsWith("/api/v1/localization", StringComparison.Ordinal)
            || path.StartsWith("/api/app/localization", StringComparison.Ordinal)) return "Localization";
        if (path.StartsWith("/api/v1/legal", StringComparison.Ordinal)
            || path.StartsWith("/api/app/legal", StringComparison.Ordinal)) return "Legal";
        if (path.StartsWith("/api/v1/audit", StringComparison.Ordinal)
            || path.StartsWith("/api/app/audit", StringComparison.Ordinal)) return "Audit";
        if (path.StartsWith("/api/v1/workflow", StringComparison.Ordinal)
            || path.StartsWith("/api/app/workflow", StringComparison.Ordinal)) return "Workflow";
        if (path.StartsWith("/api/v1/documents", StringComparison.Ordinal)
            || path.StartsWith("/api/app/documents", StringComparison.Ordinal)) return "Documents";
        if (path.StartsWith("/api/v1/numbering", StringComparison.Ordinal)
            || path.StartsWith("/api/app/numbering", StringComparison.Ordinal)) return "Numbering";
        if (path.StartsWith("/api/v1/jobs", StringComparison.Ordinal)
            || path.StartsWith("/api/app/jobs", StringComparison.Ordinal)) return "Jobs";
        if (path.StartsWith("/api/v1/api-clients", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/webhook-subscriptions", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/entitlements", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/search", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/notifications", StringComparison.Ordinal)
            || path.StartsWith("/api/app/api-clients", StringComparison.Ordinal)
            || path.StartsWith("/api/app/webhook-subscriptions", StringComparison.Ordinal)
            || path.StartsWith("/api/app/entitlements", StringComparison.Ordinal)
            || path.StartsWith("/api/app/search", StringComparison.Ordinal)
            || path.StartsWith("/api/app/notifications", StringComparison.Ordinal)) return "Integrations";
        if (path.StartsWith("/api/v1/modules", StringComparison.Ordinal)
            || path.StartsWith("/api/app/modules", StringComparison.Ordinal)) return "Modules";
        if (path.StartsWith("/api/v1/imports", StringComparison.Ordinal)
            || path.StartsWith("/api/v1/exports", StringComparison.Ordinal)
            || path.StartsWith("/api/app/imports", StringComparison.Ordinal)
            || path.StartsWith("/api/app/exports", StringComparison.Ordinal)) return "Bulk";
        if (path.StartsWith("/api/v1/retention", StringComparison.Ordinal)
            || path.StartsWith("/api/app/retention", StringComparison.Ordinal)) return "Governance";
        return "Core";
    }

    private static bool IsIgnored(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(CancellationToken)
            || t == typeof(HttpContext)
            || t == typeof(HttpRequest)
            || t == typeof(HttpResponse)
            || t == typeof(System.Security.Claims.ClaimsPrincipal)
            || t == typeof(Stream)
            || t == typeof(Microsoft.AspNetCore.Http.HttpContext)
            || t.Name == "HttpContext"
            || t.Name == "CancellationToken")
        {
            return true;
        }
        if (t.IsInterface)
        {
            // DI services are interfaces or application-layer classes; DTOs are
            // concrete records declared in the Erp.Api namespace.
            return true;
        }
        var ns = t.Namespace ?? string.Empty;
        return ns.StartsWith("Erp.Application", StringComparison.Ordinal)
            || ns.StartsWith("Erp.Domain", StringComparison.Ordinal)
            || ns.StartsWith("Erp.Infrastructure", StringComparison.Ordinal)
            || ns.StartsWith("Microsoft.Extensions", StringComparison.Ordinal);
    }

    private static bool IsBodyType(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (IsFormFile(t)) return false;
        if (SimpleTypes.Contains(t) || t.IsEnum) return false;
        if (t.IsArray || (t.IsGenericType && typeof(System.Collections.IEnumerable).IsAssignableFrom(t) && t != typeof(string))) return false;
        return t.IsClass || (t.IsValueType && !t.IsPrimitive && !t.IsEnum);
    }

    private static bool IsFormFile(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return typeof(Microsoft.AspNetCore.Http.IFormFile).IsAssignableFrom(t);
    }

    private static bool IsNullable(Type type)
    {
        return Nullable.GetUnderlyingType(type) is not null;
    }

    private static string TypeSimple(Type type, string bindingSource)
    {
        if (bindingSource == "Body")
        {
            return "any";
        }
        if (IsFormFile(type))
        {
            return "FormData";
        }
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(bool)) return "boolean";
        if (t == typeof(byte) || t == typeof(sbyte) || t == typeof(short) || t == typeof(ushort)
            || t == typeof(int) || t == typeof(uint) || t == typeof(long) || t == typeof(ulong)
            || t == typeof(float) || t == typeof(double) || t == typeof(decimal)) return "number";
        if (t == typeof(string) || t == typeof(Guid) || t == typeof(DateTime) || t == typeof(DateTimeOffset)
            || t == typeof(DateOnly) || t == typeof(TimeOnly) || t == typeof(TimeSpan) || t == typeof(char)) return "string";
        return "any";
    }

    [GeneratedRegex(@"\{([^}:?]+)[^}]*\}")]
    private static partial Regex RouteParameterRegex();
}
