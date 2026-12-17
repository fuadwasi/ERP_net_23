using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Localization.Infrastructure.Persistence;

public sealed class LocalizationResourceRepository : RepositoryBase<LocalizationResource>, ILocalizationResourceRepository
{
    public LocalizationResourceRepository(ErpDbContext db) : base(db) { }
    public async Task<LocalizationResource?> GetPublishedAsync(Guid? tenantId, string module, string key, string locale, CancellationToken ct = default)
    {
        var list = await Set.IgnoreQueryFilters().Where(r => r.Module == module && r.ResourceKey == key && r.Locale == locale && r.Status == "Published" && (r.TenantId == null || r.TenantId == tenantId)).ToListAsync(ct);
        return list.OrderByDescending(r => r.TenantId.HasValue && tenantId.HasValue && r.TenantId == tenantId).ThenByDescending(r => r.Version).FirstOrDefault();
    }
    public async Task<IReadOnlyList<LocalizationResource>> ListAsync(string? module = null, string? locale = null, Guid? tenantId = null, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(r => r.TenantId == null || r.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(module)) q = q.Where(r => r.Module == module);
        if (!string.IsNullOrWhiteSpace(locale)) q = q.Where(r => r.Locale == locale);
        return await q.OrderBy(r => r.Module).ThenBy(r => r.ResourceKey).ThenBy(r => r.Locale).ThenByDescending(r => r.Version).ToListAsync(ct);
    }
}
