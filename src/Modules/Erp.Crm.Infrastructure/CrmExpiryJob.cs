using Erp.Application;
using Erp.Domain.Entities;
using Erp.Modules.Crm.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Erp.Modules.Crm.Infrastructure;

public sealed class CrmExpiryJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private volatile string? _lastError;
    private volatile bool _running;

    public CrmExpiryJob(IServiceScopeFactory scopeFactory, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
    }

    public bool IsRunning => _running;
    public string? LastError => _lastError;
    public int IntervalSeconds => Math.Max(1, _configuration.GetValue("Crm:ExpiryJob:IntervalSeconds", 60));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _running = true;
        while (!stoppingToken.IsCancellationRequested)
        {
            if (_configuration.GetValue("Crm:ExpiryJob:Enabled", true))
            {
                try { await RunOnceAsync(stoppingToken); _lastError = null; }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { _lastError = ex.GetType().Name; }
            }
            try { await Task.Delay(TimeSpan.FromSeconds(IntervalSeconds), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
        _running = false;
    }

    public async Task<(int Expired, int Notices)> RunOnceAsync(CancellationToken ct = default)
    {
        List<Guid> tenantIds;
        using (var globalScope = _scopeFactory.CreateScope())
        {
            var globalContext = globalScope.ServiceProvider.GetRequiredService<ITenantContext>();
            globalContext.IsGlobalAccess = true;
            var tenants = await globalScope.ServiceProvider.GetRequiredService<ITenantRepository>().ListAsync(ct);
            tenantIds = tenants.Where(t => t.Status == Statuses.TenantActive).Select(t => t.Id).ToList();
        }
        var expired = 0;
        var notices = 0;
        foreach (var tenantId in tenantIds)
        {
            var result = await RunTenantAsync(tenantId, ct);
            expired += result.Expired;
            notices += result.NoticesQueued;
        }
        return (expired, notices);
    }

    public async Task<CrmExpirySweepResult> RunTenantAsync(Guid tenantId, CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.IsGlobalAccess = false;
        tenantContext.IsPlatformAdmin = false;
        tenantContext.TenantId = tenantId;
        tenantContext.UserId = null;
        tenantContext.MembershipId = null;
        tenantContext.SupportGrantId = null;
        var registry = scope.ServiceProvider.GetRequiredService<IModuleRegistry>();
        if (!await registry.IsModuleEnabledAsync(tenantId, CrmConstants.ModuleId, ct))
            return new CrmExpirySweepResult(0, 0);
        var service = scope.ServiceProvider.GetRequiredService<CrmService>();
        return await service.RunExpirySweepAsync(tenantId, ct);
    }
}
