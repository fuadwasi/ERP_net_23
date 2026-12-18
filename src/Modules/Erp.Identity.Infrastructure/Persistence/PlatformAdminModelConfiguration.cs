using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Identity.Infrastructure.Persistence;

public sealed class PlatformAdminModelConfiguration : IErpModelConfiguration
{
    public void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        modelBuilder.Entity<Country>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<StateProvince>().HasIndex(x => new { x.CountryId, x.Abbreviation });
        modelBuilder.Entity<StateProvince>().HasIndex(x => x.CountryId);
        modelBuilder.Entity<LanguagePack>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Address>().HasIndex(x => new { x.TenantId, x.OwnerType, x.OwnerId });
        modelBuilder.Entity<EventLog>().HasIndex(x => new { x.TenantId, x.OccurredAtUtc });
        modelBuilder.Entity<EventLog>().HasIndex(x => new { x.Severity, x.OccurredAtUtc });
        modelBuilder.Entity<PlatformMfaCode>().HasIndex(x => x.CodeHash).IsUnique();
        modelBuilder.Entity<EmployeeCareerEvent>().HasIndex(x => new { x.TenantId, x.EmployeeReference, x.EffectiveDate });
        modelBuilder.Entity<AttendanceRecord>().HasIndex(x => new { x.TenantId, x.EmployeeReference, x.WorkDate });
        modelBuilder.Entity<LeaveType>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        modelBuilder.Entity<LeaveAllocation>().HasIndex(x => new { x.TenantId, x.EmployeeReference, x.Year, x.LeaveTypeId });
        modelBuilder.Entity<LeaveRequest>().HasIndex(x => new { x.TenantId, x.EmployeeReference, x.StartDate });
    }
}
