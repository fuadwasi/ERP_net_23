using System.Collections.Concurrent;
using System.Data;
using System.Data.Common;
using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Erp.Infrastructure.Services;

public sealed record CapturedEmail(Guid Id, Guid TenantId, string To, string From, string Subject, string Html, string Text, string TemplateKey, string Locale, string ProviderKey, DateTime CapturedAtUtc);

public sealed class CaptureEmailStore
{
    public ConcurrentQueue<CapturedEmail> Captured { get; } = new();
    public ConcurrentDictionary<string, int> TransientFailuresRemaining { get; } = new();
    public ConcurrentDictionary<string, string> PermanentFailureFor { get; } = new();
}

public sealed class CaptureEmailProviderAdapter : IEmailProviderAdapter
{
    private readonly CaptureEmailStore _store;
    public CaptureEmailProviderAdapter(CaptureEmailStore store) { _store = store; }

    public Task<ProviderSendResult> SendAsync(EmailSendEnvelope envelope, CancellationToken ct = default)
    {
        var started = DateTime.UtcNow;
        if (_store.PermanentFailureFor.TryRemove(envelope.ToAddress, out var permanent))
        {
            return Task.FromResult(new ProviderSendResult(false, false, null, "PERMANENT_CAPTURE_FAILURE", "Permanent failure requested by test capture store for " + envelope.ToAddress, (long)(DateTime.UtcNow - started).TotalMilliseconds));
        }
        if (_store.TransientFailuresRemaining.TryGetValue(envelope.ToAddress, out var remaining) && remaining > 0)
        {
            _store.TransientFailuresRemaining.AddOrUpdate(envelope.ToAddress, remaining - 1, (_, old) => Math.Max(0, old - 1));
            return Task.FromResult(new ProviderSendResult(false, true, null, "TRANSIENT_CAPTURE_FAILURE", "Transient failure requested by test capture store", (long)(DateTime.UtcNow - started).TotalMilliseconds));
        }
        var id = "capture-" + Guid.NewGuid().ToString("N");
        _store.Captured.Enqueue(new CapturedEmail(Guid.NewGuid(), envelope.TenantId, envelope.ToAddress, envelope.FromAddress, envelope.Subject, envelope.HtmlBody, envelope.TextBody, "captured", "captured", envelope.Provider.Host, DateTime.UtcNow));
        return Task.FromResult(new ProviderSendResult(true, false, id, "OK", "Accepted by capture transport", (long)(DateTime.UtcNow - started).TotalMilliseconds));
    }
}

public sealed class EmailQueueMetrics : IEmailQueueMetrics
{
    private readonly ConcurrentDictionary<string, long> _counters = new();
    public void RecordDispatch(int claimed, int sent, int retried, int deadLettered, int suppressed, long durationMs)
    {
        Add("dispatch.claimed", claimed); Add("dispatch.sent", sent); Add("dispatch.retried", retried);
        Add("dispatch.deadLettered", deadLettered); Add("dispatch.suppressed", suppressed); Add("dispatch.durationMs", durationMs);
        Add("dispatch.cycles", 1);
    }
    private void Add(string key, long value) => _counters.AddOrUpdate(key, value, (_, old) => old + value);
    public IDictionary<string, long> Snapshot() => _counters.ToDictionary(k => k.Key, v => v.Value);
}

