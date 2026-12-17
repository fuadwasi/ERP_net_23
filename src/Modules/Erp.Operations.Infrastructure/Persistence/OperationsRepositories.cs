using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Operations.Infrastructure.Persistence;

public sealed class NumberSequenceRepository : RepositoryBase<NumberSequence>, INumberSequenceRepository
{
    public NumberSequenceRepository(ErpDbContext db) : base(db) { }
    public async Task<NumberSequence?> GetByIdForUpdateAsync(Guid id, CancellationToken ct = default)
    {
        return await Db.NumberSequences.FromSqlInterpolated($"SELECT * FROM NumberSequences WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}").IgnoreQueryFilters().FirstOrDefaultAsync(ct);
    }
    public async Task<NumberSequence?> GetByScopeAsync(Guid tenantId, string module, string documentType, string branchReference, string financialYear, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Module == module && s.DocumentType == documentType && s.BranchReference == branchReference && s.FinancialYear == financialYear, ct);
    public async Task<IReadOnlyList<NumberSequence>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ToListAsync(ct);
    public async Task AddAllocationAsync(SequenceAllocation allocation, CancellationToken ct = default) => await Db.SequenceAllocations.AddAsync(allocation, ct);
    public Task UpdateAllocationAsync(SequenceAllocation allocation, CancellationToken ct = default) { Db.SequenceAllocations.Update(allocation); return Task.CompletedTask; }
    public async Task<IReadOnlyList<SequenceAllocation>> ListAllocationsAsync(Guid sequenceId, CancellationToken ct = default) => await Db.SequenceAllocations.IgnoreQueryFilters().Where(a => a.NumberSequenceId == sequenceId).OrderByDescending(a => a.AllocatedAtUtc).ToListAsync(ct);
}
public sealed class JobRepository : RepositoryBase<ScheduledJob>, IJobRepository
{
    public JobRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ScheduledJob>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(j => j.TenantId == tenantId).OrderByDescending(j => j.CreatedAtUtc).ToListAsync(ct);
    public async Task AddExecutionAsync(JobExecution execution, CancellationToken ct = default) => await Db.JobExecutions.AddAsync(execution, ct);
    public async Task<IReadOnlyList<JobExecution>> ListExecutionsAsync(Guid jobId, CancellationToken ct = default) => await Db.JobExecutions.IgnoreQueryFilters().Where(e => e.ScheduledJobId == jobId).OrderBy(e => e.StartedAtUtc).ToListAsync(ct);
    public override async Task<ScheduledJob?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(j => j.Id == id, ct);
    public override Task UpdateAsync(ScheduledJob job, CancellationToken ct = default) { Db.ScheduledJobs.Update(job); return Task.CompletedTask; }
}
public sealed class ModuleRepository : RepositoryBase<ModuleRegistration>, IModuleRepository
{
    public ModuleRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ModuleRegistration>> ListAsync(CancellationToken ct = default) => await Set.OrderBy(m => m.ModuleId).ToListAsync(ct);
    public async Task<PagedResult<ModuleRegistration>> ListPagedAsync(int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var query = Set.AsQueryable();
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(m => m.ModuleId).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<ModuleRegistration>(items, page, pageSize, total);
    }
    public async Task<ModuleRegistration?> GetByModuleIdAsync(string moduleId, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(m => m.ModuleId == moduleId, ct);
    public async Task<TenantModuleEnablement?> GetTenantModuleAsync(Guid tenantId, string moduleId, CancellationToken ct = default) => await Db.TenantModuleEnablements.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.TenantId == tenantId && m.ModuleId == moduleId, ct);
    public async Task AddTenantModuleAsync(TenantModuleEnablement enablement, CancellationToken ct = default) => await Db.TenantModuleEnablements.AddAsync(enablement, ct);
    public async Task UpdateTenantModuleAsync(TenantModuleEnablement enablement, CancellationToken ct = default) => Db.TenantModuleEnablements.Update(enablement);
}
public sealed class ImportRepository : RepositoryBase<ImportBatch>, IImportRepository
{
    public ImportRepository(ErpDbContext db) : base(db) { }
    public async Task<ImportBatch?> GetBatchByIdempotencyAsync(Guid tenantId, string key, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.TenantId == tenantId && b.IdempotencyKey == key, ct);
    public async Task<IReadOnlyList<ImportBatch>> ListBatchesAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(b => b.TenantId == tenantId).OrderByDescending(b => b.CreatedAtUtc).ToListAsync(ct);
    public async Task<ImportBatch?> GetBatchAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == id, ct);
    public async Task AddBatchAsync(ImportBatch batch, CancellationToken ct = default) => await Set.AddAsync(batch, ct);
    public Task UpdateBatchAsync(ImportBatch batch, CancellationToken ct = default) { Set.Update(batch); return Task.CompletedTask; }
    public async Task AddRowAsync(ImportRow row, CancellationToken ct = default) => await Db.ImportRows.AddAsync(row, ct);
    public async Task<IReadOnlyList<ImportRow>> ListRowsAsync(Guid batchId, CancellationToken ct = default) => await Db.ImportRows.IgnoreQueryFilters().Where(r => r.ImportBatchId == batchId).OrderBy(r => r.RowNumber).ToListAsync(ct);
}
public sealed class ExportRepository : RepositoryBase<ExportRequest>, IExportRepository
{
    public ExportRepository(ErpDbContext db) : base(db) { }
    public async Task<ExportRequest?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.DownloadTokenHash == tokenHash, ct);
    public async Task<IReadOnlyList<ExportRequest>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(e => e.TenantId == tenantId).ToListAsync(ct);
    public override async Task<ExportRequest?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct);
}
