using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Audit.Infrastructure.Persistence;

public sealed class AuditRepository : RepositoryBase<AuditEvent>, IAuditRepository
{
    public AuditRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<AuditEvent>> ListAsync(Guid? tenantId, int limit = 200, long? afterSequence = null, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId);
        if (afterSequence.HasValue) q = q.Where(e => e.SequenceNumber > afterSequence.Value);
        return await q.OrderBy(e => e.SequenceNumber).Take(Math.Clamp(limit, 1, 1000)).ToListAsync(ct);
    }
    public async Task<PagedResult<AuditEvent>> ListPagedAsync(Guid? tenantId, int page, int pageSize, string? action = null, Guid? actorUserId = null, DateTime? fromUtc = null, DateTime? toUtc = null, string? outcome = null, string? search = null, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var query = Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(e => e.Action.Contains(action));
        if (actorUserId.HasValue) query = query.Where(e => e.ActorUserId == actorUserId.Value);
        if (!string.IsNullOrWhiteSpace(outcome)) query = query.Where(e => e.Outcome == outcome);
        if (fromUtc.HasValue) query = query.Where(e => e.OccurredAtUtc >= fromUtc.Value);
        if (toUtc.HasValue) query = query.Where(e => e.OccurredAtUtc <= toUtc.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.Action.Contains(term) || e.ResourceType.Contains(term) ||
                (e.ResourceId != null && e.ResourceId.Contains(term)) || e.DetailsJson.Contains(term) ||
                (e.ActorUserId != null && e.ActorUserId.ToString()!.Contains(term)));
        }
        var total = await query.CountAsync(ct);
        var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
        if (totalPages > 0 && page > totalPages) page = totalPages;
        var items = await query.OrderByDescending(e => e.SequenceNumber).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<AuditEvent>(items, page, pageSize, total);
    }
    public async Task<IReadOnlyList<AuditEvent>> ListByResourceAsync(Guid? tenantId, string resourceType, string resourceId, int limit = 200, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId && e.ResourceType == resourceType && e.ResourceId == resourceId).OrderByDescending(e => e.OccurredAtUtc).ThenByDescending(e => e.SequenceNumber).Take(Math.Clamp(limit, 1, 500)).ToListAsync(ct);
    public async Task<AuditEvent?> GetLastAsync(Guid? tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).OrderByDescending(e => e.SequenceNumber).FirstOrDefaultAsync(ct);
    public async Task<IReadOnlyList<AuditEvent>> ListAllForVerifyAsync(Guid? tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).OrderBy(e => e.SequenceNumber).ToListAsync(ct);
}
