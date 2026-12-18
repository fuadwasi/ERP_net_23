using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Organization.Infrastructure.Persistence;

public sealed class OrganizationUnitRepository : RepositoryBase<OrganizationUnit>, IOrganizationUnitRepository
{
    public OrganizationUnitRepository(ErpDbContext db) : base(db) { }
    public async Task<OrganizationUnit?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Code == code, ct);
    public async Task<IReadOnlyList<OrganizationUnit>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(u => u.TenantId == tenantId).OrderBy(u => u.Code).ToListAsync(ct);
}
public sealed class PositionRepository : RepositoryBase<Position>, IPositionRepository
{
    public PositionRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<Position>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(p => p.TenantId == tenantId).ToListAsync(ct);
    public new Task UpdateAsync(Position position, CancellationToken ct = default) => base.UpdateAsync(position, ct);
    public Task DeleteAsync(Position position, CancellationToken ct = default) { Set.Remove(position); return Task.CompletedTask; }
}
public sealed class EmployeeAssignmentRepository : RepositoryBase<EmployeeOrganizationAssignment>, IEmployeeAssignmentRepository
{
    public EmployeeAssignmentRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EmployeeOrganizationAssignment>> ListByEmployeeAsync(Guid tenantId, string employeeReference, CancellationToken ct = default)
        => await Set.Where(a => a.TenantId == tenantId && a.EmployeeReference == employeeReference).OrderBy(a => a.EffectiveFrom).ToListAsync(ct);
    public async Task<IReadOnlyList<EmployeeOrganizationAssignment>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(a => a.TenantId == tenantId).ToListAsync(ct);
    public async Task<EmployeeOrganizationAssignment?> GetOpenAsync(Guid tenantId, string employeeReference, CancellationToken ct = default)
        => await Set.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.EmployeeReference == employeeReference && a.EffectiveTo == null, ct);
}
public sealed class ReportingRelationshipRepository : RepositoryBase<ReportingRelationship>, IReportingRelationshipRepository
{
    public ReportingRelationshipRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<ReportingRelationship>> ListByEmployeeAsync(Guid tenantId, string employeeReference, CancellationToken ct = default)
        => await Set.Where(r => r.TenantId == tenantId && r.EmployeeReference == employeeReference).ToListAsync(ct);
    public async Task<IReadOnlyList<ReportingRelationship>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.Where(r => r.TenantId == tenantId).ToListAsync(ct);
    public new Task UpdateAsync(ReportingRelationship relationship, CancellationToken ct = default) => base.UpdateAsync(relationship, ct);
    public Task DeleteAsync(ReportingRelationship relationship, CancellationToken ct = default) { Set.Remove(relationship); return Task.CompletedTask; }
}
