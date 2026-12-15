using System.Data.Common;
using Erp.Application;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Erp.Infrastructure.Persistence;

public sealed class TenantSessionContextInterceptor : DbConnectionInterceptor
{
    private readonly ITenantContext _tenantContext;
    public TenantSessionContextInterceptor(ITenantContext tenantContext) { _tenantContext = tenantContext; }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData) => SetContext(connection);

    public override Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        SetContext(connection);
        return Task.CompletedTask;
    }

    private void SetContext(DbConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "EXEC sp_set_session_context @key=N'TenantId', @value=@tenantId; EXEC sp_set_session_context @key=N'IsPlatformAdmin', @value=@isPlatform;";
        var tenantParam = cmd.CreateParameter(); tenantParam.ParameterName = "@tenantId"; tenantParam.Value = (object?)_tenantContext.TenantId ?? DBNull.Value; cmd.Parameters.Add(tenantParam);
        var adminParam = cmd.CreateParameter(); adminParam.ParameterName = "@isPlatform"; adminParam.Value = (_tenantContext.IsPlatformAdmin || _tenantContext.IsGlobalAccess) ? 1 : 0; cmd.Parameters.Add(adminParam);
        try { cmd.ExecuteNonQuery(); } catch { /* SQL context setup must not mask underlying connection failures */ }
    }
}
