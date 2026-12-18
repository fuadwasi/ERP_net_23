using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Communication.Infrastructure.Persistence;

public sealed class EmailProviderConfigurationRepository : RepositoryBase<EmailProviderConfiguration>, IEmailProviderConfigurationRepository
{
    public EmailProviderConfigurationRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EmailProviderConfiguration>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(p => p.TenantId == tenantId).ToListAsync(ct);
    public async Task<EmailProviderConfiguration?> GetActiveDefaultAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.TenantId == tenantId && p.IsActive && p.IsDefault, ct);
    public override async Task<EmailProviderConfiguration?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == id, ct);
    public Task DeleteAsync(EmailProviderConfiguration config, CancellationToken ct = default) { Set.Remove(config); return Task.CompletedTask; }
}
public sealed class EmailQueueRepository : RepositoryBase<EmailQueueMessage>, IEmailQueueRepository
{
    public EmailQueueRepository(ErpDbContext db) : base(db) { }
    public async Task<EmailQueueMessage?> GetByIdWithTenantAsync(Guid tenantId, Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId, ct);
    public async Task<IReadOnlyList<EmailQueueMessage>> ListAsync(Guid tenantId, string? status = null, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(m => m.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(m => m.Status == status);
        return await q.OrderByDescending(m => m.CreatedAtUtc).Skip((Math.Max(1, page) - 1) * Math.Clamp(pageSize, 1, 200)).Take(Math.Clamp(pageSize, 1, 200)).ToListAsync(ct);
    }
    public async Task<int> CountAsync(Guid tenantId, string? status = null, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(m => m.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(m => m.Status == status);
        return await q.CountAsync(ct);
    }
    public async Task<IReadOnlyList<EmailQueueMessage>> ListFilteredAsync(Guid tenantId, string? status, string? recipientSearch, int page, int pageSize, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(m => m.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(m => m.Status == status);
        if (!string.IsNullOrWhiteSpace(recipientSearch))
        {
            var term = recipientSearch.Trim();
            q = q.Where(m => m.ToAddress.Contains(term) || (m.Subject != null && m.Subject.Contains(term)));
        }
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        var total = await q.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        if (totalPages > 0 && page > totalPages) page = totalPages;
        return await q.OrderByDescending(m => m.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
    }
    public async Task<int> CountFilteredAsync(Guid tenantId, string? status, string? recipientSearch, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(m => m.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(m => m.Status == status);
        if (!string.IsNullOrWhiteSpace(recipientSearch))
        {
            var term = recipientSearch.Trim();
            q = q.Where(m => m.ToAddress.Contains(term) || (m.Subject != null && m.Subject.Contains(term)));
        }
        return await q.CountAsync(ct);
    }
    public async Task<EmailQueueMessage?> FindByIdempotencyAsync(Guid tenantId, string idempotencyKey, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.TenantId == tenantId && m.IdempotencyKey == idempotencyKey, ct);
    public override async Task<EmailQueueMessage?> GetByIdAsync(Guid id, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == id, ct);
}
public sealed class EmailDeliveryAttemptRepository : RepositoryBase<EmailDeliveryAttempt>, IEmailDeliveryAttemptRepository
{
    public EmailDeliveryAttemptRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EmailDeliveryAttempt>> ListByMessageAsync(Guid messageId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(a => a.EmailQueueMessageId == messageId).OrderBy(a => a.AttemptNumber).ToListAsync(ct);
    public async Task RemoveOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default)
    {
        var old = await Set.IgnoreQueryFilters().Where(a => a.StartedAtUtc < cutoffUtc).ToListAsync(ct);
        Set.RemoveRange(old);
    }
}
public sealed class EmailSuppressionRepository : RepositoryBase<EmailSuppression>, IEmailSuppressionRepository
{
    public EmailSuppressionRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<EmailSuppression>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default) => await Set.IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ToListAsync(ct);
    public async Task<EmailSuppression?> GetByEmailAsync(Guid tenantId, string email, CancellationToken ct = default) => await Set.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.EmailAddress == email, ct);
    public Task DeleteAsync(EmailSuppression suppression, CancellationToken ct = default) { Set.Remove(suppression); return Task.CompletedTask; }
}
public sealed class NotificationTemplateRepository : RepositoryBase<NotificationTemplate>, INotificationTemplateRepository
{
    public NotificationTemplateRepository(ErpDbContext db) : base(db) { }
    public async Task<NotificationTemplate?> GetPublishedAsync(Guid? tenantId, string templateKey, string locale, DateTime now, CancellationToken ct = default)
    {
        var candidates = await Set.IgnoreQueryFilters().Where(t => t.TemplateKey == templateKey && t.Locale == locale && t.Status == "Published" && (t.TenantId == null || t.TenantId == tenantId)).ToListAsync(ct);
        return candidates.OrderByDescending(t => t.TenantId.HasValue && tenantId.HasValue && t.TenantId == tenantId).ThenByDescending(t => t.Version).FirstOrDefault();
    }
    public async Task<IReadOnlyList<NotificationTemplate>> ListAsync(Guid? tenantId, string? templateKey = null, CancellationToken ct = default)
    {
        var q = Set.IgnoreQueryFilters().Where(t => t.TenantId == null || t.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(templateKey)) q = q.Where(t => t.TemplateKey == templateKey);
        return await q.OrderBy(t => t.TemplateKey).ThenBy(t => t.Locale).ThenBy(t => t.Version).ToListAsync(ct);
    }
}
public sealed class NotificationMessageRepository : RepositoryBase<NotificationMessage>, INotificationMessageRepository
{
    public NotificationMessageRepository(ErpDbContext db) : base(db) { }
    public async Task<IReadOnlyList<NotificationMessage>> ListByRecipientAsync(Guid tenantId, Guid recipientUserId, CancellationToken ct = default)
        => await Set.IgnoreQueryFilters().Where(n => n.TenantId == tenantId && n.RecipientUserId == recipientUserId).OrderByDescending(n => n.CreatedAtUtc).ToListAsync(ct);
}
