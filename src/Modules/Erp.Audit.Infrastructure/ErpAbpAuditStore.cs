using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Volo.Abp.Auditing;
using Volo.Abp.DependencyInjection;

namespace Erp.Modules.Audit.Infrastructure;

/// <summary>
/// Diagnostic ABP audit-log sink. It keeps a bounded in-memory ring of ABP
/// audit entries for troubleshooting and never writes to the ERP hash-chained
/// AuditEvents table, which remains the authoritative compliance log.
/// </summary>
public sealed record ErpAbpAuditRecord(
    string ApplicationName,
    Guid? UserId,
    Guid? TenantId,
    string? CorrelationId,
    string? HttpMethod,
    string? Url,
    int? HttpStatusCode,
    DateTime ExecutionTime,
    int ExecutionDuration,
    int ActionCount,
    int ExceptionCount,
    DateTime StoredAtUtc);

public sealed class ErpAbpAuditStore : IAuditingStore, ISingletonDependency
{
    private readonly ConcurrentQueue<ErpAbpAuditRecord> _recent = new();
    private readonly ILogger<ErpAbpAuditStore> _logger;
    private long _savedCount;

    public ErpAbpAuditStore(ILogger<ErpAbpAuditStore> logger)
    {
        _logger = logger;
    }

    public int Capacity { get; } = 1000;
    public long SavedCount => Interlocked.Read(ref _savedCount);

    public Task SaveAsync(AuditLogInfo auditInfo)
    {
        var record = new ErpAbpAuditRecord(
            auditInfo.ApplicationName ?? string.Empty,
            auditInfo.UserId,
            auditInfo.TenantId,
            auditInfo.CorrelationId,
            auditInfo.HttpMethod,
            auditInfo.Url,
            auditInfo.HttpStatusCode,
            auditInfo.ExecutionTime,
            auditInfo.ExecutionDuration,
            auditInfo.Actions?.Count ?? 0,
            auditInfo.Exceptions?.Count ?? 0,
            DateTime.UtcNow);
        _recent.Enqueue(record);
        while (_recent.Count > Capacity && _recent.TryDequeue(out _)) { }
        Interlocked.Increment(ref _savedCount);
        _logger.LogDebug("ABP audit recorded for {ApplicationName} {Method} {Url} status={StatusCode}.",
            record.ApplicationName, record.HttpMethod, record.Url, record.HttpStatusCode);
        return Task.CompletedTask;
    }

    public IReadOnlyList<ErpAbpAuditRecord> GetRecent(int max = 100)
        => _recent.Reverse().Take(Math.Clamp(max, 1, Capacity)).ToList();
}