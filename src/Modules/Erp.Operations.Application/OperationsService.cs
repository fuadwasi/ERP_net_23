using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed record DocumentDownload(string FileName, string ContentType, byte[] Content);
public sealed record ApiClientCreated(ApiClient Client, string RawSecret);

public sealed class DocumentService
{
    private readonly IDocumentRepository _documents;
    private readonly IDocumentStorage _storage;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private const long MaxFileSize = 10 * 1024 * 1024;
    private static readonly string[] AllowedExtensions = [".pdf", ".png", ".jpg", ".jpeg", ".txt", ".csv", ".docx", ".xlsx"];
    private static readonly string[] AllowedContentTypes = ["application/pdf", "image/png", "image/jpeg", "text/plain", "text/csv", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"];

    public DocumentService(IDocumentRepository documents, IDocumentStorage storage, IAuditService audit, IUnitOfWork uow, IClock clock)
    { _documents = documents; _storage = storage; _audit = audit; _uow = uow; _clock = clock; }

    public async Task<DocumentMetadata> UploadAsync(Guid tenantId, string fileName, string contentType, byte[] content, string category, Guid? previousVersionId, string? relatedResourceType, string? relatedResourceId, Guid? uploadedByUserId, CancellationToken ct = default)
    {
        if (content.Length == 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "File is empty.");
        if (content.Length > MaxFileSize) throw new ErpException(413, ErrorCodes.ValidationFailed, "File exceeds size limit.");
        var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext) || !AllowedContentTypes.Contains(contentType?.ToLowerInvariant() ?? string.Empty))
            throw new ErpException(415, ErrorCodes.FileTypeNotAllowed, "File type is not allowed.");
        if (content.Length >= 2 && content[0] == (byte)'M' && content[1] == (byte)'Z')
            throw new ErpException(415, ErrorCodes.FileTypeNotAllowed, "Executable content is not allowed.");
        var safeName = (Path.GetFileName(fileName) ?? "file").Replace("\"", "").Replace("\r", "").Replace("\n", "");
        var version = 1;
        if (previousVersionId.HasValue)
        {
            var previous = await _documents.GetByIdAsync(previousVersionId.Value, ct);
            if (previous is null || previous.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Previous document version not found.");
            version = previous.Version + 1;
        }
        var storageKey = await _storage.SaveAsync(tenantId, category ?? "General", safeName, content, ct);
        var sha = Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
        var doc = new DocumentMetadata
        {
            TenantId = tenantId,
            FileName = safeName,
            ContentType = contentType!,
            SizeBytes = content.Length,
            Sha256 = sha,
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category,
            Version = version,
            PreviousVersionId = previousVersionId,
            StorageKey = storageKey,
            UploadedByUserId = uploadedByUserId,
            LegalHold = false,
            RelatedResourceType = relatedResourceType,
            RelatedResourceId = relatedResourceId,
            CreatedAtUtc = _clock.UtcNow
        };
        await _documents.AddAsync(doc, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "document.upload", "DocumentMetadata", doc.Id.ToString(), actorUserId: uploadedByUserId, details: new { doc.FileName, doc.Version, doc.Category, doc.SizeBytes }, ct: ct);
        return doc;
    }

