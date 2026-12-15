using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Persistence;

public static partial class DbSeeder
{
    public static async Task EnsureErrorLocalizationAsync(ErpDbContext db, CancellationToken ct = default)
    {
        var existing = await db.LocalizationResources.IgnoreQueryFilters()
            .Where(r => r.Module == "Core" && r.TenantId == null && r.ResourceKey.StartsWith("error."))
            .Select(r => r.ResourceKey + ":" + r.Locale)
            .ToListAsync(ct);
        var keys = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = false;
        foreach (var entry in LocalizationService.FallbackMessages)
        {
            var key = "error." + entry.Key;
            if (!keys.Contains(key + ":bn-BD"))
            {
                db.LocalizationResources.Add(new LocalizationResource { Module = "Core", ResourceKey = key, Locale = "bn-BD", Version = 1, Text = entry.Value.Bn, Status = "Published", PublishedAtUtc = DateTime.UtcNow });
                added = true;
            }
            if (!keys.Contains(key + ":en"))
            {
                db.LocalizationResources.Add(new LocalizationResource { Module = "Core", ResourceKey = key, Locale = "en", Version = 1, Text = entry.Value.En, Status = "Published", PublishedAtUtc = DateTime.UtcNow });
                added = true;
            }
        }
        if (added) await db.SaveChangesAsync(ct);
    }
}
