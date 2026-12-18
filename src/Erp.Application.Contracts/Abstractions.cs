using Erp.Domain.Entities;

namespace Erp.Application;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public interface ITenantContext
{
    Guid? TenantId { get; set; }
    Guid? UserId { get; set; }
    Guid? MembershipId { get; set; }
    Guid? SessionId { get; set; }
    Guid? SupportGrantId { get; set; }
    bool IsPlatformAdmin { get; set; }
    bool IsGlobalAccess { get; set; }
    string CorrelationId { get; set; }
    string? IpAddress { get; set; }
    void ClearTenant();
}

public interface IClock
{
    DateTime UtcNow { get; }
    DateOnly TodayBd { get; }
}

public interface IDatabaseHealthService
{
    Task<bool> CanConnectAsync(CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string hashed, string password);
}

/// <summary>
/// Credential verification boundary implemented by the ABP Identity store
/// bridge over the existing ERP Users table. AuthService keeps ownership of
/// MFA, sessions, lockout and recovery while password verification flows
/// through the ABP Identity store contract.
/// </summary>
public interface IIdentityCredentialVerifier
{
    Task<bool> VerifyPasswordAsync(User user, string password, CancellationToken ct = default);
}

public interface ISecretProtector
{
    string Protect(string plainText);
    string Unprotect(string protectedText);
}

public interface ITokenService
{
    string GenerateAccessToken(User user, Guid? tenantId, Guid? membershipId, Guid? sessionId, bool isPlatformAdmin, Guid? supportGrantId, DateTime expiresAtUtc);
    string GenerateOpaqueToken(int bytes = 32);
    string Sha256(string value);
    string NormalizeEmail(string email);
}

public sealed record CachePolicy(int TtlSeconds, bool CacheFailure = false);

public interface ICacheService
{
    Task<T> GetOrCreateAsync<T>(string tenantOrPlatformKey, string feature, string key, Func<CancellationToken, Task<T>> loader, CachePolicy? policy = null, CancellationToken ct = default);
    Task RemoveAsync(string fullKey);
    Task CacheMetricsAsync(string outcome, string feature);
    IDictionary<string, long> GetMetrics();
}

public interface ICacheInvalidationService
{
    Task<long> InvalidateTenantAsync(Guid tenantId, string ns, CancellationToken ct = default);
    Task InvalidatePlatformAsync(string ns, CancellationToken ct = default);
}

public interface ISecretStore
{
    Task<string> SetAsync(Guid tenantId, string name, string secretValue, CancellationToken ct = default);
    Task<string> ResolveAsync(Guid tenantId, string providerKey, string secretName, CancellationToken ct = default);
    Task RotateAsync(Guid tenantId, string providerKey, string secretName, string newValue, CancellationToken ct = default);
}

public interface IEmailProviderAdapter
{
    Task<ProviderSendResult> SendAsync(EmailSendEnvelope envelope, CancellationToken ct = default);
}

public sealed record EmailSendEnvelope(Guid TenantId, string FromAddress, string? FromName, string ToAddress, string Subject, string HtmlBody, string TextBody, EmailProviderConfiguration Provider, string? ProviderSecret, string IdempotencyKey, string CorrelationId);
public sealed record ProviderSendResult(bool Success, bool Transient, string? ProviderMessageId, string? ResponseCode, string? ResponseMessageMasked, long DurationMs);

public interface IEmailDispatcher
{
    Task<DispatchResult> DispatchDueAsync(CancellationToken ct = default);
    DispatcherState GetState();
}

public sealed record DispatchResult(int Claimed, int Sent, int Retried, int DeadLettered, int Suppressed);
public sealed record DispatcherState(bool IsRunning, DateTime? LastRunAtUtc, int IntervalSeconds, string? LastError, long TotalSent, long TotalFailed, long TotalDeadLettered, DateTime? LastHeartbeatUtc, long QueueDepth = 0, double OldestPendingAgeSeconds = 0, long DeadLetterCount = 0);

public interface IEmailQueueMetrics
{
    void RecordDispatch(int claimed, int sent, int retried, int deadLettered, int suppressed, long durationMs);
    IDictionary<string, long> Snapshot();
}

