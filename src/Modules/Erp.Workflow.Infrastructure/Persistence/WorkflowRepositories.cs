using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Workflow.Infrastructure.Persistence;

public sealed class WorkflowRepository : RepositoryBase<WorkflowDefinition>, IWorkflowRepository
{
    public WorkflowRepository(ErpDbContext db) : base(db) { }
    public async Task<WorkflowDefinition?> GetDefinitionAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == id, ct);
    public async Task AddDefinitionAsync(WorkflowDefinition definition, CancellationToken ct = default) => await Db.WorkflowDefinitions.AddAsync(definition, ct);
    public async Task<WorkflowDefinition?> GetDefinitionByCodeAsync(Guid? tenantId, string code, int? version = null, CancellationToken ct = default)
    {
        var q = Db.WorkflowDefinitions.IgnoreQueryFilters().Where(d => d.Code == code && (d.TenantId == null || d.TenantId == tenantId));
        if (version.HasValue) q = q.Where(d => d.Version == version.Value);
        return await q.OrderByDescending(d => d.TenantId == null ? 0 : 1).ThenByDescending(d => d.Version).FirstOrDefaultAsync(ct);
    }
    public async Task<IReadOnlyList<WorkflowDefinition>> ListDefinitionsAsync(Guid? tenantId, CancellationToken ct = default) => await Db.WorkflowDefinitions.IgnoreQueryFilters().Where(d => d.TenantId == null || d.TenantId == tenantId).OrderBy(d => d.Code).ThenByDescending(d => d.Version).ToListAsync(ct);
    public async Task<WorkflowInstance?> GetInstanceAsync(Guid id, CancellationToken ct = default) => await Db.WorkflowInstances.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == id, ct);
    public async Task<IReadOnlyList<WorkflowInstance>> ListInstancesAsync(Guid tenantId, CancellationToken ct = default) => await Db.WorkflowInstances.IgnoreQueryFilters().Where(i => i.TenantId == tenantId).OrderByDescending(i => i.CreatedAtUtc).ToListAsync(ct);
    public async Task AddInstanceAsync(WorkflowInstance instance, CancellationToken ct = default) => await Db.WorkflowInstances.AddAsync(instance, ct);
    public async Task UpdateInstanceAsync(WorkflowInstance instance, CancellationToken ct = default) => Db.WorkflowInstances.Update(instance);
    public async Task AddTransitionAsync(WorkflowTransition transition, CancellationToken ct = default) => await Db.WorkflowTransitions.AddAsync(transition, ct);
    public async Task<IReadOnlyList<WorkflowTransition>> ListTransitionsAsync(Guid instanceId, CancellationToken ct = default) => await Db.WorkflowTransitions.IgnoreQueryFilters().Where(t => t.WorkflowInstanceId == instanceId).OrderBy(t => t.OccurredAtUtc).ToListAsync(ct);
}
