using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Persistence;

public sealed class CountryRepository : RepositoryBase<Country>, ICountryRepository
{
    public CountryRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<Country>> ListAsync(CancellationToken ct = default) => await Set.OrderByDescending(c => c.Code == "BD").ThenBy(c => c.Name).ToListAsync(ct);
    public async Task<Country?> GetByCodeAsync(string code, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(c => c.Code == code, ct);
    public async Task AddRangeAsync(IEnumerable<Country> countries, CancellationToken ct = default) => await Set.AddRangeAsync(countries, ct);
}

public sealed class StateProvinceRepository : RepositoryBase<StateProvince>, IStateProvinceRepository
{
    public StateProvinceRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<StateProvince>> ListByCountryAsync(Guid countryId, CancellationToken ct = default) => await Set.Where(s => s.CountryId == countryId).OrderBy(s => s.DisplayOrder).ThenBy(s => s.Name).ToListAsync(ct);
    public async Task AddRangeAsync(IEnumerable<StateProvince> states, CancellationToken ct = default) => await Set.AddRangeAsync(states, ct);
}

public sealed class LanguagePackRepository : RepositoryBase<LanguagePack>, ILanguagePackRepository
{
    public LanguagePackRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<LanguagePack>> ListAsync(CancellationToken ct = default) => await Set.OrderBy(l => l.Code).ToListAsync(ct);
    public async Task<LanguagePack?> GetByCodeAsync(string code, CancellationToken ct = default) => await Set.FirstOrDefaultAsync(l => l.Code == code, ct);
}

public sealed class AddressRepository : RepositoryBase<Address>, IAddressRepository
{
    public AddressRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<Address>> ListAsync(Guid? tenantId, string ownerType, Guid ownerId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(a => a.TenantId == tenantId && a.OwnerType == ownerType && a.OwnerId == ownerId).OrderByDescending(a => a.IsDefault).ThenBy(a => a.CreatedAtUtc).ToListAsync(ct);
    public async Task<IReadOnlyList<Address>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(a => a.TenantId == tenantId).OrderByDescending(a => a.IsDefault).ThenBy(a => a.CreatedAtUtc).ToListAsync(ct);
    public override async Task<Address?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(a => a.Id == id, ct);
    public Task DeleteAsync(Address address, CancellationToken ct = default) { Set.Remove(address); return Task.CompletedTask; }
}

public sealed class EventLogRepository : RepositoryBase<EventLog>, IEventLogRepository
{
    public EventLogRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EventLog>> ListAsync(Guid? tenantId, bool platformView, int limit = 500, CancellationToken ct = default)
    {
        var query = Set.IgnoreQueryFilters().AsQueryable();
        if (!platformView) query = query.Where(e => e.TenantId == tenantId);
        return await query.OrderByDescending(e => e.OccurredAtUtc).Take(Math.Clamp(limit, 1, 2000)).ToListAsync(ct);
    }
    public async Task<PagedResult<EventLog>> ListPagedAsync(Guid? tenantId, bool platformView, int page, int pageSize, string? severity = null, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        var query = Set.IgnoreQueryFilters().AsQueryable();
        if (!platformView) query = query.Where(e => e.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(severity)) query = query.Where(e => e.Severity == severity);
        if (fromUtc.HasValue) query = query.Where(e => e.OccurredAtUtc >= fromUtc.Value);
        if (toUtc.HasValue) query = query.Where(e => e.OccurredAtUtc <= toUtc.Value);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(e => e.OccurredAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<EventLog>(items, page, pageSize, total);
    }
    public override async Task<EventLog?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, ct);
}

public sealed class PlatformMfaCodeRepository : RepositoryBase<PlatformMfaCode>, IPlatformMfaCodeRepository
{
    public PlatformMfaCodeRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<PlatformMfaCode>> ListAsync(CancellationToken ct = default) => await Set.Where(c => c.IsActive).OrderBy(c => c.CreatedAtUtc).ToListAsync(ct);
    public async Task<int> CountActiveAsync(CancellationToken ct = default) => await Set.CountAsync(c => c.IsActive, ct);
    public Task DeleteAsync(PlatformMfaCode code, CancellationToken ct = default) { Set.Remove(code); return Task.CompletedTask; }
}


public sealed class EmployeeProfileRepository : RepositoryBase<EmployeeCareerEvent>, IEmployeeProfileRepository
{
    public EmployeeProfileRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EmployeeCareerEvent>> ListCareerAsync(Guid tenantId, string employeeReference, CancellationToken ct = default)
        => await Db.EmployeeCareerEvents.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.EmployeeReference == employeeReference).OrderByDescending(x => x.EffectiveDate).ToListAsync(ct);
    public async Task AddCareerAsync(EmployeeCareerEvent item, CancellationToken ct = default) => await Db.EmployeeCareerEvents.AddAsync(item, ct);
    public async Task<IReadOnlyList<AttendanceRecord>> ListAttendanceAsync(Guid tenantId, string employeeReference, DateOnly from, DateOnly to, CancellationToken ct = default)
        => await Db.AttendanceRecords.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.EmployeeReference == employeeReference && x.WorkDate >= from && x.WorkDate <= to).OrderByDescending(x => x.WorkDate).ToListAsync(ct);
    public async Task AddAttendanceAsync(AttendanceRecord record, CancellationToken ct = default) => await Db.AttendanceRecords.AddAsync(record, ct);
    public async Task<IReadOnlyList<LeaveType>> ListLeaveTypesAsync(Guid tenantId, CancellationToken ct = default)
        => await Db.LeaveTypes.IgnoreQueryFilters().Where(x => x.TenantId == tenantId).OrderBy(x => x.Code).ToListAsync(ct);
    public async Task<IReadOnlyList<LeaveAllocation>> ListLeaveAllocationsAsync(Guid tenantId, string employeeReference, int year, CancellationToken ct = default)
        => await Db.LeaveAllocations.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.EmployeeReference == employeeReference && x.Year == year).ToListAsync(ct);
    public async Task<IReadOnlyList<LeaveRequest>> ListLeaveRequestsAsync(Guid tenantId, string employeeReference, CancellationToken ct = default)
        => await Db.LeaveRequests.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.EmployeeReference == employeeReference).OrderByDescending(x => x.StartDate).ToListAsync(ct);
    public async Task AddLeaveRequestAsync(LeaveRequest request, CancellationToken ct = default) => await Db.LeaveRequests.AddAsync(request, ct);
    public Task UpdateLeaveRequestAsync(LeaveRequest request, CancellationToken ct = default) { Db.LeaveRequests.Update(request); return Task.CompletedTask; }
    public async Task AddLeaveAllocationAsync(LeaveAllocation allocation, CancellationToken ct = default) => await Db.LeaveAllocations.AddAsync(allocation, ct);
    public Task UpdateLeaveAllocationAsync(LeaveAllocation allocation, CancellationToken ct = default) { Db.LeaveAllocations.Update(allocation); return Task.CompletedTask; }
    public async Task AddLeaveTypeAsync(LeaveType type, CancellationToken ct = default) => await Db.LeaveTypes.AddAsync(type, ct);
}
