namespace Erp.Application;

public sealed class TenantContext : ITenantContext
{
    public Guid? TenantId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? MembershipId { get; set; }
    public Guid? SessionId { get; set; }
    public Guid? SupportGrantId { get; set; }
    public bool IsPlatformAdmin { get; set; }
    public bool IsGlobalAccess { get; set; }
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString("N");
    public string? IpAddress { get; set; }

    public void ClearTenant()
    {
        TenantId = null;
        MembershipId = null;
        SupportGrantId = null;
    }
}
