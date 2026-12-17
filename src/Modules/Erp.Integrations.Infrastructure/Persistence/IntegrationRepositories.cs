using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Integrations.Infrastructure.Persistence;

public sealed class ApiClientRepository : RepositoryBase<ApiClient>, IApiClientRepository
{
    public ApiClientRepository(ErpDbContext db) : base(db) { }
    public async Task<ApiClient?> GetByClientIdAsync(string clientId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ClientId == clientId, ct);
    public async Task<IReadOnlyList<ApiClient>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(c => c.TenantId == tenantId).ToListAsync(ct);
    public override async Task<ApiClient?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id, ct);
}
public sealed class WebhookRepository : RepositoryBase<WebhookSubscription>, IWebhookRepository
{
    public WebhookRepository(ErpDbContext db) : base(db) { }
    public async Task<WebhookSubscription?> GetSubscriptionAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == id, ct);
    public async Task<IReadOnlyList<WebhookSubscription>> ListSubscriptionsAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ToListAsync(ct);
    public async Task AddSubscriptionAsync(WebhookSubscription subscription, CancellationToken ct = default) => await Db.WebhookSubscriptions.AddAsync(subscription, ct);
    public async Task AddDeliveryAsync(WebhookDelivery delivery, CancellationToken ct = default) => await Db.WebhookDeliveries.AddAsync(delivery, ct);
    public async Task<IReadOnlyList<WebhookDelivery>> ListDeliveriesAsync(Guid subscriptionId, CancellationToken ct = default) => await Db.WebhookDeliveries.IgnoreQueryFilters().Where(d => d.WebhookSubscriptionId == subscriptionId).OrderByDescending(d => d.CreatedAtUtc).ToListAsync(ct);
}
public sealed class EntitlementRepository : RepositoryBase<FeatureEntitlement>, IEntitlementRepository
{
    public EntitlementRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<FeatureEntitlement>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).ToListAsync(ct);
    public async Task<FeatureEntitlement?> GetAsync(Guid tenantId, string featureKey, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.TenantId == tenantId && e.FeatureKey == featureKey, ct);
}
public sealed class SearchRepository : ISearchRepository
{
    private readonly ErpDbContext _db;
    public SearchRepository(ErpDbContext db) { _db = db; }
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(Guid tenantId, string query, int limit, CancellationToken ct = default)
    {
        var q = new LocaleFormatter().NormalizeSearch(query);
        var hits = new List<SearchHit>();
        var users = await _db.TenantMemberships.IgnoreQueryFilters().Where(m => m.TenantId == tenantId).Join(_db.Users, m => m.UserId, u => u.Id, (m, u) => u).Where(u => u.DisplayName.ToLower().Contains(q) || u.Email.ToLower().Contains(q)).Take(limit).ToListAsync(ct);
        hits.AddRange(users.Select(u => new SearchHit("User", u.Id.ToString(), u.DisplayName, u.Email)));
        var units = await _db.OrganizationUnits.IgnoreQueryFilters().Where(o => o.TenantId == tenantId && (o.Name.ToLower().Contains(q) || o.Code.ToLower().Contains(q))).Take(limit).ToListAsync(ct);
        hits.AddRange(units.Select(o => new SearchHit("OrganizationUnit", o.Id.ToString(), o.Name, o.Code)));
        var docs = await _db.DocumentMetadata.IgnoreQueryFilters().Where(d => d.TenantId == tenantId && !d.IsDeleted && d.FileName.ToLower().Contains(q)).Take(limit).ToListAsync(ct);
        hits.AddRange(docs.Select(d => new SearchHit("Document", d.Id.ToString(), d.FileName, d.Category)));
        var sets = await _db.BangladeshLegalRuleSets.IgnoreQueryFilters().Where(r => (r.TenantId == null || r.TenantId == tenantId) && (r.Code.ToLower().Contains(q) || r.Name.ToLower().Contains(q))).Take(limit).ToListAsync(ct);
        hits.AddRange(sets.Select(r => new SearchHit("LegalRule", r.Id.ToString(), r.Name, r.Code)));
        return hits.Take(limit).ToList();
    }
}
