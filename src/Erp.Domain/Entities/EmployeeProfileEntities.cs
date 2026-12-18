using System.ComponentModel.DataAnnotations;

namespace Erp.Domain.Entities;

public sealed class EmployeeCareerEvent : TenantEntity
{
    [MaxLength(64)] public string EmployeeReference { get; set; } = string.Empty;
    [MaxLength(32)] public string EventType { get; set; } = "Promotion";
    [MaxLength(256)] public string Title { get; set; } = string.Empty;
    public DateOnly EffectiveDate { get; set; }
    [MaxLength(64)] public string? PreviousPosition { get; set; }
    [MaxLength(64)] public string? NewPosition { get; set; }
    [MaxLength(64)] public string? Score { get; set; }
    public string Details { get; set; } = "{}";
    public Guid? RecordedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AttendanceRecord : TenantEntity
{
    [MaxLength(64)] public string EmployeeReference { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public DateTime? CheckInUtc { get; set; }
    public DateTime? CheckOutUtc { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Present";
    public decimal WorkHours { get; set; }
    [MaxLength(512)] public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class LeaveType : TenantEntity
{
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    [MaxLength(128)] public string Name { get; set; } = string.Empty;
    public int AnnualAllocationDays { get; set; }
    public bool IsPaid { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed class LeaveAllocation : TenantEntity
{
    [MaxLength(64)] public string EmployeeReference { get; set; } = string.Empty;
    public Guid LeaveTypeId { get; set; }
    public int Year { get; set; }
    public decimal AllocatedDays { get; set; }
    public decimal UsedDays { get; set; }
}

public sealed class LeaveRequest : TenantEntity
{
    [MaxLength(64)] public string EmployeeReference { get; set; } = string.Empty;
    public Guid LeaveTypeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Days { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Pending";
    [MaxLength(512)] public string? Reason { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
