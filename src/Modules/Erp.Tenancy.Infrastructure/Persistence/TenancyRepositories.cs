using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Tenancy.Infrastructure.Persistence;

public sealed class TenantRepository : RepositoryBase<Tenant>, ITenantRepository
{
    public TenantRepository(ErpDbContext db) : base(db) { }
    public async Task<Tenant?> GetByCodeAsync(string code, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(t => t.Code == code, ct);
    public async Task<Tenant?> GetByDomainAsync(string domain, CancellationToken ct = default)
    {
        var d = await Db.TenantDomains.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Domain == domain, ct);
        return d is null ? null : await Set.FirstOrDefaultAsync(t => t.Id == d.TenantId, ct);
    }
    public async Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken ct = default) => await Set.OrderBy(t => t.Code).ToListAsync(ct);
    public async Task<PagedResult<Tenant>> ListPagedAsync(int page, int pageSize, string? search = null, string? status = null, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var query = Set.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t => t.Code.Contains(term) || t.Name.Contains(term) || t.LegalName.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var statusTerm = status.Trim();
            query = query.Where(t => t.Status == statusTerm);
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(t => t.Code).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Tenant>(items, page, pageSize, total);
    }
}
public sealed class PlanRepository : RepositoryBase<Plan>, IPlanRepository
{
    public PlanRepository(ErpDbContext db) : base(db) { }
    public override async Task<Plan?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(p => p.Id == id, ct);
    public async Task<Plan?> GetByCodeAsync(string code, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(p => p.Code == code, ct);
    public async Task<IReadOnlyList<Plan>> ListAsync(CancellationToken ct = default) => await Set.OrderBy(p => p.Code).ToListAsync(ct);
    public override Task UpdateAsync(Plan plan, CancellationToken ct = default) { Set.Update(plan); return Task.CompletedTask; }
}
public sealed class TenantDomainRepository : RepositoryBase<TenantDomain>, ITenantDomainRepository
{
    public TenantDomainRepository(ErpDbContext db) : base(db) { }
    public async Task<TenantDomain?> GetByDomainAsync(string domain, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Domain == domain, ct);
    public async Task<IReadOnlyList<TenantDomain>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(d => d.TenantId == tenantId).ToListAsync(ct);
    public override async Task<TenantDomain?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == id, ct);
    public Task DeleteAsync(TenantDomain domain, CancellationToken ct = default) { Set.Remove(domain); return Task.CompletedTask; }
}
public sealed class TenantSubscriptionRepository : RepositoryBase<TenantSubscription>, ITenantSubscriptionRepository
{
    public TenantSubscriptionRepository(ErpDbContext db) : base(db) { }
    public async Task<TenantSubscription?> GetByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(s => s.TenantId == tenantId, ct);
}
public sealed class TenantLegalDocumentRequirementRepository : RepositoryBase<TenantLegalDocumentRequirement>, ITenantLegalDocumentRequirementRepository
{
    public TenantLegalDocumentRequirementRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<TenantLegalDocumentRequirement>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(x => x.TenantId == tenantId).ToListAsync(ct);
    public async Task<TenantLegalDocumentRequirement?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct);
    public override Task UpdateAsync(TenantLegalDocumentRequirement requirement, CancellationToken ct = default) { Set.Update(requirement); return Task.CompletedTask; }
    public Task DeleteAsync(TenantLegalDocumentRequirement requirement, CancellationToken ct = default) { Set.Remove(requirement); return Task.CompletedTask; }
}
public sealed class SupportAccessGrantRepository : RepositoryBase<SupportAccessGrant>, ISupportAccessGrantRepository
{
    public SupportAccessGrantRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<SupportAccessGrant>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(g => g.TenantId == tenantId).OrderByDescending(g => g.CreatedAtUtc).ToListAsync(ct);
    public async Task<IReadOnlyList<SupportAccessGrant>> ListAllAsync(CancellationToken ct = default) => await Set.IgnoreQueryFilters().OrderByDescending(g => g.CreatedAtUtc).ToListAsync(ct);
    public override async Task<SupportAccessGrant?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(g => g.Id == id, ct);
}
public sealed class RetentionPolicyRepository : RepositoryBase<RetentionPolicy>, IRetentionPolicyRepository
{
    public RetentionPolicyRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<RetentionPolicy>> ListAsync(Guid? tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(p => p.TenantId == null || p.TenantId == tenantId).ToListAsync(ct);
    public async Task<RetentionPolicy?> GetAsync(Guid? tenantId, string dataCategory, CancellationToken ct = default) =>
        await Set.IgnoreQueryFilters()
            .Where(p => p.DataCategory == dataCategory && (p.TenantId == tenantId || p.TenantId == null))
            .OrderByDescending(p => p.TenantId != null)
            .FirstOrDefaultAsync(ct);
}
public sealed class CacheVersionRepository : RepositoryBase<CacheVersionStamp>, ICacheVersionRepository
{
    public CacheVersionRepository(ErpDbContext db) : base(db) { }
    public async Task<CacheVersionStamp?> GetAsync(Guid? tenantId, string ns, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(v => v.TenantId == tenantId && v.Namespace == ns, ct);
}
public sealed class IdempotencyRepository : RepositoryBase<IdempotencyRecord>, IIdempotencyRepository
{
    public IdempotencyRepository(ErpDbContext db) : base(db) { }
    public async Task<IdempotencyRecord?> GetAsync(Guid? tenantId, string key, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Key == key, ct);
}
