using System.Text.Json;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed record TenantDataExportResult(ExportRequest Export, string RawDownloadToken);
public sealed record TenantExportDownload(byte[] Content, string Format, string FileName);

public sealed class DataGovernanceService
{
    private readonly IRetentionPolicyRepository _retention;
    private readonly IExportRepository _exports;
    private readonly IDocumentRepository _documents;
    private readonly IDocumentStorage _storage;
    private readonly ITokenService _tokens;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ITenantRepository _tenants;
    private readonly IUserRepository _users;
    private readonly IOrganizationUnitRepository _orgUnits;
    private readonly IEmailQueueRepository _emailQueue;
    private readonly ITenantLegalDocumentRequirementRepository _legalRequirements;
    private readonly IImportExportCodec _codec;
    public DataGovernanceService(IRetentionPolicyRepository retention, IExportRepository exports, IDocumentRepository documents,
        IDocumentStorage storage, ITokenService tokens, IAuditService audit, IUnitOfWork uow, IClock clock,
        ITenantRepository tenants, IUserRepository users, IOrganizationUnitRepository orgUnits, IEmailQueueRepository emailQueue,
        ITenantLegalDocumentRequirementRepository legalRequirements, IImportExportCodec codec)
    {
        _retention = retention; _exports = exports; _documents = documents; _storage = storage; _tokens = tokens;
        _audit = audit; _uow = uow; _clock = clock; _tenants = tenants; _users = users; _orgUnits = orgUnits;
        _emailQueue = emailQueue; _legalRequirements = legalRequirements; _codec = codec;
    }

    public async Task<IReadOnlyList<RetentionPolicy>> ListRetentionAsync(Guid? tenantId, CancellationToken ct = default) => await _retention.ListAsync(tenantId, ct);

