using System.Security.Cryptography;
using System.Text;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class AuditService : IAuditService
{
    private readonly IAuditRepository _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ITenantContext _context;
    private readonly ITenantMembershipRepository _memberships;

    public AuditService(IAuditRepository audit, IUnitOfWork uow, IClock clock, ITenantContext context, ITenantMembershipRepository memberships)
    { _audit = audit; _uow = uow; _clock = clock; _context = context; _memberships = memberships; }

    private static readonly SemaphoreSlim AppendGate = new(1, 1);

    public async Task<AuditEvent> AppendAsync(Guid? tenantId, string action, string resourceType, string? resourceId, string outcome = "Success", object? details = null, Guid? actorUserId = null, Guid? actorMembershipId = null, CancellationToken ct = default)
    {
        await AppendGate.WaitAsync(ct);
        try
        {
            var effectiveTenantId = tenantId ?? _context.TenantId;
            if (!effectiveTenantId.HasValue && _context.UserId.HasValue)
            {
                var memberships = await _memberships.ListByUserAsync(_context.UserId.Value, ct);
                effectiveTenantId = memberships.Where(m => m.Status == Statuses.MembershipActive).Select(m => (Guid?)m.TenantId).FirstOrDefault()
                    ?? memberships.Select(m => (Guid?)m.TenantId).FirstOrDefault();
            }
            var last = await _audit.GetLastAsync(effectiveTenantId, ct);
            var sequence = (last?.SequenceNumber ?? 0) + 1;
            var detailsJson = details is null ? "{}" : System.Text.Json.JsonSerializer.Serialize(details);
            var occurred = _clock.UtcNow;
            var previousHash = last?.EventHash ?? "GENESIS";
            var hash = ComputeHash(previousHash, effectiveTenantId, sequence, action, resourceType, resourceId, outcome, occurred, detailsJson);
            var ev = new AuditEvent
            {
                TenantId = effectiveTenantId,
                SequenceNumber = sequence,
                ActorUserId = actorUserId ?? _context.UserId,
                ActorMembershipId = actorMembershipId ?? _context.MembershipId,
                SupportGrantId = _context.SupportGrantId,
                Action = action,
                ResourceType = resourceType,
                ResourceId = resourceId,
                Outcome = outcome,
                CorrelationId = _context.CorrelationId,
                IpAddress = _context.IpAddress,
                DetailsJson = detailsJson,
                PreviousHash = previousHash,
                EventHash = hash,
                OccurredAtUtc = occurred
            };
            await _audit.AddAsync(ev, ct);
            await _uow.SaveChangesAsync(ct);
            return ev;
        }
        finally
        {
            AppendGate.Release();
        }
    }

    public async Task<AuditChainResult> VerifyChainAsync(Guid? tenantId, CancellationToken ct = default)
    {
        var events = (await _audit.ListAllForVerifyAsync(tenantId, ct)).OrderBy(e => e.SequenceNumber).ToList();
        var previous = "GENESIS";
        long expectedSeq = 1;
        foreach (var e in events)
        {
            if (e.SequenceNumber != expectedSeq || !string.Equals(e.PreviousHash, previous, StringComparison.Ordinal))
                return new AuditChainResult(false, events.Count, e.SequenceNumber, "Hash chain link or sequence mismatch.");
            var hash = ComputeHash(e.PreviousHash, e.TenantId, e.SequenceNumber, e.Action, e.ResourceType, e.ResourceId, e.Outcome, e.OccurredAtUtc, e.DetailsJson);
            if (!string.Equals(hash, e.EventHash, StringComparison.Ordinal))
                return new AuditChainResult(false, events.Count, e.SequenceNumber, "Event hash mismatch (tampering detected).");
            previous = e.EventHash;
            expectedSeq++;
        }
        return new AuditChainResult(true, events.Count, null, "OK");
    }

    public async Task<IReadOnlyList<AuditEvent>> ListAsync(Guid? tenantId, int limit = 200, long? afterSequence = null, CancellationToken ct = default) => await _audit.ListAsync(tenantId, limit, afterSequence, ct);
    public async Task<PagedResult<AuditEvent>> ListPagedAsync(Guid? tenantId, int page, int pageSize, string? action = null, Guid? actorUserId = null, DateTime? fromUtc = null, DateTime? toUtc = null, string? outcome = null, string? search = null, CancellationToken ct = default)
        => await _audit.ListPagedAsync(tenantId, page, pageSize, action, actorUserId, fromUtc, toUtc, outcome, search, ct);

    public async Task<IReadOnlyList<AuditEvent>> ListByResourceAsync(Guid? tenantId, string resourceType, string resourceId, int limit = 200, CancellationToken ct = default)
        => await _audit.ListByResourceAsync(tenantId, resourceType, resourceId, Math.Clamp(limit, 1, 200), ct);

    private static string ComputeHash(string previousHash, Guid? tenantId, long sequence, string action, string resourceType, string? resourceId, string outcome, DateTime occurredAtUtc, string detailsJson)
    {
        var canonical = string.Join("|", previousHash, tenantId?.ToString("D") ?? "platform", sequence, action, resourceType, resourceId ?? "", outcome, occurredAtUtc.Ticks, detailsJson);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
