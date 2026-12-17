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
    public async Task<AuditEvent?> GetLastAsync(Guid? tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).OrderByDescending(e => e.SequenceNumber).FirstOrDefaultAsync(ct);
    public async Task<IReadOnlyList<AuditEvent>> ListAllForVerifyAsync(Guid? tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).OrderBy(e => e.SequenceNumber).ToListAsync(ct);
}
