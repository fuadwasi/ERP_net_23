using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Persistence;

public abstract class RepositoryBase<T> where T : EntityBase
{
    protected readonly ErpDbContext Db;
    protected DbSet<T> Set => Db.Set<T>();
    protected RepositoryBase(ErpDbContext db) { Db = db; }
    public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.FindAsync([id], ct);
    public virtual async Task AddAsync(T entity, CancellationToken ct = default) => await Set.AddAsync(entity, ct);
    public virtual Task UpdateAsync(T entity, CancellationToken ct = default) { Set.Update(entity); return Task.CompletedTask; }
    public virtual Task RemoveAsync(T entity, CancellationToken ct = default) { Set.Remove(entity); return Task.CompletedTask; }
}
