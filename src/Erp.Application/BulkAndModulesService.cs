using System.Text.Json;
using System.Text.RegularExpressions;
using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class BulkImportService : IBulkImportFramework
{
    private readonly IImportRepository _imports;
    private readonly IExportRepository _exports;
    private readonly IImportExportCodec _codec;
    private readonly IUserRepository _users;
    private readonly ITenantMembershipRepository _memberships;
    private readonly ITenantRepository _tenants;
    private readonly IRoleRepository _roles;
    private readonly IRoleAssignmentRepository _assignments;
    private readonly IOrganizationUnitRepository _orgUnits;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly IBackgroundTaskQueue _backgroundQueue;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ILocalizationService _localization;
    private const long MaxBytes = 10 * 1024 * 1024;
    private const int MaxRows = 10000;
    private const int BackgroundThreshold = 500;

    public BulkImportService(IImportRepository imports, IExportRepository exports, IImportExportCodec codec,
        IUserRepository users, ITenantMembershipRepository memberships, ITenantRepository tenants, IRoleRepository roles, IRoleAssignmentRepository assignments,
        IOrganizationUnitRepository orgUnits, IPasswordHasher hasher, ITokenService tokens, IBackgroundTaskQueue backgroundQueue,
        IAuditService audit, IUnitOfWork uow, IClock clock, ILocalizationService localization)
    {
        _imports = imports; _exports = exports; _codec = codec; _users = users; _memberships = memberships; _tenants = tenants; _roles = roles;
        _assignments = assignments; _orgUnits = orgUnits; _hasher = hasher; _tokens = tokens; _backgroundQueue = backgroundQueue;
        _audit = audit; _uow = uow; _clock = clock; _localization = localization;
    }

    public async Task<BulkImportResult> SubmitAsync(BulkImportRequest request, CancellationToken ct = default)
    {
        if (request.ImportType is not ("users" or "organization-units")) throw new ErpException(422, ErrorCodes.ValidationFailed, "Unsupported import type.");
        if (request.Content.Length == 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Import file is empty.");
        if (request.Content.Length > MaxBytes) throw new ErpException(413, ErrorCodes.ValidationFailed, "Import file exceeds 10 MB limit.");
        if (request.Mode is not ("AllOrNothing" or "PartialSuccess")) throw new ErpException(422, ErrorCodes.ValidationFailed, "Mode must be AllOrNothing or PartialSuccess.");
        var ext = Path.GetExtension(request.FileName ?? "").ToLowerInvariant();
        if (ext is not (".csv" or ".xlsx")) throw new ErpException(415, ErrorCodes.FileTypeNotAllowed, "Only CSV and XLSX files are supported.");
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Idempotency-Key is required for import.");
        var reqHash = _tokens.Sha256(request.ImportType + ":" + request.Mode + ":" + request.DryRun + ":" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(request.Content)));
        var existing = await _imports.GetBatchByIdempotencyAsync(request.TenantId, request.IdempotencyKey, ct);
        if (existing is not null)
        {
            if (!string.Equals(existing.RequestHash, reqHash, StringComparison.Ordinal)) throw new ErpException(409, ErrorCodes.IdempotencyConflict, "Idempotency key reused with different import payload.");
            return new BulkImportResult(existing.Id, existing.Status, existing.TotalRows, existing.ValidRows, existing.ErrorRows, existing.CommittedRows, existing.IsDryRun, false);
        }
        var rows = await _codec.ReadAsync(request.FileName ?? string.Empty, request.Content, ct);
        if (rows.Count > MaxRows) throw new ErpException(413, ErrorCodes.ValidationFailed, "Import exceeds 10,000 row limit.");
        if (!request.DryRun && request.ImportType == "users")
        {
            var tenant = await _tenants.GetByIdAsync(request.TenantId, ct);
            if (tenant is not null && tenant.MaxUsers > 0)
            {
                var currentMemberships = await _memberships.ListByTenantAsync(request.TenantId, ct);
                var validUserRows = rows.Count(r => ValidateRow("users", r, 2).Count == 0);
                if (currentMemberships.Count + validUserRows > tenant.MaxUsers)
                    throw new ErpException(409, ErrorCodes.PlanUserLimitExceeded, $"Import would exceed tenant user limit of {tenant.MaxUsers}.");
            }
        }
        var batch = new ImportBatch
        {
            TenantId = request.TenantId,
            ImportType = request.ImportType,
            FileName = Path.GetFileName(request.FileName) ?? string.Empty,
            Mode = request.Mode,
            IsDryRun = request.DryRun,
            Status = rows.Count > BackgroundThreshold ? "Queued" : "Validating",
            TotalRows = rows.Count,
            IdempotencyKey = request.IdempotencyKey,
            RequestHash = reqHash,
            CreatedByUserId = request.UserId,
            CreatedAtUtc = _clock.UtcNow
        };
        await _imports.AddBatchAsync(batch, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(request.TenantId, "import.submit", "ImportBatch", batch.Id.ToString(), actorUserId: request.UserId, details: new { request.ImportType, request.Mode, request.DryRun, rows = rows.Count }, ct: ct);
        if (rows.Count > BackgroundThreshold)
        {
            _pendingContents[batch.Id] = request.Content;
            await _backgroundQueue.EnqueueImportAsync(batch.Id);
            return new BulkImportResult(batch.Id, batch.Status, batch.TotalRows, 0, 0, 0, batch.IsDryRun, true);
        }
        await ProcessBatchCoreAsync(batch, rows, ct);
        return new BulkImportResult(batch.Id, batch.Status, batch.TotalRows, batch.ValidRows, batch.ErrorRows, batch.CommittedRows, batch.IsDryRun, false);
    }

    public async Task ProcessBatchAsync(Guid batchId, CancellationToken ct = default)
    {
        var batch = await _imports.GetBatchAsync(batchId, ct);
        if (batch is null || batch.Status != "Queued") return;
        // For background, content isn't stored; regenerate rows marker? Store original content in memory not possible.
        // In-memory background queue is accompanied by file content cache supplied through a transient store.
        if (!_pendingContents.TryRemove(batchId, out var content)) { batch.Status = "Failed"; batch.CompletedAtUtc = _clock.UtcNow; await _imports.UpdateBatchAsync(batch, ct); await _uow.SaveChangesAsync(ct); return; }
        var rows = await _codec.ReadAsync(batch.FileName, content, ct);
        await ProcessBatchCoreAsync(batch, rows, ct);
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, byte[]> _pendingContents = new();

    private async Task ProcessBatchCoreAsync(ImportBatch batch, List<Dictionary<string, string>> rows, CancellationToken ct)
    {
        if (batch.Status == "Cancelled") return;
        batch.Status = "Processing";
        await _imports.UpdateBatchAsync(batch, ct);
        var validRows = new List<Dictionary<string, string>>();
        var rowModels = new List<ImportRow>();
        var errors = new List<ImportRowError>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowErrors = ValidateRow(batch.ImportType, row, i + 2);
            if (rowErrors.Count > 0)
            {
                errors.AddRange(rowErrors);
                rowModels.Add(new ImportRow { TenantId = batch.TenantId, ImportBatchId = batch.Id, RowNumber = i + 2, Status = "Error", RawDataJson = JsonSerializer.Serialize(row), ErrorsJson = JsonSerializer.Serialize(rowErrors) });
            }
            else
            {
                validRows.Add(row);
                rowModels.Add(new ImportRow { TenantId = batch.TenantId, ImportBatchId = batch.Id, RowNumber = i + 2, Status = "Valid", RawDataJson = JsonSerializer.Serialize(row), ErrorsJson = "[]" });
            }
        }
        // persist rows
        foreach (var rm in rowModels) await _imports.AddRowAsync(rm, ct);
        batch.ValidRows = validRows.Count; batch.ErrorRows = rowModels.Count(r => r.Status == "Error");
        if (batch.IsDryRun)
        {
            batch.Status = "Completed"; batch.CommittedRows = 0; batch.CompletedAtUtc = _clock.UtcNow;
        }
        else if (batch.Mode == "AllOrNothing" && errors.Count > 0)
        {
            batch.Status = "Failed"; batch.CommittedRows = 0; batch.CompletedAtUtc = _clock.UtcNow;
        }
        else
        {
            Dictionary<string, Guid>? orgUnitMap = null;
            if (batch.ImportType == "organization-units")
            {
                orgUnitMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
                foreach (var existingUnit in await _orgUnits.ListByTenantAsync(batch.TenantId, ct))
                    orgUnitMap[existingUnit.Code] = existingUnit.Id;
            }
            var committed = 0;
            foreach (var row in validRows)
            {
                if (batch.ImportType == "users") await CommitUserRowAsync(batch, row, ct);
                else await CommitOrgRowAsync(batch, row, orgUnitMap!, ct);
                committed++;
            }
            batch.CommittedRows = committed;
            batch.Status = errors.Count > 0 ? "PartiallyCompleted" : "Completed";
            batch.CompletedAtUtc = _clock.UtcNow;
        }
        await _imports.UpdateBatchAsync(batch, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(batch.TenantId, "import.process", "ImportBatch", batch.Id.ToString(), actorUserId: batch.CreatedByUserId, details: new { batch.Status, batch.TotalRows, batch.ValidRows, batch.ErrorRows, batch.CommittedRows }, ct: ct);
    }

    private List<ImportRowError> ValidateRow(string importType, Dictionary<string, string> row, int rowNumber)
    {
        var errors = new List<ImportRowError>();
        string Get(string name) => row.TryGetValue(name, out var v) ? v.Trim() : string.Empty;
        if (importType == "users")
        {
            var email = Get("email"); var employeeId = Get("employeeId"); var displayName = Get("displayName");
            if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(employeeId)) errors.Add(new ImportRowError(rowNumber, "email", "email", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
            if (!string.IsNullOrWhiteSpace(email) && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) errors.Add(new ImportRowError(rowNumber, "email", "email", "INVALID_EMAIL", "INVALID_EMAIL"));
            if (string.IsNullOrWhiteSpace(displayName)) errors.Add(new ImportRowError(rowNumber, "displayName", "displayName", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        }
        else
        {
            var type = Get("type"); var code = Get("code"); var name = Get("name");
            if (!new[] { "BusinessUnit", "Branch", "Department", "Team" }.Contains(type, StringComparer.OrdinalIgnoreCase)) errors.Add(new ImportRowError(rowNumber, "type", "type", "INVALID_ORG_TYPE", "INVALID_ORG_TYPE"));
            if (string.IsNullOrWhiteSpace(code)) errors.Add(new ImportRowError(rowNumber, "code", "code", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
            if (string.IsNullOrWhiteSpace(name)) errors.Add(new ImportRowError(rowNumber, "name", "name", "VALIDATION_REQUIRED", "VALIDATION_REQUIRED"));
        }
        return errors;
    }

    private async Task CommitUserRowAsync(ImportBatch batch, Dictionary<string, string> row, CancellationToken ct)
    {
        string Get(string n) => row.TryGetValue(n, out var v) ? v.Trim() : "";
        var email = Get("email"); var employeeId = Get("employeeId"); var displayName = Get("displayName");
        var recipient = string.IsNullOrWhiteSpace(email) ? $"{employeeId}@employees.local" : email;
        var normalized = _tokens.NormalizeEmail(recipient);
        if (await _users.GetByNormalizedEmailAsync(normalized, ct) is not null) return;
        var user = new User { Email = recipient, NormalizedEmail = normalized, EmployeeId = string.IsNullOrWhiteSpace(employeeId) ? null : employeeId, DisplayName = displayName, Status = Statuses.UserInvited, PreferredLanguage = DomainConstants.DefaultLanguage, PasswordHash = _hasher.Hash(_tokens.GenerateOpaqueToken(24)), CreatedAtUtc = _clock.UtcNow, UpdatedAtUtc = _clock.UtcNow };
        await _users.AddAsync(user, ct);
        var membership = new TenantMembership { TenantId = batch.TenantId, UserId = user.Id, Status = Statuses.MembershipInvited, EmployeeReference = user.EmployeeId, InvitedAtUtc = _clock.UtcNow, UpdatedAtUtc = _clock.UtcNow };
        await _memberships.AddAsync(membership, ct);
        var role = await _roles.GetByCodeAsync(null, "Employee", ct);
        if (role is not null) await _assignments.AddAsync(new RoleAssignment { TenantId = batch.TenantId, MembershipId = membership.Id, RoleId = role.Id, DataScope = "Own", CreatedAtUtc = _clock.UtcNow }, ct);
    }

    private async Task CommitOrgRowAsync(ImportBatch batch, Dictionary<string, string> row, Dictionary<string, Guid> unitMap, CancellationToken ct)
    {
        string Get(string n) => row.TryGetValue(n, out var v) ? v.Trim() : "";
        var type = Get("type"); var code = Get("code");
        if (unitMap.ContainsKey(code) || await _orgUnits.GetByCodeAsync(batch.TenantId, code, ct) is not null) return;
        var parentCode = Get("parentCode");
        Guid? parentId = null;
        if (!string.IsNullOrWhiteSpace(parentCode))
        {
            if (unitMap.TryGetValue(parentCode, out var mappedParentId))
                parentId = mappedParentId;
            else
            {
                var parent = await _orgUnits.GetByCodeAsync(batch.TenantId, parentCode, ct);
                parentId = parent?.Id;
            }
        }
        var unit = new OrganizationUnit
        {
            TenantId = batch.TenantId,
            Type = new[] { "BusinessUnit", "Branch", "Department", "Team" }.First(t => t.Equals(type, StringComparison.OrdinalIgnoreCase)),
            Code = code,
            Name = Get("name"),
            ParentId = parentId,
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow
        };
        await _orgUnits.AddAsync(unit, ct);
        unitMap[unit.Code] = unit.Id;
    }

    public async Task<ImportBatch?> GetStatusAsync(Guid tenantId, Guid batchId, CancellationToken ct = default)
    {
        var batch = await _imports.GetBatchAsync(batchId, ct);
        if (batch is null || batch.TenantId != tenantId) throw new ErpException(404, ErrorCodes.NotFound, "Import batch not found.");
        return batch;
    }

    public async Task<byte[]> GetErrorReportAsync(Guid tenantId, Guid batchId, string locale, CancellationToken ct = default)
    {
        var batch = await GetStatusAsync(tenantId, batchId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Import batch not found.");
        var rows = await _imports.ListRowsAsync(batchId, ct);
        var isBn = new LocaleFormatter().ResolveLocale(locale, null, null) == "bn-BD";
        var output = new List<IReadOnlyList<string>> { new[] { isBn ? "সারি" : "row", isBn ? "কলাম" : "column", isBn ? "ফিল্ড" : "field", isBn ? "কোড" : "code", isBn ? "বার্তা" : "message" } };
        foreach (var row in rows.Where(r => r.Status == "Error"))
        {
            List<ImportRowError> errs;
            try { errs = JsonSerializer.Deserialize<List<ImportRowError>>(row.ErrorsJson) ?? []; } catch { errs = []; }
            foreach (var e in errs)
            {
                var localizedMessage = await _localization.GetMessageAsync(tenantId, e.Code, locale, null, null, ct);
                output.Add(new[] { e.RowNumber.ToString(), e.Column, e.Field, e.Code, localizedMessage });
            }
        }
        return _codec.WriteCsv(output);
    }

    public Task<byte[]> GetTemplateAsync(string importType, string format, string locale, CancellationToken ct = default)
    {
        var isBn = new LocaleFormatter().ResolveLocale(locale, null, null) == "bn-BD";
        var rows = new List<IReadOnlyList<string>>();
        if (importType == "users")
        {
            rows.Add(new[] { isBn ? "ইমেইল" : "email", isBn ? "কর্মচারী আইডি" : "employeeId", isBn ? "প্রদর্শিত নাম" : "displayName" });
            rows.Add(new[] { "user@example.test", "EMP-100", isBn ? "নমুনা ব্যবহারকারী" : "Sample User" });
        }
        else if (importType == "organization-units")
        {
            rows.Add(new[] { isBn ? "ধরন" : "type", isBn ? "কোড" : "code", isBn ? "নাম" : "name", isBn ? "পিতামাতার কোড" : "parentCode" });
            rows.Add(new[] { "Department", "FIN", isBn ? "অর্থ" : "Finance", "" });
        }
        else throw new ErpException(422, ErrorCodes.ValidationFailed, "Unsupported import type.");
        return Task.FromResult(format.Equals("xlsx", StringComparison.OrdinalIgnoreCase) ? _codec.WriteXlsx(rows, "Template") : _codec.WriteCsv(rows));
    }

    public async Task CancelAsync(Guid tenantId, Guid batchId, CancellationToken ct = default)
    {
        var batch = await GetStatusAsync(tenantId, batchId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Import batch not found.");
        if (batch.Status is "Completed" or "PartiallyCompleted" or "Failed" or "Cancelled") throw new ErpException(409, ErrorCodes.Conflict, "Import batch is already terminal.");
        batch.Status = "Cancelled"; batch.CompletedAtUtc = _clock.UtcNow;
        await _imports.UpdateBatchAsync(batch, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "import.cancel", "ImportBatch", batch.Id.ToString(), actorUserId: batch.CreatedByUserId, ct: ct);
    }

}

public sealed class ModuleRegistry : IModuleRegistry
{
    private readonly IModuleRepository _modules;
    private readonly IEntitlementRepository _entitlements;
    private readonly ICacheInvalidationService _invalidation;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ICacheService _cache;

    public ModuleRegistry(IModuleRepository modules, IEntitlementRepository entitlements, ICacheInvalidationService invalidation, IAuditService audit, IUnitOfWork uow, IClock clock, ICacheService cache)
    { _modules = modules; _entitlements = entitlements; _invalidation = invalidation; _audit = audit; _uow = uow; _clock = clock; _cache = cache; }

    public async Task<IReadOnlyList<ModuleRegistration>> ListAsync(CancellationToken ct = default) => await _cache.GetOrCreateAsync("platform", "Modules", "all", token => _modules.ListAsync(token), new CachePolicy(600), ct);

    public async Task<ModuleRegistration> RegisterAsync(ModuleManifest manifest, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(manifest.ModuleId) || string.IsNullOrWhiteSpace(manifest.DisplayName)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Module ID and display name are required.");
        if (!manifest.LocalizationLocales.Contains("bn-BD") || !manifest.LocalizationLocales.Contains("en"))
            throw new ErpException(422, ErrorCodes.ValidationFailed, "Module manifest must declare bn-BD and en localization metadata.");
        if (string.IsNullOrWhiteSpace(manifest.CoreCompatibilityRange)) throw new ErpException(422, ErrorCodes.ValidationFailed, "Core compatibility range is required.");
        if (await _modules.GetByModuleIdAsync(manifest.ModuleId, ct) is not null) throw new ErpException(409, ErrorCodes.Conflict, "Module ID already registered.");
        var registration = new ModuleRegistration
        {
            ModuleId = manifest.ModuleId.Trim(),
            DisplayName = manifest.DisplayName.Trim(),
            Version = string.IsNullOrWhiteSpace(manifest.Version) ? "1.0.0" : manifest.Version,
            CoreCompatibilityRange = manifest.CoreCompatibilityRange,
            ManifestJson = JsonSerializer.Serialize(manifest),
            IsEnabledByDefault = true,
            RegisteredAtUtc = _clock.UtcNow
        };
        await _modules.AddAsync(registration, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(null, "module.register", "ModuleRegistration", registration.Id.ToString(), details: new { registration.ModuleId, registration.Version }, ct: ct);
        await _invalidation.InvalidatePlatformAsync("Modules", ct);
        return registration;
    }

    public async Task<bool> IsModuleEnabledAsync(Guid tenantId, string moduleId, CancellationToken ct = default)
    {
        var enabled = await _cache.GetOrCreateAsync(tenantId.ToString("D"), "Modules", $"enabled:{moduleId}", async token =>
        {
            var reg = await _modules.GetByModuleIdAsync(moduleId, token) ?? throw new ErpException(404, ErrorCodes.NotFound, "Module not found.");
            var entitlement = await _entitlements.GetAsync(tenantId, "module:" + moduleId, token);
            if (entitlement is not null && (!entitlement.IsEnabled || (entitlement.ExpiresAtUtc.HasValue && entitlement.ExpiresAtUtc <= _clock.UtcNow))) return false;
            var tenantModule = await _modules.GetTenantModuleAsync(tenantId, moduleId, token);
            return tenantModule?.IsEnabled ?? reg.IsEnabledByDefault;
        }, new CachePolicy(600), ct);
        return enabled;
    }

    public async Task SetTenantModuleAsync(Guid tenantId, string moduleId, bool enabled, CancellationToken ct = default)
    {
        var reg = await _modules.GetByModuleIdAsync(moduleId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Module not found.");
        var tenantModule = await _modules.GetTenantModuleAsync(tenantId, moduleId, ct);
        if (tenantModule is null)
        {
            await _modules.AddTenantModuleAsync(new TenantModuleEnablement { TenantId = tenantId, ModuleId = reg.ModuleId, IsEnabled = enabled, EnabledAtUtc = _clock.UtcNow }, ct);
        }
        else
        {
            tenantModule.IsEnabled = enabled; tenantModule.EnabledAtUtc = _clock.UtcNow;
            await _modules.UpdateTenantModuleAsync(tenantModule, ct);
        }
        await _uow.SaveChangesAsync(ct);
        await _invalidation.InvalidateTenantAsync(tenantId, "Modules", ct);
        await _audit.AppendAsync(tenantId, "module.set", "TenantModuleEnablement", moduleId, details: new { moduleId, enabled }, ct: ct);
    }
}
