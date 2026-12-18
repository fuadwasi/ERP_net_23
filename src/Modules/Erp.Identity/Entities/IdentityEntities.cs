using System.ComponentModel.DataAnnotations;

namespace Erp.Domain.Entities;

public sealed class User : EntityBase
{
    [MaxLength(256)] public string Email { get; set; } = string.Empty;
    [MaxLength(256)] public string NormalizedEmail { get; set; } = string.Empty;
    [MaxLength(64)] public string? EmployeeId { get; set; }
    [MaxLength(32)] public string? PhoneNumber { get; set; }
    [MaxLength(256)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(1024)] public string PasswordHash { get; set; } = string.Empty;
    [MaxLength(16)] public string PreferredLanguage { get; set; } = DomainConstants.DefaultLanguage;
    [MaxLength(32)] public string Status { get; set; } = "Active";
    public bool MfaEnabled { get; set; }
    public string? MfaSecretProtected { get; set; }
    public string MfaRecoveryCodesJson { get; set; } = "[]";
    public int AccessFailedCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    [MaxLength(128)] public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public bool IsPlatformAdmin { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PasswordRecoveryToken : EntityBase
{
    public Guid UserId { get; set; }
    [MaxLength(128)] public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
    [MaxLength(32)] public string Purpose { get; set; } = "PasswordRecovery";
    [MaxLength(64)] public string? RequestedByIp { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class UserSession : EntityBase
{
    public Guid UserId { get; set; }
    public Guid? TenantId { get; set; }
    [MaxLength(256)] public string RefreshTokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public Guid? ReplacedBySessionId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TenantMembership : TenantEntity
{
    public Guid UserId { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Invited";
    [MaxLength(64)] public string? EmployeeReference { get; set; }
    public Guid? InvitedByUserId { get; set; }
    public DateTime InvitedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? JoinedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Invitation : TenantEntity
{
    [MaxLength(256)] public string Email { get; set; } = string.Empty;
    [MaxLength(64)] public string? EmployeeId { get; set; }
    public Guid RoleId { get; set; }
    [MaxLength(32)] public string DataScope { get; set; } = "Own";
    public Guid? OrgUnitId { get; set; }
    [MaxLength(256)] public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    [MaxLength(32)] public string Status { get; set; } = "Pending";
    public Guid InvitedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? AcceptedAtUtc { get; set; }
}

public sealed class Role : TenantCatalogEntity
{
    [MaxLength(64)] public string Code { get; set; } = string.Empty;
    [MaxLength(128)] public string Name { get; set; } = string.Empty;
    public bool IsSystem { get; set; }
    public int Version { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Permission : EntityBase
{
    [MaxLength(128)] public string Code { get; set; } = string.Empty;
    [MaxLength(64)] public string Module { get; set; } = string.Empty;
    [MaxLength(64)] public string Resource { get; set; } = string.Empty;
    [MaxLength(64)] public string Action { get; set; } = string.Empty;
    [MaxLength(128)] public string DescriptionKey { get; set; } = string.Empty;
}

public sealed class RolePermission
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }
}

public sealed class RoleAssignment : TenantEntity
{
    public Guid MembershipId { get; set; }
    public Guid RoleId { get; set; }
    [MaxLength(32)] public string DataScope { get; set; } = "Own";
    public Guid? OrgUnitId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class DataAccessPolicy : TenantEntity
{
    public Guid? RoleId { get; set; }
    public Guid? MembershipId { get; set; }
    [MaxLength(64)] public string ResourceType { get; set; } = string.Empty;
    [MaxLength(32)] public string DataScope { get; set; } = "Own";
    public string ConditionsJson { get; set; } = "{}";
    public bool IsActive { get; set; } = true;
}

public sealed class ApprovalLimit : TenantEntity
{
    public Guid? RoleId { get; set; }
    public Guid? PositionId { get; set; }
    public Guid? UserId { get; set; }
    [MaxLength(8)] public string Currency { get; set; } = DomainConstants.DefaultCurrency;
    public decimal MaxAmount { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Delegation : TenantEntity
{
    public Guid DelegatorMembershipId { get; set; }
    public Guid DelegateMembershipId { get; set; }
    public string ScopeJson { get; set; } = "{}";
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime EndsAtUtc { get; set; } = DateTime.UtcNow.AddDays(7);
    public bool IsActive { get; set; } = true;
}
