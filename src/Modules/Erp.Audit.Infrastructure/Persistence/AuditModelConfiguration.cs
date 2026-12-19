using Erp.Application;
using Erp.Domain.Entities;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Erp.Modules.Audit.Infrastructure.Persistence;

public sealed class AuditModelConfiguration : IErpModelConfiguration
{
    public void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        modelBuilder.Entity<AuditEvent>().HasIndex(x => new { x.TenantId, x.SequenceNumber });
        modelBuilder.Entity<AuditEvent>().HasIndex(x => new { x.TenantId, x.ResourceType, x.ResourceId, x.OccurredAtUtc });
    }
}
