using Volo.Abp.MultiTenancy;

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

/// <summary>
/// Bridges ABP's <see cref="ICurrentTenant"/> abstraction to the existing
/// request-scoped <see cref="ITenantContext"/>. This keeps the platform's
/// claim/header validation and SQL RLS session context authoritative while
/// allowing ABP modules to observe and change the current tenant.
/// </summary>
public sealed class ErpCurrentTenant : ICurrentTenant
{
    private readonly ITenantContext _tenantContext;

    public ErpCurrentTenant(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    public bool IsAvailable => true;
    public Guid? Id => _tenantContext.TenantId;
    public string? Name => null;

    public IDisposable Change(Guid? id, string? name = null)
    {
        var previousTenantId = _tenantContext.TenantId;
        _tenantContext.TenantId = id;
        return new TenantChangeScope(_tenantContext, previousTenantId);
    }

    private sealed class TenantChangeScope : IDisposable
    {
        private readonly ITenantContext _tenantContext;
        private readonly Guid? _previousTenantId;
        private bool _disposed;

        public TenantChangeScope(ITenantContext tenantContext, Guid? previousTenantId)
        {
            _tenantContext = tenantContext;
            _previousTenantId = previousTenantId;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _tenantContext.TenantId = _previousTenantId;
        }
    }
}
