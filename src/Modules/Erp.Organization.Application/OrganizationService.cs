using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class OrganizationService
{
    private readonly IOrganizationUnitRepository _units;
    private readonly IPositionRepository _positions;
    private readonly IEmployeeAssignmentRepository _assignments;
    private readonly IReportingRelationshipRepository _reporting;
    private readonly ICacheService _cache;
    private readonly ICacheInvalidationService _invalidation;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public OrganizationService(IOrganizationUnitRepository units, IPositionRepository positions,
        IEmployeeAssignmentRepository assignments, IReportingRelationshipRepository reporting,
        ICacheService cache, ICacheInvalidationService invalidation, IAuditService audit, IUnitOfWork uow, IClock clock)
    {
        _units = units; _positions = positions; _assignments = assignments; _reporting = reporting;
        _cache = cache; _invalidation = invalidation; _audit = audit; _uow = uow; _clock = clock;
    }

    public async Task<OrganizationUnit> CreateUnitAsync(Guid tenantId, string type, string code, string name, Guid? parentId, Guid? actorUserId, CancellationToken ct = default)
    {
        var allowed = new[] { "BusinessUnit", "Branch", "Department", "Team" };
        if (!allowed.Contains(type, StringComparer.OrdinalIgnoreCase)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid organization unit type.");
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Code and name are required.");
        if (await _units.GetByCodeAsync(tenantId, code, ct) is not null) throw new ErpException(409, ErrorCodes.OrgCodeConflict, "Organization unit code already exists.");
        if (parentId.HasValue)
        {
            var parent = await _units.GetByIdAsync(parentId.Value, ct);
            if (parent is null || parent.TenantId != tenantId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Parent organization unit not found.");
        }
        var unit = new OrganizationUnit { TenantId = tenantId, Type = allowed.First(x => x.Equals(type, StringComparison.OrdinalIgnoreCase)), Code = code.Trim(), Name = name.Trim(), ParentId = parentId, IsActive = true, CreatedAtUtc = _clock.UtcNow };
        await _units.AddAsync(unit, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Organization", ct);
        await _audit.AppendAsync(tenantId, "org.unit.create", "OrganizationUnit", unit.Id.ToString(), actorUserId: actorUserId, details: new { unit.Code, unit.Type }, ct: ct);
        return unit;
    }

    public async Task<IReadOnlyList<OrganizationUnit>> ListUnitsAsync(Guid tenantId, CancellationToken ct = default)
        => await _cache.GetOrCreateAsync(tenantId.ToString("D"), "Organization", "units:all", async token => await _units.ListByTenantAsync(tenantId, token), new CachePolicy(300), ct);

    public async Task<OrganizationUnit> UpdateUnitAsync(Guid tenantId, Guid unitId, string type, string code, string name, Guid? parentId, Guid? actorUserId, CancellationToken ct = default)
    {
        var allowed = new[] { "BusinessUnit", "Branch", "Department", "Team" };
        if (!allowed.Contains(type, StringComparer.OrdinalIgnoreCase)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid organization unit type.");
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Code and name are required.");
        var unit = await _units.GetByIdAsync(unitId, ct);
        if (unit is null || unit.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Organization unit not found.");
        var duplicate = await _units.GetByCodeAsync(tenantId, code.Trim(), ct);
        if (duplicate is not null && duplicate.Id != unitId) throw new ErpException(409, ErrorCodes.OrgCodeConflict, "Organization unit code already exists.");
        if (parentId.HasValue)
        {
            if (parentId.Value == unitId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Organization unit cannot be its own parent.");
            var parent = await _units.GetByIdAsync(parentId.Value, ct);
            if (parent is null || parent.TenantId != tenantId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Parent organization unit not found.");
        }
        unit.Type = allowed.First(x => x.Equals(type, StringComparison.OrdinalIgnoreCase)); unit.Code = code.Trim(); unit.Name = name.Trim(); unit.ParentId = parentId;
        await _units.UpdateAsync(unit, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Organization", ct);
        await _audit.AppendAsync(tenantId, "org.unit.update", "OrganizationUnit", unit.Id.ToString(), actorUserId: actorUserId, details: new { unit.Code, unit.Type, unit.Name }, ct: ct);
        return unit;
    }

    public async Task DeleteUnitAsync(Guid tenantId, Guid unitId, Guid? actorUserId, CancellationToken ct = default)
    {
        var unit = await _units.GetByIdAsync(unitId, ct);
        if (unit is null || unit.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Organization unit not found.");
        var assignments = await _assignments.ListByTenantAsync(tenantId, ct);
        if (assignments.Any(a => a.OrganizationUnitId == unitId && (a.EffectiveTo == null || a.EffectiveTo >= _clock.TodayBd)))
            throw new ErpException(409, ErrorCodes.OrgUnitInUse, "Organization unit is referenced by active assignments.");
        var positions = await _positions.ListByTenantAsync(tenantId, ct);
        if (positions.Any(p => p.OrganizationUnitId == unitId))
            throw new ErpException(409, ErrorCodes.OrgUnitInUse, "Organization unit is referenced by positions.");
        var allUnits = await _units.ListByTenantAsync(tenantId, ct);
        if (allUnits.Any(u => u.ParentId == unitId))
            throw new ErpException(409, ErrorCodes.OrgUnitInUse, "Organization unit has child units.");
        await _units.RemoveAsync(unit, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Organization", ct);
        await _audit.AppendAsync(tenantId, "org.unit.delete", "OrganizationUnit", unit.Id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public async Task<Position> CreatePositionAsync(Guid tenantId, string code, string title, string? grade, Guid? orgUnitId, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(title)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Position code and title are required.");
        if (orgUnitId.HasValue)
        {
            var unit = await _units.GetByIdAsync(orgUnitId.Value, ct);
            if (unit is null || unit.TenantId != tenantId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Organization unit not found.");
        }
        var existing = await _positions.ListByTenantAsync(tenantId, ct);
        if (existing.Any(p => string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase))) throw new ErpException(409, ErrorCodes.OrgCodeConflict, "Position code already exists.");
        var position = new Position { TenantId = tenantId, Code = code.Trim(), Title = title.Trim(), Grade = grade, OrganizationUnitId = orgUnitId, IsActive = true, CreatedAtUtc = _clock.UtcNow };
        await _positions.AddAsync(position, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "org.position.create", "Position", position.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return position;
    }

    public async Task<IReadOnlyList<Position>> ListPositionsAsync(Guid tenantId, CancellationToken ct = default) => await _positions.ListByTenantAsync(tenantId, ct);

    public async Task<Position> UpdatePositionAsync(Guid tenantId, Guid positionId, string code, string title, string? grade, Guid? orgUnitId, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(title)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Position code and title are required.");
        var position = await _positions.GetByIdAsync(positionId, ct);
        if (position is null || position.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Position not found.");
        if (orgUnitId.HasValue)
        {
            var unit = await _units.GetByIdAsync(orgUnitId.Value, ct);
            if (unit is null || unit.TenantId != tenantId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Organization unit not found.");
        }
        var existing = await _positions.ListByTenantAsync(tenantId, ct);
        if (existing.Any(p => p.Id != positionId && string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase))) throw new ErpException(409, ErrorCodes.OrgCodeConflict, "Position code already exists.");
        position.Code = code.Trim(); position.Title = title.Trim(); position.Grade = grade; position.OrganizationUnitId = orgUnitId;
        await _positions.UpdateAsync(position, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Organization", ct);
        await _audit.AppendAsync(tenantId, "org.position.update", "Position", position.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return position;
    }

    public async Task DeletePositionAsync(Guid tenantId, Guid positionId, Guid? actorUserId, CancellationToken ct = default)
    {
        var position = await _positions.GetByIdAsync(positionId, ct);
        if (position is null || position.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Position not found.");
        var assignments = await _assignments.ListByTenantAsync(tenantId, ct);
        if (assignments.Any(a => a.PositionId == positionId && (a.EffectiveTo == null || a.EffectiveTo >= _clock.TodayBd)))
            throw new ErpException(409, ErrorCodes.OrgUnitInUse, "Position is referenced by active assignments.");
        await _positions.DeleteAsync(position, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Organization", ct);
        await _audit.AppendAsync(tenantId, "org.position.delete", "Position", position.Id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public async Task<EmployeeOrganizationAssignment> TransferAsync(Guid tenantId, string employeeReference, string? employeeName, Guid targetOrgUnitId, Guid? positionId, DateOnly effectiveFrom, string? reason, Guid? approvedByUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(employeeReference)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Employee reference is required.");
        var target = await _units.GetByIdAsync(targetOrgUnitId, ct);
        if (target is null || target.TenantId != tenantId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Target organization unit not found.");
        if (positionId.HasValue)
        {
            var pos = await _positions.GetByIdAsync(positionId.Value, ct);
            if (pos is null || pos.TenantId != tenantId) throw new ErpException(422, ErrorCodes.ValidationFailed, "Position not found.");
        }
        var history = await _assignments.ListByEmployeeAsync(tenantId, employeeReference, ct);
        var open = history.FirstOrDefault(a => a.EffectiveTo == null);
        if (open is not null)
        {
            if (effectiveFrom <= open.EffectiveFrom) throw new ErpException(409, ErrorCodes.AssignmentOverlap, "Transfer effective date overlaps an existing assignment.");
            open.EffectiveTo = effectiveFrom.AddDays(-1);
            await _assignments.UpdateAsync(open, ct);
        }
        if (history.Any(a => a.EffectiveFrom == effectiveFrom))
            throw new ErpException(409, ErrorCodes.AssignmentOverlap, "An assignment already exists for the effective date.");
        var assignment = new EmployeeOrganizationAssignment
        {
            TenantId = tenantId,
            EmployeeReference = employeeReference.Trim(),
            EmployeeName = string.IsNullOrWhiteSpace(employeeName) ? employeeReference.Trim() : employeeName!.Trim(),
            OrganizationUnitId = targetOrgUnitId,
            PositionId = positionId,
            EffectiveFrom = effectiveFrom,
            EffectiveTo = null,
            Reason = reason,
            ApprovedByUserId = approvedByUserId,
            CreatedAtUtc = _clock.UtcNow
        };
        await _assignments.AddAsync(assignment, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Organization", ct);
        await _audit.AppendAsync(tenantId, "org.transfer", "EmployeeOrganizationAssignment", assignment.Id.ToString(), actorUserId: approvedByUserId, details: new { employeeReference, targetOrgUnitId, effectiveFrom, reason }, ct: ct);
        return assignment;
    }

    public async Task<EmployeeOrganizationAssignment> GetAssignmentAsOfAsync(Guid tenantId, string employeeReference, DateOnly asOfDate, CancellationToken ct = default)
    {
        var history = await _assignments.ListByEmployeeAsync(tenantId, employeeReference, ct);
        var match = history.Where(a => a.EffectiveFrom <= asOfDate && (a.EffectiveTo == null || asOfDate <= a.EffectiveTo.Value)).OrderByDescending(a => a.EffectiveFrom).FirstOrDefault();
        return match ?? throw new ErpException(404, ErrorCodes.NotFound, "No assignment for that employee on the requested date.");
    }

    public async Task<IReadOnlyList<EmployeeOrganizationAssignment>> GetAssignmentHistoryAsync(Guid tenantId, string employeeReference, CancellationToken ct = default)
        => (await _assignments.ListByEmployeeAsync(tenantId, employeeReference, ct)).OrderBy(a => a.EffectiveFrom).ToList();

    public async Task<ReportingRelationship> CreateReportingAsync(Guid tenantId, string employeeReference, string managerEmployeeReference, string relationshipType, DateOnly effectiveFrom, DateOnly? effectiveTo, bool isActing, bool isDelegated, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(employeeReference) || string.IsNullOrWhiteSpace(managerEmployeeReference)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Employee and manager references are required.");
        var allowed = new[] { "Primary", "Secondary", "Matrix" };
        if (!allowed.Contains(relationshipType, StringComparer.OrdinalIgnoreCase)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid relationship type.");
        if (effectiveTo.HasValue && effectiveTo.Value < effectiveFrom) throw new ErpException(422, ErrorCodes.InvalidEffectiveRange, "Effective end cannot be before effective start.");
        var relationship = new ReportingRelationship { TenantId = tenantId, EmployeeReference = employeeReference.Trim(), ManagerEmployeeReference = managerEmployeeReference.Trim(), RelationshipType = allowed.First(x => x.Equals(relationshipType, StringComparison.OrdinalIgnoreCase)), EffectiveFrom = effectiveFrom, EffectiveTo = effectiveTo, IsActing = isActing, IsDelegated = isDelegated, CreatedAtUtc = _clock.UtcNow };
        await _reporting.AddAsync(relationship, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Organization", ct);
        await _audit.AppendAsync(tenantId, "org.reporting.create", "ReportingRelationship", relationship.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return relationship;
    }

    public async Task<IReadOnlyList<ReportingRelationship>> ListReportingAsync(Guid tenantId, CancellationToken ct = default) => await _reporting.ListByTenantAsync(tenantId, ct);

    public async Task<ReportingRelationship> EndReportingAsync(Guid tenantId, Guid id, DateOnly effectiveTo, Guid? actorUserId, CancellationToken ct = default)
    {
        var relationship = (await _reporting.ListByTenantAsync(tenantId, ct)).FirstOrDefault(r => r.Id == id)
            ?? throw new ErpException(404, ErrorCodes.NotFound, "Reporting line not found.");
        if (effectiveTo < relationship.EffectiveFrom) throw new ErpException(422, ErrorCodes.InvalidEffectiveRange, "Effective end cannot be before effective start.");
        relationship.EffectiveTo = effectiveTo;
        await _reporting.UpdateAsync(relationship, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Organization", ct);
        await _audit.AppendAsync(tenantId, "org.reporting.end", "ReportingRelationship", relationship.Id.ToString(), actorUserId: actorUserId, details: new { effectiveTo }, ct: ct);
        return relationship;
    }

    public async Task DeleteReportingAsync(Guid tenantId, Guid id, Guid? actorUserId, CancellationToken ct = default)
    {
        var relationship = (await _reporting.ListByTenantAsync(tenantId, ct)).FirstOrDefault(r => r.Id == id)
            ?? throw new ErpException(404, ErrorCodes.NotFound, "Reporting line not found.");
        await _reporting.DeleteAsync(relationship, ct);
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Organization", ct);
        await _audit.AppendAsync(tenantId, "org.reporting.delete", "ReportingRelationship", id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public async Task<IReadOnlyList<ReportingRelationship>> GetReportingAsOfAsync(Guid tenantId, string employeeReference, DateOnly asOfDate, CancellationToken ct = default)
    {
        var list = await _reporting.ListByEmployeeAsync(tenantId, employeeReference, ct);
        return list.Where(r => r.EffectiveFrom <= asOfDate && (r.EffectiveTo == null || asOfDate <= r.EffectiveTo.Value)).ToList();
    }
}
