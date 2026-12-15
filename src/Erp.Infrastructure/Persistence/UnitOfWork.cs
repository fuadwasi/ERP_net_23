using Erp.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Erp.Infrastructure.Persistence;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly ErpDbContext _db;
    private IDbContextTransaction? _transaction;

    public EfUnitOfWork(ErpDbContext db) { _db = db; }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default) => await _db.SaveChangesAsync(ct);

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction is null) _transaction = await _db.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_transaction is not null) { await _transaction.CommitAsync(ct); await _transaction.DisposeAsync(); _transaction = null; }
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_transaction is not null) { await _transaction.RollbackAsync(ct); await _transaction.DisposeAsync(); _transaction = null; }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default)
    {
        if (_transaction is not null) return await action(ct);
        var strategy = _db.Database.CreateExecutionStrategy();
        T result = default!;
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                result = await action(ct);
                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        });
        return result;
    }
}

public interface ITenantContextAccessor
{
    ITenantContext Context { get; }
}