    public async Task<DocumentDownload> DownloadAsync(Guid tenantId, Guid documentId, Guid? actorUserId, CancellationToken ct = default)
    {
        var doc = await _documents.GetByIdAsync(documentId, ct);
        if (doc is null || doc.TenantId != tenantId || doc.IsDeleted) throw new ErpException(404, ErrorCodes.NotFound, "Document not found.");
        var bytes = await _storage.ReadAsync(doc.StorageKey, ct);
        await _audit.AppendAsync(tenantId, "document.download", "DocumentMetadata", doc.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return new DocumentDownload(doc.FileName, doc.ContentType, bytes);
    }

    public async Task<DocumentMetadata> SetLegalHoldAsync(Guid tenantId, Guid documentId, bool hold, Guid? actorUserId, CancellationToken ct = default)
    {
        var doc = await _documents.GetByIdAsync(documentId, ct);
        if (doc is null || doc.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Document not found.");
        doc.LegalHold = hold;
        await _documents.UpdateAsync(doc, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "document.legal-hold", "DocumentMetadata", doc.Id.ToString(), actorUserId: actorUserId, details: new { hold }, ct: ct);
        return doc;
    }

    public async Task DeleteAsync(Guid tenantId, Guid documentId, Guid? actorUserId, CancellationToken ct = default)
    {
        var doc = await _documents.GetByIdAsync(documentId, ct);
        if (doc is null || doc.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Document not found.");
        if (doc.LegalHold) throw new ErpException(409, ErrorCodes.Conflict, "Document is under legal hold and cannot be deleted.");
        doc.IsDeleted = true;
        await _documents.UpdateAsync(doc, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "document.delete", "DocumentMetadata", doc.Id.ToString(), actorUserId: actorUserId, ct: ct);
    }

    public async Task<IReadOnlyList<DocumentMetadata>> ListAsync(Guid tenantId, CancellationToken ct = default) => (await _documents.ListByTenantAsync(tenantId, ct)).Where(d => !d.IsDeleted).ToList();

    public async Task<IReadOnlyList<DocumentMetadata>> ListVersionsAsync(Guid tenantId, Guid documentId, CancellationToken ct = default)
    {
        var doc = await _documents.GetByIdAsync(documentId, ct);
        if (doc is null || doc.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Document not found.");
        var all = await _documents.ListByTenantAsync(tenantId, ct);
        var chain = new List<DocumentMetadata> { doc };
        var current = doc;
        while (current.PreviousVersionId.HasValue)
        {
            var prev = all.FirstOrDefault(d => d.Id == current.PreviousVersionId.Value);
            if (prev is null) break;
            chain.Add(prev);
            current = prev;
        }
        return chain.OrderBy(d => d.Version).ToList();
    }
}

public sealed class NumberSequenceService
{
    private readonly INumberSequenceRepository _sequences;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public NumberSequenceService(INumberSequenceRepository sequences, IAuditService audit, IUnitOfWork uow, IClock clock)
    { _sequences = sequences; _audit = audit; _uow = uow; _clock = clock; }

    public async Task<NumberSequence> CreateAsync(Guid tenantId, string module, string documentType, string branchReference, string financialYear, string prefix, int padding, string gapPolicy, string? statutoryHookKey, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(documentType)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Document type is required.");
        if (padding <= 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Padding must be greater than zero.");
        if (gapPolicy is not ("AllowGaps" or "NoGaps")) throw new ErpException(422, ErrorCodes.ValidationFailed, "Gap policy must be AllowGaps or NoGaps.");
        var existing = await _sequences.GetByScopeAsync(tenantId, module, documentType, branchReference ?? string.Empty, financialYear ?? string.Empty, ct);
        if (existing is not null) throw new ErpException(409, ErrorCodes.Conflict, "Sequence already exists for this scope.");
        var seq = new NumberSequence
        {
            TenantId = tenantId,
            Module = module,
            DocumentType = documentType,
            BranchReference = branchReference ?? string.Empty,
            FinancialYear = financialYear ?? string.Empty,
            Prefix = prefix ?? string.Empty,
            Pattern = !string.IsNullOrWhiteSpace(branchReference) ? "{PREFIX}-{BRANCH}-{0000}" : "{PREFIX}-{YYYY}-{0000}",
            Padding = padding > 0 ? padding : 4,
            GapPolicy = gapPolicy,
            StatutoryHookKey = statutoryHookKey,
            NextValue = 1,
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow
        };
        await _sequences.AddAsync(seq, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "numbering.sequence.create", "NumberSequence", seq.Id.ToString(), actorUserId: actorUserId, details: new { module, documentType, gapPolicy }, ct: ct);
        return seq;
    }

    public async Task<string> AllocateAsync(Guid tenantId, Guid sequenceId, Guid? actorUserId, CancellationToken ct = default)
    {
        var allocated = await _uow.ExecuteInTransactionAsync(async token =>
        {
            var seq = await _sequences.GetByIdForUpdateAsync(sequenceId, token);
            if (seq is null || seq.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Number sequence not found.");
            if (!seq.IsActive) throw new ErpException(409, ErrorCodes.Conflict, "Sequence is inactive.");
            var value = seq.NextValue;
            seq.NextValue = value + 1;
            var pattern = string.IsNullOrWhiteSpace(seq.Pattern) ? "{PREFIX}-{YYYY}-{0000}" : seq.Pattern;
            var number = pattern.Replace("{PREFIX}", seq.Prefix)
                .Replace("{BRANCH}", seq.BranchReference)
                .Replace("{YYYY}", _clock.TodayBd.Year.ToString())
                .Replace("{0000}", value.ToString(new string('0', Math.Max(1, seq.Padding))));
            await _sequences.UpdateAsync(seq, token);
            await _sequences.AddAllocationAsync(new SequenceAllocation { TenantId = tenantId, NumberSequenceId = seq.Id, AllocatedNumber = number, AllocatedAtUtc = _clock.UtcNow, Status = "Allocated" }, token);
            await _uow.SaveChangesAsync(token);
            return number;
        }, ct);
        await _audit.AppendAsync(tenantId, "numbering.allocate", "NumberSequence", sequenceId.ToString(), actorUserId: actorUserId, details: new { allocated }, ct: ct);
        return allocated;
    }

    public async Task<IReadOnlyList<SequenceAllocation>> ListAllocationsAsync(Guid tenantId, Guid sequenceId, CancellationToken ct = default)
    {
        var seq = await _sequences.GetByIdAsync(sequenceId, ct);
        if (seq is null || seq.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Number sequence not found.");
        return await _sequences.ListAllocationsAsync(sequenceId, ct);
    }

    public async Task<object> VoidAllocationAsync(Guid tenantId, Guid sequenceId, Guid allocationId, string? reason, Guid? actorUserId, CancellationToken ct = default)
    {
        string number = string.Empty; string gapPolicy = string.Empty; long nextValue = 0; bool reused = false;
        await _uow.ExecuteInTransactionAsync(async token =>
        {
            var seq = await _sequences.GetByIdForUpdateAsync(sequenceId, token);
            if (seq is null || seq.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Number sequence not found.");
            var allocations = await _sequences.ListAllocationsAsync(sequenceId, token);
            var allocation = allocations.FirstOrDefault(a => a.Id == allocationId && a.TenantId == tenantId)
                ?? throw new ErpException(404, ErrorCodes.NotFound, "Sequence allocation not found.");
            if (allocation.Status != "Allocated") throw new ErpException(409, ErrorCodes.Conflict, "Allocation is already voided.");
            if (seq.GapPolicy == "NoGaps")
            {
                var latest = allocations.Where(a => a.Status == "Allocated")
                    .OrderByDescending(a => a.AllocatedAtUtc).ThenByDescending(a => a.Id).FirstOrDefault();
                if (latest is null || latest.Id != allocation.Id)
                    throw new ErpException(409, ErrorCodes.Conflict, "Only the latest allocation can be voided under NoGaps policy.");
                seq.NextValue = Math.Max(1, seq.NextValue - 1);
                reused = true;
            }
            allocation.Status = "Voided";
            allocation.Reason = string.IsNullOrWhiteSpace(reason) ? "Voided" : reason.Trim();
            await _sequences.UpdateAllocationAsync(allocation, token);
            await _sequences.UpdateAsync(seq, token);
            await _uow.SaveChangesAsync(token);
            number = allocation.AllocatedNumber; gapPolicy = seq.GapPolicy; nextValue = seq.NextValue;
            return true;
        }, ct);
        await _audit.AppendAsync(tenantId, "numbering.void", "NumberSequence", sequenceId.ToString(), actorUserId: actorUserId, details: new { allocationId, number, gapPolicy, reused, reason }, ct: ct);
        return new { allocationId, number, status = "Voided", gapPolicy, nextValue, reuseNextNumber = reused };
    }

    public async Task<IReadOnlyList<NumberSequence>> ListAsync(Guid tenantId, CancellationToken ct = default) => await _sequences.ListByTenantAsync(tenantId, ct);
}

public sealed class JobService
{
    private readonly IJobRepository _jobs;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public JobService(IJobRepository jobs, IAuditService audit, IUnitOfWork uow, IClock clock)
    { _jobs = jobs; _audit = audit; _uow = uow; _clock = clock; }

    public async Task<ScheduledJob> CreateAsync(Guid tenantId, string name, string jobType, string? cron, DateTime? nextRunUtc, string timeZone, bool recurring, string? idempotencyKey, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(jobType)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Job name and type are required.");
        if (!string.IsNullOrWhiteSpace(cron) && !IsValidCron(cron)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid cron expression.");
        if (!string.IsNullOrWhiteSpace(timeZone))
        {
            try { TimeZoneInfo.FindSystemTimeZoneById(timeZone); } catch { throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid timezone."); }
        }
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existingJobs = await _jobs.ListByTenantAsync(tenantId, ct);
            var existingJob = existingJobs.FirstOrDefault(j => string.Equals(j.IdempotencyKey, idempotencyKey, StringComparison.OrdinalIgnoreCase));
            if (existingJob is not null)
            {
                if (!string.Equals(existingJob.Name, name.Trim(), StringComparison.Ordinal) || !string.Equals(existingJob.JobType, jobType.Trim(), StringComparison.Ordinal))
                    throw new ErpException(409, ErrorCodes.IdempotencyConflict, "Idempotency key reused with different job payload.");
                return existingJob;
            }
        }
        var job = new ScheduledJob
        {
            TenantId = tenantId,
            Name = name.Trim(),
            JobType = jobType.Trim(),
            ScheduleCron = cron,
            NextRunAtUtc = nextRunUtc ?? _clock.UtcNow.AddMinutes(1),
            TimeZone = string.IsNullOrWhiteSpace(timeZone) ? DomainConstants.DefaultTimeZone : timeZone,
            IsRecurring = recurring,
            IsEnabled = true,
            Status = "Scheduled",
            IdempotencyKey = idempotencyKey,
            CreatedAtUtc = _clock.UtcNow
        };
        await _jobs.AddAsync(job, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "job.create", "ScheduledJob", job.Id.ToString(), actorUserId: actorUserId, details: new { job.Name, job.JobType }, ct: ct);
        return job;
    }

    public async Task<IReadOnlyList<ScheduledJob>> ListAsync(Guid tenantId, CancellationToken ct = default) => await _jobs.ListByTenantAsync(tenantId, ct);

    private static bool IsValidCron(string cron)
    {
        var fields = cron.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 5) return false;
        var fieldPattern = new Regex(@"^(\*|\d+|\d+-\d+|\d+(,\d+)+)(/\d+)?$", RegexOptions.Compiled);
        return fields.All(f => fieldPattern.IsMatch(f));
    }

    public async Task<ScheduledJob> CancelAsync(Guid tenantId, Guid jobId, Guid? actorUserId, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(jobId, ct);
        if (job is null || job.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Scheduled job not found.");
        if (job.Status == "Cancelled") throw new ErpException(409, ErrorCodes.Conflict, "Job is already cancelled.");
        job.Status = "Cancelled"; job.IsEnabled = false;
        await _jobs.UpdateAsync(job, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "job.cancel", "ScheduledJob", job.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return job;
    }

    public async Task<JobExecution> ExecuteAsync(Guid tenantId, Guid jobId, bool transientFailure = false, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(jobId, ct);
        if (job is null || job.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Scheduled job not found.");
        if (!job.IsEnabled || job.Status == "Cancelled") throw new ErpException(409, ErrorCodes.Conflict, "Job is not enabled.");
        var prior = await _jobs.ListExecutionsAsync(jobId, ct);
        var attempt = prior.Count + 1;
        var fail = transientFailure && attempt == 1;
        var execution = new JobExecution
        {
            TenantId = tenantId,
            ScheduledJobId = jobId,
            Status = fail ? "Failed" : "Succeeded",
            StartedAtUtc = _clock.UtcNow,
            FinishedAtUtc = _clock.UtcNow,
            AttemptNumber = attempt,
            ErrorMasked = fail ? "Simulated transient failure" : null,
            CorrelationId = Guid.NewGuid().ToString("N")
        };
        await _jobs.AddExecutionAsync(execution, ct);
        if (fail) { job.NextRunAtUtc = _clock.UtcNow.AddMinutes(1); job.Status = "RetryScheduled"; }
        else if (!job.IsRecurring) { job.Status = "Completed"; job.IsEnabled = false; }
        await _jobs.UpdateAsync(job, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "job.execute", "ScheduledJob", jobId.ToString(), details: new { execution.Status, attempt }, ct: ct);
        return execution;
    }

    public async Task<IReadOnlyList<JobExecution>> ListExecutionsAsync(Guid tenantId, Guid jobId, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(jobId, ct);
        if (job is null || job.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Scheduled job not found.");
        return await _jobs.ListExecutionsAsync(jobId, ct);
    }
}

public sealed class IntegrationService
{
    private readonly IApiClientRepository _clients;
    private readonly IWebhookRepository _webhooks;
    private readonly IEntitlementRepository _entitlements;
    private readonly INotificationMessageRepository _notifications;
    private readonly ISearchRepository _search;
    private readonly ITokenService _tokens;
    private readonly IAuditService _audit;
    private readonly ICacheInvalidationService _invalidation;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ICacheService _cache;

    public IntegrationService(IApiClientRepository clients, IWebhookRepository webhooks, IEntitlementRepository entitlements,
        INotificationMessageRepository notifications, ISearchRepository search, ITokenService tokens,
        IAuditService audit, ICacheInvalidationService invalidation, IUnitOfWork uow, IClock clock, ICacheService cache)
    {
        _clients = clients; _webhooks = webhooks; _entitlements = entitlements; _notifications = notifications; _search = search;
        _tokens = tokens; _audit = audit; _invalidation = invalidation; _uow = uow; _clock = clock; _cache = cache;
    }

    public async Task<ApiClientCreated> CreateApiClientAsync(Guid tenantId, string name, IEnumerable<string> scopes, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Client name is required.");
        var rawSecret = _tokens.GenerateOpaqueToken(32);
        var client = new ApiClient
        {
            TenantId = tenantId,
            ClientId = "cli_" + Guid.NewGuid().ToString("N"),
            Name = name.Trim(),
            SecretHash = _tokens.Sha256(rawSecret),
            ScopesCsv = string.Join(',', scopes ?? []),
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow
        };
        await _clients.AddAsync(client, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "api-client.create", "ApiClient", client.Id.ToString(), actorUserId: actorUserId, details: new { client.ClientId, scopes = client.ScopesCsv }, ct: ct);
        return new ApiClientCreated(client, rawSecret);
    }

    public async Task<IReadOnlyList<ApiClient>> ListApiClientsAsync(Guid tenantId, CancellationToken ct = default) => await _clients.ListByTenantAsync(tenantId, ct);

    public async Task<ApiClient> RevokeApiClientAsync(Guid tenantId, Guid clientId, Guid? actorUserId, CancellationToken ct = default)
    {
        var client = await _clients.GetByIdAsync(clientId, ct);
        if (client is null || client.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "API client not found.");
        client.IsActive = false; client.RevokedAtUtc = _clock.UtcNow;
        await _clients.UpdateAsync(client, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "api-client.revoke", "ApiClient", client.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return client;
    }

    public async Task<ApiClientCreated> RotateApiClientSecretAsync(Guid tenantId, Guid clientId, Guid? actorUserId, CancellationToken ct = default)
    {
        var client = await _clients.GetByIdAsync(clientId, ct);
        if (client is null || client.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "API client not found.");
        var raw = _tokens.GenerateOpaqueToken(32);
        client.SecretHash = _tokens.Sha256(raw);
        await _clients.UpdateAsync(client, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "api-client.rotate", "ApiClient", client.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return new ApiClientCreated(client, raw);
    }

    public async Task<bool> AuthenticateApiClientAsync(string clientId, string secret, string? requiredScope, CancellationToken ct = default)
    {
        var client = await _clients.GetByClientIdAsync(clientId, ct);
        if (client is null || !client.IsActive || client.RevokedAtUtc.HasValue) return false;
        if (!string.Equals(client.SecretHash, _tokens.Sha256(secret), StringComparison.Ordinal)) return false;
        if (!string.IsNullOrWhiteSpace(requiredScope) && !client.ScopesCsv.Split(',').Contains(requiredScope, StringComparer.OrdinalIgnoreCase)) return false;
        client.LastUsedAtUtc = _clock.UtcNow;
        await _clients.UpdateAsync(client, ct);
        await _uow.SaveChangesAsync(ct);
        return true;
    }

    public async Task<WebhookSubscription> CreateWebhookSubscriptionAsync(Guid tenantId, IEnumerable<string> eventTypes, string targetUrl, Guid? secretReferenceId, Guid? actorUserId, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(targetUrl, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http"))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Valid webhook target URL is required.");
        var sub = new WebhookSubscription { TenantId = tenantId, EventTypesCsv = string.Join(',', eventTypes ?? []), TargetUrl = targetUrl, SecretReferenceId = secretReferenceId, IsActive = true, CreatedAtUtc = _clock.UtcNow };
        await _webhooks.AddSubscriptionAsync(sub, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "webhook.subscription.create", "WebhookSubscription", sub.Id.ToString(), actorUserId: actorUserId, details: new { targetUrl }, ct: ct);
        return sub;
    }

    public async Task<IReadOnlyList<WebhookSubscription>> ListWebhookSubscriptionsAsync(Guid tenantId, CancellationToken ct = default) => await _webhooks.ListSubscriptionsAsync(tenantId, ct);

    public async Task<WebhookDelivery> EnqueueWebhookDeliveryAsync(Guid tenantId, Guid subscriptionId, string eventType, object payload, CancellationToken ct = default)
    {
        var sub = await _webhooks.GetSubscriptionAsync(subscriptionId, ct);
        if (sub is null || sub.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Webhook subscription not found.");
        var delivery = new WebhookDelivery { TenantId = tenantId, WebhookSubscriptionId = subscriptionId, EventType = eventType, PayloadJson = JsonSerializer.Serialize(payload), Status = "Queued", NextAttemptAtUtc = _clock.UtcNow, CreatedAtUtc = _clock.UtcNow };
        await _webhooks.AddDeliveryAsync(delivery, ct);
        await _uow.SaveChangesAsync(ct);
        return delivery;
    }

    public async Task<IReadOnlyList<WebhookDelivery>> ListWebhookDeliveriesAsync(Guid tenantId, Guid subscriptionId, CancellationToken ct = default)
    {
        var sub = await _webhooks.GetSubscriptionAsync(subscriptionId, ct);
        if (sub is null || sub.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Webhook subscription not found.");
        return await _webhooks.ListDeliveriesAsync(subscriptionId, ct);
    }

    public async Task<IReadOnlyList<FeatureEntitlement>> ListEntitlementsAsync(Guid tenantId, CancellationToken ct = default)
        => await _cache.GetOrCreateAsync(tenantId.ToString("D"), "Entitlements", "all", token => _entitlements.ListByTenantAsync(tenantId, token), new CachePolicy(300), ct);

    public async Task<FeatureEntitlement> SetEntitlementAsync(Guid tenantId, string featureKey, bool isEnabled, int? limit, string? source, DateTime? expiresAtUtc, Guid? actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(featureKey)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Feature key is required.");
        var entitlement = await _entitlements.GetAsync(tenantId, featureKey, ct);
        if (entitlement is null)
        {
            entitlement = new FeatureEntitlement { TenantId = tenantId, FeatureKey = featureKey, IsEnabled = isEnabled, LimitValue = limit, Source = source ?? "Plan", ExpiresAtUtc = expiresAtUtc };
            await _entitlements.AddAsync(entitlement, ct);
        }
        else
        {
            entitlement.IsEnabled = isEnabled; entitlement.LimitValue = limit; entitlement.Source = source ?? entitlement.Source; entitlement.ExpiresAtUtc = expiresAtUtc;
            await _entitlements.UpdateAsync(entitlement, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Entitlements", ct);
        await _audit.AppendAsync(tenantId, "entitlement.set", "FeatureEntitlement", entitlement.Id.ToString(), actorUserId: actorUserId, details: new { featureKey, isEnabled, limit }, ct: ct);
        return entitlement;
    }

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(Guid tenantId, string query, int limit, IEnumerable<string> allowedTypes, CancellationToken ct = default)
    {
        var hits = await _search.SearchAsync(tenantId, query, Math.Clamp(limit, 1, 100), ct);
        return hits.Where(h => allowedTypes.Contains(h.Type, StringComparer.OrdinalIgnoreCase)).Take(Math.Clamp(limit, 1, 100)).ToList();
    }

    public async Task<NotificationMessage> CreateNotificationAsync(Guid tenantId, Guid recipientUserId, string templateKey, string title, string body, string locale, string? linkUrl, CancellationToken ct = default)
    {
        var normalized = new LocaleFormatter().ResolveLocale(locale, null, DomainConstants.DefaultLanguage);
        var message = new NotificationMessage { TenantId = tenantId, RecipientUserId = recipientUserId, TemplateKey = templateKey, Locale = normalized, TemplateVersion = 1, Title = title, Body = body, LinkUrl = linkUrl, Status = "Unread", CreatedAtUtc = _clock.UtcNow };
        await _notifications.AddAsync(message, ct);
        await _uow.SaveChangesAsync(ct);
        return message;
    }

    public async Task<IReadOnlyList<NotificationMessage>> ListNotificationsAsync(Guid tenantId, Guid recipientUserId, CancellationToken ct = default)
        => await _notifications.ListByRecipientAsync(tenantId, recipientUserId, ct);

    public async Task<NotificationMessage> UpdateNotificationStatusAsync(Guid tenantId, Guid recipientUserId, Guid notificationId, string action, CancellationToken ct = default)
    {
        var message = await _notifications.GetByIdAsync(notificationId, ct);
        if (message is null || message.TenantId != tenantId || message.RecipientUserId != recipientUserId) throw new ErpException(404, ErrorCodes.NotFound, "Notification not found.");
        if (action == "read")
        {
            message.Status = "Read"; message.ReadAtUtc = _clock.UtcNow;
        }
        else if (action == "archive")
        {
            message.Status = "Archived"; message.ArchivedAtUtc = _clock.UtcNow;
        }
        else throw new ErpException(422, ErrorCodes.ValidationFailed, "Invalid notification action.");
        await _notifications.UpdateAsync(message, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "notification." + action, "NotificationMessage", message.Id.ToString(), actorUserId: recipientUserId, ct: ct);
        return message;
    }
}
