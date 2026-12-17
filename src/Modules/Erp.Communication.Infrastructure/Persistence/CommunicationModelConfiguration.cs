using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Communication.Infrastructure.Persistence;

public sealed class CommunicationModelConfiguration : IErpModelConfiguration
{
    public void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        modelBuilder.Entity<EmailQueueMessage>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<EmailQueueMessage>().HasIndex(x => new { x.Status, x.AvailableAtUtc, x.Priority, x.ScheduledForUtc });
        modelBuilder.Entity<EmailQueueMessage>().HasIndex(x => new { x.TenantId, x.IdempotencyKey });
        modelBuilder.Entity<NotificationTemplate>().HasIndex(x => new { x.TenantId, x.Module, x.TemplateKey, x.Locale, x.Version }).IsUnique();
    }
}