public sealed record EmailEnqueueRequest(Guid TenantId, string ToAddress, string? ToDisplayName, string? Cc, string? Bcc, string FromAddress, string? FromName, string? ReplyTo, string Subject, string HtmlBody, string TextBody, string TemplateKey, string Locale, int TemplateVersion, string? TemplateData, Guid? ProviderConfigurationId, string Status = "Queued", int Priority = 5, DateTime? ScheduledForUtc = null, int? MaxAttempts = null, string? IdempotencyKey = null, string? CorrelationId = null, Guid? CreatedByUserId = null);

public interface ICommunicationService
{
    Task<EmailQueueMessage> EnqueueAsync(EmailEnqueueRequest request, CancellationToken ct = default);
    Task<EmailQueueMessage> EnqueueLocalizedAsync(Guid tenantId, string toAddress, string? toName, string recipientLocale, string templateKey, Dictionary<string, string> data, string? idempotencyKey, Guid? createdByUserId, int priority = 5, DateTime? scheduledForUtc = null, bool deferSave = false, int maxAttempts = 5, CancellationToken ct = default);
    Task<EmailQueueMessage> EnqueueTestAsync(Guid tenantId, string toAddress, string locale, Guid? createdByUserId, CancellationToken ct = default);
}

public interface IMfaTestCodePolicy
{
    bool IsValidForUser(string email, string code);
}

public interface IPlatformMfaCodeService
{
    Task<bool> HasActiveCodesAsync(CancellationToken ct = default);
    Task<bool> VerifyAsync(string code, CancellationToken ct = default);
}

public interface IPlatformLoginPolicy
{
    Task<int> GetRememberMeDaysAsync(CancellationToken ct = default);
}

public interface ILocalizationXmlStore
{
    Task UpsertAsync(string locale, string module, string key, string text, Guid? tenantId, CancellationToken ct = default);
}

