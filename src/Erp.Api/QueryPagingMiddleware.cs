using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Erp.Api;

/// <summary>
/// Provides consistent server-side paging, search, filtering and sorting for JSON array
/// list endpoints when the caller supplies page/pageSize query parameters. Endpoints
/// that already return a paged object are left untouched.
/// </summary>
public sealed class QueryPagingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly RequestDelegate _next;

    public QueryPagingMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var wantsPaging = HttpMethods.IsGet(context.Request.Method)
            && (context.Request.Query.ContainsKey("page") || context.Request.Query.ContainsKey("pageSize"));
        if (!wantsPaging)
        {
            await _next(context);
            return;
        }

        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await _next(context);
            buffer.Position = 0;
            var contentType = context.Response.ContentType ?? string.Empty;
            if (context.Response.StatusCode == StatusCodes.Status200OK && contentType.Contains("json", StringComparison.OrdinalIgnoreCase))
            {
                string raw;
                using (var reader = new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true))
                {
                    raw = await reader.ReadToEndAsync();
                }

                JsonDocument? doc = null;
                try { doc = JsonDocument.Parse(raw); } catch (JsonException) { doc = null; }
                if (doc is not null)
                {
                    using (doc)
                    {
                        if (doc.RootElement.ValueKind == JsonValueKind.Array)
                        {
                            var items = doc.RootElement.EnumerateArray().Select(e => e.Clone()).ToList();
                            items = ApplyFilters(items, context.Request.Query);
                            items = ApplySort(items, context.Request.Query);

                            var totalCount = items.Count;
                            var pageSize = ParseInt(context.Request.Query["pageSize"].FirstOrDefault(), 20, 1, 200);
                            var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
                            var page = ParseInt(context.Request.Query["page"].FirstOrDefault(), 1, 1, int.MaxValue);
                            if (totalPages > 0 && page > totalPages) page = totalPages;
                            var pageItems = items.Skip((page - 1) * pageSize).Take(pageSize).ToList();

                            var payload = JsonSerializer.Serialize(new
                            {
                                items = pageItems,
                                page,
                                pageSize,
                                totalCount,
                                totalPages
                            }, JsonOptions);

                            context.Response.ContentType = "application/json; charset=utf-8";
                            context.Response.ContentLength = null;
                            context.Response.Body = originalBody;
                            await context.Response.WriteAsync(payload);
                            return;
                        }
                    }
                }
            }

            buffer.Position = 0;
            context.Response.Body = originalBody;
            await buffer.CopyToAsync(originalBody);
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }

    private static List<JsonElement> ApplyFilters(List<JsonElement> items, IQueryCollection query)
    {
        var search = (query["search"].FirstOrDefault() ?? query["q"].FirstOrDefault() ?? string.Empty).Trim();
        var status = (query["status"].FirstOrDefault() ?? string.Empty).Trim();
        var severity = (query["severity"].FirstOrDefault() ?? string.Empty).Trim();

        if (string.IsNullOrEmpty(search) && string.IsNullOrEmpty(status) && string.IsNullOrEmpty(severity)) return items;

        return items.Where(item =>
        {
            if (item.ValueKind != JsonValueKind.Object) return false;
            if (!string.IsNullOrEmpty(status) && !MatchesProperty(item, "status", status)) return false;
            if (!string.IsNullOrEmpty(severity) && !MatchesProperty(item, "severity", severity)) return false;
            if (!string.IsNullOrEmpty(search))
            {
                foreach (var prop in item.EnumerateObject())
                {
                    var val = prop.Value.ValueKind switch
                    {
                        JsonValueKind.String => prop.Value.GetString(),
                        JsonValueKind.Number => prop.Value.GetRawText(),
                        JsonValueKind.True => "true",
                        JsonValueKind.False => "false",
                        JsonValueKind.Null => null,
                        _ => prop.Value.GetRawText()
                    };
                    if (val is not null && val.Contains(search, StringComparison.OrdinalIgnoreCase)) return true;
                }
                return false;
            }
            return true;
        }).ToList();
    }

    private static bool MatchesProperty(JsonElement item, string property, string expected)
    {
        foreach (var prop in item.EnumerateObject())
        {
            if (string.Equals(prop.Name, property, StringComparison.OrdinalIgnoreCase))
            {
                var val = prop.Value.ValueKind == JsonValueKind.String ? prop.Value.GetString() : prop.Value.GetRawText();
                return string.Equals(val, expected, StringComparison.OrdinalIgnoreCase);
            }
        }
        return false;
    }

    private static List<JsonElement> ApplySort(List<JsonElement> items, IQueryCollection query)
    {
        var sortBy = (query["sortBy"].FirstOrDefault() ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(sortBy)) return items;
        var descending = string.Equals(query["sortDir"].FirstOrDefault(), "desc", StringComparison.OrdinalIgnoreCase);
        return descending
            ? items.OrderByDescending(x => GetSortKey(x, sortBy), SortComparer.Instance).ToList()
            : items.OrderBy(x => GetSortKey(x, sortBy), SortComparer.Instance).ToList();
    }

    private static SortValue GetSortKey(JsonElement item, string property)
    {
        if (item.ValueKind != JsonValueKind.Object) return new SortValue(null, null);
        foreach (var prop in item.EnumerateObject())
        {
            if (!string.Equals(prop.Name, property, StringComparison.OrdinalIgnoreCase)) continue;
            if (prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetDecimal(out var dec))
                return new SortValue(dec, prop.Value.GetRawText());
            if (prop.Value.ValueKind == JsonValueKind.String)
            {
                var str = prop.Value.GetString() ?? string.Empty;
                return DateTimeOffset.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt)
                    ? new SortValue(dt.UtcDateTime.Ticks, str)
                    : new SortValue(null, str);
            }
            if (prop.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                return new SortValue(prop.Value.ValueKind == JsonValueKind.True ? 1m : 0m, prop.Value.GetRawText());
            return new SortValue(null, prop.Value.GetRawText());
        }
        return new SortValue(null, null);
    }

    private static int ParseInt(string? raw, int fallback, int min, int max)
    {
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)) return fallback;
        return Math.Clamp(value, min, max);
    }

    private readonly record struct SortValue(decimal? Number, string? Text);

    private sealed class SortComparer : IComparer<SortValue>
    {
        public static readonly SortComparer Instance = new();
        public int Compare(SortValue x, SortValue y)
        {
            if (x.Number.HasValue && y.Number.HasValue) return x.Number.Value.CompareTo(y.Number.Value);
            if (x.Number.HasValue) return -1;
            if (y.Number.HasValue) return 1;
            return string.Compare(x.Text ?? string.Empty, y.Text ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }
    }
}
