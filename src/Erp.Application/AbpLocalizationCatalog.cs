using System.Reflection;
using System.Text.Json;
using Erp.Domain.Localization;

namespace Erp.Application;

/// <summary>
/// Exposes the embedded ABP localization resource catalog to the
/// /api/abp/application-configuration and /api/abp/application-localization
/// compatibility endpoints consumed by ABP Angular.
/// </summary>
public static class ErpAbpLocalizationCatalog
{
    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> Catalogs = new(LoadCatalogs);

    public static IReadOnlyDictionary<string, string> GetTexts(string? requestedCulture)
    {
        var culture = NormalizeCulture(requestedCulture);
        return Catalogs.Value.TryGetValue(culture, out var texts)
            ? texts
            : Catalogs.Value.TryGetValue("en", out var fallback) ? fallback : new Dictionary<string, string>();
    }

    public static string NormalizeCulture(string? requestedCulture)
    {
        if (string.IsNullOrWhiteSpace(requestedCulture)) return "en";
        var first = requestedCulture.Split(',')[0].Split(';')[0].Trim();
        if (first.StartsWith("bn", StringComparison.OrdinalIgnoreCase)) return "bn-BD";
        if (first.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return "en";
        return "en";
    }

    public static object GetCurrentCulture(string? requestedCulture)
    {
        var culture = NormalizeCulture(requestedCulture);
        return culture == "bn-BD"
            ? new
            {
                displayName = "বাংলা (বাংলাদেশ)",
                englishName = "Bangla (Bangladesh)",
                threeLetterIsoLanguageName = "ben",
                twoLetterIsoLanguageName = "bn",
                isRightToLeft = false,
                cultureName = "bn-BD",
                name = "bn-BD",
                nativeName = "বাংলা (বাংলাদেশ)",
                dateTimeFormat = new
                {
                    calendarAlgorithmType = "SolarCalendar",
                    dateTimeFormatLong = "dddd, dd MMMM yyyy",
                    shortDatePattern = "dd/MM/yyyy",
                    fullDateTimePattern = "dddd, dd MMMM yyyy h:mm:ss tt",
                    dateSeparator = "/",
                    shortTimePattern = "h:mm tt",
                    longTimePattern = "h:mm:ss tt"
                }
            }
            : new
            {
                displayName = "English",
                englishName = "English",
                threeLetterIsoLanguageName = "eng",
                twoLetterIsoLanguageName = "en",
                isRightToLeft = false,
                cultureName = "en",
                name = "en",
                nativeName = "English",
                dateTimeFormat = new
                {
                    calendarAlgorithmType = "GregorianCalendar",
                    dateTimeFormatLong = "dddd, MMMM d, yyyy",
                    shortDatePattern = "M/d/yyyy",
                    fullDateTimePattern = "dddd, MMMM d, yyyy h:mm:ss tt",
                    dateSeparator = "/",
                    shortTimePattern = "h:mm tt",
                    longTimePattern = "h:mm:ss tt"
                }
            };
    }

    public static IReadOnlyList<object> GetLanguages() =>
    [
        new { cultureName = "en", uiCultureName = "en", displayName = "English", twoLetterISOLanguageName = "en" },
        new { cultureName = "bn-BD", uiCultureName = "bn-BD", displayName = "বাংলা", twoLetterISOLanguageName = "bn" }
    ];

    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadCatalogs()
    {
        var assembly = typeof(ErpResource).Assembly;
        var result = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (culture, fileName) in new[] { ("en", "en.json"), ("bn-BD", "bn-BD.json") })
        {
            var resourceName = $"Erp.Domain.Localization.Erp.{fileName}";
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                result[culture] = new Dictionary<string, string>();
                continue;
            }
            using var document = JsonDocument.Parse(stream);
            var texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (document.RootElement.TryGetProperty("texts", out var textsElement) && textsElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in textsElement.EnumerateObject())
                {
                    texts[property.Name] = property.Value.GetString() ?? string.Empty;
                }
            }
            result[culture] = texts;
        }
        return result;
    }
}