public interface IAuditService
{
    Task<AuditEvent> AppendAsync(Guid? tenantId, string action, string resourceType, string? resourceId, string outcome = "Success", object? details = null, Guid? actorUserId = null, Guid? actorMembershipId = null, CancellationToken ct = default);
    Task<AuditChainResult> VerifyChainAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEvent>> ListAsync(Guid? tenantId, int limit = 200, long? afterSequence = null, CancellationToken ct = default);
    Task<PagedResult<AuditEvent>> ListPagedAsync(Guid? tenantId, int page, int pageSize, string? action = null, Guid? actorUserId = null, DateTime? fromUtc = null, DateTime? toUtc = null, string? outcome = null, string? search = null, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEvent>> ListByResourceAsync(Guid? tenantId, string resourceType, string resourceId, int limit = 200, CancellationToken ct = default);
}

public sealed record AuditChainResult(bool Valid, long EventsChecked, long? BrokenSequence, string? Message);
public sealed record StatutoryCalendarResolution(Guid CalendarId, int Version, DateOnly AsOfDate, string Jurisdiction, string Locale, IReadOnlyList<StatutoryHoliday> Holidays);

public interface IAuthorizationService
{
    Task<bool> HasPermissionAsync(Guid? tenantId, Guid? userId, Guid? membershipId, string permissionCode, CancellationToken ct = default);
    Task<AuthorizationDecision> AuthorizeAsync(Guid tenantId, Guid userId, Guid? membershipId, string permissionCode, string? resourceType = null, string? resourceId = null, decimal? amount = null, CancellationToken ct = default);
}

public sealed record AuthorizationDecision(bool Allowed, string Code, string Reason);

public interface ILocaleFormatter
{
    string ResolveLocale(string? requestedLocale, string? userPreference, string? tenantDefault);
    string FormatDate(DateTime utc, string locale, bool banglaNumerals = false);
    string FormatNumber(decimal value, string locale, bool banglaNumerals = false);
    string FormatCurrency(decimal value, string currency, string locale, bool banglaNumerals = false);
    string ToBanglaNumerals(string input);
    string NormalizeSearch(string input);
}

public interface ILocalizationService
{
    Task<string> GetTextAsync(Guid? tenantId, string module, string key, string? requestedLocale, string? userPreference, string? tenantDefault, CancellationToken ct = default);
    Task<string> GetMessageAsync(Guid? tenantId, string code, string? requestedLocale, string? userPreference, string? tenantDefault, CancellationToken ct = default);
    Task<string> ResolveLocaleAsync(Guid? tenantId, Guid? userId, string? explicitLocale, string? acceptLanguage, CancellationToken ct = default);
    Task<bool> CheckCompletenessAsync(CancellationToken ct = default);
}

public interface ILegalRuleProvider
{
    Task<ResolvedLegalRule> ResolveRuleAsync(string ruleKey, DateOnly asOfDate, Guid? tenantId, CancellationToken ct = default);
    Task<LegalRuleValidationResult> ValidateTenantPolicyAsync(Guid tenantId, string ruleKey, decimal value, DateOnly asOfDate, CancellationToken ct = default);
}

public interface IStatutoryCalendarProvider
{
    Task<StatutoryCalendarResolution> ResolveCalendarAsync(Guid? tenantId, DateOnly asOfDate, string? locale, CancellationToken ct = default);
}

public interface IStatutoryTemplateProvider
{
    Task<string> RenderStatutoryTemplateAsync(Guid? tenantId, string templateKey, string locale, DateOnly asOfDate, Dictionary<string, string> data, CancellationToken ct = default);
}

public interface ILegalMinimumPolicyValidator
{
    Task<LegalRuleValidationResult> ValidateTenantPolicyAsync(Guid tenantId, string ruleKey, decimal value, DateOnly asOfDate, CancellationToken ct = default);
}

public sealed record ResolvedLegalRule(string RuleKey, Guid VersionId, int Version, DateOnly EffectiveFrom, DateOnly? EffectiveTo, Dictionary<string, decimal> Parameters, Dictionary<string, string> Labels, string Disclaimer, string? LegalSourceTitle = null, string? LegalReviewReference = null, IReadOnlyList<LegalReviewSignoff>? Signoffs = null);
public sealed record LegalRuleValidationResult(bool Allowed, string Code, string Message, string? RuleKey, int? Version, decimal? RequiredMinimum);

public interface IModuleRegistry
{
    Task<IReadOnlyList<ModuleRegistration>> ListAsync(CancellationToken ct = default);
    Task<PagedResult<ModuleRegistration>> ListPagedAsync(int page, int pageSize, CancellationToken ct = default);
    Task<ModuleRegistration> RegisterAsync(ModuleManifest manifest, CancellationToken ct = default);
    Task<bool> IsModuleEnabledAsync(Guid tenantId, string moduleId, CancellationToken ct = default);
    Task SetTenantModuleAsync(Guid tenantId, string moduleId, bool enabled, CancellationToken ct = default);
    Task<ModuleRegistration> SetGlobalModuleEnabledAsync(string moduleId, bool enabled, CancellationToken ct = default);
}

public sealed class ModuleManifest
{
    public string ModuleId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0.0";
    public string CoreCompatibilityRange { get; set; } = ">=1.0.0 <2.0.0";
    public List<string> Permissions { get; set; } = [];
    public List<string> NavigationKeys { get; set; } = [];
    public List<string> ConfigurationKeys { get; set; } = [];
    public List<string> LocalizationLocales { get; set; } = [];
    public List<string> LegalPolicyHooks { get; set; } = [];
    public List<string> Jobs { get; set; } = [];
    public List<string> Events { get; set; } = [];
    public List<string> Migrations { get; set; } = [];
    public string EntitlementFeatureKey { get; set; } = string.Empty;
    public string DataOwnership { get; set; } = string.Empty;
}

public sealed record BulkImportRequest(Guid TenantId, string ImportType, string FileName, byte[] Content, string Mode, bool DryRun, string IdempotencyKey, string Locale, Guid? UserId, Guid? MembershipId);
public sealed record BulkImportResult(Guid BatchId, string Status, int TotalRows, int ValidRows, int ErrorRows, int CommittedRows, bool DryRun, bool IsBackground);
public interface IBulkImportTypeHandler
{
    string ImportType { get; }
    Task<List<ImportRowError>> ValidateRowAsync(Guid tenantId, Dictionary<string, string> row, int rowNumber, CancellationToken ct = default);
    Task CommitRowAsync(Guid tenantId, Dictionary<string, string> row, Guid? actorUserId, CancellationToken ct = default);
    IReadOnlyList<IReadOnlyList<string>> GetTemplateRows(string locale);
}
public sealed record ImportRowError(int RowNumber, string Column, string Field, string Code, string Message);

public interface IBulkImportFramework
{
    Task<BulkImportResult> SubmitAsync(BulkImportRequest request, CancellationToken ct = default);
    Task ProcessBatchAsync(Guid batchId, CancellationToken ct = default);
    Task<ImportBatch?> GetStatusAsync(Guid tenantId, Guid batchId, CancellationToken ct = default);
    Task<byte[]> GetErrorReportAsync(Guid tenantId, Guid batchId, string locale, CancellationToken ct = default);
    Task<byte[]> GetTemplateAsync(string importType, string format, string locale, CancellationToken ct = default);
    Task CancelAsync(Guid tenantId, Guid batchId, CancellationToken ct = default);
    Task<IReadOnlyList<ImportBatch>> ListBatchesAsync(Guid tenantId, CancellationToken ct = default);
}

public interface IImportExportCodec
{
    Task<List<Dictionary<string, string>>> ReadAsync(string fileName, byte[] content, CancellationToken ct = default);
    byte[] WriteCsv(IEnumerable<IReadOnlyList<string>> rows);
    byte[] WriteXlsx(IEnumerable<IReadOnlyList<string>> rows, string sheetName = "Sheet1");
}

public interface IDocumentStorage
{
    Task<string> SaveAsync(Guid tenantId, string category, string fileName, byte[] content, CancellationToken ct = default);
    Task<byte[]> ReadAsync(string storageKey, CancellationToken ct = default);
    Task<bool> DeleteAsync(string storageKey, CancellationToken ct = default);
}

public interface IIdempotencyService
{
    Task<(bool Replayed, int StatusCode, string ResponseJson)> TryGetReplayAsync(Guid? tenantId, string key, string requestHash, CancellationToken ct = default);
    Task SaveAsync(Guid? tenantId, string key, string requestHash, int statusCode, string responseJson, CancellationToken ct = default);
}

public sealed class IdempotencyService : IIdempotencyService
{
    private readonly IIdempotencyRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    public IdempotencyService(IIdempotencyRepository repo, IUnitOfWork uow, IClock clock) { _repo = repo; _uow = uow; _clock = clock; }
    public async Task<(bool Replayed, int StatusCode, string ResponseJson)> TryGetReplayAsync(Guid? tenantId, string key, string requestHash, CancellationToken ct = default)
    {
        var record = await _repo.GetAsync(tenantId, key, ct);
        if (record is null || record.ExpiresAtUtc <= _clock.UtcNow) return (false, 0, string.Empty);
        if (!string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal)) throw new ErpException(409, ErrorCodes.IdempotencyConflict, "Idempotency key reused with different request.");
        return (true, record.StatusCode, record.ResponseJson);
    }
    public async Task SaveAsync(Guid? tenantId, string key, string requestHash, int statusCode, string responseJson, CancellationToken ct = default)
    {
        var record = await _repo.GetAsync(tenantId, key, ct);
        if (record is null)
        {
            await _repo.AddAsync(new IdempotencyRecord { TenantId = tenantId, Key = key, RequestHash = requestHash, StatusCode = statusCode, ResponseJson = responseJson, ExpiresAtUtc = _clock.UtcNow.AddHours(24) }, ct);
        }
        else
        {
            record.RequestHash = requestHash; record.StatusCode = statusCode; record.ResponseJson = responseJson; record.ExpiresAtUtc = _clock.UtcNow.AddHours(24);
            await _repo.UpdateAsync(record, ct);
        }
        await _uow.SaveChangesAsync(ct);
    }
}

public interface IBackgroundTaskQueue
{
    ValueTask EnqueueImportAsync(Guid batchId);
    ValueTask<Guid> DequeueImportAsync(CancellationToken ct);
}

public interface IPdfRenderer
{
    byte[] RenderTextPdf(string title, string body, string locale);
}

public sealed record ValidationErrorItem(string Field, string Code, string Message);