public sealed class EmailDispatcher : BackgroundService, IEmailDispatcher
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly IEmailQueueMetrics _metrics;
    private long _totalSent;
    private long _totalFailed;
    private long _totalDeadLettered;
    private DateTime? _lastRunAtUtc;
    private DateTime? _lastHeartbeatUtc;
    private string? _lastError;
    private int _intervalSeconds = 60;
    private long _queueDepth;
    private double _oldestPendingAge;
    private long _deadLetterCount;
    private volatile bool _running;

    public EmailDispatcher(IServiceScopeFactory scopeFactory, IConfiguration configuration, IEmailQueueMetrics metrics)
    { _scopeFactory = scopeFactory; _configuration = configuration; _metrics = metrics; }

    public int ResolveIntervalSeconds()
    {
        var raw = _configuration["Communication:EmailQueue:DispatchIntervalSeconds"];
        if (string.IsNullOrWhiteSpace(raw)) return 60;
        return int.TryParse(raw, out var value) && value > 0 ? value : 60;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _running = true;
        while (!stoppingToken.IsCancellationRequested)
        {
            _intervalSeconds = ResolveIntervalSeconds();
            if (_configuration.GetValue("Communication:EmailQueue:Enabled", true))
            {
                try { await DispatchDueAsync(stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { _lastError = ex.GetType().Name; _lastHeartbeatUtc = DateTime.UtcNow; }
            }
            try { await Task.Delay(TimeSpan.FromSeconds(Math.Max(1, _intervalSeconds)), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
        _running = false;
    }

    public async Task<DispatchResult> DispatchDueAsync(CancellationToken ct = default)
    {
        _intervalSeconds = ResolveIntervalSeconds();
        var batchSize = Math.Max(1, _configuration.GetValue("Communication:EmailQueue:BatchSize", 50));
        var maxAttemptsDefault = Math.Max(1, _configuration.GetValue("Communication:EmailQueue:MaxAttempts", 5));
        var baseDelay = Math.Max(1, _configuration.GetValue("Communication:EmailQueue:RetryBaseDelaySeconds", 60));
        var lockLease = Math.Max(1, _configuration.GetValue("Communication:EmailQueue:LockLeaseSeconds", 120));
        var retentionDays = Math.Max(1, _configuration.GetValue("Communication:EmailQueue:RetentionDays", 30));
        var instanceId = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";
        int claimed = 0, sent = 0, retried = 0, dead = 0, suppressed = 0;
        var startedAt = DateTime.UtcNow;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var sp = scope.ServiceProvider;
            var db = sp.GetRequiredService<ErpDbContext>();
            var tenantContext = sp.GetRequiredService<ITenantContext>();
            tenantContext.IsGlobalAccess = true; // dispatcher operates across tenant queue rows with explicit per-row TenantId validation
            var adapter = sp.GetRequiredService<IEmailProviderAdapter>();
            var secretStore = sp.GetRequiredService<ISecretStore>();
            var clock = sp.GetRequiredService<IClock>();
            for (var i = 0; i < batchSize; i++)
            {
                if (ct.IsCancellationRequested) break;
                var now = clock.UtcNow;
                var id = await ClaimOneAsync(db, now, instanceId, lockLease, ct);
                if (!id.HasValue) break;
                claimed++;
                var message = await db.EmailQueueMessages.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == id.Value, ct);
                if (message is null) continue;
                var outcome = await ProcessClaimedAsync(db, message, adapter, secretStore, clock, maxAttemptsDefault, baseDelay, retentionDays, ct);
                if (outcome == "Sent") sent++;
                else if (outcome == "Retry") retried++;
                else if (outcome == "Suppressed") suppressed++;
                else dead++;
            }
            var queueRows = await db.EmailQueueMessages.IgnoreQueryFilters().Where(m => m.Status == "Queued" || m.Status == "Processing" || m.Status == "Failed").ToListAsync(ct);
            _queueDepth = queueRows.Count;
            _oldestPendingAge = queueRows.Count == 0 ? 0 : queueRows.Max(m => (clock.UtcNow - m.CreatedAtUtc).TotalSeconds);
            _deadLetterCount = await db.EmailQueueMessages.IgnoreQueryFilters().CountAsync(m => m.Status == "DeadLettered", ct);
            _totalSent += sent; _totalFailed += dead; _totalDeadLettered += dead;
            // retention cleanup for terminal rows
            var cutoff = clock.UtcNow.AddDays(-retentionDays);
            var oldTerminal = await db.EmailQueueMessages.IgnoreQueryFilters()
                .Where(m => (m.Status == "Sent" || m.Status == "DeadLettered" || m.Status == "Cancelled" || m.Status == "Suppressed") && m.UpdatedAtUtc < cutoff).Select(m => m.Id).ToListAsync(ct);
            if (oldTerminal.Count > 0)
            {
                await db.EmailDeliveryAttempts.IgnoreQueryFilters().Where(a => oldTerminal.Contains(a.EmailQueueMessageId)).ExecuteDeleteAsync(ct);
                await db.EmailQueueMessages.IgnoreQueryFilters().Where(m => oldTerminal.Contains(m.Id)).ExecuteDeleteAsync(ct);
            }
        }
        catch (Exception ex)
        {
            _lastError = ex.GetType().Name;
            _lastHeartbeatUtc = DateTime.UtcNow;
            throw;
        }
        finally
        {
            var duration = (long)(DateTime.UtcNow - startedAt).TotalMilliseconds;
            _lastRunAtUtc = DateTime.UtcNow;
            _lastHeartbeatUtc = DateTime.UtcNow;
            _metrics.RecordDispatch(claimed, sent, retried, dead, suppressed, duration);
        }
        return new DispatchResult(claimed, sent, retried, dead, suppressed);
    }

    private static async Task<Guid?> ClaimOneAsync(ErpDbContext db, DateTime now, string instanceId, int leaseSeconds, CancellationToken ct)
    {
        var conn = db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
UPDATE TOP (1) EmailQueueMessages
SET Status = 'Processing', LockOwner = @owner, LockLeaseExpiresAtUtc = @lease, UpdatedAtUtc = @now, AttemptCount = AttemptCount + 1
OUTPUT INSERTED.Id
WHERE Id = (
    SELECT TOP (1) Id FROM EmailQueueMessages WITH (UPDLOCK, READPAST)
    WHERE (Status = 'Queued' AND AvailableAtUtc <= @now AND (ScheduledForUtc IS NULL OR ScheduledForUtc <= @now) AND (NextAttemptAtUtc IS NULL OR NextAttemptAtUtc <= @now))
       OR (Status = 'Processing' AND LockLeaseExpiresAtUtc IS NOT NULL AND LockLeaseExpiresAtUtc < @now)
    ORDER BY Priority DESC, AvailableAtUtc ASC
)";
            AddParam(cmd, "@owner", instanceId); AddParam(cmd, "@lease", now.AddSeconds(leaseSeconds)); AddParam(cmd, "@now", now);
            var result = await cmd.ExecuteScalarAsync(ct);
            return result is Guid g ? g : null;
        }
        finally { if (shouldClose && conn.State == ConnectionState.Open) await conn.CloseAsync(); }
    }

    private static void AddParam(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter(); p.ParameterName = name; p.Value = value; cmd.Parameters.Add(p);
    }

    private async Task<string> ProcessClaimedAsync(ErpDbContext db, EmailQueueMessage message, IEmailProviderAdapter adapter, ISecretStore secretStore, IClock clock, int maxAttemptsDefault, int baseDelaySeconds, int retentionDays, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var attemptNumber = Math.Max(1, message.AttemptCount);
        var maxAttempts = message.MaxAttempts > 0 ? message.MaxAttempts : maxAttemptsDefault;
        var attempt = new EmailDeliveryAttempt { TenantId = message.TenantId, EmailQueueMessageId = message.Id, AttemptNumber = attemptNumber, StartedAtUtc = now, Outcome = "Sent" };
        if (await db.EmailQueueMessages.IgnoreQueryFilters().AnyAsync(m => m.TenantId == message.TenantId && m.IdempotencyKey == message.IdempotencyKey && message.IdempotencyKey != null && m.Status == "Sent" && m.Id != message.Id, ct))
        {
            message.Status = Statuses.EmailCancelled; message.LastErrorCode = "IDEMPOTENCY_ALREADY_SENT"; message.LastErrorMessageMasked = "Idempotency key already sent for tenant."; message.LockOwner = null; message.LockLeaseExpiresAtUtc = null; message.UpdatedAtUtc = now;
            attempt.Outcome = "Suppressed"; attempt.FinishedAtUtc = now;
            db.EmailDeliveryAttempts.Add(attempt); db.EmailQueueMessages.Update(message); await db.SaveChangesAsync(ct);
            return "Suppressed";
        }
        if (await db.EmailSuppressions.IgnoreQueryFilters().AnyAsync(s => s.TenantId == message.TenantId && s.EmailAddress == message.ToAddress.ToLower(), ct))
        {
            message.Status = Statuses.EmailSuppressed; message.LastErrorCode = "SUPPRESSED"; message.LastErrorMessageMasked = "Recipient is suppressed."; message.LockOwner = null; message.LockLeaseExpiresAtUtc = null; message.UpdatedAtUtc = now;
            attempt.Outcome = "Suppressed"; attempt.FinishedAtUtc = now;
            db.EmailDeliveryAttempts.Add(attempt); db.EmailQueueMessages.Update(message); await db.SaveChangesAsync(ct);
            return "Suppressed";
        }
        EmailProviderConfiguration provider;
        if (message.ProviderConfigurationId.HasValue)
            provider = await db.EmailProviderConfigurations.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == message.ProviderConfigurationId && p.TenantId == message.TenantId, ct)
                       ?? await db.EmailProviderConfigurations.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.TenantId == message.TenantId && p.IsActive && p.IsDefault, ct)
                       ?? new EmailProviderConfiguration { TenantId = message.TenantId, FromAddress = message.FromAddress, FromName = message.FromName ?? string.Empty };
        else
            provider = await db.EmailProviderConfigurations.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.TenantId == message.TenantId && p.IsActive && p.IsDefault, ct)
                       ?? new EmailProviderConfiguration { TenantId = message.TenantId, FromAddress = message.FromAddress, FromName = message.FromName ?? string.Empty };
        string? providerSecret = null;
        if (provider.SecretReferenceId.HasValue)
        {
            var reference = await db.SecretReferences.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == provider.SecretReferenceId.Value && s.TenantId == message.TenantId && !s.IsRevoked, ct);
            if (reference is not null)
            {
                try { providerSecret = await secretStore.ResolveAsync(message.TenantId, reference.ProviderKey, reference.Name, ct); }
                catch { providerSecret = null; }
            }
        }
        // tenant context isolation: provider resolved only for message.TenantId; envelope carries tenantId
        ProviderSendResult result;
        try
        {
            result = await adapter.SendAsync(new EmailSendEnvelope(message.TenantId, message.FromAddress, message.FromName, message.ToAddress, message.Subject, message.HtmlBody, message.TextBody, provider, providerSecret, message.IdempotencyKey ?? string.Empty, message.CorrelationId ?? string.Empty), ct);
        }
        catch (Exception)
        {
            result = new ProviderSendResult(false, true, null, "PROVIDER_EXCEPTION", "Provider exception", 0);
        }
        attempt.FinishedAtUtc = clock.UtcNow; attempt.DurationMs = result.DurationMs; attempt.ProviderResponseCode = result.ResponseCode; attempt.ProviderResponseMasked = result.ResponseMessageMasked;
        message.LockOwner = null; message.LockLeaseExpiresAtUtc = null; message.UpdatedAtUtc = clock.UtcNow;
        string outcome;
        if (result.Success)
        {
            message.Status = Statuses.EmailSent; message.ProviderMessageId = result.ProviderMessageId; message.SentAtUtc = clock.UtcNow; message.LastErrorCode = null; message.LastErrorMessageMasked = null; message.NextAttemptAtUtc = null;
            attempt.Outcome = "Sent"; outcome = "Sent";
        }
        else
        {
            attempt.Outcome = result.Transient ? "TransientFailure" : "PermanentFailure";
            message.LastErrorCode = result.ResponseCode ?? "PROVIDER_ERROR";
            message.LastErrorMessageMasked = result.ResponseMessageMasked;
            var nextStatus = EmailRetryPolicy.DecideStatus(attemptNumber, maxAttempts, result.Transient);
            message.Status = nextStatus;
            if (nextStatus == Statuses.EmailQueued)
            {
                var jitter = Random.Shared.NextDouble() * 0.2 - 0.1;
                var next = EmailRetryPolicy.ComputeNextAttempt(clock.UtcNow, attemptNumber, baseDelaySeconds, jitter);
                message.NextAttemptAtUtc = next; message.AvailableAtUtc = next;
            }
            outcome = nextStatus == Statuses.EmailQueued ? "Retry" : "DeadLettered";
        }
        db.EmailDeliveryAttempts.Add(attempt);
        db.EmailQueueMessages.Update(message);
        await db.SaveChangesAsync(ct);
        return outcome;
    }

    public DispatcherState GetState() => new(_running, _lastRunAtUtc, _intervalSeconds, _lastError, _totalSent, _totalFailed, _totalDeadLettered, _lastHeartbeatUtc, _queueDepth, _oldestPendingAge, _deadLetterCount);
}
