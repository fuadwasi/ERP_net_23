using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Documents.Infrastructure.Persistence;

public sealed class DocumentRepository : RepositoryBase<DocumentMetadata>, IDocumentRepository
{
    public DocumentRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<DocumentMetadata>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(d => d.TenantId == tenantId).OrderByDescending(d => d.CreatedAtUtc).ToListAsync(ct);
    public async Task<IReadOnlyList<DocumentMetadata>> ListVersionsAsync(Guid tenantId, Guid rootId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(d => d.TenantId == tenantId && (d.Id == rootId || d.PreviousVersionId == rootId)).OrderBy(d => d.Version).ToListAsync(ct);
    public override async Task<DocumentMetadata?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == id, ct);
}
