using System.ComponentModel.DataAnnotations;

namespace Erp.Domain.Entities;

public sealed class OrganizationUnit : TenantEntity
{
    [MaxLength(32)] public string Type { get; set; } = "Department";
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    [MaxLength(256)] public string Name { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Position : TenantEntity
{
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    [MaxLength(256)] public string Title { get; set; } = string.Empty;
    [MaxLength(64)] public string? Grade { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EmployeeOrganizationAssignment : TenantEntity
{
    [MaxLength(64)] public string EmployeeReference { get; set; } = string.Empty;
    [MaxLength(256)] public string EmployeeName { get; set; } = string.Empty;
    public Guid OrganizationUnitId { get; set; }
    public Guid? PositionId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    [MaxLength(512)] public string? Reason { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ReportingRelationship : TenantEntity
{
    [MaxLength(64)] public string EmployeeReference { get; set; } = string.Empty;
    [MaxLength(64)] public string ManagerEmployeeReference { get; set; } = string.Empty;
    [MaxLength(32)] public string RelationshipType { get; set; } = "Primary";
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActing { get; set; }
    public bool IsDelegated { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
