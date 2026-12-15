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

    private static string ComputeHash(string previousHash, Guid? tenantId, long sequence, string action, string resourceType, string? resourceId, string outcome, DateTime occurredAtUtc, string detailsJson)
    {
        var canonical = string.Join("|", previousHash, tenantId?.ToString("D") ?? "platform", sequence, action, resourceType, resourceId ?? "", outcome, occurredAtUtc.Ticks, detailsJson);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

public sealed class WorkflowService
{
    private readonly IWorkflowRepository _workflow;
    private readonly IAuditService _audit;
    private readonly IClock _clock;
    private readonly IUnitOfWork _uow;

    public WorkflowService(IWorkflowRepository workflow, IAuditService audit, IClock clock, IUnitOfWork uow)
    { _workflow = workflow; _audit = audit; _clock = clock; _uow = uow; }

    public async Task<WorkflowDefinition> CreateDefinitionAsync(Guid? tenantId, string code, string name, string stepsJson, string conditionsJson, int version, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Workflow code and name are required.");
        try { System.Text.Json.JsonDocument.Parse(stepsJson); System.Text.Json.JsonDocument.Parse(conditionsJson); } catch { throw new ErpException(422, ErrorCodes.ValidationFailed, "Steps and conditions must be valid JSON."); }
        var existing = await _workflow.GetDefinitionByCodeAsync(tenantId, code, version, ct);
        if (existing is not null) throw new ErpException(409, ErrorCodes.Conflict, "Workflow definition version already exists.");
        var def = new WorkflowDefinition { TenantId = tenantId, Code = code.Trim(), Name = name.Trim(), Version = version <= 0 ? 1 : version, StepsJson = stepsJson, ConditionsJson = conditionsJson, Status = "Published", CreatedAtUtc = _clock.UtcNow };
        await _workflow.AddDefinitionAsync(def, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "workflow.definition.create", "WorkflowDefinition", def.Id.ToString(), actorUserId: actorUserId, details: new { code, def.Version }, ct: ct);
        return def;
    }

    public async Task<IReadOnlyList<WorkflowDefinition>> ListDefinitionsAsync(Guid? tenantId, CancellationToken ct = default) => await _workflow.ListDefinitionsAsync(tenantId, ct);

    public async Task<WorkflowInstance> SubmitAsync(Guid tenantId, string code, string entityType, string entityId, decimal amount, string currency, Guid submittedByUserId, CancellationToken ct = default)
    {
        var definition = await _workflow.GetDefinitionByCodeAsync(tenantId, code, null, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Workflow definition not found.");
        var route = EvaluateRoute(definition, amount);
        var instance = new WorkflowInstance
        {
            TenantId = tenantId,
            DefinitionId = definition.Id,
            DefinitionVersion = definition.Version,
            EntityType = entityType,
            EntityId = entityId,
            Amount = amount,
            Currency = string.IsNullOrWhiteSpace(currency) ? DomainConstants.DefaultCurrency : currency,
            CurrentStep = 1,
            Status = "InProgress",
            SubmittedByUserId = submittedByUserId,
            CreatedAtUtc = _clock.UtcNow,
            UpdatedAtUtc = _clock.UtcNow
        };
        await _workflow.AddInstanceAsync(instance, ct);
        await _workflow.AddTransitionAsync(new WorkflowTransition { TenantId = tenantId, WorkflowInstanceId = instance.Id, Step = instance.CurrentStep, Decision = "Submitted", ActorUserId = submittedByUserId, OccurredAtUtc = _clock.UtcNow }, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "workflow.submit", "WorkflowInstance", instance.Id.ToString(), actorUserId: submittedByUserId, details: new { code, amount, step = instance.CurrentStep }, ct: ct);
        return instance;
    }

    public async Task<WorkflowInstance> ApproveAsync(Guid tenantId, Guid instanceId, Guid actorUserId, string? comment, CancellationToken ct = default)
    {
        var instance = await GetInstanceForUpdateAsync(tenantId, instanceId, ct);
        if (instance.Status != "InProgress" && instance.Status != "Pending") throw new ErpException(409, ErrorCodes.Conflict, "Workflow is not awaiting approval.");
        if (instance.SubmittedByUserId == actorUserId) throw new ErpException(403, ErrorCodes.SelfApprovalNotAllowed, "Self-approval is not allowed.");
        var definition = await _workflow.GetDefinitionAsync(instance.DefinitionId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Workflow definition not found.");
        var route = EvaluateRoute(definition, instance.Amount);
        if (instance.CurrentStep < route.RequiredSteps)
        {
            instance.CurrentStep++;
            instance.Status = "InProgress";
        }
        else
        {
            instance.Status = "Approved";
        }
        instance.UpdatedAtUtc = _clock.UtcNow;
        await _workflow.UpdateInstanceAsync(instance, ct);
        await _workflow.AddTransitionAsync(new WorkflowTransition { TenantId = tenantId, WorkflowInstanceId = instance.Id, Step = instance.CurrentStep, Decision = "Approved", ActorUserId = actorUserId, Comment = comment, OccurredAtUtc = _clock.UtcNow }, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "workflow.approve", "WorkflowInstance", instance.Id.ToString(), actorUserId: actorUserId, details: new { instance.CurrentStep, instance.Status }, ct: ct);
        return instance;
    }

    public async Task<WorkflowInstance> RejectAsync(Guid tenantId, Guid instanceId, Guid actorUserId, string? comment, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(comment)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Rejection reason is required.");
        var instance = await GetInstanceForUpdateAsync(tenantId, instanceId, ct);
        if (instance.Status != "InProgress" && instance.Status != "Pending") throw new ErpException(409, ErrorCodes.Conflict, "Workflow is not awaiting approval.");
        if (instance.SubmittedByUserId == actorUserId) throw new ErpException(403, ErrorCodes.SelfApprovalNotAllowed, "Self-approval/rejection by maker is not allowed.");
        instance.Status = "Rejected"; instance.UpdatedAtUtc = _clock.UtcNow;
        await _workflow.UpdateInstanceAsync(instance, ct);
        await _workflow.AddTransitionAsync(new WorkflowTransition { TenantId = tenantId, WorkflowInstanceId = instance.Id, Step = instance.CurrentStep, Decision = "Rejected", ActorUserId = actorUserId, Comment = comment, OccurredAtUtc = _clock.UtcNow }, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "workflow.reject", "WorkflowInstance", instance.Id.ToString(), actorUserId: actorUserId, details: new { comment }, ct: ct);
        return instance;
    }

    public async Task<WorkflowInstance> ResubmitAsync(Guid tenantId, Guid instanceId, Guid actorUserId, CancellationToken ct = default)
    {
        var instance = await GetInstanceForUpdateAsync(tenantId, instanceId, ct);
        if (instance.Status != "Rejected") throw new ErpException(409, ErrorCodes.Conflict, "Only rejected workflows can be resubmitted.");
        instance.Status = "InProgress"; instance.UpdatedAtUtc = _clock.UtcNow;
        await _workflow.UpdateInstanceAsync(instance, ct);
        await _workflow.AddTransitionAsync(new WorkflowTransition { TenantId = tenantId, WorkflowInstanceId = instance.Id, Step = instance.CurrentStep, Decision = "Resubmitted", ActorUserId = actorUserId, OccurredAtUtc = _clock.UtcNow }, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "workflow.resubmit", "WorkflowInstance", instance.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return instance;
    }

    public async Task<WorkflowInstance> CancelAsync(Guid tenantId, Guid instanceId, Guid actorUserId, CancellationToken ct = default)
    {
        var instance = await GetInstanceForUpdateAsync(tenantId, instanceId, ct);
        if (instance.Status is "Approved" or "Rejected" or "Cancelled") throw new ErpException(409, ErrorCodes.Conflict, "Workflow cannot be cancelled.");
        instance.Status = "Cancelled"; instance.UpdatedAtUtc = _clock.UtcNow;
        await _workflow.UpdateInstanceAsync(instance, ct);
        await _workflow.AddTransitionAsync(new WorkflowTransition { TenantId = tenantId, WorkflowInstanceId = instance.Id, Step = instance.CurrentStep, Decision = "Cancelled", ActorUserId = actorUserId, OccurredAtUtc = _clock.UtcNow }, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "workflow.cancel", "WorkflowInstance", instance.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return instance;
    }

    public async Task<object> SimulateAsync(Guid tenantId, string code, decimal amount, CancellationToken ct = default)
    {
        var definition = await _workflow.GetDefinitionByCodeAsync(tenantId, code, null, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Workflow definition not found.");
        var route = EvaluateRoute(definition, amount);
        return new { code, definitionVersion = definition.Version, amount, proposedStep = route.ProposedStep, requiredSteps = route.RequiredSteps, descriptionKey = route.RequiredSteps > 1 ? "workflow.multiLevelApproval" : "workflow.singleLevelApproval" };
    }

    public async Task<WorkflowInstance> GetInstanceAsync(Guid tenantId, Guid id, CancellationToken ct = default)
    {
        var instance = await _workflow.GetInstanceAsync(id, ct);
        if (instance is null || instance.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Workflow instance not found.");
        return instance;
    }

    public async Task<IReadOnlyList<WorkflowInstance>> ListInstancesAsync(Guid tenantId, CancellationToken ct = default) => await _workflow.ListInstancesAsync(tenantId, ct);
    public async Task<IReadOnlyList<WorkflowTransition>> ListTransitionsAsync(Guid instanceId, CancellationToken ct = default) => await _workflow.ListTransitionsAsync(instanceId, ct);

    private async Task<WorkflowInstance> GetInstanceForUpdateAsync(Guid tenantId, Guid instanceId, CancellationToken ct)
    {
        var instance = await _workflow.GetInstanceAsync(instanceId, ct);
        if (instance is null || instance.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Workflow instance not found.");
        return instance;
    }

    private static (int ProposedStep, int RequiredSteps) EvaluateRoute(WorkflowDefinition definition, decimal amount)
    {
        var stepsFromDefinition = 1;
        var highStep = 2;
        decimal threshold = decimal.MaxValue;
        try
        {
            using var stepsDoc = System.Text.Json.JsonDocument.Parse(definition.StepsJson);
            if (stepsDoc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array) stepsFromDefinition = Math.Max(1, stepsDoc.RootElement.GetArrayLength());
            using var condDoc = System.Text.Json.JsonDocument.Parse(definition.ConditionsJson);
            if (condDoc.RootElement.TryGetProperty("thresholdAmount", out var th)) threshold = th.GetDecimal();
            if (condDoc.RootElement.TryGetProperty("highStep", out var hs)) highStep = hs.GetInt32();
            if (condDoc.RootElement.TryGetProperty("requiredSteps", out var rs)) stepsFromDefinition = Math.Max(1, rs.GetInt32());
        }
        catch { }
        if (amount > threshold && stepsFromDefinition > 1)
        {
            var required = Math.Max(stepsFromDefinition, highStep);
            return (required, required);
        }
        return (1, 1);
    }
}