    public async Task<RetentionPolicy> SetRetentionAsync(Guid? tenantId, string dataCategory, int retentionDays, Guid? actorUserId, CancellationToken ct = default)
    {
        if (retentionDays < 1) throw new ErpException(422, ErrorCodes.ValidationFailed, "Retention days must be positive.");
        var policy = await _retention.GetAsync(tenantId, dataCategory, ct);
        if (policy is null || policy.TenantId != tenantId)
        {
            policy = new RetentionPolicy { TenantId = tenantId, DataCategory = dataCategory, RetentionDays = retentionDays, UpdatedByUserId = actorUserId, UpdatedAtUtc = _clock.UtcNow };
            await _retention.AddAsync(policy, ct);
        }
        else
        {
            policy.RetentionDays = retentionDays; policy.UpdatedByUserId = actorUserId; policy.UpdatedAtUtc = _clock.UtcNow;
            await _retention.UpdateAsync(policy, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "retention.set", "RetentionPolicy", policy.Id.ToString(), actorUserId: actorUserId, details: new { dataCategory, retentionDays }, ct: ct);
        return policy;
    }

    public async Task<TenantDataExportResult> RequestTenantExportAsync(Guid tenantId, Guid? actorUserId, string format = "json", CancellationToken ct = default)
    {
        var normalizedFormat = string.IsNullOrWhiteSpace(format) ? "json" : format.Trim().ToLowerInvariant();
        if (normalizedFormat is not ("json" or "csv")) throw new ErpException(422, ErrorCodes.ValidationFailed, "Unsupported export format. Use json or csv.");
        var bytes = await BuildTenantExportAsync(tenantId, normalizedFormat, ct);
        var exportId = Guid.NewGuid();
        var fileName = $"tenant-{tenantId:D}-export-{exportId:N}.{normalizedFormat}";
        var storageKey = await _storage.SaveAsync(tenantId, "exports", fileName, bytes, ct);
        var token = _tokens.GenerateOpaqueToken(32);
        var export = new ExportRequest
        {
            Id = exportId,
            TenantId = tenantId,
            ExportType = "TenantData",
            Format = normalizedFormat,
            Status = "Completed",
            FileName = fileName,
            StorageKey = storageKey,
            DownloadTokenHash = _tokens.Sha256(token),
            ExpiresAtUtc = _clock.UtcNow.AddMinutes(15),
            CreatedByUserId = actorUserId,
            CreatedAtUtc = _clock.UtcNow,
            CompletedAtUtc = _clock.UtcNow
        };
        await _exports.AddAsync(export, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "data-export.request", "ExportRequest", export.Id.ToString(), actorUserId: actorUserId, details: new { export.ExportType, export.Format, expiry = export.ExpiresAtUtc }, ct: ct);
        return new TenantDataExportResult(export, token);
    }

    private async Task<byte[]> BuildTenantExportAsync(Guid tenantId, string format, CancellationToken ct)
    {
        var tenant = await _tenants.GetByIdAsync(tenantId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Tenant not found.");
        var users = await _users.ListByTenantAsync(tenantId, ct);
        var orgUnits = await _orgUnits.ListByTenantAsync(tenantId, ct);
        var requirements = await _legalRequirements.ListByTenantAsync(tenantId, ct);
        var queueRows = await _emailQueue.ListAsync(tenantId, null, 1, 200, ct);
        var userRows = users.Select(u => new { u.Id, u.Email, u.DisplayName, u.EmployeeId, u.Status, u.PreferredLanguage }).ToList();
        var unitRows = orgUnits.Select(o => new { o.Id, o.Code, o.Name, o.Type, o.ParentId, o.IsActive }).ToList();
        var requirementRows = requirements.Select(r => new { r.Id, r.Category, r.DocumentName, r.IsRequired }).ToList();
        var queueSummary = queueRows.Select(m => new { m.Id, m.ToAddress, m.Subject, m.Status, m.Priority, m.Locale, m.CreatedAtUtc, m.SentAtUtc }).ToList();
        if (format == "csv")
        {
            var rows = new List<IReadOnlyList<string>>
            {
                new[] { "section", "id", "code_or_email", "name", "status_or_type", "extra" },
                new[] { "tenant", tenant.Id.ToString(), tenant.Code, tenant.Name, tenant.Status, $"{tenant.Country};{tenant.Currency};{tenant.TimeZone};{tenant.DefaultLanguage}" }
            };
            rows.AddRange(userRows.Select(u => (IReadOnlyList<string>)new[] { "user", u.Id.ToString(), u.Email, u.DisplayName, u.Status, u.EmployeeId ?? string.Empty }));
            rows.AddRange(unitRows.Select(o => (IReadOnlyList<string>)new[] { "organizationUnit", o.Id.ToString(), o.Code, o.Name, o.Type, o.ParentId?.ToString() ?? string.Empty }));
            rows.AddRange(requirementRows.Select(r => (IReadOnlyList<string>)new[] { "legalDocumentRequirement", r.Id.ToString(), r.Category, r.DocumentName, r.IsRequired ? "Required" : "Optional", string.Empty }));
            rows.AddRange(queueSummary.Select(m => (IReadOnlyList<string>)new[] { "emailQueue", m.Id.ToString(), m.ToAddress, m.Subject, m.Status, m.Locale }));
            return _codec.WriteCsv(rows);
        }
        var payload = new
        {
            tenantId,
            exportType = "TenantData",
            generatedAtUtc = _clock.UtcNow,
            note = "Tenant-scoped non-secret metadata export. Passwords, secrets, tokens, credentials and email bodies are excluded.",
            tenant = new { tenant.Id, tenant.Code, tenant.Name, tenant.LegalName, tenant.Status, tenant.Country, tenant.Currency, tenant.TimeZone, tenant.DefaultLanguage, tenant.SupportedLanguages, tenant.PlanCode, tenant.MaxUsers },
            users = userRows,
            organizationUnits = unitRows,
            legalDocumentRequirements = requirementRows,
            emailQueue = queueSummary
        };
        return JsonSerializer.SerializeToUtf8Bytes(payload, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = true });
    }

    public async Task<TenantExportDownload> DownloadExportAsync(Guid tenantId, Guid exportId, string token, Guid? actorUserId, CancellationToken ct = default)
    {
        var export = await _exports.GetByIdAsync(exportId, ct);
        if (export is not null && export.TenantId != tenantId)
        {
            await _audit.AppendAsync(tenantId, "data-export.download.denied", "ExportRequest", exportId.ToString(), outcome: "Denied", actorUserId: actorUserId, details: new { requestedExportId = exportId, reason = "tenant_mismatch" }, ct: ct);
            throw new ErpException(404, ErrorCodes.NotFound, "Export not found.");
        }
        if (export is null || export.Status != "Completed") throw new ErpException(404, ErrorCodes.NotFound, "Export not found.");
        if (export.ConsumedAtUtc.HasValue || !export.ExpiresAtUtc.HasValue || export.ExpiresAtUtc <= _clock.UtcNow)
        {
            await _audit.AppendAsync(tenantId, "data-export.download.denied", "ExportRequest", export.Id.ToString(), outcome: "Denied", actorUserId: actorUserId, ct: ct);
            throw new ErpException(404, ErrorCodes.NotFound, "Export download expired or already consumed.");
        }
        if (!string.Equals(export.DownloadTokenHash, _tokens.Sha256(token), StringComparison.Ordinal))
        {
            await _audit.AppendAsync(tenantId, "data-export.download.denied", "ExportRequest", export.Id.ToString(), outcome: "Denied", actorUserId: actorUserId, ct: ct);
            throw new ErpException(404, ErrorCodes.NotFound, "Export not found.");
        }
        var storageKey = export.StorageKey ?? throw new ErpException(404, ErrorCodes.NotFound, "Export content is not available.");
        var payload = await _storage.ReadAsync(storageKey, ct);
        export.ConsumedAtUtc = _clock.UtcNow;
        await _exports.UpdateAsync(export, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "data-export.download", "ExportRequest", export.Id.ToString(), actorUserId: actorUserId, ct: ct);
        return new TenantExportDownload(payload, export.Format, export.FileName ?? $"export-{export.Id}.{export.Format}");
    }

    public Task<object> DeleteExpiredDocumentsAsync(Guid tenantId, Guid? actorUserId, CancellationToken ct = default)
        => DeleteExpiredDocumentsAsync(tenantId, actorUserId, null, ct);

    public async Task<object> DeleteExpiredDocumentsAsync(Guid tenantId, Guid? actorUserId, DateTime? asOfUtc, CancellationToken ct = default)
    {
        var docs = await _documents.ListByTenantAsync(tenantId, ct);
        var policy = await _retention.GetAsync(tenantId, "Documents", ct) ?? new RetentionPolicy { RetentionDays = 365 };
        var effectiveNow = (asOfUtc ?? _clock.UtcNow).ToUniversalTime();
        var cutoff = effectiveNow.AddDays(-policy.RetentionDays);
        var held = 0; var deleted = 0; var deletedIds = new List<Guid>();
        foreach (var doc in docs.Where(d => !d.IsDeleted && !d.LegalHold && d.CreatedAtUtc < cutoff))
        {
            doc.IsDeleted = true; deleted++; deletedIds.Add(doc.Id);
            await _documents.UpdateAsync(doc, ct);
        }
        foreach (var doc in docs.Where(d => d.LegalHold)) held++;
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "retention.cleanup", "DocumentMetadata", null, actorUserId: actorUserId, details: new { deleted, held, asOfUtc = effectiveNow }, ct: ct);
        return new { candidateDeleted = deleted, legalHoldSkipped = held, deletedDocumentIds = deletedIds, asOfUtc = effectiveNow };
    }
}
